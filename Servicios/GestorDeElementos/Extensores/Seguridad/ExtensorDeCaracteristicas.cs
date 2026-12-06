using ServicioDeDatos;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Seguridad;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestorDeElementos.Extensores
{
    // Características del usuario conectado (permisos de la clase Caracteristica, ver enumCaracteristica). Se leen de la vista de permisos
    // efectivos del usuario (USUARIO_PERMISO: los de los roles de sus puestos y los directos de sus puestos), así que no dependen del
    // trabajo de generar seguridad, y se cachean por usuario (CacheDe.Permisos_Caracteristica). La caché se vacía (EliminarCacheDeCaracteristicas)
    // al cambiar los roles o los permisos directos de un puesto, los permisos de un rol o los puestos de un usuario. El administrador las
    // tiene todas
    public static class ExtensorDeCaracteristicas
    {
        public static bool TieneLaCaracteristica(this ContextoSe contexto, enumCaracteristica caracteristica)
        {
            if (contexto.DatosDeConexion.EsAdministrador)
                return true;

            var idPermiso = IdDelPermiso(contexto, caracteristica);
            return idPermiso > 0 && contexto.CaracteristicasDelUsuario().Contains(idPermiso);
        }

        public static bool EsAlmacenero(this ContextoSe contexto) => contexto.TieneLaCaracteristica(enumCaracteristica.Almacenero);

        // Lo que mueve el stock de un almacén (dar entrada a una compra, devolverla al proveedor, recuentos y regularizaciones, servir a obra)
        // sólo lo hace el almacenero
        public static void ValidarQueEsAlmacenero(this ContextoSe contexto, string accion)
        {
            if (!contexto.EsAlmacenero())
                Gestor.Errores.GestorDeErrores.Emitir($"No puede {accion}: sólo lo puede hacer quien tiene la característica de almacenero ('{enumCaracteristica.Almacenero.NombreDelPermiso()}')");
        }

        // Ids de los permisos de la clase Caracteristica que tiene el usuario conectado
        public static List<int> CaracteristicasDelUsuario(this ContextoSe contexto)
        {
            var idUsuario = contexto.DatosDeConexion.IdUsuario;
            var cache = ServicioDeCaches.Obtener(CacheDe.Permisos_Caracteristica);
            var indice = idUsuario.ToString();
            if (!cache.ContainsKey(indice))
            {
                var clase = enumClaseDePermiso.Caracteristica.ToString();
                cache[indice] = contexto.Set<UsuariosDeUnPermisoDtm>()
                    .Where(up => up.IdUsuario == idUsuario && contexto.Set<PermisoDtm>().Any(p => p.Id == up.IdPermiso && p.Clase.Nombre == clase))
                    .Select(up => up.IdPermiso)
                    .Distinct()
                    .ToList();
            }
            return (List<int>)cache[indice];
        }

        // Id del permiso "CARACTERISTICA: <descripción>"; 0 si aún no se ha creado (no se cachea, para verlo en cuanto lo cree el inicializador)
        private static int IdDelPermiso(ContextoSe contexto, enumCaracteristica caracteristica)
        {
            var nombre = caracteristica.NombreDelPermiso();
            var cache = ServicioDeCaches.Obtener(CacheDe.Permisos_PermisoDeCaracteristica);
            if (cache.ContainsKey(nombre))
                return (int)cache[nombre];

            var id = contexto.Set<PermisoDtm>().Where(p => p.Nombre == nombre).Select(p => p.Id).FirstOrDefault();
            if (id > 0)
                cache[nombre] = id;
            return id;
        }

        // Al cambiar los roles o los permisos directos de un puesto, los permisos de un rol o los puestos de un usuario
        public static void EliminarCacheDeCaracteristicas()
        {
            ServicioDeCaches.EliminarCache(CacheDe.Permisos_Caracteristica);
        }
    }
}
