using System;
using Utilidades;

namespace ModeloDeDto.Logistica
{
    // Devolución de sobrante de una línea servida de una salida de obra (acción "Devolver" de sus líneas, ver Logistica.Dso_DevolverLinea y
    // SalidasDeObraController.epDevolverSobrante). Se proponen la fecha de salida de la línea y lo que queda en la obra (lo servido menos lo
    // ya devuelto); el precio es el de salida de la línea y no se cambia
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, MostrarExpresion = "Devolver sobrante")]
    public class DevolverSobranteDto
    {
        [IUPropiedad(Etiqueta = "Id de la línea", Visible = false)]
        public int IdLinea { get; set; }

        [IUPropiedad(
           Etiqueta = "Fecha",
           Ayuda = "fecha en la que el sobrante vuelve al almacén",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           Obligatorio = true,
           Formato = enumFormato.Fecha,
           Fila = 0,
           Columna = 0)
        ]
        public DateTime? Fecha { get; set; }

        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           Ayuda = "cantidad que vuelve al almacén, como mucho lo servido menos lo ya devuelto",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           Obligatorio = true,
           Formato = enumFormato.Numero_4,
           Fila = 0,
           Columna = 1)
        ]
        public decimal? Cantidad { get; set; }

        [IUPropiedad(
           Etiqueta = "Precio",
           Tipo = typeof(decimal),
           Ayuda = "precio de salida de la línea",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 0,
           Columna = 2)
        ]
        public decimal? Precio { get; set; }
    }
}
