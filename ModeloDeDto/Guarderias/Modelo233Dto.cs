using System;
using Utilidades;

namespace ModeloDeDto.Guarderias
{
    public static class ltrDeUnModelo233
    {
        public const string Menu_CrearModelo233 = "Crear modelo 233";
        public const string Menu_CsvModelo233 = "Asociar CSV y justificante";
        public const string Menu_FacturasDelModelo233 = "Facturas presentadas";
    }

    // Declaración del modelo 233 (gastos en guarderías) de una sociedad y un ejercicio. Sólo se consulta: la crea el trabajo de crear el
    // modelo 233 y, una vez presentada en la AEAT, se le asocia el CSV y el justificante (ver DescriptorModelo233)
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, MostrarExpresion = nameof(Nombre), SoloGrid = true, OpcionDeCrear = false, OpcionDeBorrar = false, OpcionDeEnviar = false, OpcionDeTransitar = false)]
    public class Modelo233Dto : ElmentoAuditadoDto
    {
        // Calculado: "Modelo 233 de la sociedad: (NIF) Ejercicio: (aaaa)"; el enlace descarga el fichero CSV generado para importar en la AEAT
        [IUPropiedad(Etiqueta = "Declaración",
            Ayuda = "descargar el fichero generado para presentar en la AEAT",
            VisibleEnGrid = true,
            PorAnchoMnt = 45,
            TipoDeControl = enumTipoControl.Referencia,
            AccionRef = "javascript: " + nameof(enumNameSpaceTs.Guarderias) + "." + nameof(enumFunctionTs.Modelo233_DescargarDeclaracion) + "(numeroDeFila)")]
        public string Nombre { get; set; }

        [IUPropiedad(Etiqueta = "Id de la sociedad", Visible = false)]
        public int IdSociedad { get; set; }

        [IUPropiedad(Etiqueta = "Sociedad", Ayuda = "sociedad declarante", VisibleEnGrid = true, Ordenar = true, PorAnchoMnt = 25)]
        public string Sociedad { get; set; }

        [IUPropiedad(Etiqueta = "Ejercicio", Ayuda = "ejercicio declarado", Tipo = typeof(int), Alineada = enumAliniacion.derecha, VisibleEnGrid = true, Ordenar = true, TamanoFijo = "120px")]
        public int Ejercicio { get; set; }

        [IUPropiedad(Etiqueta = "Facturas", Ayuda = "facturas emitidas incluidas en la declaración", Tipo = typeof(int), Alineada = enumAliniacion.derecha, VisibleEnGrid = true, TamanoFijo = "120px")]
        public int Facturas { get; set; }

        [IUPropiedad(Etiqueta = "Id del archivo", Visible = false)]
        public int? IdArchivo { get; set; }

        // El enlace descarga el justificante de la presentación; vacío mientras no se haya presentado
        [IUPropiedad(Etiqueta = "CSV",
            Ayuda = "descargar el justificante de la presentación",
            VisibleEnGrid = true,
            PorAnchoMnt = 20,
            TipoDeControl = enumTipoControl.Referencia,
            AccionRef = "javascript: " + nameof(enumNameSpaceTs.Guarderias) + "." + nameof(enumFunctionTs.Modelo233_DescargarJustificante) + "(numeroDeFila)")]
        public string CSV { get; set; }

        [IUPropiedad(Etiqueta = "Id del justificante", Visible = false)]
        public int? IdJustificante { get; set; }

        // Calculado: tiene justificante, ya no se puede regenerar
        [IUPropiedad(Etiqueta = "Presentado", Visible = false)]
        public bool Presentado { get; set; }

        // Calculado: el usuario es interventor de la sociedad, puede asociar el CSV y el justificante
        [IUPropiedad(Etiqueta = "Es interventor", Visible = false)]
        public bool EsInterventor { get; set; }
    }

    // Datos que pide la modal de crear el modelo 233: la sociedad es la del filtro (ver Modelo233.ts) y el ejercicio por defecto el anterior
    [IUDto(MostrarExpresion = nameof(IUsaNombreDto.Nombre))]
    public class CrearModelo233Dto
    {
        [IUPropiedad(
            Etiqueta = "Sociedad",
            Ayuda = "sociedad declarante, la seleccionada en el filtro",
            TipoDeControl = enumTipoControl.RestrictorDeEdicion,
            MostrarExpresion = nameof(Sociedad),
            Fila = 0,
            Columna = 0,
            AutoSpan = true,
            Controlador = nameof(enumControladoresTerceros.Sociedades),
            VistaDondeNavegar = enumVistasTerceros.CrudSociedades)]
        public int IdSociedad { get; set; }

        [IUPropiedad(Etiqueta = "Sociedad", Visible = false)]
        public string Sociedad { get; set; }

        [IUPropiedad(
             Etiqueta = "Ejercicio",
             Ayuda = "ejercicio a declarar (4 dígitos)",
             Tipo = typeof(int),
             TipoDeControl = enumTipoControl.Editor,
             Alineada = enumAliniacion.derecha,
             Obligatorio = true,
             Fila = 1,
             Columna = 0,
             AnchoMaximo = "120px",
             LongitudMaxima = 4)]
        public int Ejercicio { get; set; }
    }

    // Datos que pide la modal de asociar a la declaración presentada el CSV y el justificante (pdf) que devuelve la AEAT
    [IUDto(MostrarExpresion = nameof(IUsaNombreDto.Nombre))]
    public class CSVModelo233Dto
    {
        [IUPropiedad(
             Etiqueta = "CSV",
             Ayuda = "código seguro de verificación de la presentación",
             TipoDeControl = enumTipoControl.Editor,
             Obligatorio = true,
             Fila = 0,
             Columna = 0,
             AutoSpan = true,
             LongitudMaxima = 50)]
        public string CSV { get; set; }

        [IUPropiedad(
            Etiqueta = "Justificante",
            Ayuda = "seleccione el justificante (pdf) de la presentación",
            Tipo = typeof(int),
            TipoDeControl = enumTipoControl.SelectorDeUnArchivo,
            ExtensionesValidas = ".pdf",
            Fila = 1,
            Columna = 0,
            AutoSpan = true)]
        public int IdJustificante { get; set; }
    }
}
