using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.SistemaDocumental;
using ModeloDeDto;
using ModeloDeDto.Logistica;
using ModeloDeDto.Terceros;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.Terceros;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestoresDeNegocio.Logistica
{
    // Información para imprimir el documento de una salida de obra (ver ReporteDeSalidaDeObra), como la oferta de un documento de venta
    // (GeneradorDeOfertaDeVentaRpt): en la cabecera el almacén de origen y el expediente de destino, en el detalle las líneas y, si los hay,
    // los sobrantes
    public class GeneradorDeSalidaDeObraRpt : IGeneradorRpt<SalidaDeObraDto>
    {
        private ContextoSe Contexto { get; }
        private SalidaDeObraDtm Salida { get; }

        public GeneradorDeSalidaDeObraRpt(ContextoSe contexto, SalidaDeObraDtm salida)
        {
            Contexto = contexto;
            Salida = salida;
        }

        public IInformacionRpt<SalidaDeObraDto> ObtenerInformacionDeRpt(string plantilla)
        {
            var rpt = new SalidaDeObraRpt();
            rpt.Datos = Salida.MapearDto<SalidaDeObraDto>(Contexto);

            var lineas = Salida.Detalles<LineaDeUnaSalidaDeObraDtm>(Contexto, aplicarJoin: true).OrderBy(linea => linea.Orden).ToList();
            rpt.Lineas = lineas.Select(linea => linea.MapearDto<LineaDeUnaSalidaDeObraDto>(Contexto)).ToList();
            rpt.Sobrantes = Salida.Detalles<SobranteDeObraDtm>(Contexto, aplicarJoin: true).OrderBy(s => s.DevueltoEl).ThenBy(s => s.Id)
                .Select(s => s.MapearDto<SobranteDeObraDto>(Contexto)).ToList();
            rpt.TotalServido = System.Math.Round(lineas.Where(l => l.Servida(Contexto)).Sum(l => l.Importe), 2);
            rpt.TotalDevuelto = System.Math.Round(rpt.Sobrantes.Sum(s => s.Importe), 2);

            var almacen = Salida.Almacen(Contexto);
            rpt.Almacen = almacen.Expresion;
            rpt.DireccionDelAlmacen = DireccionPrincipal(almacen);
            var expediente = Salida.Expediente(Contexto);
            rpt.Expediente = expediente.Referencia;
            rpt.NombreDelExpediente = expediente.Nombre;
            rpt.DireccionDeLaObra = DireccionPrincipal(expediente);

            var cg = Salida.Cg(Contexto, aplicarJoin: true);
            rpt.Sociedad = Contexto.SeleccionarDto<SociedadDto, SociedadDtm>(
                          id: cg.IdSociedad,
                          parametros: new ParametrosDeNegocio(enumTipoOperacion.LeerSinBloqueo, new Dictionary<string, object> { { ltrParametrosNeg.ObtenerDatosFiscales, true } }));

            rpt.Logo = rpt.Sociedad.IdArchivo is null
            ? string.Empty
            : ServidorDocumental.DescargarArchivo(Contexto, (int)rpt.Sociedad.IdArchivo, solicitadoPorLaCola: false, erroSiNoEstaEnLaruta: false);
            if (rpt.Logo == ApiDeArchivos.FicheroNoEncontrado)
                rpt.Logo = string.Empty;

            rpt.Parametros = OfertaDeVentaRpt.ParametrosDeImpresion;
            return rpt;
        }

        // la primera dirección activa del elemento, en una línea; vacía si no tiene
        private string DireccionPrincipal(IElementoDtm elemento)
        {
            var direccion = elemento.Direcciones(Contexto).FirstOrDefault(d => d.Activo);
            if (direccion is null)
                return string.Empty;
            var calle = $"{direccion.Calle}{(direccion.Numero is null ? "" : $" {direccion.Numero}")}";
            return string.Join(", ", new[] { calle, $"{direccion.Cp} {direccion.Municipio}".Trim(), direccion.Provincia }.Where(x => !x.IsNullOrEmpty()));
        }
    }
}
