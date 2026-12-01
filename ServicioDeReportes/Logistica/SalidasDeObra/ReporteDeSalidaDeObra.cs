using ModeloDeDto;
using ModeloDeDto.Logistica;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ServicioDeReportes.Base;
using Utilidades;

namespace ServicioDeReportes.Logistica
{
    // Documento de una salida de obra: en la cabecera de dónde sale (el almacén) y a dónde va (el expediente y su obra), con la fecha de
    // solicitud y para cuándo se pide; en el detalle las líneas con su fecha de salida, su precio de salida y lo devuelto de cada una y, si hay
    // sobrantes, otro detalle con cada devolución y su fecha (las fechas de cada fila pueden ser distintas a las de la cabecera, porque el
    // material se entrega y se devuelve en varias veces)
    public class ReporteDeSalidaDeObra : IDocument
    {
        public SalidaDeObraRpt Salida { get; }

        public ReporteDeSalidaDeObra(IInformacionRpt<SalidaDeObraDto> salidaRpt)
        {
            Salida = (SalidaDeObraRpt)salidaRpt;
        }

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container
                .Page(page =>
                {
                    page.Margin(Salida.Marco);

                    page.Header().Element(Cabecera);
                    page.Content().Element(Cuerpo);

                    page.Footer().Component(new PieDePaginaCentrado(Salida.TamanoPieDePagina, Salida.MostrarImpresoEl));
                });
        }

        private void Cabecera(IContainer encabezado)
        {
            encabezado.Row(cabecera =>
            {
                cabecera.RelativeItem().AlignLeft().Column(columna =>
                {
                    columna.Item().Text($"Salida de obra: ({Salida.Datos.Referencia}) {Salida.Datos.Nombre}")
                        .FontSize(Salida.TamanoTitulo).SemiBold().FontColor(Salida.ColorTitulo);

                    columna.Item().Text(text =>
                    {
                        if (Salida.Datos.SolicitadoEl is not null)
                        {
                            text.Span("Solicitado el: ").SemiBold();
                            text.Span($"{((System.DateTime)Salida.Datos.SolicitadoEl):dd-MM-yyyy}   ");
                        }
                        if (Salida.Datos.EntregarlaEl is not null)
                        {
                            text.Span("Entregarla el: ").SemiBold();
                            text.Span($"{((System.DateTime)Salida.Datos.EntregarlaEl):dd-MM-yyyy}   ");
                        }
                        text.Span("Estado: ").SemiBold();
                        text.Span(Salida.Datos.Estado ?? string.Empty);
                    });
                });

                cabecera.ConstantItem(10);
                cabecera.ConstantItem(Salida.AnchoLogo).AlignRight().Row(fila =>
                    ApiDeReportes.RenderLogo(fila, Salida.MostrarLogo ? Salida.Logo : string.Empty, Salida.AnchoLogo, Salida.AnchoLogo, texto: " "));
            });
        }

        private void Cuerpo(IContainer container)
        {
            container.PaddingVertical(30).Column(column =>
            {
                column.Spacing(20);

                column.Item().Row(row =>
                {
                    row.RelativeItem().Element(x => EstilosRpt.Encabezado(x, Salida.TamanoEncabezado)).Column(origen =>
                    {
                        origen.Item().Text("Origen").SemiBold();
                        origen.Item().Text($"Almacén: {Salida.Almacen}");
                        if (!Salida.DireccionDelAlmacen.IsNullOrEmpty()) origen.Item().Text(Salida.DireccionDelAlmacen).FontSize(8);
                        origen.Item().Text(Salida.Sociedad?.RazonSocial ?? string.Empty).FontSize(8);
                    });
                    row.ConstantItem(50);
                    row.RelativeItem().Element(x => EstilosRpt.Encabezado(x, Salida.TamanoEncabezado)).Column(destino =>
                    {
                        destino.Item().Text("Destino").SemiBold();
                        destino.Item().Text($"Expediente: {Salida.Expediente}");
                        destino.Item().Text(Salida.NombreDelExpediente ?? string.Empty).FontSize(8);
                        if (!Salida.DireccionDeLaObra.IsNullOrEmpty()) destino.Item().Text($"Obra: {Salida.DireccionDeLaObra}").FontSize(8);
                    });
                });

                if (!Salida.Datos.Descripcion.IsNullOrEmpty())
                    column.Item().Text(Salida.Datos.Descripcion).FontSize(8).FontColor(Colors.Grey.Darken2);

                column.Item().Text("Material").SemiBold();
                column.Item().Element(LineasDeLaSalida);

                if (Salida.HaySobrantes)
                {
                    column.Item().Text("Sobrantes devueltos al almacén").SemiBold();
                    column.Item().Element(SobrantesDeLaSalida);
                }

                column.Item().PaddingRight(5).AlignRight().Column(totales =>
                {
                    totales.Item().AlignRight().Text($"Servido: {Salida.TotalServido.Moneda(alineacion: false)}");
                    if (Salida.HaySobrantes)
                        totales.Item().AlignRight().Text($"Devuelto: {Salida.TotalDevuelto.Moneda(alineacion: false)}");
                    totales.Item().AlignRight().Text($"En obra: {Salida.TotalEnObra.Moneda(alineacion: false)}").SemiBold();
                });
            });
        }

        private void LineasDeLaSalida(IContainer container)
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
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                table.Header(header =>
                {
                    header.Cell().Element(EstilosRpt.Negrita).Text("#").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).Text("Material").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Cantidad").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignCenter().Text("Salida el").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Precio salida").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Importe").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Devuelto").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignCenter().Text("Devuelto el").Style(headerStyle);
                });

                foreach (var linea in Salida.Lineas)
                {
                    table.Cell().Element(EstilosRpt.Celda).Text($"{linea.Orden}");
                    table.Cell().Element(EstilosRpt.Celda).PaddingRight(5).Text(linea.Unitario ?? string.Empty);
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(linea.Cantidad.Formatear(decimales: Decimales(linea.Cantidad), alineacion: false));
                    table.Cell().Element(EstilosRpt.Celda).AlignCenter().Text(linea.ServidaEl is null ? "pendiente" : ((System.DateTime)linea.ServidaEl).ToString("dd-MM-yyyy"));
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(linea.Servida ? linea.Precio.Moneda(decimales: Decimales(linea.Precio), alineacion: false) : string.Empty);
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(linea.Servida ? linea.Importe.Moneda(alineacion: false) : string.Empty);
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(linea.Devuelto == 0 ? string.Empty : linea.Devuelto.Formatear(decimales: Decimales(linea.Devuelto), alineacion: false));
                    table.Cell().Element(EstilosRpt.Celda).AlignCenter().Text(linea.DevueltoEl is null ? string.Empty : ((System.DateTime)linea.DevueltoEl).ToString("dd-MM-yyyy"));
                }
            });
        }

        private void SobrantesDeLaSalida(IContainer container)
        {
            var headerStyle = TextStyle.Default.SemiBold();

            container.Table(table =>
            {
                table.ColumnsDefinition(columns =>
                {
                    columns.RelativeColumn(3);
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                    columns.RelativeColumn();
                });

                table.Header(header =>
                {
                    header.Cell().Element(EstilosRpt.Negrita).Text("Línea").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignCenter().Text("Devuelto el").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Cantidad").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Precio").Style(headerStyle);
                    header.Cell().Element(EstilosRpt.Negrita).AlignRight().Text("Importe").Style(headerStyle);
                });

                foreach (var sobrante in Salida.Sobrantes)
                {
                    table.Cell().Element(EstilosRpt.Celda).PaddingRight(5).Text(sobrante.Linea ?? string.Empty);
                    table.Cell().Element(EstilosRpt.Celda).AlignCenter().Text(sobrante.DevueltoEl.ToString("dd-MM-yyyy"));
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(sobrante.Cantidad.Formatear(decimales: Decimales(sobrante.Cantidad), alineacion: false));
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(sobrante.Precio.Moneda(decimales: Decimales(sobrante.Precio), alineacion: false));
                    table.Cell().Element(EstilosRpt.Celda).AlignRight().Text(sobrante.Importe.Moneda(alineacion: false));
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
