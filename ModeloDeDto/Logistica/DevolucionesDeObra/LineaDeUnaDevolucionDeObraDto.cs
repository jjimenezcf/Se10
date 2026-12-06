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
            Etiqueta = "Material",
            Ayuda = "Indique el material que vuelve de la obra (sólo materiales, no servicios); al pasar a la cantidad se propone lo que hay en la obra a la fecha de devolución y se muestra el precio de entrada",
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
        // informativa: la fecha de devolución es la de la cabecera ("Devuelto el"), una para todo el documento; en blanco si no la tiene (se
        // recibe hoy). No se graba en la línea (ver Logistica.Ddo_InicializarModalParaCrearLineas)
        [IUPropiedad(
           Etiqueta = "Devuelto el",
           Ayuda = "fecha de devolución de la cabecera, a la que se recibe en el almacén (si es posterior a hoy o está en blanco, hoy); con ella se propone lo que hay en la obra",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Fecha,
           Fila = 2,
           Columna = 0)
        ]
        public DateTime? DevueltaEl { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           Ayuda = "cantidad que vuelve de la obra; se propone lo que hay del material en la obra a la fecha de devolución, que es lo máximo",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           Obligatorio = true,
           Formato = enumFormato.Numero_6,
           Fila = 2,
           Columna = 1,
           // al entrar en la cantidad, si ha cambiado el material, se propone lo que hay en la obra y se muestra el precio de entrada (sólo
           // en la modal de crear: ver Logistica.Ddo_LeerStockYPmp)
           OnFocus = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_LeerStockYPmp) + "(this)")
        ]
        public decimal Cantidad { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "Precio de entrada",
           Tipo = typeof(decimal),
           Ayuda = "precio al que entra en el almacén: el medio ponderado del material en la obra a la fecha de devolución (compras directas, salidas de los almacenes y devoluciones), no el de salida; recibida la línea, el de su entrada",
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
           Etiqueta = "Recibida el",
           Ayuda = "fecha en la que la línea entró en el almacén",
           TipoDeControl = enumTipoControl.SelectorDeFecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Fecha,
           Fila = 3,
           Columna = 0)
        ]
        public DateTime? RecibidaEl { get; set; }

        //--------------------------------------------
        [IUPropiedad(
           Etiqueta = "En obra",
           Tipo = typeof(decimal),
           Ayuda = "cantidad del material en la obra del expediente (lo entrado desde los almacenes y por compras directas, menos lo devuelto); de una línea pendiente, a su fecha de devolución",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           VisibleAlCrear = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_6,
           Fila = 3,
           Columna = 1)
        ]
        public decimal? EnObra { get; set; }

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
           Columna = 2)
        ]
        public decimal Importe { get; set; }


        //--------------------------------------------
        // Filas 5 a 7, a la derecha y uno debajo del otro (sólo al crear): qué más se hace tras crear la línea. "Dar por devuelto" exige "Dar por enviado": al
        // marcar devuelto se marca enviado y al desmarcar enviado se desmarca devuelto (ver Logistica.Ddo_AlCambiarEnviado y GestorDeLineasDeUnaDevolucionDeObra)
        [IUPropiedad(
            Etiqueta = "Dar por enviado",
            Ayuda = "Tras crear la línea, si la devolución está en cumplimentación se envía al almacén",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_AlCambiarEnviado) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 5,
            Columna = 2
            )
        ]
        public bool Enviado { get; set; }

        [IUPropiedad(
            Etiqueta = "Dar por devuelto",
            Ayuda = "Tras crear la línea se recibe en el almacén (y la devolución pasa a recibiéndose, sin cerrarla): sólo quien tiene la característica de almacenero y puede gestionar la devolución recibiéndose",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_AlCambiarRecibido) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 6,
            Columna = 2
            )
        ]
        public bool Recibido { get; set; }

        // "Cerrar documento" exige enviarla y recibirla: al marcarlo se marcan los dos anteriores y al desmarcar cualquiera de ellos se desmarca
        // éste (ver Logistica.Ddo_AlCambiarCerrado); el servidor recibe todo lo pendiente y cierra la devolución (ver GestorDeLineasDeUnaDevolucionDeObra)
        [IUPropiedad(
            Etiqueta = "Cerrar documento",
            Ayuda = "Tras crear la línea se recibe todo lo pendiente en el almacén y se cierra la devolución: exige 'Dar por enviado' y 'Dar por devuelto'",
            TipoDeControl = enumTipoControl.Check,
            css = enumCssControles.CheckApilado,
            VisibleEnGrid = false,
            VisibleAlEditar = false,
            Obligatorio = false,
            OnChange = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_AlCambiarCerrado) + "(this)",
            MantenerHuecoDeLaIzquierda = true,
            Fila = 7,
            Columna = 2
            )
        ]
        public bool CerrarDocumento { get; set; }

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
