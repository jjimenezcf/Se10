using ModeloDeDto.Reporte;
using ModeloDeDto.Terceros;
using System.Collections.Generic;

namespace ModeloDeDto.Logistica
{
    // Datos del documento de una salida de obra (ver ReporteDeSalidaDeObra): de qué almacén sale y a qué expediente va, las líneas con su fecha
    // de salida y su precio de salida y, si los hay, los sobrantes devueltos con su fecha de devolución
    public class SalidaDeObraRpt : InformacionBaseRpt<SalidaDeObraDto>
    {
        public List<LineaDeUnaSalidaDeObraDto> Lineas { get; set; }
        public List<SobranteDeObraDto> Sobrantes { get; set; }
        public SociedadDto Sociedad { get; set; }
        public override string Logo { get; set; }

        // origen: el almacén y su dirección; destino: el expediente y la dirección de su obra (si la tiene)
        public string Almacen { get; set; }
        public string DireccionDelAlmacen { get; set; }
        public string Expediente { get; set; }
        public string NombreDelExpediente { get; set; }
        public string DireccionDeLaObra { get; set; }

        public decimal TotalServido { get; set; }
        public decimal TotalDevuelto { get; set; }
        public decimal TotalEnObra => TotalServido - TotalDevuelto;
        public bool HaySobrantes => Sobrantes is not null && Sobrantes.Count > 0;
    }
}
