using GestoresDeNegocio.TrabajosSometidos;
using ServicioDeDatos.TrabajosSometidos;
using ServicioDeDatos;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using GestorDeElementos;
using ServicioDeDatos.Guarderias;
using GestorDeElementos.Extensores;
using Utilidades;
using Gestor.Errores;
using ServicioDeDatos.Terceros;
using ServicioDeDatos.Ventas;
using ModeloDeDto.Guarderias;
using System.IO;
using System.Linq;
using GestoresDeNegocio.SistemaDocumental;

namespace GestoresDeNegocio.Guarderias
{
    public enum enumTrabajosDeGuarderias
    {
        [Description("Elimina los permisos de agenda de los puestos de trabajo")]
        AnularPermisosDeAgendas,
        [Description("Genera la declaración del modelo 233 de una sociedad y un ejercicio")]
        CrearModelo233Dto
    }

    public class TrabajosDeGuarderia
    {
        public static TrabajoDeUsuarioDtm SometerAnularPermisosDeAgendas(ContextoSe contexto)
        {
            var dll = Assembly.GetExecutingAssembly().GetName().Name;
            var clase = typeof(TrabajosDeGuarderia).FullName;
            var ts = GestorDeTrabajosSometido.CrearObtener(contexto, enumTrabajosDeGuarderias.AnularPermisosDeAgendas.Descripcion(), dll,clase, nameof(enumTrabajosDeGuarderias.AnularPermisosDeAgendas), comunicarFin: false);
            var datosDeCreacion = new Dictionary<string, object>
            {
                { nameof(TrabajoDeUsuarioDtm.Planificado), DateTime.Now.AddDays(1) },
                { nameof(TrabajoDeUsuarioDtm.Periodicidad), 86400}
            };
            return GestorDeTrabajosDeUsuario.CrearSiNoEstaPendiente(contexto, ts, datosDeCreacion);
        }

        public static void AnularPermisosDeAgendas(EntornoDeTrabajo entorno)
        {
            var contexto = entorno.contextoDelProceso;
            contexto.IniciarTraza(nameof(AnularPermisosDeAgendas));
            try
            {
                if (!ExtensorDeGuarderias.ModuloActivo(contexto))
                {
                    entorno.CrearTraza($"Modulo de guarderia no activo");
                    return;
                }
                var ultimaEjecucion = entorno.TrabajoSometido.UltimaEjecucion(contexto);
                var filtros = new List<ClausulaDeFiltrado>
                {
                    new ClausulaDeFiltrado(nameof(CursoDeGuarderiaDtm.Fin), enumCriteriosDeFiltrado.menor, DateTime.Now.Date)
                };
                if (ultimaEjecucion != null) filtros.Add(new ClausulaDeFiltrado(nameof(CursoDeGuarderiaDtm.Fin), enumCriteriosDeFiltrado.mayorIgual, ultimaEjecucion.Terminado));
                var cursosTerminados = contexto.SeleccionarTodos<CursoDeGuarderiaDtm>(filtros);
                if (cursosTerminados.Count > 0)
                {
                    foreach (var curso in cursosTerminados)
                    {
                        var tran = contexto.IniciarTransaccion();
                        try
                        {
                            var matriculados = curso.Detalles<InfanteDeUnCursoDtm>(contexto, aplicarJoin: true);
                            foreach (var matriculado in matriculados)
                            {
                                matriculado.Infante(contexto).Agenda(contexto).DesasignarPermisoAlPuesto(contexto, curso.IdGestor, ServicioDeDatos.Seguridad.enumModoDeAccesoDeDatos.Consultor);
                                matriculado.Infante(contexto).Agenda(contexto).DesasignarPermisoAlPuesto(contexto, curso.IdConsultor, ServicioDeDatos.Seguridad.enumModoDeAccesoDeDatos.Gestor);
                            }
                            contexto.Commit(tran);
                            entorno.CrearTraza($"Acceso a las agendas del curso '{curso.Expresion}' quitadas");
                        }
                        catch(Exception ex)
                        {
                            entorno.AnotarError($"No se ha podido anular el permiso a la agenda del curso '{curso.Expresion}'", ex);
                            contexto.Rollback(tran);
                        }
                    }
                }
                entorno.CrearTraza($"Fin del proceso realizado");
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }
        //-------------------------------------------------------------------------------------------------------------
        // Modelo 233: declaración informativa de gastos en guarderías de una sociedad y un ejercicio
        //-------------------------------------------------------------------------------------------------------------

        // Valida que el usuario intervenga la sociedad, que la declaración del ejercicio no esté presentada y que haya facturas que declarar,
        // y somete el trabajo que la genera
        public static TrabajoDeUsuarioDtm SometerCrearModelo233(ContextoSe contexto, int idSociedad, int ejercicio)
        {
            if (ejercicio < 2000 || ejercicio > DateTime.Now.Year)
                GestorDeErrores.Emitir($"El ejercicio '{ejercicio}' no es válido");

            // sin naturalezas definidas en GUARDERIA_NATURALEZAS_DEL_MODELO233 no hay nada que declarar: error para que se defina el parámetro
            GeneradorDelModelo233.NaturalezasDelModelo233(contexto, errorSiNoHay: true);

            var sociedad = contexto.SeleccionarPorId<SociedadDtm>(idSociedad);
            GestorDelModelo233.ValidarInterventor(contexto, sociedad);
            ValidarQueNoEstaPresentado(contexto, sociedad, ejercicio);
            GeneradorDelModelo233.Autorizacion(contexto, sociedad);

            var registros = new GeneradorDelModelo233(contexto, sociedad, ejercicio).Componer();
            if (registros.Count == 0)
                GestorDeErrores.Emitir($"No hay facturas emitidas en el ejercicio {ejercicio} a los padres de los niños de la guardería de la sociedad '{sociedad.Expresion}' que declarar en el modelo 233");

            var dll = Assembly.GetExecutingAssembly().GetName().Name;
            var clase = typeof(TrabajosDeGuarderia).FullName;
            var ts = GestorDeTrabajosSometido.CrearObtener(contexto, enumTrabajosDeGuarderias.CrearModelo233Dto.Descripcion(), dll, clase, nameof(enumTrabajosDeGuarderias.CrearModelo233Dto), comunicarFin: true);

            var parametrosEntrada = new Dictionary<string, object> {
                { nameof(ModeloDeDto.Guarderias.CrearModelo233Dto.IdSociedad), idSociedad },
                { nameof(ModeloDeDto.Guarderias.CrearModelo233Dto.Ejercicio), ejercicio }
            };
            var datosDeCreacion = new Dictionary<string, object>
            {
                { nameof(TrabajoDeUsuarioDtm.Parametros), parametrosEntrada.ToJson() },
                { nameof(TrabajoDeUsuarioDtm.Planificado), DateTime.Now.AddMinutes(-1) }
            };

            return GestorDeTrabajosDeUsuario.Crear(contexto, ts, datosDeCreacion);
        }

        private static void ValidarQueNoEstaPresentado(ContextoSe contexto, SociedadDtm sociedad, int ejercicio)
        {
            var presentado = contexto.Set<Modelo233Dtm>().Any(m => m.IdSociedad == sociedad.Id && m.Ejercicio == ejercicio && (m.IdJustificante != null || m.CSV != null));
            if (presentado)
                GestorDeErrores.Emitir($"El modelo 233 de la sociedad '{sociedad.Expresion}' del ejercicio {ejercicio} ya está presentado, no se puede volver a generar");
        }

        // Punto de entrada del trabajo: elimina la declaración no presentada del ejercicio (cabecera y facturas), genera el fichero para la
        // AEAT, lo sube al sistema documental y registra la declaración con las facturas que la componen
        public static void CrearModelo233Dto(EntornoDeTrabajo entorno)
        {
            var contexto = entorno.contextoDelProceso;
            Dictionary<string, object> parametros = entorno.TrabajoDeUsuario.Parametros.ToDiccionarioDeParametros();
            var idSociedad = (int)parametros.LeerValor<long>(nameof(ModeloDeDto.Guarderias.CrearModelo233Dto.IdSociedad));
            var ejercicio = (int)parametros.LeerValor<long>(nameof(ModeloDeDto.Guarderias.CrearModelo233Dto.Ejercicio));

            contexto.IniciarTraza(nameof(enumTrabajosDeGuarderias.CrearModelo233Dto));
            try
            {
                var sociedad = contexto.SeleccionarPorId<SociedadDtm>(idSociedad);
                ValidarQueNoEstaPresentado(contexto, sociedad, ejercicio);

                var generador = new GeneradorDelModelo233(contexto, sociedad, ejercicio, traza => entorno.CrearTraza(traza));
                var autorizacion = GeneradorDelModelo233.Autorizacion(contexto, sociedad);
                var registros = generador.Componer();
                if (registros.Count == 0)
                    GestorDeErrores.Emitir($"No hay facturas emitidas en el ejercicio {ejercicio} que declarar en el modelo 233 de la sociedad '{sociedad.Expresion}'");

                var ruta = generador.Fichero(registros, autorizacion, Path.Combine(CacheDeVariable.Cfg_RutaDeDescarga, Guid.NewGuid().ToString("N")));

                var tran = contexto.IniciarTransaccion();
                try
                {
                    var anterior = contexto.Set<Modelo233Dtm>().FirstOrDefault(m => m.IdSociedad == idSociedad && m.Ejercicio == ejercicio);
                    if (anterior is not null)
                    {
                        contexto.Set<FacturaDelModelo233Dtm>().RemoveRange(contexto.Set<FacturaDelModelo233Dtm>().Where(f => f.IdModelo233 == anterior.Id).ToList());
                        contexto.Set<Modelo233Dtm>().Remove(anterior);
                        contexto.SaveChanges();
                        entorno.CrearTraza($"Eliminada la declaración no presentada del ejercicio {ejercicio}");
                    }

                    var modelo = new Modelo233Dtm
                    {
                        IdSociedad = idSociedad,
                        Ejercicio = ejercicio,
                        IdArchivo = contexto.SubirArchivo(ruta),
                        IdUsuaCrea = contexto.DatosDeConexion.IdUsuario,
                        FechaCreacion = DateTime.Now
                    };
                    contexto.Set<Modelo233Dtm>().Add(modelo);
                    contexto.SaveChanges();

                    var facturas = registros.SelectMany(r => r.Facturas).Select(f => f.Id).Distinct();
                    contexto.Set<FacturaDelModelo233Dtm>().AddRange(facturas.Select(idFactura => new FacturaDelModelo233Dtm { IdModelo233 = modelo.Id, IdFacturaEmt = idFactura }));
                    contexto.SaveChanges();

                    contexto.Commit(tran);
                    entorno.CrearTraza($"{GestorDelModelo233.Nombre(sociedad, ejercicio)}: {registros.Count} niños declarados, {facturas.Count()} facturas, {registros.Sum(r => r.Gastos):0.00} € de gastos");
                }
                catch
                {
                    contexto.Rollback(tran);
                    throw;
                }
            }
            catch (Exception e)
            {
                entorno.AnotarError(e);
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

    }
}
