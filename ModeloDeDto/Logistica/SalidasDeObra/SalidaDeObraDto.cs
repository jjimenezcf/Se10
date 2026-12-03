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
    public class SalidaDeObraDto : ElementoDeUnProcesoDto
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
            Ayuda = "Almacén de donde sale el material",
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
            trasSeleccionar = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_Tras_Seleccionar_Almacen) + "()",
            trasBlanquear = "javascript:" + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_Tras_Blanquear_Almacen) + "()"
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

        // sólo expedientes en las etapas en las que se pueden asociar presupuestos o en ejecución (lo valida además el servidor, ver
        // ExtensorDeSalidasDeObra.ValidarExpediente)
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
            // el texto escrito se busca con FiltraParaSalidaDeAlmacen y el ts añade el almacén elegido: sólo expedientes de su sociedad (ver
            // FiltrosDeExpedientes.FiltrarParaSalidaDeAlmacen y Logistica.Dso_FiltrosDeExpediente)
            BuscarPor = ltrDeUnExpediente.FiltraParaSalidaDeAlmacen,
            OtrosClausulasDeFiltrado = "javascript: " + nameof(enumNameSpaceTs.Logistica) + "." + nameof(enumFunctionTs.Dso_FiltrosDeExpediente) + "()",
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
            , Etiqueta = "Solicitado el"
            , Ayuda = "Fecha en la que se pide el material; si no se indica, hoy"
            , Ordenar = true
            , OrdenarGridPor = nameof(SalidaDeObraDto.SolicitadoEl)
            , TipoDeControl = enumTipoControl.SelectorDeFecha
            , VisibleEnGrid = true
            , EditableAlCrear = true
            , EditableAlEditar = true
            , Formato = enumFormato.Fecha
            , Fila = 2
            , Columna = 0
            , Posicion = 1
            , AnchoMaximo = "11em")]
        public DateTime? SolicitadoEl { get; set; }

        //-------------------------------------------------------------------------------------------------------------
        [IUPropiedad(
              PorAnchoMnt = 15
            , Etiqueta = "Entregarla el"
            , Ayuda = "Fecha para la que se necesita el material en la obra (si no se indica, hoy; no puede ser anterior a hoy); se propone en cada línea, que puede pedirse para otra fecha y servirse en varias veces"
            , Ordenar = true
            , OrdenarGridPor = nameof(SalidaDeObraDto.EntregarlaEl)
            , TipoDeControl = enumTipoControl.SelectorDeFecha
            , VisibleEnGrid = true
            , EditableAlCrear = true
            , EditableAlEditar = true
            , Formato = enumFormato.Fecha
            , Fila = 2
            , Columna = 0
            , Posicion = 2
            , AnchoMaximo = "11em")]
        public DateTime? EntregarlaEl { get; set; }

        //--------------------------------------------
        // cifras de la cabecera, en una fila (ver GestorDeSalidasDeObra.DespuesDeMapearElElemento): en porcentaje del valor de lo solicitado,
        // lo servido, lo devuelto (sobrantes) y lo que queda por servir, y el valor de lo que está en la obra
        [IUPropiedad(
           Etiqueta = "Solicitado",
           Tipo = typeof(decimal),
           Ayuda = "valor de todo lo pedido (lo servido a su precio de salida y lo pendiente al precio medio del almacén hoy): es el 100 %",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Porcentaje,
           Fila = 12,
           Columna = 0,
           VisibleEnGrid = false
            )
        ]
        public decimal? Solicitado { get; set; }

        [IUPropiedad(
           Etiqueta = "Servido",
           Tipo = typeof(decimal),
           Ayuda = "porcentaje del valor solicitado que ha salido del almacén a la obra, a su precio de salida",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Porcentaje,
           Fila = 12,
           Columna = 1,
           VisibleEnGrid = false
            )
        ]
        public decimal? Servido { get; set; }

        [IUPropiedad(
           Etiqueta = "Devuelto",
           Tipo = typeof(decimal),
           Ayuda = "porcentaje del valor solicitado que ha vuelto de la obra al almacén como sobrante",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Porcentaje,
           Fila = 12,
           Columna = 2,
           VisibleEnGrid = false
            )
        ]
        public decimal? Devuelto { get; set; }

        [IUPropiedad(
           Etiqueta = "Pendiente",
           Tipo = typeof(decimal),
           Ayuda = "porcentaje del valor solicitado que aún no se ha servido, al precio medio del almacén hoy",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Porcentaje,
           Fila = 12,
           Columna = 3,
           VisibleEnGrid = false
            )
        ]
        public decimal? Pendiente { get; set; }

        [IUPropiedad(
           Etiqueta = "Valor en obra",
           Tipo = typeof(decimal),
           Ayuda = "valor de lo servido menos lo devuelto, al precio de salida de cada línea",
           TipoDeControl = enumTipoControl.Editor,
           Alineada = enumAliniacion.derecha,
           VisibleAlCrear = false,
           EditableAlEditar = false,
           Obligatorio = false,
           Formato = enumFormato.Moneda,
           Fila = 12,
           Columna = 4,
           VisibleEnGrid = false
            )
        ]
        public decimal? ValorEnObra { get; set; }

        // si el usuario conectado tiene la característica de almacenero (ver ExtensorDeCaracteristicas): sólo él sirve, añade líneas una vez
        // solicitada y devuelve sobrantes (ver Logistica.CrudEdicionSalidaDeObra.AjustarLineasSegunEtapa)
        [IUPropiedad(Etiqueta = "Es almacenero", Visible = false)]
        public bool EsAlmacenero { get; set; }

    }

}
