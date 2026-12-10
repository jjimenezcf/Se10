using ServicioDeDatos.Seguridad;
using Utilidades;

namespace ModeloDeDto.Ventas
{
    /// <summary>
    /// Datos que se muestran, en consulta, antes de enviar una factura a FACe (ver GestorDeFacturasEmt.InformacionDeEnviarAFace)
    /// </summary>
    [IUDto(MostrarExpresion = nameof(IUsaNombreDto.Nombre))]
    public class EnviarAFaceDto : ISelectorDto
    {
        //-------------------------------------------------------------------------------------------------------------
        [IUPropiedad(
         Etiqueta = "Id de la factura seleccionada",
         Visible = false
         )]
        public int IdElemento { get; set; }

        [IUPropiedad(
            Etiqueta = "Factura",
            Ayuda = "factura que se envía a FACe",
            TipoDeControl = enumTipoControl.ListaDinamica,
            GuardarEn = nameof(IdElemento),
            Controlador = nameof(enumControladoresVentas.FacturasEmt),
            SeleccionarDe = typeof(FacturaEmtDto),
            VistaDondeNavegar = enumVistasVentas.CrudFacturasEmt,
            RestrictorFijo = ltrParametrosDto.Negocio + ";" + nameof(enumNegocio.FacturaEmitida) + ";" + nameof(enumModoDeAccesoDeDatos.Gestor),
            Negocio = enumNegocio.FacturaEmitida,
            LongitudMinimaParaBuscar = 1,
            MostrarExpresion = nameof(FacturaEmtDto.Expresion),
            Tipo = typeof(string),
            Fila = 0,
            Columna = 0,
            EditableAlCrear = false,
            EditableAlEditar = false,
            AutoSpan = true)]
        public string Elemento { get; set; }

        //-------------------------------------------------------------------------------------------------------------
        [IUPropiedad(
            Etiqueta = "Url del servicio de FACe",
            Ayuda = "dirección a la que se envía la factura (parámetro FAE_FACE_URL)",
            Tipo = typeof(string),
            TipoDeControl = enumTipoControl.Editor,
            EditableAlCrear = false,
            EditableAlEditar = false,
            Obligatorio = false,
            Fila = 1,
            Columna = 0,
            AutoSpan = true)]
        public string Url { get; set; }

        //-------------------------------------------------------------------------------------------------------------
        [IUPropiedad(
            Etiqueta = "Certificado con el que se firma",
            Ayuda = "datos del certificado de la sociedad y correo al que FACe envía los comunicados",
            Tipo = typeof(string),
            TipoDeControl = enumTipoControl.AreaDeTexto,
            NumeroDeFilas = 5,
            EditableAlCrear = false,
            EditableAlEditar = false,
            Obligatorio = false,
            Fila = 2,
            Columna = 0,
            AutoSpan = true)]
        public string Certificado { get; set; }

        //-------------------------------------------------------------------------------------------------------------
        [IUPropiedad(Etiqueta = "Web de alta en FACe", Visible = false)]
        public string UrlDeAlta { get; set; }
    }
}
