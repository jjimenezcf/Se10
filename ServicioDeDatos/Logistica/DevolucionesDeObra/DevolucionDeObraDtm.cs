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
    public class ltrDeUnaDevolucionDeObra
    {
        public const string IdExpediente = nameof(DevolucionDeObraDtm.IdExpediente);
        // con alguna línea del unitario
        public const string FiltroPorUnitario = nameof(FiltroPorUnitario);
        // líneas recibidas desde la obra de un expediente (span "Devoluciones al almacén" del expediente); coincide con
        // LineaDeUnaDevolucionDeObraDto.IdExpediente, la propiedad restrictora del grid del expediente
        public const string FiltroPorExpediente = "IdExpediente";
        // línea sobre la que se ejecuta una acción del grid de líneas (recibir, anular la recepción)
        public const string IdLinea = nameof(IdLinea);
        // lo pone AntesDeTransitar: la devolución que se persiste al cambiar de estado no pasa las validaciones de la cabecera de
        // AntesDePersistir (lo editado que se guarda antes de transitar sí)
        public const string PersistiendoElCambioDeEstado = nameof(PersistiendoElCambioDeEstado);
        // checks "Enviado" y "Recibido" de la modal de crear una línea: tras crearla se envía la devolución y se recibe la línea (ver
        // GestorDeLineasDeUnaDevolucionDeObra)
        public const string EnviarAlCrear = nameof(EnviarAlCrear);
        public const string RecibirAlCrear = nameof(RecibirAlCrear);
        public const string CerrarAlCrear = nameof(CerrarAlCrear);
    }

    // Documento de devolución de material de la obra de un expediente a un almacén, al revés que la salida de obra (SalidaDeObraDtm): el
    // usuario o el almacenero lo redacta indicando el material que vuelve y cuándo (DevueltoEl); el almacenero lo recibe, línea a línea o todo
    // de una vez (cada línea tiene su fecha de recepción), y cada línea recibida entra en el almacén al precio medio ponderado del material en
    // la obra: lo que ha entrado en ella desde los almacenes (salidas de obra menos sus sobrantes) y por compras directas (recepciones de
    // pedidos en el expediente menos lo devuelto al proveedor), ver ExtensorDeDevolucionesDeObra.PrecioMedioEnObra
    [Table(Tablas.DEVOLUCIONOBRA, Schema = Esquemas.LOGISTICA)]
    public class DevolucionDeObraDtm : ElementoDeProcesoDtm, IUsaExpediente
    {
        public int IdAlmacen { get; set; }
        public AlmacenDtm Almacen { get; set; }

        public int? IdExpediente { get; set; }
        public ExpedienteDtm Expediente { get; set; }

        // cuándo sale el material de la obra: se propone como fecha de recepción de las líneas
        public DateTime? DevueltoEl { get; set; }

        public new TipoDeDevolucionDeObraDtm Tipo { get; set; }
        public new EstadoDeUnaDevolucionDeObraDtm Estado { get; set; }
    }


    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.AUDITORIA), Schema = Esquemas.LOGISTICA)]
    public class AuditoriaDeUnaDevolucionDeObraDtm : AuditoriaDtm
    {
    }


    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.ARCHIVO), Schema = Esquemas.LOGISTICA)]
    public class ArchivosDeUnaDevolucionDeObraDtm : VinculoDtm
    {
        public DevolucionDeObraDtm DevolucionDeObra { get; set; }
        public ArchivoDtm Archivo { get; set; }
    }

    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.OBSERVACION), Schema = Esquemas.LOGISTICA)]
    public class ObservacionesDeUnaDevolucionDeObraDtm : ObservacionDtm
    {
        public override enumNegocio Negocio => enumNegocio.DevolucionObra;
    }

    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.PERMISO), Schema = Esquemas.LOGISTICA)]
    public class PermisoDeLaDevolucionDeObraDtm : PermisosDelElementoDtm
    {
    }

    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.TRAZA), Schema = Esquemas.LOGISTICA)]
    public class TrazasDeUnaDevolucionDeObraDtm : TrazaDtm
    {
        public override enumNegocio Negocio => enumNegocio.DevolucionObra;
    }

    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.HISTORIA), Schema = Esquemas.LOGISTICA)]
    public class HitosDeUnaDevolucionDeObraDtm : HitoDtm
    {

    }

    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.ARCHIVADOR), Schema = Esquemas.LOGISTICA)]
    public class ArchivadoresDeUnaDevolucionDeObraDtm : VinculoDtm
    {
        public DevolucionDeObraDtm DevolucionDeObra { get; set; }
        public ArchivadorDtm Archivador { get; set; }
    }


    public static partial class ModeloDeDevolucionDeObra
    {

        public static void DevolucionDeObra(ModelBuilder modelBuilder)
        {
            ApiDeElementoDtm.DefinirCamposDelElementoDtm<DevolucionDeObraDtm>(modelBuilder);
            ApiDeElementoDtm.DefinirCampoCg<DevolucionDeObraDtm>(modelBuilder, nameof(DevolucionDeObraDtm.Cg));
            ApiDeElementoDtm.DefinirCampoTipo<DevolucionDeObraDtm>(modelBuilder, nameof(DevolucionDeObraDtm.Tipo));
            ApiDeElementoDtm.DefinirCampoEstado<DevolucionDeObraDtm>(modelBuilder, nameof(DevolucionDeObraDtm.Estado));

            ApiDeRegistroDtm.DefinirCampoFk<DevolucionDeObraDtm>(modelBuilder, nameof(DevolucionDeObraDtm.Almacen), nameof(DevolucionDeObraDtm.IdAlmacen), ICampos.ID_ALMACEN, requerida: true, unico: false);
            ModeloDeExpediente.DefinirExpediente<DevolucionDeObraDtm>(modelBuilder, true);

            modelBuilder.Entity<DevolucionDeObraDtm>().Property(p => p.DevueltoEl).HasColumnName(ICampos.DEVUELTO_EL).HasColumnType(IDominio.DATETIME_2).IsRequired(false);
        }

        internal static void Trazas(ModelBuilder modelBuilder)
        {
            ApiTraza.DefinirCampos<TrazasDeUnaDevolucionDeObraDtm, DevolucionDeObraDtm>(modelBuilder);
        }

        internal static void Auditoria(ModelBuilder modelBuilder)
        {
            ApiDeAuditoria.DefinirCamposDeAuditoriaDtm<AuditoriaDeUnaDevolucionDeObraDtm>(modelBuilder);
        }

        internal static void Archivos(ModelBuilder modelBuilder)
        {
            ApiDeVinculos.DefinirCampos<ArchivosDeUnaDevolucionDeObraDtm>(modelBuilder, nameof(ArchivosDeUnaDevolucionDeObraDtm.DevolucionDeObra), nameof(ArchivosDeUnaDevolucionDeObraDtm.Archivo));
        }

        internal static void Observaciones(ModelBuilder modelBuilder)
        {
            ApiDeObservaciones.DefinirCampos<ObservacionesDeUnaDevolucionDeObraDtm, DevolucionDeObraDtm>(modelBuilder);
        }

        internal static void Permisos(ModelBuilder modelBuilder)
        {
            ApiPermisosDelElemento.DefinirCampos<PermisoDeLaDevolucionDeObraDtm, DevolucionDeObraDtm>(modelBuilder);
        }

        internal static void Historia(ModelBuilder modelBuilder)
        {
            ApiDeHitos.DefinirCampos<HitosDeUnaDevolucionDeObraDtm, DevolucionDeObraDtm, EstadoDeUnaDevolucionDeObraDtm, TransicionesDeUnaDevolucionDeObraDtm, ObservacionesDeUnaDevolucionDeObraDtm>(modelBuilder);
        }

        internal static void Archivadores(ModelBuilder modelBuilder)
        {
            ApiDeVinculos.DefinirCampos<ArchivadoresDeUnaDevolucionDeObraDtm>(modelBuilder, nameof(ArchivadoresDeUnaDevolucionDeObraDtm.DevolucionDeObra), nameof(ArchivadoresDeUnaDevolucionDeObraDtm.Archivador));
        }

    }
}
