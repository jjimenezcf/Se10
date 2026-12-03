using System;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Expediente;
using ServicioDeDatos.Negocio;
using ServicioDeDatos.SistemaDocumental;
using System.ComponentModel.DataAnnotations.Schema;
using Utilidades;

namespace ServicioDeDatos.Logistica
{
    public class ltrDeUnaSalidaDeObra
    {
        public const string IdExpediente = nameof(SalidaDeObraDtm.IdExpediente);
        // con alguna línea del unitario
        public const string FiltroPorUnitario = nameof(FiltroPorUnitario);
        // líneas servidas en la obra de un expediente (span "Entregas de almacén" del expediente)
        // coincide con LineaDeUnaSalidaDeObraDto.IdExpediente, la propiedad restrictora del grid del expediente
        public const string FiltroPorExpediente = "IdExpediente";
        // lo pone AntesDeTransitar: la salida que se persiste al cambiar de estado (con la fecha de solicitud que se le haya asignado) no
        // pasa las validaciones de la cabecera de AntesDePersistir
        public const string AsignandoFechasAlTransitar = nameof(AsignandoFechasAlTransitar);
        // checks "Dar por solicitado" y "Dar por servido" de la modal de crear una línea (ver GestorDeLineasDeUnaSalidaDeObra)
        public const string SolicitarAlCrear = nameof(SolicitarAlCrear);
        public const string ServirAlCrear = nameof(ServirAlCrear);
        public const string CerrarAlCrear = nameof(CerrarAlCrear);
    }

    // Documento de salida de material de un almacén a la obra de un expediente: el usuario o el almacenero lo redacta (a partir de una
    // petición, un correo...) indicando para cuándo se necesita (EntregarlaEl); el almacenero lo sirve, total o parcialmente y en varias veces
    // (cada línea tiene su fecha de salida), y lo que sobra en la obra vuelve al almacén como sobrante (SobranteDeObraDtm)
    [Table(Tablas.SALIDAOBRA, Schema = Esquemas.LOGISTICA)]
    public class SalidaDeObraDtm : ElementoDeProcesoDtm, IUsaExpediente
    {
        public int IdAlmacen { get; set; }
        public AlmacenDtm Almacen { get; set; }

        public int? IdExpediente { get; set; }
        public ExpedienteDtm Expediente { get; set; }

        public DateTime? SolicitadoEl { get; set; }
        public DateTime? EntregarlaEl { get; set; }

        public new TipoDeSalidaDeObraDtm Tipo { get; set; }
        public new EstadoDeUnaSalidaDeObraDtm Estado { get; set; }
    }


    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.AUDITORIA), Schema = Esquemas.LOGISTICA)]
    public class AuditoriaDeUnaSalidaDeObraDtm : AuditoriaDtm
    {
    }


    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.ARCHIVO), Schema = Esquemas.LOGISTICA)]
    public class ArchivosDeUnaSalidaDeObraDtm : VinculoDtm
    {
        public SalidaDeObraDtm SalidaDeObra { get; set; }
        public ArchivoDtm Archivo { get; set; }
    }

    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.OBSERVACION), Schema = Esquemas.LOGISTICA)]
    public class ObservacionesDeUnaSalidaDeObraDtm : ObservacionDtm
    {
        public override enumNegocio Negocio => enumNegocio.SalidaObra;
    }

    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.PERMISO), Schema = Esquemas.LOGISTICA)]
    public class PermisoDeLaSalidaDeObraDtm : PermisosDelElementoDtm
    {
    }

    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.TRAZA), Schema = Esquemas.LOGISTICA)]
    public class TrazasDeUnaSalidaDeObraDtm : TrazaDtm
    {
        public override enumNegocio Negocio => enumNegocio.SalidaObra;
    }

    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.HISTORIA), Schema = Esquemas.LOGISTICA)]
    public class HitosDeUnaSalidaDeObraDtm : HitoDtm
    {

    }

    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.ARCHIVADOR), Schema = Esquemas.LOGISTICA)]
    public class ArchivadoresDeUnaSalidaDeObraDtm : VinculoDtm
    {
        public SalidaDeObraDtm SalidaDeObra { get; set; }
        public ArchivadorDtm Archivador { get; set; }
    }


    public static partial class ModeloDeSalidaDeObra
    {

        public static void SalidaDeObra(ModelBuilder modelBuilder)
        {
            ApiDeElementoDtm.DefinirCamposDelElementoDtm<SalidaDeObraDtm>(modelBuilder);
            ApiDeElementoDtm.DefinirCampoCg<SalidaDeObraDtm>(modelBuilder, nameof(SalidaDeObraDtm.Cg));
            ApiDeElementoDtm.DefinirCampoTipo<SalidaDeObraDtm>(modelBuilder, nameof(SalidaDeObraDtm.Tipo));
            ApiDeElementoDtm.DefinirCampoEstado<SalidaDeObraDtm>(modelBuilder, nameof(SalidaDeObraDtm.Estado));

            ApiDeRegistroDtm.DefinirCampoFk<SalidaDeObraDtm>(modelBuilder, nameof(SalidaDeObraDtm.Almacen), nameof(SalidaDeObraDtm.IdAlmacen), ICampos.ID_ALMACEN, requerida: true, unico: false);
            ModeloDeExpediente.DefinirExpediente<SalidaDeObraDtm>(modelBuilder, true);

            modelBuilder.Entity<SalidaDeObraDtm>().Property(p => p.SolicitadoEl).HasColumnName(ICampos.SOLICITADO_EL).HasColumnType(IDominio.DATETIME_2).IsRequired(false);
            modelBuilder.Entity<SalidaDeObraDtm>().Property(p => p.EntregarlaEl).HasColumnName(ICampos.ENTREGARLA_EL).HasColumnType(IDominio.DATETIME_2).IsRequired(false);
        }

        internal static void Trazas(ModelBuilder modelBuilder)
        {
            ApiTraza.DefinirCampos<TrazasDeUnaSalidaDeObraDtm, SalidaDeObraDtm>(modelBuilder);
        }

        internal static void Auditoria(ModelBuilder modelBuilder)
        {
            ApiDeAuditoria.DefinirCamposDeAuditoriaDtm<AuditoriaDeUnaSalidaDeObraDtm>(modelBuilder);
        }

        internal static void Archivos(ModelBuilder modelBuilder)
        {
            ApiDeVinculos.DefinirCampos<ArchivosDeUnaSalidaDeObraDtm>(modelBuilder, nameof(ArchivosDeUnaSalidaDeObraDtm.SalidaDeObra), nameof(ArchivosDeUnaSalidaDeObraDtm.Archivo));
        }

        internal static void Observaciones(ModelBuilder modelBuilder)
        {
            ApiDeObservaciones.DefinirCampos<ObservacionesDeUnaSalidaDeObraDtm, SalidaDeObraDtm>(modelBuilder);
        }

        internal static void Permisos(ModelBuilder modelBuilder)
        {
            ApiPermisosDelElemento.DefinirCampos<PermisoDeLaSalidaDeObraDtm, SalidaDeObraDtm>(modelBuilder);
        }

        internal static void Historia(ModelBuilder modelBuilder)
        {
            ApiDeHitos.DefinirCampos<HitosDeUnaSalidaDeObraDtm, SalidaDeObraDtm, EstadoDeUnaSalidaDeObraDtm, TransicionesDeUnaSalidaDeObraDtm, ObservacionesDeUnaSalidaDeObraDtm>(modelBuilder);
        }

        internal static void Archivadores(ModelBuilder modelBuilder)
        {
            ApiDeVinculos.DefinirCampos<ArchivadoresDeUnaSalidaDeObraDtm>(modelBuilder, nameof(ArchivadoresDeUnaSalidaDeObraDtm.SalidaDeObra), nameof(ArchivadoresDeUnaSalidaDeObraDtm.Archivador));
        }

    }
}
