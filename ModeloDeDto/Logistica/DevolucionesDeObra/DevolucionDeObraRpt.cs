using ModeloDeDto.Reporte;
using ModeloDeDto.Terceros;
using System.Collections.Generic;

namespace ModeloDeDto.Logistica
{
    // Datos del documento de una devolución de obra (ver ReporteDeDevolucionDeObra): de qué expediente vuelve el material y a qué almacén, y
    // las líneas con su fecha de recepción y su precio (el medio del material en la obra al recibirla)
    public class DevolucionDeObraRpt : InformacionBaseRpt<DevolucionDeObraDto>
    {
        public List<LineaDeUnaDevolucionDeObraDto> Lineas { get; set; }
        public SociedadDto Sociedad { get; set; }
        public override string Logo { get; set; }

        // origen: el expediente y la dirección de su obra (si la tiene); destino: el almacén y su dirección
        public string Expediente { get; set; }
        public string NombreDelExpediente { get; set; }
        public string DireccionDeLaObra { get; set; }
        public string Almacen { get; set; }
        public string DireccionDelAlmacen { get; set; }

        public decimal TotalRecibido { get; set; }
    }
}
