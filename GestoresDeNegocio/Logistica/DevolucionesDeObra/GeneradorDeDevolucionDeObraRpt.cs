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
    // Información para imprimir el documento de una devolución de obra (ver ReporteDeDevolucionDeObra), como el de la salida de obra
    // (GeneradorDeSalidaDeObraRpt): en la cabecera el expediente de origen y el almacén de destino, en el detalle las líneas
    public class GeneradorDeDevolucionDeObraRpt : IGeneradorRpt<DevolucionDeObraDto>
    {
        private ContextoSe Contexto { get; }
        private DevolucionDeObraDtm Devolucion { get; }

        public GeneradorDeDevolucionDeObraRpt(ContextoSe contexto, DevolucionDeObraDtm devolucion)
        {
            Contexto = contexto;
            Devolucion = devolucion;
        }

        public IInformacionRpt<DevolucionDeObraDto> ObtenerInformacionDeRpt(string plantilla)
        {
            var rpt = new DevolucionDeObraRpt();
            rpt.Datos = Devolucion.MapearDto<DevolucionDeObraDto>(Contexto);

            var lineas = Devolucion.Detalles<LineaDeUnaDevolucionDeObraDtm>(Contexto, aplicarJoin: true).OrderBy(linea => linea.Orden).ToList();
            rpt.Lineas = lineas.Select(linea => linea.MapearDto<LineaDeUnaDevolucionDeObraDto>(Contexto)).ToList();
            rpt.TotalRecibido = System.Math.Round(lineas.Where(l => l.Recibida).Sum(l => l.Importe), 2);

            var expediente = Devolucion.Expediente(Contexto);
            rpt.Expediente = expediente.Referencia;
            rpt.NombreDelExpediente = expediente.Nombre;
            rpt.DireccionDeLaObra = DireccionPrincipal(expediente);
            var almacen = Devolucion.Almacen(Contexto);
            rpt.Almacen = almacen.Expresion;
            rpt.DireccionDelAlmacen = DireccionPrincipal(almacen);

            var cg = Devolucion.Cg(Contexto, aplicarJoin: true);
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
