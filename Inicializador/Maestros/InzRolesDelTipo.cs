using GestorDeElementos;
using GestorDeElementos.Extensores;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Seguridad;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace Inicializador
{
    // Roles de datos de un tipo de un negocio, para no tener que definirlos a mano en cada implantación: los crea (o completa) el inicializador
    // del negocio en su método de permisos, después de definir sus estados, transiciones y tipos.
    //   - "<Negocio>: (Gestor) <Tipo>": gestor del tipo, los estados en los que se trabaja el elemento y las transiciones del usuario
    //   - "<Negocio>: (Consultor) <Tipo>": consultor del tipo
    // p.ej. "Devolución de obra: (Gestor) DDO: General". Los permisos de los centros gestores no van en estos roles (se dan por CG).
    public static class InzRolesDelTipo
    {
        public static string NombreDelRol(enumNegocio negocio, enumModoDeAccesoDeDatos modo, string nombreDelTipo) => $"{negocio.Singular()}: ({modo}) {nombreDelTipo}";

        /// <summary>
        /// Crea los roles de gestor y de consultor del tipo con los estados y transiciones del gestor indicados (sus nombres, los del Inz).
        /// Si no se indican (null) se deducen del flujo del tipo, ver EstadosDelGestor y TransicionesDelGestor. Si el rol ya existe se le
        /// añaden los permisos que le falten
        /// </summary>
        public static void CrearRoles(ContextoSe contexto, enumNegocio negocio, string nombreDelTipo, IEnumerable<string> estadosDelGestor = null, IEnumerable<string> transicionesDelGestor = null)
        {
            contexto.IniciarTraza($"Roles del tipo '{nombreDelTipo}' {negocio.ConArticulo()}");
            try
            {
                // se leen sin caché: el inicializador acaba de crear los tipos, los estados y las transiciones
                ServicioDeCaches.EliminarElemento(CacheDe.Tipos, negocio.ToString());
                ServicioDeCaches.EliminarElemento(CacheDe.Negocio_Transiciones, negocio.ToString());

                var tipo = negocio.Tipos(contexto).FirstOrDefault(t => t.Nombre == nombreDelTipo);
                if (tipo is null)
                    Gestor.Errores.GestorDeErrores.Emitir($"No se ha definido el tipo '{nombreDelTipo}' {negocio.ConArticulo()}, no se pueden crear sus roles");

                // un tipo sin flujo (p.ej. los de archivador) no tiene estados ni transiciones: sus roles sólo llevan el permiso del tipo
                var conFlujo = tipo is TipoConFlujoDtm;
                var estados = conFlujo ? contexto.Estados(negocio).ToList() : new List<EstadoDtm>();
                var transiciones = conFlujo ? negocio.Transiciones(contexto) : new List<TransicionDtm>();

                var permisosDelGestor = new List<int> { tipo.IdPermisoDeGestor };
                var idsDeEstados = estadosDelGestor is null
                    ? EstadosDelGestor(tipo, estados, transiciones)
                    : estadosDelGestor.Select(nombre => Estado(estados, nombre, negocio).Id).ToList();
                permisosDelGestor.AddRange(estados.Where(e => idsDeEstados.Contains(e.Id)).Select(e => e.IdPermiso));
                permisosDelGestor.AddRange(transicionesDelGestor is null
                    ? TransicionesDelGestor(idsDeEstados, transiciones).Select(t => t.IdPermiso)
                    : transicionesDelGestor.Select(nombre => Transicion(transiciones, nombre, negocio).IdPermiso));

                CrearRol(contexto, NombreDelRol(negocio, enumModoDeAccesoDeDatos.Gestor, nombreDelTipo),
                    $"Gestiona {negocio.Plural(true)} del tipo '{nombreDelTipo}': el tipo, los estados en los que se trabajan y las transiciones del usuario", permisosDelGestor);
                CrearRol(contexto, NombreDelRol(negocio, enumModoDeAccesoDeDatos.Consultor, nombreDelTipo),
                    $"Consulta {negocio.Plural(true)} del tipo '{nombreDelTipo}'", new List<int> { tipo.IdPermisoDeConsultor });
            }
            finally
            {
                contexto.CerrarTraza();
            }
        }

        /// <summary>
        /// Crea los roles de gestor y de consultor de todos los tipos activos del negocio, con los estados y transiciones del gestor deducidos
        /// del flujo de cada tipo (ver CrearRoles). Lo llaman los inicializadores de los negocios tras crear sus tipos; es idempotente, así que
        /// en negocios con varios inicializadores (expedientes, tareas) cada uno completa los roles de todos los tipos
        /// </summary>
        public static void CrearRolesDeLosTipos(ContextoSe contexto, enumNegocio negocio)
        {
            ServicioDeCaches.EliminarElemento(CacheDe.Tipos, negocio.ToString());
            foreach (var nombre in negocio.Tipos(contexto).Where(t => t.Activo).Select(t => t.Nombre).ToList())
                CrearRoles(contexto, negocio, nombre);
        }

        /// <summary>
        /// Añade al rol de gestor de cada tipo activo del negocio las transiciones del usuario indicadas (sus nombres, los del Inz) que no se
        /// deducen del flujo: las que salen de un estado terminado o cancelado (p.ej. reabrir), ver TransicionesDelGestor. Crea los roles si
        /// no existen; es idempotente
        /// </summary>
        public static void AnadirTransicionesAlGestor(ContextoSe contexto, enumNegocio negocio, params string[] transicionesDelUsuario)
        {
            ServicioDeCaches.EliminarElemento(CacheDe.Negocio_Transiciones, negocio.ToString());
            var transiciones = negocio.Transiciones(contexto);
            var permisos = transicionesDelUsuario.Select(nombre => Transicion(transiciones, nombre, negocio).IdPermiso).ToList();
            ServicioDeCaches.EliminarElemento(CacheDe.Tipos, negocio.ToString());
            foreach (var tipo in negocio.Tipos(contexto).Where(t => t.Activo).Select(t => t.Nombre).ToList())
                CrearRol(contexto, NombreDelRol(negocio, enumModoDeAccesoDeDatos.Gestor, tipo),
                    $"Gestiona {negocio.Plural(true)} del tipo '{tipo}': el tipo, los estados en los que se trabajan y las transiciones del usuario", permisos);
        }

        private static void CrearRol(ContextoSe contexto, string nombre, string descripcion, IEnumerable<int> permisos)
        {
            var rol = new RolDtm { Nombre = nombre, Descripcion = descripcion }.PersistirPorNombre(contexto, errorSiYaExiste: false);
            foreach (var idPermiso in permisos.Where(id => id > 0).Distinct())
                contexto.CrearRelacion<PermisosDeUnRolDtm>(nameof(PermisosDeUnRolDtm.IdRol), rol.Id, idPermiso, errorSiExiste: false);
        }

        // Estados en los que el gestor trabaja el elemento: los alcanzables desde el estado inicial del tipo (por cualquier transición activa,
        // del usuario o del sistema) que no son terminados ni cancelados. Se recorre el flujo del tipo y no todos los estados del negocio porque
        // hay negocios (expedientes, tareas) con varios flujos, uno por tipo. Un tipo sin flujo no tiene estados
        private static List<int> EstadosDelGestor(ITipoDeElementoDtm tipo, List<EstadoDtm> estados, List<TransicionDtm> transiciones)
        {
            if (tipo is not TipoConFlujoDtm conFlujo || conFlujo.IdEstado == 0)
                return new List<int>();

            var alcanzables = new HashSet<int> { conFlujo.IdEstado };
            var pendientes = new Queue<int>(alcanzables);
            while (pendientes.Count > 0)
            {
                var origen = pendientes.Dequeue();
                foreach (var destino in transiciones.Where(t => t.Activo && t.IdOrigen == origen).Select(t => t.IdDestino))
                    if (alcanzables.Add(destino))
                        pendientes.Enqueue(destino);
            }
            return estados.Where(e => alcanzables.Contains(e.Id) && !e.Terminado && !e.Cancelado).Select(e => e.Id).ToList();
        }

        // Transiciones del usuario (no del sistema, que no necesitan permiso del usuario) activas que salen de los estados del gestor
        private static IEnumerable<TransicionDtm> TransicionesDelGestor(List<int> estadosDelGestor, List<TransicionDtm> transiciones)
            => transiciones.Where(t => t.Activo && !t.DelSistema && estadosDelGestor.Contains(t.IdOrigen));

        private static EstadoDtm Estado(List<EstadoDtm> estados, string nombre, enumNegocio negocio)
        {
            var estado = estados.FirstOrDefault(e => e.Nombre == nombre);
            if (estado is null)
                Gestor.Errores.GestorDeErrores.Emitir($"No existe el estado '{nombre}' {negocio.ConArticulo()}");
            return estado;
        }

        private static TransicionDtm Transicion(List<TransicionDtm> transiciones, string nombre, enumNegocio negocio)
        {
            var transicion = transiciones.FirstOrDefault(t => t.Nombre == nombre);
            if (transicion is null)
                Gestor.Errores.GestorDeErrores.Emitir($"No existe la transición '{nombre}' {negocio.ConArticulo()}");
            return transicion;
        }
    }
}
