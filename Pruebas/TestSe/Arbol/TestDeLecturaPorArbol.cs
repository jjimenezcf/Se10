using System;
using System.Collections.Generic;
using System.Linq;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Gastos;
using GestoresDeNegocio.Tarea;
using GestoresDeNegocio.Ventas;
using ModeloDeDto;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Terceros;
using Utilidades;
using ValidacionesBase;

namespace PruebasDeIntegracion
{
    // Sólo lectura. Para cada negocio y con distintos filtros comprueba que:
    //  - el grid devuelve lo que cuenta (y, en los filtros por centro gestor, tipo y estado, lo mismo que se calcula directamente sobre la tabla)
    //  - el árbol suma lo mismo que el grid
    //  - leyendo rama a rama salen los mismos elementos que en el grid, sin repetir ni perder ninguno
    public class TestDeLecturaPorArbol
    {
        [Prueba]
        public void Tareas()
        {
            var contexto = Inicializaciones.CrearContextoParaUsuario(ContextoSe.Login_Admin, debbugar: false);
            Comprobar(contexto, enumNegocio.Tarea, () => GestorDeTareas.Gestor(contexto, contexto.Mapeador));
        }

        [Prueba]
        public void FacturasEmitidas()
        {
            var contexto = Inicializaciones.CrearContextoParaUsuario(ContextoSe.Login_Admin, debbugar: false);
            Comprobar(contexto, enumNegocio.FacturaEmitida, () => GestorDeFacturasEmt.Gestor(contexto, contexto.Mapeador));
        }

        [Prueba]
        public void FacturasRecibidas()
        {
            var contexto = Inicializaciones.CrearContextoParaUsuario(ContextoSe.Login_Admin, debbugar: false);
            Comprobar(contexto, enumNegocio.FacturaRecibida, () => GestorDeFacturasRec.Gestor(contexto, contexto.Mapeador));
        }

        private static void Comprobar<TRegistro, TElemento>(ContextoSe contexto, enumNegocio negocio, Func<GestorDeElementos<ContextoSe, TRegistro, TElemento>> crearGestor)
        where TRegistro : ElementoDeProcesoDtm
        where TElemento : ElementoDto
        {
            var gestor = crearGestor();
            var todos = contexto.Set<TRegistro>().ToList();
            var noBloqueados = todos.Where(x => !(x is IUsaBloqueo b && b.Bloqueado)).ToList();
            Validar.Que(noBloqueados.Count > 0, $"No hay elementos de {negocio} con los que probar");

            var estados = negocio.Estados(contexto);
            var cerrados = estados.Where(e => e.Cancelado || e.Terminado).Select(e => e.Id).ToHashSet();
            var cancelados = estados.Where(e => e.Cancelado).Select(e => e.Id).ToHashSet();

            // los valores de los filtros se toman de los datos: los que más elementos tienen
            var idCg = noBloqueados.GroupBy(x => x.IdCg).OrderByDescending(g => g.Count()).First().Key;
            var idTipo = noBloqueados.GroupBy(x => x.IdTipo).OrderByDescending(g => g.Count()).First().Key;
            var idEstado = noBloqueados.GroupBy(x => x.IdEstado).OrderByDescending(g => g.Count()).First().Key;
            var palabra = noBloqueados.SelectMany(x => (x.Nombre ?? "").Split(' ')).Where(p => p.Length > 3)
                .GroupBy(p => p).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "a";

            var cgs = CentroGestorSql.CentrosGestoresDependientes(contexto, idCg).Select(x => x.Id).Append(idCg).ToHashSet();
            var tipos = negocio.ObtenerIdsDelTipoConHijos(contexto, idTipo).Append(idTipo).ToHashSet();

            ClausulaDeFiltrado Igual(string clausula, object valor) => new ClausulaDeFiltrado(clausula, enumCriteriosDeFiltrado.igual, valor.ToString());
            ClausulaDeFiltrado MostrarTodos() => Igual(ltrParametrosNeg.QueMostrar, ltrParametrosNeg.MostrarTodos);
            List<int> Ids(Func<TRegistro, bool> condicion) => noBloqueados.Where(condicion).Select(x => x.Id).ToList();

            // cada filtro con los ids que debe devolver; null cuando sólo se comparan grid y árbol
            var casos = new (string Nombre, Func<List<ClausulaDeFiltrado>> Filtros, List<int> Esperados)[]
            {
                ("sin filtros", () => new List<ClausulaDeFiltrado>(), Ids(x => !cerrados.Contains(x.IdEstado))),
                ("mostrar todos", () => new List<ClausulaDeFiltrado> { MostrarTodos() }, Ids(x => true)),
                ("excluir cancelados", () => new List<ClausulaDeFiltrado> { Igual(ltrParametrosNeg.ExcluirCancelados, true) }, null),
                ("por centro gestor", () => new List<ClausulaDeFiltrado> { MostrarTodos(), Igual(nameof(IUsaCg.IdCg), idCg) }, Ids(x => cgs.Contains(x.IdCg))),
                ("por tipo", () => new List<ClausulaDeFiltrado> { MostrarTodos(), Igual(nameof(IUsaTipo.IdTipo), idTipo) }, Ids(x => tipos.Contains(x.IdTipo))),
                ("por estado", () => new List<ClausulaDeFiltrado> { Igual(nameof(IUsaEstado.IdEstado), idEstado) }, Ids(x => x.IdEstado == idEstado)),
                ("por centro gestor y tipo", () => new List<ClausulaDeFiltrado> { MostrarTodos(), Igual(nameof(IUsaCg.IdCg), idCg), Igual(nameof(IUsaTipo.IdTipo), idTipo) },
                    Ids(x => cgs.Contains(x.IdCg) && tipos.Contains(x.IdTipo))),
                ($"por nombre '{palabra}'", () => new List<ClausulaDeFiltrado> { MostrarTodos(), new ClausulaDeFiltrado(nameof(INombre.Nombre), enumCriteriosDeFiltrado.contiene, palabra) }, null)
            };

            var fallos = new List<string>();
            foreach (var caso in casos)
                fallos.AddRange(CompararGridYArbol(crearGestor, caso.Nombre, caso.Filtros, caso.Esperados));

            fallos.AddRange(ComprobarConUnUsuarioSinSerAdministrador(contexto, crearGestor));

            Validar.Que(fallos.Count == 0, string.Join(Environment.NewLine, fallos));
        }

        private static ParametrosDeNegocio ParametrosDelGrid(enumTipoOperacion operacion) => new ParametrosDeNegocio(operacion, new Dictionary<string, object>
        {
            { ltrParametrosNeg.Peticion, enumPeticion.epLeerDatosParaElGrid },
            { ltrParametrosNeg.EsUnaPeticion, true }
        });

        // los gestores van rellenando la lista de filtros que reciben, así que cada lectura parte de una nueva
        private static List<string> CompararGridYArbol<TRegistro, TElemento>(Func<GestorDeElementos<ContextoSe, TRegistro, TElemento>> crearGestor, string caso,
            Func<List<ClausulaDeFiltrado>> filtros, List<int> esperados)
        where TRegistro : ElementoDeProcesoDtm
        where TElemento : ElementoDto
        {
            var fallos = new List<string>();
            var gestor = crearGestor();

            var grid = gestor.LeerRegistros(0, -1, filtros(), null, ParametrosDelGrid(enumTipoOperacion.LeerSinBloqueo)).Select(x => x.Id).ToList();
            var total = gestor.Contar(filtros(), ParametrosDelGrid(enumTipoOperacion.Contar));
            var arbol = gestor.LeerArbol(filtros(), ParametrosDelGrid(enumTipoOperacion.Contar));

            Console.WriteLine($"  {caso}: grid {grid.Count}, árbol {arbol.Total} en {arbol.Ramas.Count} ramas (la mayor, de {arbol.Ramas.Select(x => x.Total).DefaultIfEmpty().Max()})");

            if (total != grid.Count)
                fallos.Add($"{caso}: el grid cuenta {total} y lee {grid.Count}");
            if (esperados is not null && !new HashSet<int>(esperados).SetEquals(grid))
                fallos.Add($"{caso}: el grid lee {grid.Count} elementos y sobre la tabla salen {esperados.Count}");
            if (arbol.Total != grid.Count)
                fallos.Add($"{caso}: el árbol suma {arbol.Total} y el grid lee {grid.Count}");

            var porRamas = new List<int>();
            foreach (var rama in arbol.Ramas)
            {
                List<ClausulaDeFiltrado> FiltrosDeLaRama()
                {
                    var delNodo = filtros();
                    delNodo.Add(new ClausulaDeFiltrado(FiltrosDelNodo.IdCg, enumCriteriosDeFiltrado.igual, rama.IdCg.ToString()));
                    delNodo.Add(new ClausulaDeFiltrado(FiltrosDelNodo.IdTipo, enumCriteriosDeFiltrado.igual, rama.IdTipo.ToString()));
                    delNodo.Add(new ClausulaDeFiltrado(FiltrosDelNodo.IdEstado, enumCriteriosDeFiltrado.igual, rama.IdEstado.ToString()));
                    return delNodo;
                }

                // como la vista en árbol, de 50 en 50 y ordenado por nombre, como pide el grid
                var deLaRama = new List<TRegistro>();
                List<TRegistro> pagina;
                do
                {
                    pagina = gestor.LeerRegistros(deLaRama.Count, 50, FiltrosDeLaRama(), new List<ClausulaDeOrdenacion> { new ClausulaDeOrdenacion(nameof(INombre.Nombre), ModoDeOrdenancion.ascendente) }, ParametrosDelGrid(enumTipoOperacion.LeerSinBloqueo));
                    deLaRama.AddRange(pagina);
                }
                while (pagina.Count == 50 && deLaRama.Count <= rama.Total);

                var nombre = $"{caso}, rama cg {rama.IdCg} tipo {rama.IdTipo} estado {rama.IdEstado}";
                if (deLaRama.Count != rama.Total)
                    fallos.Add($"{nombre}: el árbol indica {rama.Total} y se leen {deLaRama.Count}");
                if (deLaRama.Any(x => x.IdCg != rama.IdCg || x.IdTipo != rama.IdTipo || x.IdEstado != rama.IdEstado))
                    fallos.Add($"{nombre}: se leen elementos de otra rama");
                porRamas.AddRange(deLaRama.Select(x => x.Id));
            }

            if (porRamas.Count != porRamas.Distinct().Count())
                fallos.Add($"{caso}: leyendo por ramas se repiten elementos");
            if (!new HashSet<int>(grid).SetEquals(porRamas))
                fallos.Add($"{caso}: por ramas salen {porRamas.Count} elementos y en el grid {grid.Count}");

            return fallos;
        }

        // con el primer usuario que no sea administrador y vea algo, para que intervenga la seguridad
        private static List<string> ComprobarConUnUsuarioSinSerAdministrador<TRegistro, TElemento>(ContextoSe contexto, Func<GestorDeElementos<ContextoSe, TRegistro, TElemento>> crearGestor)
        where TRegistro : ElementoDeProcesoDtm
        where TElemento : ElementoDto
        {
            List<ClausulaDeFiltrado> MostrarTodos() => new List<ClausulaDeFiltrado>
            {
                new ClausulaDeFiltrado(ltrParametrosNeg.QueMostrar, enumCriteriosDeFiltrado.igual, ltrParametrosNeg.MostrarTodos)
            };

            var logins = contexto.Set<UsuarioDtm>().Where(x => !x.EsAdministrador && x.Activo).Select(x => x.Login).ToList();
            foreach (var login in logins)
            {
                contexto.AsignarUsuario(login);
                if (crearGestor().Contar(MostrarTodos(), ParametrosDelGrid(enumTipoOperacion.Contar)) == 0)
                    continue;

                return CompararGridYArbol(crearGestor, $"usuario sin ser administrador (id {contexto.Usuario.Id})", MostrarTodos, null);
            }

            Console.WriteLine("  sin comprobar con un usuario que no sea administrador: ninguno ve elementos");
            return new List<string>();
        }
    }
}
