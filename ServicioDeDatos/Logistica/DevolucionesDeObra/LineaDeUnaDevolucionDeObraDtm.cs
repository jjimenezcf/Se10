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

    // Línea de una devolución de obra: el material y la cantidad que vuelve de la obra al almacén. Mientras no se recibe, IdMovimientoDeAlmacen
    // es null y Precio 0. Al recibirla se crea su entrada en el almacén (MovimientoDeAlmacenDtm.IdLineaDeDevolucionDeObra, tipo Devolución de
    // consumo), valorada al precio medio ponderado del material en la obra a esa fecha, que se guarda en Precio, y la línea apunta a ella
    // (IdMovimientoDeAlmacen, cuya RealizadoEl es la fecha de recepción)
    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.LINEA), Schema = Esquemas.LOGISTICA)]
    public class LineaDeUnaDevolucionDeObraDtm : RegistroDtm, IDetalle, IAuditoria, IMovimientoDeAlmacen
    {
        public int IdElemento { get; set; }
        public DevolucionDeObraDtm Elemento { get; set; }
        IElementoDtm IDetalle.Elemento => Elemento;

        public int Orden { get; set; }
        public int IdUnitario { get; set; }
        public UnitarioDtm Unitario { get; set; }

        public decimal Cantidad { get; set; }
        public decimal Precio { get; set; }
        // entrada en el almacén de la línea (ver IMovimientoDeAlmacen): null mientras no se recibe; su RealizadoEl es la fecha de recepción
        public int? IdMovimientoDeAlmacen { get; set; }
        public MovimientoDeAlmacenDtm MovimientoDeAlmacen { get; set; }

        public bool Recibida => IdMovimientoDeAlmacen is not null;
        public decimal Importe => Precio * Cantidad;

        public enumNegocio Negocio => enumNegocio.DevolucionObra;

        public int IdUsuaCrea { get; set; }
        public DateTime FechaCreacion { get; set; }
        public UsuarioDtm UsuarioCreador { get; set; }

        public int? IdUsuaModi { get; set; }
        public DateTime? FechaModificacion { get; set; }
        public UsuarioDtm UsuarioModificador { get; set; }

        [Timestamp]
        public byte[] RowVersion { get; set; }
    }

    public static partial class ModeloDeDevolucionDeObra
    {
        internal static void DatosDeLineaDeUnaDevolucionDeObra(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Ignore(x => x.Negocio);
            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Ignore(x => x.Elemento);
            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Ignore(x => x.Recibida);
            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Ignore(x => x.Importe);

            ApiDeRegistroDtm.DefinirCampoFk<LineaDeUnaDevolucionDeObraDtm>(modelBuilder, nameof(LineaDeUnaDevolucionDeObraDtm.Elemento), nameof(LineaDeUnaDevolucionDeObraDtm.IdElemento), ICampos.ID_ELEMENTO, requerida: true, unico: false);

            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Property(nameof(LineaDeUnaDevolucionDeObraDtm.Orden)).HasColumnName(ICampos.ORDEN).HasColumnType(IDominio.INT).IsRequired(true);

            ApiDeRegistroDtm.DefinirCampoFk<LineaDeUnaDevolucionDeObraDtm>(modelBuilder, nameof(LineaDeUnaDevolucionDeObraDtm.Unitario), nameof(LineaDeUnaDevolucionDeObraDtm.IdUnitario), ICampos.ID_UNITARIO, requerida: true, unico: false);

            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Property(nameof(LineaDeUnaDevolucionDeObraDtm.Cantidad)).HasColumnName(ICampos.CANTIDAD).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Property(nameof(LineaDeUnaDevolucionDeObraDtm.Precio)).HasColumnName(ICampos.PRECIO).HasColumnType(IDominio.DECIMAL).IsRequired(true);
            ApiDeRegistroDtm.DefinirCampoFk<LineaDeUnaDevolucionDeObraDtm>(modelBuilder, nameof(LineaDeUnaDevolucionDeObraDtm.MovimientoDeAlmacen), nameof(LineaDeUnaDevolucionDeObraDtm.IdMovimientoDeAlmacen), ICampos.ID_MOVIMIENTO, requerida: false, unico: false);

            ApiDeElementoDtm.DefinirCamposDeAuditoria<LineaDeUnaDevolucionDeObraDtm>(modelBuilder);
        }
    }
}
