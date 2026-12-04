using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Contabilidad;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.MaestrosTecnico;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations.Schema;

namespace ServicioDeDatos.Logistica
{
    public enum enumClaseDeMovimiento
    {
        [Description("Entrada")]
        Entrada,
        [Description("Salida")]
        Salida,
        [Description("Inicial")]
        Inicial,
        [Description("Ajuste")]
        Ajuste,
        [Description("Regularización")]
        Regularizacion,
        [Description("Nulo")]
        Nulo
    }

    public enum enumTiposDeMovimiento
    {
        [Description("Stock inicial")]
        StockInicial,
        [Description("Compra de materiales")]
        Compra,
        [Description("Venta de materiales")]
        Venta,
        [Description("Consumo")]
        Consumo,
        [Description("Devolución de compra")]
        DevCompra,
        [Description("Devolución de consumo")]
        DevConsumo,
        [Description("Devolución de venta")]
        DevVenta,
        [Description("Incremento de stock")]
        Incremento,
        [Description("Decremento de stock")]
        Decremento,
        [Description("Ajuste de precio")]
        AjustePrecio,
        [Description("Reserva de stock")]
        Reserva,
        [Description("Cancelación de reserva")]
        CancelaReserva
    }

    public class ltrDeUnMovimientoDeAlmacen
    {
        public static string FiltroPorAlmacen => nameof(FiltroPorAlmacen);

        public static string FiltroParaAlmacenesAccesibles => nameof(FiltroParaAlmacenesAccesibles);
        public static string FiltroPorRealizadoEl => nameof(FiltroPorRealizadoEl);
        public static string FiltroPorTipoMovimiento => nameof(FiltroPorTipoMovimiento);
        public static string FiltroPorUnitario => nameof(FiltroPorUnitario);

        // fecha a la que se consulta el inventario (ver GestorDeInventario): se toma el último movimiento de cada unitario hasta el fin de ese día
        public static string FiltroPorFechaDeInventario => nameof(FiltroPorFechaDeInventario);

        public static string EstoyBarriendo => nameof(EstoyBarriendo);

        public static string Accion_AnularEntradaDeCompra => nameof(Accion_AnularEntradaDeCompra);
        public static string Accion_AnularDevolucionDeCompra => nameof(Accion_AnularDevolucionDeCompra);
        // al devolver un documento de venta de servido a solicitado se borran las salidas de sus líneas (ver ExtensorDeVentas.AntesDeDevolverASolicitado)
        public static string Accion_AnularSalidaDeVenta => nameof(Accion_AnularSalidaDeVenta);
        // al anular la salida de una línea de una salida de obra o un sobrante de obra (ver ExtensorDeSalidasDeObra)
        public static string Accion_AnularSalidaDeObra => nameof(Accion_AnularSalidaDeObra);
        public static string Accion_AnularSobranteDeObra => nameof(Accion_AnularSobranteDeObra);
        // al anular la recepción de una línea de una devolución de obra (ver ExtensorDeDevolucionesDeObra)
        public static string Accion_AnularDevolucionDeObra => nameof(Accion_AnularDevolucionDeObra);
        // al enganchar (o desenganchar) un registro a su movimiento (ver IMovimientoDeAlmacen y ExtensorDeAlmacenes.EngancharMovimiento): los
        // gestores que no admiten modificaciones (entregas y devoluciones de pedidos) la dejan pasar
        public static string Accion_EngancharMovimiento => nameof(Accion_EngancharMovimiento);

    }

    [Table(Tablas.ALMACEN_TIPO_MOVIMIENTO, Schema = Esquemas.LOGISTICA)]
    public class TipoMovimientoDtm : RegistroConNombreDtm, IRegistroDeParametrizacion
    {
        public enumClaseDeMovimiento ClaseMovimiento { get; set; }
    }

    [Table(Tablas.ALMACEN_MOVIMIENTO, Schema = Esquemas.LOGISTICA)]
    public class MovimientoDeAlmacenDtm : RegistroDtm, IAuditoria, IUsaPreasiento
    {
        public int IdAlmacen { get; set; }
        public AlmacenDtm Almacen { get; set; }

        public int IdUnitario { get; set; }
        public UnitarioDtm Unitario { get; set; }

        public int IdTipoMovimiento { get; set; }
        public TipoMovimientoDtm TipoMovimiento { get; set; }

        public decimal Cantidad { get; set; }
        public decimal Stock { get; set; }
        public decimal Precio { get; set; }
        public decimal Valor { get; set; }

        public System.DateTime RealizadoEl { get; set; }

        // Origen o destino del movimiento (según la ClaseMovimiento del TipoMovimiento). Todavía no existen los Dtm de estos negocios.
        public int? IdMovimiento { get; set; }
        public int? IdLineaDeRecepcion { get; set; }

        public RecepcionDeLineaDtm LineaDeRecepcion { get; set; }

        // devolución de compra: la salida de lo devuelto de una entrega (también lleva IdLineaDeRecepcion, la de la entrega devuelta)
        public int? IdLineaDevolucion { get; set; }
        public DevolucionDeEntregaDtm LineaDeDevolucion { get; set; }
        // regularización: la línea del recuento que lo genera (hasta dos movimientos por línea, ver IDosMovimientosDeAlmacen)
        public int? IdLineaInventario { get; set; }
        public LineasDeUnaRegularizacionDtm LineaDeInventario { get; set; }

        // venta de material: la salida de lo vendido en la línea de un documento de venta
        public int? IdLineaDeVenta { get; set; }
        public LineaDeUnaVentaDtm LineaDeVenta { get; set; }

        // devolución de venta: la entrada de lo devuelto en la línea de una devolución de venta
        public int? IdLineaDeDevolucionDeVenta { get; set; }
        public LineaDeUnaDevolucionDeVentaDtm LineaDeDevolucionDeVenta { get; set; }

        // salida de obra: la salida (consumo) de lo servido en la línea de una salida de obra a la obra de su expediente
        public int? IdLineaDeSalidaDeObra { get; set; }
        public LineaDeUnaSalidaDeObraDtm LineaDeSalidaDeObra { get; set; }

        // sobrante de obra: la entrada (devolución de consumo) de lo que vuelve de la obra de una línea servida de una salida de obra
        public int? IdSobranteDeObra { get; set; }
        public SobranteDeObraDtm SobranteDeObra { get; set; }

        // devolución de obra: la entrada (devolución de consumo) de lo que vuelve de la obra en la línea de una devolución de obra
        public int? IdLineaDeDevolucionDeObra { get; set; }
        public LineaDeUnaDevolucionDeObraDtm LineaDeDevolucionDeObra { get; set; }

        public int? IdPreasiento { get; set; }
        public PreasientoDtm Preasiento { get; set; }
        public string Referencia { get; set; }

        public int IdUsuaCrea { get; set; }
        public int? IdUsuaModi { get; set; }
        public System.DateTime FechaCreacion { get; set; }
        public UsuarioDtm UsuarioCreador { get; set; }
        public System.DateTime? FechaModificacion { get; set; }
        public UsuarioDtm UsuarioModificador { get; set; }

        [System.ComponentModel.DataAnnotations.Timestamp]
        public byte[] RowVersion { get; set; }
    }

    public static partial class ModeloDeAlmacen
    {
        public static void TipoDeMovimiento(ModelBuilder modelBuilder)
        {
            ApiDeRegistroDtm.DefinirCampoIdDtm<TipoMovimientoDtm>(modelBuilder);
            ApiDeNombreDtm.DefinirCampoNombreDtm<TipoMovimientoDtm>(modelBuilder, unico: true);

            modelBuilder.Entity<TipoMovimientoDtm>().Property(p => p.ClaseMovimiento).HasColumnName(ICampos.CLASE).HasColumnType(IDominio.VARCHAR_20).IsRequired(true);
        }

        public static void Movimiento(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<MovimientoDeAlmacenDtm>().Ignore(p => p.Referencia);

            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.Almacen), nameof(MovimientoDeAlmacenDtm.IdAlmacen), ICampos.ID_ALMACEN, requerida: true, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.Unitario), nameof(MovimientoDeAlmacenDtm.IdUnitario), ICampos.ID_UNITARIO, requerida: true, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.TipoMovimiento), nameof(MovimientoDeAlmacenDtm.IdTipoMovimiento), ICampos.ID_TIPO_MOVIMIENTO, requerida: true, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.Preasiento), nameof(MovimientoDeAlmacenDtm.IdPreasiento), ICampos.ID_PREASIENTO, requerida: false, unico: false);

            modelBuilder.Entity<MovimientoDeAlmacenDtm>().Property(p => p.Cantidad).HasColumnName(ICampos.CANTIDAD).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            modelBuilder.Entity<MovimientoDeAlmacenDtm>().Property(p => p.Stock).HasColumnName(ICampos.STOCK).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            modelBuilder.Entity<MovimientoDeAlmacenDtm>().Property(p => p.Precio).HasColumnName(ICampos.PRECIO).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            modelBuilder.Entity<MovimientoDeAlmacenDtm>().Property(p => p.Valor).HasColumnName(ICampos.VALOR).HasColumnType(IDominio.DECIMAL).IsRequired(true);

            modelBuilder.Entity<MovimientoDeAlmacenDtm>().Property(p => p.RealizadoEl).HasColumnName(ICampos.REALIZADO_EL).HasColumnType(IDominio.DATETIME_2).IsRequired(true);

            modelBuilder.Entity<MovimientoDeAlmacenDtm>().Property(p => p.IdMovimiento).HasColumnName(ICampos.ID_MOVIMIENTO).HasColumnType(IDominio.INT).IsRequired(false);
            // la entrada de compra apunta a la entrega de la línea del pedido que la origina (RecepcionDeLineaDtm)
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.LineaDeRecepcion), nameof(MovimientoDeAlmacenDtm.IdLineaDeRecepcion), ICampos.ID_LINEA_RECEPCION, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.LineaDeDevolucion), nameof(MovimientoDeAlmacenDtm.IdLineaDevolucion), ICampos.ID_LINEA_DEVOLUCION, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.LineaDeVenta), nameof(MovimientoDeAlmacenDtm.IdLineaDeVenta), ICampos.ID_LINEA_VENTA, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.LineaDeDevolucionDeVenta), nameof(MovimientoDeAlmacenDtm.IdLineaDeDevolucionDeVenta), ICampos.ID_LINEA_DEVOLUCION_VENTA, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.LineaDeSalidaDeObra), nameof(MovimientoDeAlmacenDtm.IdLineaDeSalidaDeObra), ICampos.ID_LINEA_SALIDA_OBRA, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.SobranteDeObra), nameof(MovimientoDeAlmacenDtm.IdSobranteDeObra), ICampos.ID_SOBRANTE_OBRA, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.LineaDeDevolucionDeObra), nameof(MovimientoDeAlmacenDtm.IdLineaDeDevolucionDeObra), ICampos.ID_LINEA_DEVOLUCION_OBRA, requerida: false, unico: false);
            ApiDeRegistroDtm.DefinirCampoFk<MovimientoDeAlmacenDtm>(modelBuilder, nameof(MovimientoDeAlmacenDtm.LineaDeInventario), nameof(MovimientoDeAlmacenDtm.IdLineaInventario), ICampos.ID_LINEA_INVENTARIO, requerida: false, unico: false);

            ApiDeElementoDtm.DefinirCamposDeAuditoria<MovimientoDeAlmacenDtm>(modelBuilder);
        }
    }
}
