using ModeloDeDto.Terceros;
using ServicioDeDatos.Guarderias;
using ServicioDeDatos.Terceros;
using System;
using Utilidades;

namespace ModeloDeDto.Guarderias
{
    // Autorización de una guardería (sociedad) como centro de educación infantil, que se declara en el fichero del modelo 233. Sólo la
    // crea o modifica un administrador parametrizador; el resto de usuarios con acceso a la vista la consultan
    [IUDto(AnchoEtiqueta = 20, AnchoSeparador = 5, MostrarExpresion = nameof(Sociedad), OpcionDeBorrar = true)]
    public class AutorizacionDelModelo233Dto : ElementoDto
    {
        //----------------------------------------------
        [IUPropiedad(Etiqueta = "Id de la sociedad", Visible = false)]
        public int IdSociedad { get; set; }

        [IUPropiedad(
            Etiqueta = "Sociedad",
            Ayuda = "Sociedad gestionada (guardería) autorizada",
            TipoDeControl = enumTipoControl.ListaDinamica,
            GuardarEn = nameof(IdSociedad),
            Controlador = nameof(enumControladoresTerceros.Sociedades),
            SeleccionarDe = typeof(SociedadDto),
            VistaDondeNavegar = enumVistasTerceros.CrudSociedades,
            Negocio = enumNegocio.Sociedad,
            LongitudMinimaParaBuscar = 1,
            MostrarExpresion = nameof(SociedadDto.Expresion),
            BuscarPor = ltrDeSociedad.FiltroParaSociedadesGestionadas,
            Tipo = typeof(string),
            Fila = 0,
            Columna = 0,
            Obligatorio = true,
            Ordenar = true,
            OrdenarGridPor = nameof(Sociedad) + "." + nameof(SociedadDtm.Nombre),
            EditableAlCrear = true,
            EditableAlEditar = false)]
        public string Sociedad { get; set; }

        //----------------------------------------------
        [IUPropiedad(
            Etiqueta = "Tipo",
            Ayuda = "Tipo de autorización",
            TipoDeControl = enumTipoControl.Enumerado,
            Tipo = typeof(enumTipoDeAutorizacion233),
            GuardarEn = nameof(Tipo),
            Obligatorio = true,
            Fila = 1,
            Columna = 0,
            Ordenar = true)]
        public string Tipo { get; set; }

        [IUPropiedad(
            Etiqueta = "Autorización",
            Ayuda = "Número de la autorización (obligatorio con tipo 1)",
            Tipo = typeof(string),
            LongitudMaxima = 50,
            Obligatorio = false,
            Fila = 1,
            Columna = 1)]
        public string Autorizacion { get; set; }

        //----------------------------------------------
        [IUPropiedad(
            Etiqueta = "Expedida por",
            Ayuda = "Comunidad que la expidió (obligatorio con tipo 1)",
            TipoDeControl = enumTipoControl.Enumerado,
            Tipo = typeof(enumCcaaDelModelo233),
            GuardarEn = nameof(CCAA),
            Obligatorio = false,
            Fila = 2,
            Columna = 0,
            Ordenar = true)]
        public string CCAA { get; set; }

        [IUPropiedad(
            Etiqueta = "Válida hasta",
            Ayuda = "Fin de la autorización (vacío si no caduca)",
            TipoDeControl = enumTipoControl.SelectorDeFecha,
            Formato = enumFormato.Fecha,
            Obligatorio = false,
            Ordenar = true,
            Fila = 2,
            Columna = 1)]
        public DateTime? FechaFin { get; set; }

        //----------------------------------------------
        [IUPropiedad(
            Etiqueta = "NIF del titular",
            Ayuda = "Sólo si el titular de la autorización no es la sociedad",
            Tipo = typeof(string),
            LongitudMaxima = 20,
            Obligatorio = false,
            Fila = 3,
            Columna = 0)]
        public string NifTitular { get; set; }
    }
}
