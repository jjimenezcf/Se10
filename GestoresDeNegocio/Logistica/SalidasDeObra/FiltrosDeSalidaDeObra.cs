using GestorDeElementos;
using ServicioDeDatos;
using ServicioDeDatos.Logistica;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestoresDeNegocio.Logistica
{
    // Filtros propios de las salidas de obra y de sus líneas (ver GestorDeSalidasDeObra y GestorDeLineasDeUnaSalidaDeObra.AplicarFiltros)
    public static class FiltrosDeSalidaDeObra
    {
        // salidas de obra con alguna línea del material
        public static IQueryable<SalidaDeObraDtm> FiltroPorUnitario(this IQueryable<SalidaDeObraDtm> consulta, ContextoSe contexto, List<ClausulaDeFiltrado> filtros)
        {
            var filtro = filtros.FirstOrDefault(x => x.Clausula.ToLower() == ltrDeUnaSalidaDeObra.FiltroPorUnitario.ToLower() && !x.Aplicado);
            if (filtro != null)
            {
                var idUnitario = filtro.Valor.Entero();
                consulta = consulta.Where(s => contexto.Set<LineaDeUnaSalidaDeObraDtm>().Any(l => l.IdElemento == s.Id && l.IdUnitario == idUnitario));
                filtro.Aplicado = true;
            }
            return consulta;
        }

        // Líneas servidas en la obra de un expediente (span "Entregas de almacén" del expediente). IdExpediente no es una columna de la línea:
        // al marcarlo como aplicado no lo intenta aplicar el filtro genérico por propiedades, que va después de AplicarFiltros. Se muestran
        // aunque la salida esté cerrada (no se aplica el filtro de estado)
        public static IQueryable<LineaDeUnaSalidaDeObraDtm> FiltroPorExpediente(this IQueryable<LineaDeUnaSalidaDeObraDtm> consulta, ContextoSe contexto, List<ClausulaDeFiltrado> filtros, ParametrosDeNegocio parametros)
        {
            var filtro = filtros.FirstOrDefault(x => x.Clausula.ToLower() == ltrDeUnaSalidaDeObra.FiltroPorExpediente.ToLower() && !x.Aplicado);
            if (filtro != null)
            {
                var idExpediente = filtro.Valor.Entero();
                consulta = consulta.Where(l => contexto.Set<MovimientoDeAlmacenDtm>().Any(m => m.IdLineaDeSalidaDeObra == l.Id) && contexto.Set<SalidaDeObraDtm>().Any(s => s.Id == l.IdElemento && s.IdExpediente == idExpediente));
                filtro.Aplicado = true;
                parametros.AplicarFiltroQueMostrar = false;
            }
            return consulta;
        }
    }
}
