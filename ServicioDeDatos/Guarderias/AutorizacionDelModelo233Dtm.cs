using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Terceros;
using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServicioDeDatos.Guarderias
{
    // Tipo de autorización del centro en el modelo 233 (el valor es el código que va en el fichero de la AEAT)
    public enum enumTipoDeAutorizacion233
    {
        [Description("1 - Autorización de la autoridad educativa competente")]
        AutoridadEducativa = 1,
        [Description("2 - Otra autorización (p. ej. licencia municipal)")]
        OtraAutorizacion = 2
    }

    // Quién expidió la autorización de tipo 1 (el valor es el código que va en el fichero de la AEAT)
    public enum enumCcaaDelModelo233
    {
        [Description("01 - Andalucía")] Andalucia = 1,
        [Description("02 - Aragón")] Aragon = 2,
        [Description("03 - Asturias")] Asturias = 3,
        [Description("04 - Baleares")] Baleares = 4,
        [Description("05 - Canarias")] Canarias = 5,
        [Description("06 - Cantabria")] Cantabria = 6,
        [Description("07 - Castilla y León")] CastillaYLeon = 7,
        [Description("08 - Castilla-La Mancha")] CastillaLaMancha = 8,
        [Description("09 - Cataluña")] Cataluna = 9,
        [Description("10 - Comunidad Valenciana")] ComunidadValenciana = 10,
        [Description("11 - Extremadura")] Extremadura = 11,
        [Description("12 - Galicia")] Galicia = 12,
        [Description("13 - Madrid")] Madrid = 13,
        [Description("14 - Murcia")] Murcia = 14,
        [Description("15 - Navarra")] Navarra = 15,
        [Description("16 - País Vasco")] PaisVasco = 16,
        [Description("17 - La Rioja")] LaRioja = 17,
        [Description("18 - Ministerio de Educación")] MinisterioDeEducacion = 18
    }

    // Autorización de la guardería (sociedad) como centro de educación infantil que se declara en cada fila del fichero del modelo 233.
    // Una por sociedad; sólo la crea o modifica un administrador parametrizador. Tipo y CCAA guardan el nombre del enumerado
    [Table(Tablas.AUTORIZACIONES, Schema = Esquemas.GUARDERIA)]
    public class AutorizacionDelModelo233Dtm : RegistroDtm, INecesitaSerParametrizador
    {
        public int IdSociedad { get; set; }
        public SociedadDtm Sociedad { get; set; }

        public string Tipo { get; set; }
        public string Autorizacion { get; set; }
        public string CCAA { get; set; }
        public DateTime? FechaFin { get; set; }
        public string NifTitular { get; set; }

        public enumTipoDeAutorizacion233 TipoDeAutorizacion => Enum.Parse<enumTipoDeAutorizacion233>(Tipo);
        public enumCcaaDelModelo233? Comunidad => string.IsNullOrWhiteSpace(CCAA) ? null : Enum.Parse<enumCcaaDelModelo233>(CCAA);
    }

    public static partial class ModeloDeGuarderias
    {
        public static void AutorizacionesDelModelo233(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AutorizacionDelModelo233Dtm>().Ignore(x => x.TipoDeAutorizacion);
            modelBuilder.Entity<AutorizacionDelModelo233Dtm>().Ignore(x => x.Comunidad);

            // una autorización por sociedad
            ApiDeRegistroDtm.DefinirCampoFk<AutorizacionDelModelo233Dtm>(modelBuilder, nameof(AutorizacionDelModelo233Dtm.Sociedad), nameof(AutorizacionDelModelo233Dtm.IdSociedad), ICampos.ID_SOCIEDAD, requerida: true, unico: true);

            modelBuilder.Entity<AutorizacionDelModelo233Dtm>().Property(p => p.Tipo).HasColumnName(ICampos.TIPO_AUTORIZACION).HasColumnType(IDominio.VARCHAR_30).IsRequired(true);
            modelBuilder.Entity<AutorizacionDelModelo233Dtm>().Property(p => p.Autorizacion).HasColumnName(ICampos.AUTORIZACION).HasColumnType(IDominio.VARCHAR_50).IsRequired(false);
            modelBuilder.Entity<AutorizacionDelModelo233Dtm>().Property(p => p.CCAA).HasColumnName(ICampos.CCAA).HasColumnType(IDominio.VARCHAR_30).IsRequired(false);
            modelBuilder.Entity<AutorizacionDelModelo233Dtm>().Property(p => p.FechaFin).HasColumnName(ICampos.FECHA_FIN).HasColumnType(IDominio.DATE).IsRequired(false);
            modelBuilder.Entity<AutorizacionDelModelo233Dtm>().Property(p => p.NifTitular).HasColumnName(ICampos.NIF_TITULAR).HasColumnType(IDominio.VARCHAR_20).IsRequired(false);
        }
    }
}
