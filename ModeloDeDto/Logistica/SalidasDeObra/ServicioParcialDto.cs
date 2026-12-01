using System;
using Utilidades;

namespace ModeloDeDto.Logistica
{
    // Entrega parcial de una línea de una salida de obra (acción "Parcial" de sus líneas, ver Logistica.Dso_ServicioParcial y
    // SalidasDeObraController.epServicioParcial). Muestra el almacén y el expediente, se propone la fecha (la de "Servir el" si no es
    // posterior a hoy) y el stock disponible a esa fecha, y como cantidad lo que se puede servir: lo pedido o, si no hay bastante, el stock.
    // Lo que no se sirve queda en una línea nueva pendiente de servir
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, MostrarExpresion = "Entrega parcial")]
    public class ServicioParcialDto
    {
        [IUPropiedad(Etiqueta = "Id de la línea", Visible = false)]
        public int IdLinea { get; set; }

        [IUPropiedad(
           Etiqueta = "Almacén",
           TipoDeControl = enumTipoControl.Editor,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Fila = 0,
           Columna = 0)
        ]
        public string Almacen { get; set; }

        [IUPropiedad(
           Etiqueta = "Expediente",
           TipoDeControl = enumTipoControl.Editor,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Fila = 1,
           Columna = 0)
        ]
        public string Expediente { get; set; }

        [IUPropiedad(
           Etiqueta = "Fecha",
           Ayuda = "fecha de salida del almacén; al cambiarla se recalcula el stock disponible",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           OnBlur = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_RecalcularStock) + "()",
           Obligatorio = true,
           Formato = enumFormato.Fecha,
           Fila = 2,
           Columna = 0)
        ]
        public DateTime? Fecha { get; set; }

        [IUPropiedad(
           Etiqueta = "Stock disponible",
           Tipo = typeof(decimal),
           Ayuda = "stock del material en el almacén a la fecha indicada",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_4,
           Fila = 2,
           Columna = 1)
        ]
        public decimal? Stock { get; set; }

        [IUPropiedad(
           Etiqueta = "Cantidad servida",
           Tipo = typeof(decimal),
           Ayuda = "cantidad que sale ahora; como mucho lo pedido en la línea y el stock disponible",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           Obligatorio = true,
           Formato = enumFormato.Numero_4,
           Fila = 3,
           Columna = 0)
        ]
        public decimal? Cantidad { get; set; }
    }
}
