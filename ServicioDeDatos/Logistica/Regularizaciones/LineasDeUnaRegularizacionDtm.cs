using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.MaestrosTecnico;
using Utilidades;

namespace ServicioDeDatos.Logistica
{

    [Table(Tablas.REGULARIZACION + "_" + nameof(Sufijo.LINEA), Schema = Esquemas.LOGISTICA)]
    public class LineasDeUnaRegularizacionDtm : RegistroDtm, IDetalle, IAuditoria, IDosMovimientosDeAlmacen
    {
        // los movimientos que genera al aplicar el recuento (ver IDosMovimientosDeAlmacen): el de cantidad y el ajuste de precio
        public int? IdMovimientoDeAlmacen { get; set; }
        public MovimientoDeAlmacenDtm MovimientoDeAlmacen { get; set; }
        public int? IdSegundoMovimiento { get; set; }
        public MovimientoDeAlmacenDtm SegundoMovimiento { get; set; }

        public int IdElemento { get; set; }
        public RegularizacionDtm Elemento { get; set; }
        IElementoDtm IDetalle.Elemento => Elemento;

        public int Orden { get; set; }

        // día en el que se hizo el recuento de la línea: es la fecha (a las 00:00) de los movimientos de almacén que genera al aplicarla
        public DateTime Fecha { get; set; }
        public int IdUnitario { get; set; }
        public UnitarioDtm Unitario { get; set; }

        public decimal Cantidad { get; set; }
        public decimal Precio { get; set; }
        public enumNegocio Negocio => enumNegocio.Regularizacion;

        public int IdUsuaCrea { get; set; }
        public DateTime FechaCreacion { get; set; }
        public UsuarioDtm UsuarioCreador { get; set; }

        public int? IdUsuaModi { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public UsuarioDtm UsuarioModificador { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
    }

    public static partial class ModeloDeRegularizacion
    {
        internal static void DatosDeLineaDeUnaRegularizacion(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LineasDeUnaRegularizacionDtm>().Ignore(x => x.Negocio);
            modelBuilder.Entity<LineasDeUnaRegularizacionDtm>().Ignore(x => x.Elemento);

            ApiDeRegistroDtm.DefinirCampoFk<LineasDeUnaRegularizacionDtm>(modelBuilder, nameof(LineasDeUnaRegularizacionDtm.Elemento), nameof(LineasDeUnaRegularizacionDtm.IdElemento), ICampos.ID_ELEMENTO, requerida: true, unico: false);

            modelBuilder.Entity<LineasDeUnaRegularizacionDtm>().Property(nameof(LineasDeUnaRegularizacionDtm.Orden)).HasColumnName(ICampos.ORDEN).HasColumnType(IDominio.INT).IsRequired(true);

            modelBuilder.Entity<LineasDeUnaRegularizacionDtm>().Property(nameof(LineasDeUnaRegularizacionDtm.Fecha)).HasColumnName(ICampos.FECHA).HasColumnType(IDominio.DATE).IsRequired(true);

            ApiDeRegistroDtm.DefinirCampoFk<LineasDeUnaRegularizacionDtm>(modelBuilder, nameof(LineasDeUnaRegularizacionDtm.Unitario), nameof(LineasDeUnaRegularizacionDtm.IdUnitario), ICampos.ID_UNITARIO, requerida: true, unico: false);

            modelBuilder.Entity<LineasDeUnaRegularizacionDtm>().Property(nameof(LineasDeUnaRegularizacionDtm.Cantidad)).HasColumnName(ICampos.CANTIDAD).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            modelBuilder.Entity<LineasDeUnaRegularizacionDtm>().Property(nameof(LineasDeUnaRegularizacionDtm.Precio)).HasColumnName(ICampos.PRECIO).HasColumnType(IDominio.DECIMAL).IsRequired(true);

            modelBuilder.Entity<LineasDeUnaRegularizacionDtm>().HasIndex(x => new { x.IdElemento, x.IdUnitario }).HasDatabaseName($"I_{ApiDeRegistroDtm.NombreDeTabla(typeof(LineasDeUnaRegularizacionDtm))}_{ICampos.ID_ELEMENTO}_{ICampos.ID_UNITARIO}").IsUnique();

            ApiDeRegistroDtm.DefinirCampoFk<LineasDeUnaRegularizacionDtm>(modelBuilder, nameof(LineasDeUnaRegularizacionDtm.MovimientoDeAlmacen), nameof(LineasDeUnaRegularizacionDtm.IdMovimientoDeAlmacen), ICampos.ID_MOVIMIENTO, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<LineasDeUnaRegularizacionDtm>(modelBuilder, nameof(LineasDeUnaRegularizacionDtm.SegundoMovimiento), nameof(LineasDeUnaRegularizacionDtm.IdSegundoMovimiento), ICampos.ID_SEGUNDO_MOVIMIENTO, requerida: false, unico: false);

            ApiDeElementoDtm.DefinirCamposDeAuditoria<LineasDeUnaRegularizacionDtm>(modelBuilder);
        }
    }
}
