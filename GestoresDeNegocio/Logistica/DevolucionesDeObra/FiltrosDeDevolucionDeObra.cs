using GestorDeElementos;
using ServicioDeDatos;
using ServicioDeDatos.Logistica;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestoresDeNegocio.Logistica
{
    // Filtros propios de las devoluciones de obra (ver GestorDeDevolucionesDeObra.AplicarFiltros)
    public static class FiltrosDeDevolucionDeObra
    {
        // devoluciones de obra con alguna línea del material
        public static IQueryable<DevolucionDeObraDtm> FiltroPorUnitario(this IQueryable<DevolucionDeObraDtm> consulta, ContextoSe contexto, List<ClausulaDeFiltrado> filtros)
        {
            var filtro = filtros.FirstOrDefault(x => x.Clausula.ToLower() == ltrDeUnaDevolucionDeObra.FiltroPorUnitario.ToLower() && !x.Aplicado);
            if (filtro != null)
            {
                var idUnitario = filtro.Valor.Entero();
                consulta = consulta.Where(d => contexto.Set<LineaDeUnaDevolucionDeObraDtm>().Any(l => l.IdElemento == d.Id && l.IdUnitario == idUnitario));
                filtro.Aplicado = true;
            }
            return consulta;
        }

        // Líneas recibidas desde la obra de un expediente (span "Devoluciones al almacén" del expediente). IdExpediente no es una columna de la
        // línea: al marcarlo como aplicado no lo intenta aplicar el filtro genérico por propiedades. Se muestran aunque la devolución esté
        // cerrada (no se aplica el filtro de estado)
        public static IQueryable<LineaDeUnaDevolucionDeObraDtm> FiltroPorExpediente(this IQueryable<LineaDeUnaDevolucionDeObraDtm> consulta, ContextoSe contexto, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            var filtro = filtros.FirstOrDefault(x => x.Clausula.ToLower() == ltrDeUnaDevolucionDeObra.FiltroPorExpediente.ToLower() && !x.Aplicado);
            if (filtro != null)
            {
                var idExpediente = filtro.Valor.Entero();
                consulta = consulta.Where(l => l.IdMovimientoDeAlmacen != null && contexto.Set<DevolucionDeObraDtm>().Any(d => d.Id == l.IdElemento && d.IdExpediente == idExpediente));
                filtro.Aplicado = true;
                parametros.AplicarFiltroQueMostrar = false;
            }
            return consulta;
        }
    }
}
