using System;
using ServicioDeDatos;
using Utilidades;
using ModeloDeDto.MaestrosTecnico;
using ServicioDeDatos.MaestrosTecnico;

namespace ModeloDeDto.Logistica
{
    // Línea de una salida de obra:
    //   fila 0: la salida de obra (Elemento, ver GestorDeLineasDeUnaSalidaDeObra.DespuesDeMapearElElemento)
    //   fila 1: orden, material y "Servida el" (editable mientras no se sirve)
    //   fila 2: cantidad, stock, precio de salida e importe. El stock y el precio son los del almacén a la fecha en que sale la línea (su
    //           "Servida el" o, si no la tiene, hoy): al salir de la cantidad se piden al servidor (ver Logistica.Dso_LeerStockYPrecio); en
    //           una servida, el precio es el de su salida
    // Lo devuelto (sobrantes) sólo se ve en el grid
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
            CssDeLaFila = enumCssGrid.fila_1fr_2fr_1fr
            )
        ]
        public int Orden { get; set; }

        //----------------------------------------------------------
        [IUPropiedad(Etiqueta = "Id del unitario", Visible = false)]
        public int IdUnitario { get; set; }

        [IUPropiedad(
            Etiqueta = "Material",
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
            // sólo materiales (naturaleza de clase Material): los servicios no salen del almacén (lo valida además el servidor)
            OtrosClausulasDeFiltrado = "javascript: " + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_FiltrosPorClaseDeUnitario) + "()"
            )
        ]
        public string Unitario { get; set; }

        //--------------------------------------------
        // fecha en la que se sirve (la del movimiento de salida del almacén): se puede indicar mientras la línea no se sirve (no posterior a hoy y
        // posterior al último cierre contable); al servirla se usa ésta y, si no hay, hoy. Servida ya no se cambia (ver GestorDeLineasDeUnaSalidaDeObra.AntesDePersistir)
        [IUPropiedad(
           Etiqueta = "Servida el",
           Ayuda = "fecha en la que se sirve la línea (sale del almacén a la obra): posterior al último cierre contable y no posterior a hoy; si no se indica, la del día en que se sirve. Una vez servida no se cambia",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           Obligatorio = false,
           Formato = enumFormato.Fecha,
           // al salir, si ya hay cantidad, se vuelven a leer el stock y el precio a esa fecha (ver Logistica.Dso_AlSalirDeServidaEl)
           OnBlur = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_AlSalirDeServidaEl) + "(this)",
           Fila = 1,
           Columna = 2)
        ]
        public DateTime? ServidaEl { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           Ayuda = "cantidad pedida; al salir se leen del almacén el stock y el precio de salida a la fecha en que sale la línea",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           Obligatorio = true,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 0,
           OnBlur = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_LeerStockYPrecio) + "(this)")
        ]
        public decimal Cantidad { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Stock a fecha",
           Tipo = typeof(decimal),
           Ayuda = "stock del material en el almacén a la fecha en que sale la línea (su fecha de servida o, si no la tiene, hoy): si es menor que lo pedido no se podrá servir sin una compra previa",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 1)
        ]
        public decimal? Stock { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Precio de salida",
           Tipo = typeof(decimal),
           Ayuda = "precio medio del almacén a la fecha en que sale la línea; una vez servida, el de su salida, que es también el precio al que se devuelve el sobrante",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 2)
        ]
        public decimal Precio { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Importe",
           Tipo = typeof(decimal),
           Ayuda = "cantidad x precio de salida",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Moneda,
           Fila = 2,
           Columna = 3)
        ]
        public decimal Importe { get; set; }

        //--------------------------------------------
        // Filas 3 y 4, a la derecha y uno debajo del otro (sólo al crear): qué más se hace tras crear la línea, como en las devoluciones de obra.
        // Servido exige solicitado: al marcar servido se marca solicitado y al desmarcar solicitado se desmarca servido (ver
        // Logistica.Dso_AlCambiarSolicitado y GestorDeLineasDeUnaSalidaDeObra)
        [IUPropiedad(
            Etiqueta = "Dar por solicitado",
            Ayuda = "Tras crear la línea, si la salida está en cumplimentación se envía al almacén (pasa a solicitado)",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_AlCambiarSolicitado) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 3,
            Columna = 3
            )
        ]
        public bool DarPorSolicitado { get; set; }

        [IUPropiedad(
            Etiqueta = "Dar por servido",
            Ayuda = "Tras crear la línea, ya solicitada, la salida pasa a sirviendo y se sirve todo lo pendiente (sin cerrarla): sólo quien tiene la característica de almacenero",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_AlCambiarServido) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 4,
            Columna = 3
            )
        ]
        public bool DarPorServido { get; set; }

        // exige solicitado y servido: al marcarlo se marcan los dos y al desmarcar cualquiera de ellos se desmarca (ver Logistica.Dso_AlCambiarCerrado)
        [IUPropiedad(
            Etiqueta = "Cerrar documento",
            Ayuda = "Tras crear la línea y servir todo lo pendiente, la salida se cierra",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_AlCambiarCerrado) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 5,
            Columna = 3
            )
        ]
        public bool CerrarDocumento { get; set; }

        //--------------------------------------------
        // sólo en el grid (ver DescriptorDeSalidasDeObra)
        [IUPropiedad(
           Etiqueta = "Devuelto",
           Tipo = typeof(decimal),
           Ayuda = "cantidad de la línea que ha vuelto al almacén como sobrante",
           VisibleAlCrear = false,
           VisibleAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6)
        ]
        public decimal Devuelto { get; set; }

        [IUPropiedad(
           Etiqueta = "Devuelto el",
           Ayuda = "fecha de la última devolución de sobrante de la línea",
           VisibleAlCrear = false,
           VisibleAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Fecha)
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

        // lo que queda en la obra: lo servido menos los sobrantes devueltos, a su precio; es lo que suma en los gastos del expediente (ver
        // ExtensorDeSalidasDeObra.EntregadoDesdeAlmacenes)
        [IUPropiedad(Etiqueta = "En obra", Visible = false)]
        public decimal EnObra { get; set; }

        [IUPropiedad(Etiqueta = "Importe en obra", Visible = false)]
        public decimal ImporteEnObra { get; set; }

    }
}
