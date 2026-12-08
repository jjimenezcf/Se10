using ServicioDeDatos;
using GestorDeElementos;
using ServicioDeDatos.Guarderias;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestoresDeNegocio.Guarderias
{
    // Filtros del crud del modelo 233 (ver DescriptorModelo233)
    public static class FiltrosDelModelo233
    {
        public static IQueryable<Modelo233Dtm> FiltroPorSociedad(this IQueryable<Modelo233Dtm> consulta, List<ClausulaDeFiltrado> filtros)
        {
            var filtro = filtros.FirstOrDefault(x => x.Clausula.ToLower() == ltrDelModelo233.FiltroPorSociedad.ToLower() && !x.Aplicado);
            if (filtro != null && filtro.Valor.Entero() > 0)
            {
                var idSociedad = filtro.Valor.Entero();
                consulta = consulta.Where(x => x.IdSociedad == idSociedad);
                filtro.Aplicado = true;
            }
            return consulta;
        }

        public static IQueryable<Modelo233Dtm> FiltroPorEjercicio(this IQueryable<Modelo233Dtm> consulta, List<ClausulaDeFiltrado> filtros)
        {
            var filtro = filtros.FirstOrDefault(x => x.Clausula.ToLower() == ltrDelModelo233.FiltroPorEjercicio.ToLower() && !x.Aplicado);
            if (filtro != null && filtro.Valor.Entero() > 0)
            {
                var ejercicio = filtro.Valor.Entero();
                consulta = consulta.Where(x => x.Ejercicio == ejercicio);
                filtro.Aplicado = true;
            }
            return consulta;
        }
    }
}
