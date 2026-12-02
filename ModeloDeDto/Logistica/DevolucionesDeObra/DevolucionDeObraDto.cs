using System;
using Utilidades;
using ModeloDeDto.Expediente;
using ServicioDeDatos;
using ServicioDeDatos.Expediente;
using ServicioDeDatos.Logistica;
using ServicioDeDatos.Seguridad;

namespace ModeloDeDto.Logistica
{

    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, MostrarExpresion = nameof(IUsaNombreDto.Nombre), EditarTrasCrear = true)]
    public class DevolucionDeObraDto : ElementoDeUnProcesoDto
    {

        //--------------------------------------------
        [IUPropiedad(Etiqueta = "", Oculto = true, Obligatorio = false, VisibleEnGrid = false, Fila = 0, Columna = 0, Posicion = 0)]
        public new int IdCg { get; set; }

        [IUPropiedad(Etiqueta = "", Oculto = true, Obligatorio = false, VisibleEnGrid = false, Fila = 0, Columna = 0, Posicion = 0)]
        public new string Cg { get; set; }

        //--------------------------------------------
        [IUPropiedad(
            Etiqueta = "Id del almacén",
            Visible = false
            )
        ]
        public int IdAlmacen { get; set; }

        [IUPropiedad(
            Etiqueta = "Almacén",
            Ayuda = "Almacén al que vuelve el material",
            TipoDeControl = enumTipoControl.ListaDinamica,
            SeleccionarDe = typeof(AlmacenDto),
            GuardarEn = nameof(IdAlmacen),
            MostrarExpresion = nameof(AlmacenDtm.Expresion),
            Controlador = nameof(enumControladoresLogistica.Almacenes),
            VistaDondeNavegar = enumVistasLogisticas.CrudAlmacenes,
            RestrictorFijo = nameof(ltrParametrosEp.negocio) + ";" + nameof(enumNegocio.Almacen) + ";" + nameof(enumModoDeAccesoDeDatos.Gestor),
            Negocio = enumNegocio.Almacen,
            LongitudMinimaParaBuscar = 1,
            Fila = 0,
            Columna = 0,
            Obligatorio = true,
            EditableAlCrear = true,
            EditableAlEditar = false,
            VisibleEnGrid = true,
            AutoSpan = true,
            trasSeleccionar = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_Tras_Seleccionar_Almacen) + "()",
            trasBlanquear = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_Tras_Blanquear_Almacen) + "()"
            )
        ]
        public string Almacen { get; set; }

        //--------------------------------------------
        [IUPropiedad(
            Etiqueta = "Id del expediente",
            Visible = false
            )
        ]
        public int? IdExpediente { get; set; }

        // sólo expedientes en las etapas en las que se pueden asociar presupuestos o en ejecución y de la sociedad del almacén, como en la
        // salida de obra (lo valida además el servidor, ver ExtensorDeDevolucionesDeObra.ValidarExpediente y ValidarSociedad)
        [IUPropiedad(
            Etiqueta = "Expediente",
            Ayuda = "expediente de cuya obra vuelve el material",
            TipoDeControl = enumTipoControl.ListaDinamica,
            SeleccionarDe = typeof(ExpedienteDto),
            GuardarEn = nameof(IdExpediente),
            MostrarExpresion = nameof(ExpedienteDtm.Expresion),
            Controlador = nameof(enumControladoresAdministrativos.Expedientes),
            VistaDondeNavegar = enumVistasAdministrativo.CrudExpedientes,
            RestrictorFijo = ltrDeUnExpediente.SelectorParaSalidaDeAlmacen + Simbolos.PuntoComa + nameof(enumEtapasDeExpedientes.EXP_Etapa_Asociar_Presupuestos) + Simbolos.separadorDeEtapas + nameof(enumEtapasDeExpedientes.EXP_Etapa_Ejecucion),
            // el texto escrito se busca con FiltraParaSalidaDeAlmacen y el ts añade el almacén elegido: sólo expedientes de su sociedad (ver
            // FiltrosDeExpedientes.FiltrarParaSalidaDeAlmacen y Logistica.Ddo_FiltrosDeExpediente)
            BuscarPor = ltrDeUnExpediente.FiltraParaSalidaDeAlmacen,
            OtrosClausulasDeFiltrado = "javascript: " + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Ddo_FiltrosDeExpediente) + "()",
            Fila = 2,
            Columna = 0,
            Posicion = 0,
            Obligatorio = true,
            EditableAlCrear = true,
            EditableAlEditar = false,
            VisibleEnGrid = true,
            LongitudMinimaParaBuscar = 1,
            AutoSpan = true
            )
        ]
        public string Expediente { get; set; }

        //-------------------------------------------------------------------------------------------------------------
        [IUPropiedad(
              PorAnchoMnt = 15
            , Etiqueta = "Devuelto el"
            , Ayuda = "Fecha en la que el material sale de la obra hacia el almacén; se propone como fecha de recepción de las líneas (si es posterior a hoy, se reciben hoy)"
            , Ordenar = true
            , OrdenarGridPor = nameof(DevolucionDeObraDto.DevueltoEl)
            , TipoDeControl = enumTipoControl.SelectorDeFecha
            , VisibleEnGrid = true
            , EditableAlCrear = true
            , EditableAlEditar = true
            , Formato = enumFormato.Fecha
            , Fila = 2
            , Columna = 0
            , Posicion = 1
            , AnchoMaximo = "11em")]
        public DateTime? DevueltoEl { get; set; }

        //--------------------------------------------
        // cifras de la cabecera (ver GestorDeDevolucionesDeObra.DespuesDeMapearElElemento): lo que se devuelve, lo recibido en el almacén, lo
        // pendiente de recibir y el valor de lo recibido
        [IUPropiedad(
           Etiqueta = "A devolver",
           Tipo = typeof(decimal),
           Ayuda = "cantidad total de las líneas",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_4,
           Fila = 12,
           Columna = 0,
           VisibleEnGrid = false
            )
        ]
        public decimal? ADevolver { get; set; }

        [IUPropiedad(
           Etiqueta = "Recibido",
           Tipo = typeof(decimal),
           Ayuda = "cantidad que ha entrado en el almacén",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_4,
           Fila = 12,
           Columna = 1,
           VisibleEnGrid = false
            )
        ]
        public decimal? Recibido { get; set; }

        [IUPropiedad(
           Etiqueta = "Pendiente",
           Tipo = typeof(decimal),
           Ayuda = "cantidad que aún no se ha recibido en el almacén",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Numero_4,
           Fila = 12,
           Columna = 2,
           VisibleEnGrid = false
            )
        ]
        public decimal? Pendiente { get; set; }

        [IUPropiedad(
           Etiqueta = "Valor devuelto",
           Tipo = typeof(decimal),
           Ayuda = "valor de lo recibido en el almacén, al precio medio del material en la obra de cada línea; se descuenta de los gastos del expediente",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Moneda,
           Fila = 13,
           Columna = 0,
           VisibleEnGrid = false
            )
        ]
        public decimal? ValorDevuelto { get; set; }

        // si el usuario conectado tiene la característica de almacenero (ver ExtensorDeCaracteristicas): sólo él recibe, añade líneas una vez
        // enviada y anula recepciones (ver Logistica.CrudEdicionDevolucionDeObra.AjustarLineasSegunEtapa)
        [IUPropiedad(Etiqueta = "Es almacenero", Visible = false)]
        public bool EsAlmacenero { get; set; }

    }

}
