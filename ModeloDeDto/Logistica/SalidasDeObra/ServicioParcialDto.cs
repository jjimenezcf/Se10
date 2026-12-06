using System;
using Utilidades;

namespace ModeloDeDto.Logistica
{
    // Entrega parcial de una línea de una salida de obra (acción "Parcial" de sus líneas, ver Logistica.Dso_ServicioParcial y
    // SalidasDeObraController.epServicioParcial). Muestra en una fila el almacén y el expediente, en otra el material de la línea (se toma
    // del grid) y en la tercera "Servida el" (la de la línea o, si no tiene, hoy; nunca posterior a hoy), el stock disponible a esa fecha y
    // como cantidad lo que se puede servir: lo pedido o, si no hay bastante, el stock. Lo que no se sirve queda en una línea nueva pendiente
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, MostrarExpresion = "Entrega parcial")]
    public class ServicioParcialDto
    {
        [IUPropiedad(Etiqueta = "Id de la línea", Visible = false)]
        public int IdLinea { get; set; }

        [IUPropiedad(
            Etiqueta = "Almacén",
            Ayuda = "almacén de donde sale el material",
            TipoDeControl = enumTipoControl.RestrictorDeEdicion,
            MostrarExpresion = nameof(Almacen),
            Fila = 0,
            Columna = 0,
            VisibleEnGrid = false,
            Obligatorio = false,
            Controlador = nameof(enumControladoresLogistica.Almacenes),
            VistaDondeNavegar = enumVistasLogisticas.CrudAlmacenes
            )
        ]
        public int? IdAlmacen { get; set; }

        [IUPropiedad(Etiqueta = "Almacén", Visible = false)]
        public string Almacen { get; set; }

        [IUPropiedad(
            Etiqueta = "Expediente",
            Ayuda = "expediente a cuya obra va el material",
            TipoDeControl = enumTipoControl.RestrictorDeEdicion,
            MostrarExpresion = nameof(Expediente),
            Fila = 0,
            Columna = 1,
            VisibleEnGrid = false,
            Obligatorio = false,
            Controlador = nameof(enumControladoresAdministrativos.Expedientes),
            VistaDondeNavegar = enumVistasAdministrativo.CrudExpedientes
            )
        ]
        public int? IdExpediente { get; set; }

        [IUPropiedad(Etiqueta = "Expediente", Visible = false)]
        public string Expediente { get; set; }

        [IUPropiedad(
            Etiqueta = "Material",
            Ayuda = "material de la línea que se sirve",
            TipoDeControl = enumTipoControl.RestrictorDeEdicion,
            MostrarExpresion = nameof(Unitario),
            Fila = 1,
            Columna = 0,
            VisibleEnGrid = false,
            Obligatorio = false,
            Controlador = nameof(enumControladoresMt.Unitarios),
            VistaDondeNavegar = enumVistasMts.CrudUnitarios
            )
        ]
        public int? IdUnitario { get; set; }

        [IUPropiedad(Etiqueta = "Material", Visible = false)]
        public string Unitario { get; set; }

        [IUPropiedad(
           Etiqueta = "Servida el",
           Ayuda = "fecha en la que sale del almacén (la de \"Servida el\" de la línea o, si no tiene, hoy); no puede ser posterior a hoy y, al cambiarla, se recalcula el stock disponible",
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
           Fila = 2,
           Columna = 2)
        ]
        public decimal? Cantidad { get; set; }
    }
}
