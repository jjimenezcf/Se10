using System;
using Utilidades;

namespace ModeloDeDto.Logistica
{
    // Sobrante de una línea servida de una salida de obra, para el grid de sobrantes de su edición (ver GestorDeSobrantesDeObra). No se crea
    // ni se edita desde el grid: se crea con la acción Devolver de la línea (DevolverSobranteDto) y se anula desde el grid
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, OpcionDeBorrar = false)]
    public class SobranteDeObraDto : EsUnDetalleDto
    {
        [IUPropiedad(Etiqueta = "Id de la línea", Visible = false)]
        public int IdLinea { get; set; }

        [IUPropiedad(
           Etiqueta = "Línea",
           Ayuda = "línea servida de la que sobra",
           TipoDeControl = enumTipoControl.Editor,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Fila = 1,
           Columna = 0)
        ]
        public string Linea { get; set; }

        [IUPropiedad(
           Etiqueta = "Devuelto el",
           Ayuda = "fecha en la que vuelve al almacén",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Formato = enumFormato.Fecha,
           Fila = 2,
           Columna = 0)
        ]
        public DateTime DevueltoEl { get; set; }

        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 1)
        ]
        public decimal Cantidad { get; set; }

        [IUPropiedad(
           Etiqueta = "Precio",
           Tipo = typeof(decimal),
           Ayuda = "precio de salida de la línea",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 2)
        ]
        public decimal Precio { get; set; }

        [IUPropiedad(
           Etiqueta = "Importe",
           Tipo = typeof(decimal),
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Formato = enumFormato.Moneda,
           Fila = 2,
           Columna = 3)
        ]
        public decimal Importe { get; set; }
    }
}
