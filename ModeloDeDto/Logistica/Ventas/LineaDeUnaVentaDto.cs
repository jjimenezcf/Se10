using ServicioDeDatos;
using Utilidades;
using ModeloDeDto.MaestrosTecnico;
using ServicioDeDatos.MaestrosTecnico;

namespace ModeloDeDto.Logistica
{
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, OpcionDeBorrar = false)]
    public class LineaDeUnaVentaDto : EsUnDetalleDto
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
            Etiqueta = "Material",
            Ayuda = "Indique el material",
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
            trasSeleccionar = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dsa_Tras_Seleccionar_Unitario) + "([" + nameof(enumParamTs.idLista) + "])",
            trasBlanquear = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dsa_Tras_Blanquear_Unitario) + "()"
            )
        ]
        public string Unitario { get; set; }

        //--------------------------------------------
        // sólo al crear: stock del material en el almacén a la fecha en que saldrá (la "Servido el" del documento o, si no la tiene, hoy); lo
        // pide la modal al elegir el material (ver VentasController.epStockAFecha y Logistica.Dsa_LeerStock)
        [IUPropiedad(
           Etiqueta = "Stock",
           Tipo = typeof(decimal),
           Ayuda = "stock del material en el almacén a la fecha en que sale (la de \"Servido el\" del documento de venta o, si no la tiene, hoy)",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlEditar = false,
           VisibleEnGrid = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 0)
        ]
        public decimal? Stock { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           Ayuda = "cantidad vendida",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           OnBlur = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dsa_CalcularImportesDeLinea) + "()",
           Obligatorio = true,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 1)
        ]
        public decimal Cantidad { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Precio de venta",
           Tipo = typeof(decimal),
           Ayuda = "precio de venta del unitario",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           OnBlur = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dsa_CalcularImportesDeLinea) + "()",
           Obligatorio = true,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 2)
        ]
        public decimal Precio { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Descuento",
           Tipo = typeof(decimal),
           Ayuda = "porcentaje de descuento",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           OnBlur = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dsa_CalcularImportesDeLinea) + "()",
           Obligatorio = false,
           Formato = enumFormato.Porcentaje,
           Fila = 2,
           Columna = 3)
        ]
        public decimal? Descuento { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Importe",
           Tipo = typeof(decimal),
           Ayuda = "importe de la línea (cantidad x precio - descuento)",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Moneda,
           Fila = 2,
           Columna = 4)
        ]
        public decimal Importe { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Precio almacén",
           Tipo = typeof(decimal),
           Ayuda = "valor del stock (precio medio ponderado) en el almacén a fecha de solicitud",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Moneda,
           MantenerHuecoDeLaIzquierda = true,
           Fila = 3,
           Columna = 3)
        ]
        public decimal? PrecioAlmacen { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Margen",
           Tipo = typeof(decimal),
           Ayuda = "margen del precio de venta neto sobre el precio del almacén, si es negativo se vende por debajo del coste",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Porcentaje,
           MantenerHuecoDeLaIzquierda = true,
           Fila = 3,
           Columna = 4)
        ]
        public decimal? Margen { get; set; }

        //--------------------------------------------
        // Filas 4 y 5, a la derecha y uno debajo del otro (sólo al crear): qué más se hace tras crear la línea, como en las salidas de obra.
        // Prefacturado exige servido: al marcar prefacturado se marca servido y al desmarcar servido se desmarca prefacturado (ver
        // Logistica.Dsa_AlCambiarLineaServida y GestorDeLineasDeUnaVenta)
        [IUPropiedad(
            Etiqueta = "Dar por servido",
            Ayuda = "Tras crear la línea, si el documento de venta está solicitado se sirve: sale del almacén",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dsa_AlCambiarLineaServida) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 4,
            Columna = 4
            )
        ]
        public bool DarPorServido { get; set; }

        [IUPropiedad(
            Etiqueta = "Dar por prefacturado",
            Ayuda = "Tras crear la línea y servirla, el documento de venta pasa a facturación y se crea su prefactura",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dsa_AlCambiarLineaPrefacturada) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 5,
            Columna = 4
            )
        ]
        public bool DarPorPrefacturado { get; set; }

        // lo ya devuelto de la línea en las devoluciones de venta, para proponer lo que queda por devolver (ver Logistica.Dsa_DevolverLinea)
        [IUPropiedad(Etiqueta = "Cantidad devuelta", Visible = false)]
        public decimal CantidadDevuelta { get; set; }

    }
}
