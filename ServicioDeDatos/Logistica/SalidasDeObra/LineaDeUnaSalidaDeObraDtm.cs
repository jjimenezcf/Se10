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
    // Línea de una salida de obra: el material y la cantidad que se pide. Mientras no se sirve, Precio es 0 e IdMovimientoDeAlmacen null; se
    // sirve a la fecha de la entrega parcial o, si no se indica, a la "Entregarla el" de la cabecera (si no la tiene o es posterior, hoy; ver
    // ExtensorDeSalidasDeObra.FechaDeServicio). Al servirla se crea su salida del almacén (MovimientoDeAlmacenDtm.IdLineaDeSalidaDeObra),
    // valorada al precio medio vigente, que se guarda en Precio (el de salida, que es también el de devolución de lo que sobre), y la línea
    // apunta a ella (IdMovimientoDeAlmacen, cuya RealizadoEl es la fecha de servida). Si se sirve sólo una parte (entrega parcial), la línea
    // se queda con lo servido y lo que falta pasa a una línea nueva pendiente de servir
    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.LINEA), Schema = Esquemas.LOGISTICA)]
    public class LineaDeUnaSalidaDeObraDtm : RegistroDtm, IDetalle, IAuditoria, IMovimientoDeAlmacen
    {
        public int IdElemento { get; set; }
        public SalidaDeObraDtm Elemento { get; set; }
        IElementoDtm IDetalle.Elemento => Elemento;

        public int Orden { get; set; }
        public int IdUnitario { get; set; }
        public UnitarioDtm Unitario { get; set; }

        public decimal Cantidad { get; set; }
        public decimal Precio { get; set; }
        // salida del almacén de la línea (ver IMovimientoDeAlmacen): null mientras no se sirve; su RealizadoEl es la fecha de servida
        public int? IdMovimientoDeAlmacen { get; set; }
        public MovimientoDeAlmacenDtm MovimientoDeAlmacen { get; set; }
        public decimal Importe => Precio * Cantidad;

        public enumNegocio Negocio => enumNegocio.SalidaObra;

        public int IdUsuaCrea { get; set; }
        public DateTime FechaCreacion { get; set; }
        public UsuarioDtm UsuarioCreador { get; set; }

        public int? IdUsuaModi { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public UsuarioDtm UsuarioModificador { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
    }

    // Sobrante de una línea servida de una salida de obra: lo que vuelve de la obra al almacén, al precio de salida de la línea. Al crearlo se
    // crea su entrada en el almacén (MovimientoDeAlmacenDtm.IdSobranteDeObra) a la fecha DevueltoEl
    [Table(Tablas.SALIDAOBRA + "_" + nameof(Sufijo.SOBRANTE), Schema = Esquemas.LOGISTICA)]
    public class SobranteDeObraDtm : RegistroDtm, IDetalle, IAuditoria, IMovimientoDeAlmacen
    {
        // la entrada en el almacén de lo que vuelve de la obra (ver IMovimientoDeAlmacen)
        public int? IdMovimientoDeAlmacen { get; set; }
        public MovimientoDeAlmacenDtm MovimientoDeAlmacen { get; set; }

        public int IdElemento { get; set; }
        public SalidaDeObraDtm Elemento { get; set; }
        IElementoDtm IDetalle.Elemento => Elemento;

        public int IdLinea { get; set; }
        public LineaDeUnaSalidaDeObraDtm Linea { get; set; }

        public DateTime DevueltoEl { get; set; }
        public decimal Cantidad { get; set; }
        public decimal Precio { get; set; }

        public decimal Importe => Precio * Cantidad;

        public enumNegocio Negocio => enumNegocio.SalidaObra;

        public int IdUsuaCrea { get; set; }
        public DateTime FechaCreacion { get; set; }
        public UsuarioDtm UsuarioCreador { get; set; }

        public int? IdUsuaModi { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public UsuarioDtm UsuarioModificador { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
    }

    public static partial class ModeloDeSalidaDeObra
    {
        internal static void DatosDeLineaDeUnaSalidaDeObra(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LineaDeUnaSalidaDeObraDtm>().Ignore(x => x.Negocio);
            modelBuilder.Entity<LineaDeUnaSalidaDeObraDtm>().Ignore(x => x.Elemento);
            modelBuilder.Entity<LineaDeUnaSalidaDeObraDtm>().Ignore(x => x.Importe);

            ApiDeRegistroDtm.DefinirCampoFk<LineaDeUnaSalidaDeObraDtm>(modelBuilder, nameof(LineaDeUnaSalidaDeObraDtm.Elemento), nameof(LineaDeUnaSalidaDeObraDtm.IdElemento), ICampos.ID_ELEMENTO, requerida: true, unico: false);

            modelBuilder.Entity<LineaDeUnaSalidaDeObraDtm>().Property(nameof(LineaDeUnaSalidaDeObraDtm.Orden)).HasColumnName(ICampos.ORDEN).HasColumnType(IDominio.INT).IsRequired(true);

            ApiDeRegistroDtm.DefinirCampoFk<LineaDeUnaSalidaDeObraDtm>(modelBuilder, nameof(LineaDeUnaSalidaDeObraDtm.Unitario), nameof(LineaDeUnaSalidaDeObraDtm.IdUnitario), ICampos.ID_UNITARIO, requerida: true, unico: false);

            modelBuilder.Entity<LineaDeUnaSalidaDeObraDtm>().Property(nameof(LineaDeUnaSalidaDeObraDtm.Cantidad)).HasColumnName(ICampos.CANTIDAD).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            modelBuilder.Entity<LineaDeUnaSalidaDeObraDtm>().Property(nameof(LineaDeUnaSalidaDeObraDtm.Precio)).HasColumnName(ICampos.PRECIO).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            ApiDeRegistroDtm.DefinirCampoFk<LineaDeUnaSalidaDeObraDtm>(modelBuilder, nameof(LineaDeUnaSalidaDeObraDtm.MovimientoDeAlmacen), nameof(LineaDeUnaSalidaDeObraDtm.IdMovimientoDeAlmacen), ICampos.ID_MOVIMIENTO, requerida: false, unico: false);

            ApiDeElementoDtm.DefinirCamposDeAuditoria<LineaDeUnaSalidaDeObraDtm>(modelBuilder);
        }

        internal static void DatosDeSobranteDeObra(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<SobranteDeObraDtm>().Ignore(x => x.Negocio);
            modelBuilder.Entity<SobranteDeObraDtm>().Ignore(x => x.Elemento);
            modelBuilder.Entity<SobranteDeObraDtm>().Ignore(x => x.Importe);

            ApiDeRegistroDtm.DefinirCampoFk<SobranteDeObraDtm>(modelBuilder, nameof(SobranteDeObraDtm.Elemento), nameof(SobranteDeObraDtm.IdElemento), ICampos.ID_ELEMENTO, requerida: true, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<SobranteDeObraDtm>(modelBuilder, nameof(SobranteDeObraDtm.Linea), nameof(SobranteDeObraDtm.IdLinea), ICampos.ID_LINEA, requerida: true, unico: false);

            modelBuilder.Entity<SobranteDeObraDtm>().Property(nameof(SobranteDeObraDtm.DevueltoEl)).HasColumnName(ICampos.DEVUELTO_EL).HasColumnType(IDominio.DATETIME_2).IsRequired(true);
            modelBuilder.Entity<SobranteDeObraDtm>().Property(nameof(SobranteDeObraDtm.Cantidad)).HasColumnName(ICampos.CANTIDAD).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            modelBuilder.Entity<SobranteDeObraDtm>().Property(nameof(SobranteDeObraDtm.Precio)).HasColumnName(ICampos.PRECIO).HasColumnType(IDominio.DECIMAL).IsRequired(true);

            ApiDeRegistroDtm.DefinirCampoFk<SobranteDeObraDtm>(modelBuilder, nameof(SobranteDeObraDtm.MovimientoDeAlmacen), nameof(SobranteDeObraDtm.IdMovimientoDeAlmacen), ICampos.ID_MOVIMIENTO, requerida: false, unico: false);

            ApiDeElementoDtm.DefinirCamposDeAuditoria<SobranteDeObraDtm>(modelBuilder);
        }
    }
}
