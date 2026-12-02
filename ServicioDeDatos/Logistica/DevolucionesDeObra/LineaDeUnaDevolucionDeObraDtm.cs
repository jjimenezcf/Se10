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

    // Línea de una devolución de obra: el material y la cantidad que vuelve de la obra al almacén. Mientras no se recibe, RecibidaEl es null y
    // Precio 0. Al recibirla se crea su entrada en el almacén (MovimientoDeAlmacenDtm.IdLineaDeDevolucionDeObra, tipo Devolución de consumo) a
    // la fecha RecibidaEl, valorada al precio medio ponderado del material en la obra a esa fecha, que se guarda en Precio
    [Table(Tablas.DEVOLUCIONOBRA + "_" + nameof(Sufijo.LINEA), Schema = Esquemas.LOGISTICA)]
    public class LineaDeUnaDevolucionDeObraDtm : RegistroDtm, IDetalle, IAuditoria
    {
        public int IdElemento { get; set; }
        public DevolucionDeObraDtm Elemento { get; set; }
        IElementoDtm IDetalle.Elemento => Elemento;

        public int Orden { get; set; }
        public int IdUnitario { get; set; }
        public UnitarioDtm Unitario { get; set; }

        public decimal Cantidad { get; set; }
        public decimal Precio { get; set; }
        public DateTime? RecibidaEl { get; set; }

        public bool Recibida => RecibidaEl is not null;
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
            modelBuilder.Entity<LineaDeUnaDevolucionDeObraDtm>().Property(nameof(LineaDeUnaDevolucionDeObraDtm.RecibidaEl)).HasColumnName(ICampos.RECIBIDA_EL).HasColumnType(IDominio.DATETIME_2).IsRequired(false);

            ApiDeElementoDtm.DefinirCamposDeAuditoria<LineaDeUnaDevolucionDeObraDtm>(modelBuilder);
        }
    }
}
