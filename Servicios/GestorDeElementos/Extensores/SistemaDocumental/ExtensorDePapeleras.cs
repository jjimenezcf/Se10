using Gestor.Errores;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.SistemaDocumental;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using Utilidades;

namespace GestorDeElementos.Extensores
{
    // Papelera de un elemento: archivador del tipo de copia de seguridad (parámetro ARC_Tipo_Papelera) vinculado al elemento como uno más de
    // sus archivadores. Al eliminar un archivo anexado al elemento que no está anexado en ningún otro sitio, en vez de borrarlo se lleva a su
    // papelera (si ARC_Papelera_Habilitada); desde ahí el usuario lo puede recuperar al elemento, quitar o vaciarla (OperarConLaPapelera). El trabajo de vaciar papeleras
    // elimina los archivos que llevan en ella más de ARC_Meses_En_Papelera meses y las papeleras que se quedan vacías.
    // Las papeleras no se muestran en las listas de archivadores, y quien es gestor del elemento lo es de su papelera (ApiDePermisos).
    public static class ExtensorDePapeleras
    {
        public static bool EsPapelera(this ArchivadorDtm archivador)
        {
            var idTipo = ParametrosDeArchivadores.IdTipoPapelera;
            return idTipo > 0 && archivador.IdTipo == idTipo;
        }

        // Si al quitar el último vínculo de un archivo con un elemento de este negocio se lleva a la papelera en vez de borrarlo
        public static bool UsaPapelera(this enumNegocio negocio)
        => negocio != enumNegocio.Archivador && negocio != enumNegocio.Carpeta
           && negocio.UsaArchivadores()
           && ParametrosDeArchivadores.IdTipoPapelera > 0
           && ParametrosDeArchivadores.PapeleraHabilitada;

        public static ArchivadorDtm Papelera(this enumNegocio negocio, ContextoSe contexto, int idElemento)
        {
            var idTipo = ParametrosDeArchivadores.IdTipoPapelera;
            if (idTipo == 0 || !negocio.UsaArchivadores())
                return null;

            var archivadores = negocio.Archivadores(contexto).Where(v => v.idElemento1 == idElemento).Select(v => v.idElemento2);
            return contexto.Set<ArchivadorDtm>().FirstOrDefault(a => a.IdTipo == idTipo && archivadores.Contains(a.Id));
        }

        public static int? IdPapelera(this enumNegocio negocio, ContextoSe contexto, int idElemento) => negocio.Papelera(contexto, idElemento)?.Id;

        // Anexa el archivo a la papelera del elemento (la crea si no la tiene). Hay que llamarlo antes o después de quitar el vínculo del archivo
        // con el elemento, pero siempre en lugar de eliminar el archivo
        public static ArchivadorDtm EnviarALaPapelera(this IRegistro elemento, ContextoSe contexto, enumNegocio negocio, ArchivoDtm archivo)
        {
            var papelera = negocio.Papelera(contexto, elemento.Id) ?? CrearPapelera(contexto, negocio, elemento);
            var sinValidar = new Dictionary<string, object> { { ltrParametrosNeg.ValidarPermisosDePersistencia, false } };

            GestorDeVinculos.Vincular(contexto, enumNegocio.Archivador, enumNegocio.Archivos, papelera.Id, archivo.Id, sinValidar);

            var referencia = ReferenciaDelElemento(contexto, negocio, elemento);
            archivo.AuditarOperacion(contexto, ltrDeAuditoriaDeArchivo.EnviarALaPapelera
                .Replace("[0]", contexto.DatosDeConexion.Login)
                .Replace("[1]", DateTime.Now.ToString(FormatoDeFecha))
                .Replace("[2]", $"Eliminado de '{referencia}'"));

            if (elemento is IUsaTraza conTraza)
                conTraza.CrearTraza(contexto, "Archivo enviado a la papelera", $"Se ha eliminado el archivo '{archivo.Nombre}' y se ha llevado a la papelera '{papelera.Nombre}'");

            VinculoSql.BlanquearCacheDeAnexados(contexto, typeof(ArchivadorDtm), papelera.Id);
            ServicioDeCaches.EliminarElemento(CacheDe.Arc_ListaDeArchivosExt, papelera.Id.ToString());
            ServicioDeCaches.EliminarElemento(CacheDe.Arc_CantidadDeArchivos, papelera.Id.ToString());
            return papelera;
        }

        // Si la papelera se ha quedado sin archivos ni carpetas se elimina: se quitan sus vínculos con los elementos, sus observaciones, sus
        // trazas y finalmente el archivador. Se hace como administrador: lo pide el sistema, no el usuario (que puede ser sólo gestor del elemento)
        public static bool EliminarSiEstaVacia(this ArchivadorDtm papelera, ContextoSe contexto)
        {
            ServicioDeCaches.EliminarElemento(CacheDe.Arc_HayCarpetas, papelera.Id.ToString());
            if (!papelera.EsPapelera() || papelera.TieneArchivos(contexto) || papelera.HayCarpetas(contexto))
                return false;

            var usuarioDeConexion = contexto.SeleccionarPorId<UsuarioDtm>(contexto.DatosDeConexion.IdUsuario);
            var otorgado = usuarioDeConexion.OtorgarAdministrador(contexto);
            try
            {
                var sinValidar = new Dictionary<string, object> { { ltrParametrosNeg.ValidarPermisosDePersistencia, false } };
                foreach (var (negocio, idElemento) in papelera.ElementosDeLaPapelera(contexto))
                {
                    GestorDeVinculos.BorrarVinculo(contexto, negocio, enumNegocio.Archivador, idElemento, papelera.Id, sinValidar);
                    VinculoSql.BlanquearCacheDeAnexados(contexto, negocio.TipoDtm(), idElemento);
                }

                var parametrosDeBorrado = new Dictionary<string, object> { { ltrDeObservaciones.CreadaPorAdminSe, true }, { ltrDeObservaciones.PermitirEliminar, true } };
                foreach (var observacion in enumNegocio.Archivador.Observaciones(contexto).Where(o => o.IdElemento == papelera.Id).ToList())
                    observacion.EliminarObservacion(contexto, parametrosDeBorrado);

                // bloqueos, desbloqueos... que se anotan en la papelera al operar con ella
                var gestorDeTrazas = GestorDeTrazas.Gestor(contexto, enumNegocio.Archivador);
                foreach (var traza in enumNegocio.Archivador.Trazas(contexto).Where(t => t.IdElemento == papelera.Id).ToList())
                    gestorDeTrazas.PersistirRegistro(traza, new ParametrosDeNegocio(enumTipoOperacion.Eliminar) { ValidarPermisosDePersistencia = false });

                papelera.Eliminar(contexto, sinValidar);
            }
            finally
            {
                usuarioDeConexion.AnularAdministrador(contexto, otorgado);
            }
            return true;
        }

        public enum enumOperacionDePapelera { Quitar, Recuperar, Vaciar }

        // Opciones del menú de edición de una papelera (sólo deja descargar o zipear sus archivos):
        //  - Quitar: elimina definitivamente los archivos indicados
        //  - Recuperar: los vuelve a anexar al elemento de la papelera y los quita de ella
        //  - Vaciar: elimina definitivamente todos sus archivos
        // Si se queda vacía la papelera se elimina (ApiDeArchivos.QuitarAnexado). Devuelve el número de archivos tratados
        public static int OperarConLaPapelera(this ArchivadorDtm papelera, ContextoSe contexto, enumOperacionDePapelera operacion, List<int> idsDeArchivos)
        {
            if (!papelera.EsPapelera())
                GestorDeErrores.Emitir($"El archivador '{papelera.Nombre}' no es una papelera");

            if (!contexto.DatosDeConexion.EsAdministrador && papelera.ModoDeAccesoALaPapelera(contexto) != enumModoDeAccesoDeDatos.Gestor)
                GestorDeErrores.Emitir($"Para operar con la papelera '{papelera.Nombre}' ha de ser gestor del elemento al que pertenece");

            var archivosDeLaPapelera = papelera.Vinculados<ArchivoDtm>(contexto).Select(a => a.Id).ToList();
            var ids = operacion == enumOperacionDePapelera.Vaciar
                ? archivosDeLaPapelera
                : (idsDeArchivos ?? new List<int>()).Distinct().ToList();

            if (ids.Count == 0)
                GestorDeErrores.Emitir(operacion == enumOperacionDePapelera.Vaciar ? "La papelera no tiene archivos" : "Ha de marcar los archivos de la papelera");

            var noEstan = ids.Where(id => !archivosDeLaPapelera.Contains(id)).ToList();
            if (noEstan.Count > 0)
                GestorDeErrores.Emitir($"Hay archivos marcados que no están en la papelera '{papelera.Nombre}'");

            (enumNegocio negocio, int idElemento) destino = default;
            IRegistro elemento = null;
            if (operacion == enumOperacionDePapelera.Recuperar)
            {
                var elementos = papelera.ElementosDeLaPapelera(contexto);
                if (elementos.Count != 1)
                    GestorDeErrores.Emitir($"La papelera '{papelera.Nombre}' ha de estar vinculada a un único elemento para recuperar sus archivos y lo está a {elementos.Count}");
                destino = elementos[0];
                elemento = (IRegistro)destino.negocio.LeerRegistro(contexto, destino.idElemento);
            }

            var usuarioDeConexion = contexto.SeleccionarPorId<UsuarioDtm>(contexto.DatosDeConexion.IdUsuario);
            var otorgado = usuarioDeConexion.OtorgarAdministrador(contexto);
            try
            {
                var sinValidar = new Dictionary<string, object> { { ltrParametrosNeg.ValidarPermisosDePersistencia, false } };
                foreach (var id in ids)
                {
                    var archivo = contexto.SeleccionarPorId<ArchivoDtm>(id);
                    if (operacion == enumOperacionDePapelera.Recuperar)
                    {
                        // primero se anexa al elemento, así al quitarlo de la papelera no se queda sin referencias y no se elimina
                        GestorDeVinculos.Vincular(contexto, destino.negocio, enumNegocio.Archivos, destino.idElemento, archivo.Id, sinValidar);
                        VinculoSql.BlanquearCacheDeAnexados(contexto, destino.negocio.TipoDtm(), destino.idElemento);
                        archivo.AuditarOperacion(contexto, ltrDeAuditoriaDeArchivo.Mover
                            .Replace("[0]", contexto.DatosDeConexion.Login)
                            .Replace("[1]", DateTime.Now.ToString(FormatoDeFecha))
                            .Replace("[2]", $"Recuperado de la papelera '{papelera.Nombre}'"));
                        if (elemento is IUsaTraza conTraza)
                            conTraza.CrearTraza(contexto, "Archivo recuperado de la papelera", $"Se ha recuperado el archivo '{archivo.Nombre}' de la papelera '{papelera.Nombre}'");
                    }

                    papelera.QuitarAnexado(contexto, archivo.Id, validarPersistencia: false, QuitarDeRestoDeAnexados: false);
                }
            }
            finally
            {
                usuarioDeConexion.AnularAdministrador(contexto, otorgado);
            }
            return ids.Count;
        }

        private static ArchivadorDtm CrearPapelera(ContextoSe contexto, enumNegocio negocio, IRegistro elemento)
        {
            var idCg = elemento is IUsaCg conCg && conCg.IdCg > 0
                ? conCg.IdCg
                : ExtensionCentrosGestores.Cfg_CG_De_Documentacion(contexto).Id;

            var papelera = new ArchivadorDtm
            {
                IdCg = idCg,
                IdTipo = ParametrosDeArchivadores.IdTipoPapelera,
                Nombre = $"Papelera de {ReferenciaDelElemento(contexto, negocio, elemento)}".Left(250),
                Descripcion = "Archivos eliminados del elemento; se eliminan definitivamente al cabo de unos meses (parámetro ARC_Meses_En_Papelera)",
            }.InsertarComoAdministrador(contexto);

            GestorDeVinculos.Vincular(contexto, negocio, enumNegocio.Archivador, elemento.Id, papelera.Id,
                new Dictionary<string, object> { { ltrParametrosNeg.ValidarPermisosDePersistencia, false } });
            return papelera;
        }

        private static string ReferenciaDelElemento(ContextoSe contexto, enumNegocio negocio, IRegistro elemento)
        {
            var referencia = elemento is IElementoDtm conReferencia ? conReferencia.Referencia(contexto) : elemento.Id.ToString();
            return $"{negocio.Singular().ToLower()}: {referencia}";
        }

        // Quien es gestor de alguno de los elementos a los que está vinculada la papelera es gestor de la papelera, y si solo los puede consultar
        // es consultor; null si la papelera no está vinculada a ningún elemento (se aplica la seguridad normal de los archivadores)
        public static enumModoDeAccesoDeDatos? ModoDeAccesoALaPapelera(this ArchivadorDtm papelera, ContextoSe contexto)
        {
            enumModoDeAccesoDeDatos? modo = null;
            foreach (var (negocio, idElemento) in papelera.ElementosDeLaPapelera(contexto))
            {
                var modoAlElemento = ApiDePermisos.LeerModoDeAcceso(contexto, negocio, idElemento);
                if (modoAlElemento.SoyGestor())
                    return enumModoDeAccesoDeDatos.Gestor;

                if (modoAlElemento.SoyConsultor())
                    modo = enumModoDeAccesoDeDatos.Consultor;
                else if (modo is null)
                    modo = enumModoDeAccesoDeDatos.SinPermiso;
            }
            return modo;
        }

        // Elementos a los que está vinculada la papelera (normalmente uno)
        public static List<(enumNegocio negocio, int idElemento)> ElementosDeLaPapelera(this ArchivadorDtm papelera, ContextoSe contexto)
        {
            var elementos = new List<(enumNegocio negocio, int idElemento)>();
            foreach (var negocio in NegociosDeSe.VinculadosConArchivadores())
            {
                var vinculos = VinculoSql.LeerVinculosAl(contexto, negocio.TipoDtm(), enumNegocio.Archivador, typeof(ArchivadorDtm), papelera.Id, filtros: null);
                elementos.AddRange(vinculos.Select(v => (negocio, v.idElemento1)));
            }
            return elementos;
        }

        public const string FormatoDeFecha = "dd-MM-yyyy HH:mm:ss";

        // Fecha en la que el archivo se envió por última vez a la papelera, según su auditoría; null si no consta
        public static DateTime? EnviadoALaPapeleraEl(this ArchivoDtm archivo, ContextoSe contexto)
        {
            var prefijo = $"{ltrDeAuditoriaDeArchivo.enuAccion.Papelera}:";
            var auditoria = contexto.Set<AuditoriaDeUnArchivoDtm>()
                .Where(a => a.IdArchivo == archivo.Id && a.Auditoria.StartsWith(prefijo))
                .OrderByDescending(a => a.Id)
                .Select(a => a.Auditoria)
                .FirstOrDefault();

            if (auditoria is null)
                return null;

            var fecha = Regex.Match(auditoria, @"\((\d{2}-\d{2}-\d{4} \d{2}:\d{2}:\d{2})\)");
            return fecha.Success && DateTime.TryParseExact(fecha.Groups[1].Value, FormatoDeFecha, CultureInfo.InvariantCulture, DateTimeStyles.None, out var enviado)
                ? enviado
                : null;
        }
    }
}
