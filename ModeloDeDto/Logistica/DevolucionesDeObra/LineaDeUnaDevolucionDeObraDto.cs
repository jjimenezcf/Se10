using System;
using ServicioDeDatos;
using Utilidades;
using ModeloDeDto.MaestrosTecnico;
using ServicioDeDatos.MaestrosTecnico;

namespace ModeloDeDto.Logistica
{
    // Línea de una devolución de obra. El precio (el medio del material en la obra al recibirla) y la fecha de recepción no se editan: los pone
    // el sistema al recibir la línea (ver ExtensorDeDevolucionesDeObra)
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, OpcionDeBorrar = false)]
    public class LineaDeUnaDevolucionDeObraDto : EsUnDetalleDto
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
            Ayuda = "Indique el material que vuelve de la obra: sólo unitarios de naturaleza de clase material, no servicios",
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
            // sólo materiales (naturaleza de clase Material): los servicios no entran en el almacén (lo valida además el servidor)
            OtrosClausulasDeFiltrado = "javascript: " + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_FiltrosPorClaseDeUnitario) + "()"
            )
        ]
        public string Unitario { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           Ayuda = "cantidad que vuelve de la obra; como mucho lo que hay del material en la obra",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           Obligatorio = true,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 0)
        ]
        public decimal Cantidad { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "En obra",
           Tipo = typeof(decimal),
           Ayuda = "cantidad del material en la obra del expediente (lo entrado desde los almacenes y por compras directas, menos lo devuelto); de una línea pendiente, a la fecha de devolución",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 1)
        ]
        public decimal? EnObra { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Precio",
           Tipo = typeof(decimal),
           Ayuda = "precio medio ponderado del material en la obra al recibir la línea (de una pendiente, el que tendría a la fecha de devolución)",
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
           Ayuda = "importe de la línea (cantidad x precio)",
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
           Etiqueta = "Recibida el",
           Ayuda = "fecha en la que la línea entró en el almacén",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Fecha,
           Fila = 4,
           Columna = 0)
        ]
        public DateTime? RecibidaEl { get; set; }

        // si la línea ya ha entrado en el almacén (ver Logistica.Ddo_RecibirLinea)
        [IUPropiedad(Etiqueta = "Recibida", Visible = false)]
        public bool Recibida { get; set; }

        // devolución de obra, almacén y expediente de la línea, para el span "Devoluciones al almacén" del expediente (ver DescriptorDeExpedientes)
        [IUPropiedad(Etiqueta = "Devolución de obra", Visible = false)]
        public string DevolucionDeObra { get; set; }

        [IUPropiedad(Etiqueta = "Almacén", Visible = false)]
        public string Almacen { get; set; }

        [IUPropiedad(Etiqueta = "Id del expediente", Visible = false)]
        public int IdExpediente { get; set; }

    }
}
