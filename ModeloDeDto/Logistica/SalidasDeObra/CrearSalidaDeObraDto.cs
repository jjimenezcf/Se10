using System;
using Utilidades;
using ModeloDeDto.Expediente;
using ServicioDeDatos;
using ServicioDeDatos.Expediente;

namespace ModeloDeDto.Logistica
{
    // Salida a obra desde la consulta de inventario (opción "Salida a obra", ver DescriptorDeInventario e Inventario.ts), como la venta de
    // material (CrearVentaDto). El almacén y el material son los de la fila seleccionada y sólo se muestran; se pide el expediente, la fecha
    // de salida (sin hora, posterior al último cierre contable y no posterior a hoy) y la cantidad; el coste (precio medio del material en el
    // almacén a la fecha) es informativo y se recalcula al cambiar la fecha. Al aceptar se llama a SalidasDeObraController.epCrearSalidaDeObra
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, MostrarExpresion = "Salida a obra")]
    public class CrearSalidaDeObraDto
    {
        //--------------------------------------------
        // Fila 0: lo que sale y desde dónde, sólo se muestra
        [IUPropiedad(
            Etiqueta = "Almacén",
            Ayuda = "Almacén desde el que sale el material",
            TipoDeControl = enumTipoControl.RestrictorDeEdicion,
            MostrarExpresion = nameof(Almacen),
            Fila = 0,
            Columna = 0,
            VisibleEnGrid = false,
            Obligatorio = true,
            Controlador = nameof(enumControladoresLogistica.Almacenes),
            VistaDondeNavegar = enumVistasLogisticas.CrudAlmacenes
            )
        ]
        public int IdAlmacen { get; set; }

        [IUPropiedad(Etiqueta = "Almacén", Visible = false)]
        public string Almacen { get; set; }

        [IUPropiedad(
            Etiqueta = "Material",
            Ayuda = "Material que sale a la obra",
            TipoDeControl = enumTipoControl.RestrictorDeEdicion,
            MostrarExpresion = nameof(Unitario),
            Fila = 0,
            Columna = 1,
            VisibleEnGrid = false,
            Obligatorio = true,
            Controlador = nameof(enumControladoresMt.Unitarios),
            VistaDondeNavegar = enumVistasMts.CrudUnitarios
            )
        ]
        public int IdUnitario { get; set; }

        [IUPropiedad(Etiqueta = "Material", Visible = false)]
        public string Unitario { get; set; }

        //--------------------------------------------
        // Fila 1: a qué obra va: sólo expedientes de la sociedad del almacén en las etapas en las que se pueden asociar presupuestos o en
        // ejecución, como en la salida de obra (lo valida además el servidor)
        [IUPropiedad(
         Etiqueta = "Id del expediente",
         Visible = false
         )]
        public int IdExpediente { get; set; }

        [IUPropiedad(
            Etiqueta = "Expediente",
            Ayuda = "expediente a cuya obra va el material",
            TipoDeControl = enumTipoControl.ListaDinamica,
            SeleccionarDe = typeof(ExpedienteDto),
            GuardarEn = nameof(IdExpediente),
            MostrarExpresion = nameof(ExpedienteDtm.Expresion),
            Controlador = nameof(enumControladoresAdministrativos.Expedientes),
            VistaDondeNavegar = enumVistasAdministrativo.CrudExpedientes,
            RestrictorFijo = ltrDeUnExpediente.SelectorParaSalidaDeAlmacen + Simbolos.PuntoComa + nameof(enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos) + Simbolos.separadorDeEtapas + nameof(enumEtapasDeExpedientes.EXP_Etapa_Ejecucion),
            BuscarPor = ltrDeUnExpediente.FiltraParaSalidaDeAlmacen,
            OtrosClausulasDeFiltrado = "javascript: " + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Inv_FiltrosDeExpediente) + "()",
            LongitudMinimaParaBuscar = 1,
            Tipo = typeof(string),
            Fila = 1,
            Columna = 0,
            Obligatorio = true,
            EditableAlCrear = true,
            AutoSpan = true)]
        public string Expediente { get; set; }

        //--------------------------------------------
        // Fila 2: fecha y cantidad de la salida, y el coste informativo
        [IUPropiedad(
              Etiqueta = "Fecha de salida"
            , Ayuda = "Fecha de la salida del almacén: no puede ser posterior a hoy y ha de ser posterior al último cierre contable; al cambiarla se recalcula el coste"
            , TipoDeControl = enumTipoControl.SelectorDeFecha
            , Formato = enumFormato.Fecha
            , OnBlur = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Inv_RecalcularCosteDeLaSalida) + "()"
            , Obligatorio = true
            , Fila = 2
            , Columna = 0)]
        public DateTime? Fecha { get; set; }

        [IUPropiedad(
           Etiqueta = "Cantidad",
           Tipo = typeof(decimal),
           Ayuda = "cantidad que sale a la obra, como mucho el stock del material en el almacén a la fecha",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           Obligatorio = true,
           Formato = enumFormato.Numero_4,
           Fila = 2,
           Columna = 1)
        ]
        public decimal? Cantidad { get; set; }

        [IUPropiedad(
           Etiqueta = "Coste",
           Tipo = typeof(decimal),
           Ayuda = "precio medio del material en el almacén a la fecha de salida: es el precio al que sale (informativo)",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           EditableAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Moneda,
           Fila = 2,
           Columna = 2)
        ]
        public decimal? Coste { get; set; }
    }
}
