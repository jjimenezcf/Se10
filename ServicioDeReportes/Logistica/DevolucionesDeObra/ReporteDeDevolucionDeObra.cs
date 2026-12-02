using ModeloDeDto;
using ModeloDeDto.Logistica;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ServicioDeReportes.Base;
using Utilidades;

namespace ServicioDeReportes.Logistica
{
    // Documento de una devolución de obra: en la cabecera de dónde sale (el expediente y su obra) y a dónde va (el almacén), con la fecha de
    // devolución; en el detalle las líneas con su fecha de recepción en el almacén y su precio (el medio del material en la obra al recibirla)
    public class ReporteDeDevolucionDeObra : IDocument
    {
        public DevolucionDeObraRpt Devolucion { get; }

        public ReporteDeDevolucionDeObra(IInformacionRpt<DevolucionDeObraDto> devolucionRpt)
        {
            Devolucion = (DevolucionDeObraRpt)devolucionRpt;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.Margin(Devolucion.Marco);

                    page.Header().Element(Cabecera);
                    page.Content().Element(Cuerpo);

                    page.Footer().Component(new PieDePaginaCentrado(Devolucion.TamanoPieDePagina, Devolucion.MostrarImpresoEl));
                });
        }

        private void Cabecera(IContainer encabezado)
        {
            encabezado.Row(cabecera =>
            {
                cabecera.RelativeItem().AlignLeft().Column(columna =>
                {
                    columna.Item().Text($"Devolución de obra: ({Devolucion.Datos.Referencia}) {Devolucion.Datos.Nombre}")
                        .FontSize(Devolucion.TamanoTitulo).SemiBold().FontColor(Devolucion.ColorTitulo);

                    if (Devolucion.Datos.DevueltoEl is not null)
                        columna.Item().Text(text =>
                        {
                            text.Span("Devuelto el: ").SemiBold();
                            text.Span($"{((System.DateTime)Devolucion.Datos.DevueltoEl):dd-MM-yyyy}");
                        });

                    // debajo de la fecha de devolución, cuándo se imprime el documento
                    columna.Item().Text(text =>
                    {
                        text.Span("Impreso el: ").SemiBold();
                        text.Span($"{System.DateTime.Now:dd-MM-yyyy}");
                    });
                });

                cabecera.ConstantItem(10);
                cabecera.ConstantItem(Devolucion.AnchoLogo).AlignRight().Row(fila =>
                    ApiDeReportes.RenderLogo(fila, Devolucion.MostrarLogo ? Devolucion.Logo : string.Empty, Devolucion.AnchoLogo, Devolucion.AnchoLogo, texto: " "));
            });
        }

        private void Cuerpo(IContainer container)
        {
            container.PaddingVertical(30).Column(column =>
            {
                column.Spacing(20);

                column.Item().Row(row =>
                {
                    row.RelativeItem().Element(x => EstilosRpt.Encabezado(x, Devolucion.TamanoEncabezado)).Column(origen =>
                    {
                        origen.Item().Text("Origen").SemiBold();
                        origen.Item().Text($"Expediente: {Devolucion.Expediente}");
                        origen.Item().Text(Devolucion.NombreDelExpediente ?? string.Empty).FontSize(8);
                        if (!Devolucion.DireccionDeLaObra.IsNullOrEmpty()) origen.Item().Text($"Obra: {Devolucion.DireccionDeLaObra}").FontSize(8);
                    });
                    row.ConstantItem(50);
                    row.RelativeItem().Element(x => EstilosRpt.Encabezado(x, Devolucion.TamanoEncabezado)).Column(destino =>
                    {
                        destino.Item().Text("Destino").SemiBold();
                        destino.Item().Text($"Almacén: {Devolucion.Almacen}");
                        if (!Devolucion.DireccionDelAlmacen.IsNullOrEmpty()) destino.Item().Text(Devolucion.DireccionDelAlmacen).FontSize(8);
                        destino.Item().Text(Devolucion.Sociedad?.RazonSocial ?? string.Empty).FontSize(8);
                    });
                });

                if (!Devolucion.Datos.Descripcion.IsNullOrEmpty())
                    column.Item().Text(Devolucion.Datos.Descripcion).FontSize(8).FontColor(Colors.Grey.Darken2);

                column.Item().Text("Material").SemiBold();
                column.Item().Element(LineasDeLaDevolucion);

                column.Item().PaddingRight(5).AlignRight().Text($"Recibido: {Devolucion.TotalRecibido.Moneda(alineacion: false)}").SemiBold();
            });
        }

        private void LineasDeLaDevolucion(IContainer container)
        {
            var headerStyle = TextStyle.Default.SemiBold();

            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.ConstantColumn(30);
                    columns.RelativeColumn(3);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                table.Header(header =>
                {
                    header.Cell().Element(EstilosRpt.Negrita).Text("#").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).Text("Material").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Cantidad").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignCenter().Text("Recibida el").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Precio").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Importe").Style(headerStyle);
                });

                foreach (var linea in Devolucion.Lineas)
                {
                    table.Cell().Element(EstilosRpt.Celda).Text($"{linea.Orden}");
                    table.Cell().Element(EstilosRpt.Celda).PaddingRight(5).Text(linea.Unitario ?? string.Empty);
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(linea.Cantidad.Formatear(decimales: Decimales(linea.Cantidad), alineacion: false));
                    table.Cell().Element(EstilosRpt.Celda).AlignCenter().Text(linea.RecibidaEl is null ? "pendiente" : ((System.DateTime)linea.RecibidaEl).ToString("dd-MM-yyyy"));
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(linea.Recibida ? linea.Precio.Moneda(decimales: Decimales(linea.Precio), alineacion: false) : string.Empty);
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(linea.Recibida ? linea.Importe.Moneda(alineacion: false) : string.Empty);
                }
            });
        }

        private static int Decimales(decimal? valor)
        {
            if (valor is null) return 2;
            var texto = ((decimal)valor).ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
            var posicionDelPunto = texto.IndexOf('.');
            return posicionDelPunto < 0 ? 2 : System.Math.Max(2, texto.Length - posicionDelPunto - 1);
        }
    }
}
