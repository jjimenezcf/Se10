using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Seguridad;
using Utilidades;

namespace ServicioDeDatos.Logistica
{

    [Table(Tablas.DEVOLUCIONOBRA + "_" + Sufijo.ESTADO, Schema = Esquemas.LOGISTICA)]
    public class EstadoDeUnaDevolucionDeObraDtm : EstadoDtm, IInstanciaEstado
    {
        public static new enumNegocio Negocio => enumNegocio.DevolucionObra;
    }

    [Table(Tablas.DEVOLUCIONOBRA + "_" + Sufijo.TRANSICION, Schema = Esquemas.LOGISTICA)]
    public class TransicionesDeUnaDevolucionDeObraDtm : TransicionDtm
    {
    }

    [Table(Tablas.DEVOLUCIONOBRA + "_" + Sufijo.ACCION, Schema = Esquemas.LOGISTICA)]
    public class AccionesDeUnaDevolucionDeObraDtm : AccionesDeTrnDtm
    {
    }

    // El negocio se deduce de la tabla de tipo (DEVOLUCIONOBRA_TIPO --> DevolucionObra); además se declara en la propiedad estática Negocio,
    // como en el resto de tipos, por si algún día la tabla no coincidiera
    [Table(Tablas.DEVOLUCIONOBRA + "_" + Sufijo.TIPO, Schema = Esquemas.LOGISTICA)]
    public class TipoDeDevolucionDeObraDtm : TipoConFlujoDtm, IPermisoDeInterventor
    {
        public TipoDeDevolucionDeObraDtm Padre { get; set; }
        public int IdPermisoInterventor { get; set; }
        public PermisoDtm PermisoDeInterventor { get; set; }

        public new EstadoDeUnaDevolucionDeObraDtm Estado { get; set; }

        public override IEstado iEstado => Estado;
        public static new enumNegocio Negocio => enumNegocio.DevolucionObra;
    }

    public static partial class ModeloDeDevolucionDeObra
    {
        internal static void EstadosDeUnaDevolucionDeObra(ModelBuilder modelBuilder)
        {
            ApiDeEstado.DefinirCampos<EstadoDeUnaDevolucionDeObraDtm>(modelBuilder);
        }

        internal static void TransicionesDeUnaDevolucionDeObra(ModelBuilder modelBuilder)
        {
            ApiDeTransicion.DefinirCampos<TransicionesDeUnaDevolucionDeObraDtm, EstadoDeUnaDevolucionDeObraDtm>(modelBuilder);
        }

        internal static void AccionesDeUnaDevolucionDeObra(ModelBuilder modelBuilder)
        {
            ApiDeAccionDeTrn.DefinirCampos<AccionesDeUnaDevolucionDeObraDtm, TransicionesDeUnaDevolucionDeObraDtm>(modelBuilder);
        }

        internal static void TipoDeDevolucionDeObra(ModelBuilder modelBuilder)
        {
            ApiTipoDeElementoDtm.DefinirCamposDelTipoElementoDtm<TipoDeDevolucionDeObraDtm>(modelBuilder);

            modelBuilder.Entity<TipoDeDevolucionDeObraDtm>().Property(x => x.IdEstado).HasColumnType(IDominio.INT).HasColumnName(ICampos.ID_ESTADO).IsRequired();

            ApiDeRegistroDtm.DefinirFk<TipoDeDevolucionDeObraDtm>(modelBuilder, nameof(TipoDeDevolucionDeObraDtm.Padre), nameof(TipoDeDevolucionDeObraDtm.IdPadre), ICampos.ID_PADRE, unico: false);
            ApiDeRegistroDtm.DefinirFk<TipoDeDevolucionDeObraDtm>(modelBuilder, nameof(TipoDeDevolucionDeObraDtm.Estado), nameof(TipoDeDevolucionDeObraDtm.IdEstado), ICampos.ID_ESTADO, unico: false);
        }
    }
}
