using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.SistemaDocumental;
using ServicioDeDatos.Terceros;
using ServicioDeDatos.Ventas;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServicioDeDatos.Guarderias
{
    public static class ltrDelModelo233
    {
        public const string Modelo = "233";
        public const string FiltroPorSociedad = nameof(FiltroPorSociedad);
        public const string FiltroPorEjercicio = nameof(FiltroPorEjercicio);
        // filtro de facturas emitidas: las presentadas en una declaración del modelo 233
        public const string FiltroPorModelo233 = nameof(FiltroPorModelo233);
        // filtros de facturas emitidas para la IA: con líneas de las naturalezas del modelo 233 (subvencionables), incluidas en una declaración
        // (ambos con el ejercicio opcional en el valor) y atribuidas a un niño de la guardería (por su nombre)
        public const string SujetaAlModelo233 = nameof(SujetaAlModelo233);
        public const string IncluidaEnElModelo233 = nameof(IncluidaEnElModelo233);
        public const string InfanteDelModelo233 = nameof(InfanteDelModelo233);
    }

    // Declaración informativa del modelo 233 (gastos en guarderías) de una sociedad para un ejercicio. La genera el trabajo de crear el
    // modelo 233 (ver TrabajosDeGuarderia): el archivo es el fichero CSV a importar en la sede de la AEAT; una vez presentada, el usuario
    // asocia el CSV (código seguro de verificación) y el justificante en pdf, y la declaración ya no se puede regenerar
    [Table(Tablas.MODELO_233, Schema = Esquemas.GUARDERIA)]
    public class Modelo233Dtm : RegistroDtm, IAuditoria, IUsaArchivo
    {
        public int IdSociedad { get; set; }
        public SociedadDtm Sociedad { get; set; }
        public int Ejercicio { get; set; }

        // fichero CSV generado con la declaración
        public int? IdArchivo { get; set; }
        public ArchivoDtm Archivo { get; set; }

        // justificante de la presentación (pdf) y su código seguro de verificación
        public int? IdJustificante { get; set; }
        public ArchivoDtm Justificante { get; set; }
        public string CSV { get; set; }

        public bool Presentado => IdJustificante is not null;

        public int IdUsuaCrea { get; set; }
        public DateTime FechaCreacion { get; set; }
        public UsuarioDtm UsuarioCreador { get; set; }
        public int? IdUsuaModi { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public UsuarioDtm UsuarioModificador { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
    }

    // Facturas emitidas usadas para componer la declaración del modelo 233
    [Table(Tablas.MODELO_233_FACTURA, Schema = Esquemas.GUARDERIA)]
    public class FacturaDelModelo233Dtm : RegistroDtm
    {
        public int IdModelo233 { get; set; }
        public Modelo233Dtm Modelo233 { get; set; }
        public int IdFacturaEmt { get; set; }
        public FacturaEmtDtm FacturaEmt { get; set; }
    }

    public static partial class ModeloDeGuarderias
    {
        public static void Modelo233(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<Modelo233Dtm>().Ignore(x => x.Presentado);

            ApiDeRegistroDtm.DefinirCampoFk<Modelo233Dtm>(modelBuilder, nameof(Modelo233Dtm.Sociedad), nameof(Modelo233Dtm.IdSociedad), ICampos.ID_SOCIEDAD, requerida: true, unico: false);
            modelBuilder.Entity<Modelo233Dtm>().Property(p => p.Ejercicio).HasColumnName(ICampos.EJERCICIO).HasColumnType(IDominio.INT).IsRequired(true);

            ApiDeElementoDtm.DefinirCampoArchivo<Modelo233Dtm>(modelBuilder, obligatorio: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<Modelo233Dtm>(modelBuilder, nameof(Modelo233Dtm.Justificante), nameof(Modelo233Dtm.IdJustificante), ICampos.ID_JUSTIFICANTE, requerida: false, unico: false);
            modelBuilder.Entity<Modelo233Dtm>().Property(p => p.CSV).HasColumnName(ICampos.CSV).HasColumnType(IDominio.VARCHAR_50).IsRequired(false);

            // una declaración por sociedad y ejercicio
            modelBuilder.Entity<Modelo233Dtm>().HasAlternateKey(x => new { x.IdSociedad, x.Ejercicio }).HasName($"AK_{Tablas.MODELO_233}_{ICampos.ID_SOCIEDAD}_{ICampos.EJERCICIO}");

            ApiDeElementoDtm.DefinirCamposDeAuditoria<Modelo233Dtm>(modelBuilder);
        }

        public static void FacturasDelModelo233(ModelBuilder modelBuilder)
        {
            ApiDeRegistroDtm.DefinirCampoFk<FacturaDelModelo233Dtm>(modelBuilder, nameof(FacturaDelModelo233Dtm.Modelo233), nameof(FacturaDelModelo233Dtm.IdModelo233), ICampos.ID_MODELO_233, requerida: true, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<FacturaDelModelo233Dtm>(modelBuilder, nameof(FacturaDelModelo233Dtm.FacturaEmt), nameof(FacturaDelModelo233Dtm.IdFacturaEmt), ICampos.ID_FACTURA_EMT, requerida: true, unico: false);
            modelBuilder.Entity<FacturaDelModelo233Dtm>().HasAlternateKey(x => new { x.IdModelo233, x.IdFacturaEmt }).HasName($"AK_{Tablas.MODELO_233_FACTURA}_{ICampos.ID_MODELO_233}_{ICampos.ID_FACTURA_EMT}");
        }
    }
}
