using System;
using ServicioDeDatos;
using Utilidades;
using ModeloDeDto.MaestrosTecnico;
using ServicioDeDatos.MaestrosTecnico;

namespace ModeloDeDto.Logistica
{
    // Línea de una salida de obra. El precio de salida (el del almacén al servirla) y las fechas de salida y de devolución no se editan:
    // los pone el sistema al servir la línea y al devolver sobrante (ver ExtensorDeSalidasDeObra)
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, OpcionDeBorrar = false)]
    public class LineaDeUnaSalidaDeObraDto : EsUnDetalleDto
    {

        //--------------------------------------------
        [IUPropiedad(
            Etiqueta = "Orden",
            Ayuda = "orden de la línea",
            Tipo = typeof(int),
            Fila = 1,
            Columna = 0,
            CssDeLaFila = enumCssGrid.fila200pxFr
            )
        ]
        public int Orden { get; set; }

        //----------------------------------------------------------
        [IUPropiedad(Etiqueta = "Id del unitario", Visible = false)]
        public int IdUnitario { get; set; }

        [IUPropiedad(
            Etiqueta = "Unitario",
            Ayuda = "Indique el material: sólo unitarios de naturaleza de clase material, no servicios",
            TipoDeControl = enumTipoControl.ListaDinamica,
            SeleccionarDe = typeof(UnitarioDto),
            // en la lista se ve "(referencia) nombre" del unitario
            MostrarExpresion = "([" + nameof(UnitarioDto.Referencia) + "]) [" + nameof(UnitarioDto.Nombre) + "]",
            GuardarEn = nameof(IdUnitario),
            Controlador = nameof(enumControladoresMt.Unitarios),
            VistaDondeNavegar = enumVistasMts.CrudUnitarios,
            BuscarPor = nameof(UnitarioDtm.Nombre),
            CriterioDeBusqueda = enumCriteriosDeFiltrado.contiene,
            Fila = 1,
            Columna = 1,
            Ordenar = true,
            Obligatorio = true,
            EditableAlEditar = false,
            AutoSpan = true,
            // sólo materiales (naturaleza de clase Material): los servicios no salen del almacén (lo valida además el servidor)
            OtrosClausulasDeFiltrado = "javascript: " + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_FiltrosPorClaseDeUnitario) + "()"
            )
        ]
        public string Unitario { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           Ayuda = "cantidad pedida",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           Obligatorio = true,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 0)
        ]
        public decimal Cantidad { get; set; }

        //--------------------------------------------
        // se propone la fecha "Entregarla el" de la cabecera; no puede ser anterior a hoy (ver GestorDeLineasDeUnaSalidaDeObra.AntesDePersistir)
        [IUPropiedad(
           Etiqueta = "Entregar el",
           Ayuda = "fecha para la que se pide la línea; no puede ser anterior a hoy",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           Obligatorio = false,
           Formato = enumFormato.Fecha,
           Fila = 2,
           Columna = 1)
        ]
        public DateTime? EntregarEl { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Stock",
           Tipo = typeof(decimal),
           Ayuda = "stock del material en el almacén a la fecha de entrega: si es menor que lo pedido no se podrá servir sin una compra previa",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 2)
        ]
        public decimal? Stock { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Precio de salida",
           Tipo = typeof(decimal),
           Ayuda = "precio medio del almacén al servir la línea; es también el precio al que se devuelve el sobrante",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 3,
           Columna = 0)
        ]
        public decimal Precio { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Importe",
           Tipo = typeof(decimal),
           Ayuda = "importe de la línea servida (cantidad x precio de salida)",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Moneda,
           Fila = 3,
           Columna = 1)
        ]
        public decimal Importe { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Salida el",
           Ayuda = "fecha en la que la línea salió del almacén a la obra",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Fecha,
           Fila = 4,
           Columna = 0)
        ]
        public DateTime? ServidaEl { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Devuelto",
           Tipo = typeof(decimal),
           Ayuda = "cantidad de la línea que ha vuelto al almacén como sobrante",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 4,
           Columna = 1)
        ]
        public decimal Devuelto { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Devuelto el",
           Ayuda = "fecha de la última devolución de sobrante de la línea",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Fecha,
           Fila = 4,
           Columna = 2)
        ]
        public DateTime? DevueltoEl { get; set; }

        // si la línea ya ha salido del almacén (ver Logistica.Dso_ServirLinea)
        [IUPropiedad(Etiqueta = "Servida", Visible = false)]
        public bool Servida { get; set; }

        // salida de obra y expediente de la línea, para el span "Entregas de almacén" del expediente (ver DescriptorDeExpedientes)
        [IUPropiedad(Etiqueta = "Salida de obra", Visible = false)]
        public string SalidaDeObra { get; set; }

        [IUPropiedad(Etiqueta = "Almacén", Visible = false)]
        public string Almacen { get; set; }

        [IUPropiedad(Etiqueta = "Id del expediente", Visible = false)]
        public int IdExpediente { get; set; }

    }
}
