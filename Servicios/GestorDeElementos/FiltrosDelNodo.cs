using Microsoft.EntityFrameworkCore;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using System;
using System.Linq;
using Utilidades;

namespace GestorDeElementos
{
    // Cláusulas con las que la vista en árbol lee los elementos de una rama. Son exactas: no valen IdCg ni IdTipo porque
    // éstas incluyen los centros gestores dependientes y los subtipos, y un elemento saldría en más de una rama
    public static class FiltrosDelNodo
    {
        public const string IdCg = "NodoIdCg";
        public const string IdTipo = "NodoIdTipo";
        public const string IdEstado = "NodoIdEstado";

        public static bool EsDelNodo(this ClausulaDeFiltrado filtro) => Propiedad(filtro) != null;

        public static IQueryable<TRegistro> FiltrarPorNodo<TRegistro>(this IQueryable<TRegistro> consulta, ClausulaDeFiltrado filtro)
        where TRegistro : RegistroDtm
        {
            var propiedad = Propiedad(filtro);
            var id = filtro.Valor.Entero();
            return consulta.Where(x => EF.Property<int>(x, propiedad) == id);
        }

        private static string Propiedad(ClausulaDeFiltrado filtro)
        {
            if (filtro.Clausula.Equals(IdCg, StringComparison.OrdinalIgnoreCase)) return nameof(IUsaCg.IdCg);
            if (filtro.Clausula.Equals(IdTipo, StringComparison.OrdinalIgnoreCase)) return nameof(IUsaTipo.IdTipo);
            if (filtro.Clausula.Equals(IdEstado, StringComparison.OrdinalIgnoreCase)) return nameof(IUsaEstado.IdEstado);
            return null;
        }
    }
}
