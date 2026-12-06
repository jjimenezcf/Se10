using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Seguridad;
using Utilidades;

namespace ServicioDeDatos.Logistica
{

    [Table(Tablas.SALIDAOBRA + "_" + Sufijo.ESTADO, Schema = Esquemas.LOGISTICA)]
    public class EstadoDeUnaSalidaDeObraDtm : EstadoDtm, IInstanciaEstado
    {
        public static new enumNegocio Negocio => enumNegocio.SalidaObra;
    }

    [Table(Tablas.SALIDAOBRA + "_" + Sufijo.TRANSICION, Schema = Esquemas.LOGISTICA)]
    public class TransicionesDeUnaSalidaDeObraDtm : TransicionDtm
    {
    }

    [Table(Tablas.SALIDAOBRA + "_" + Sufijo.ACCION, Schema = Esquemas.LOGISTICA)]
    public class AccionesDeUnaSalidaDeObraDtm : AccionesDeTrnDtm
    {
    }

    // El negocio se deduce de la tabla de tipo (SALIDAOBRA_TIPO --> SalidaObra); además se declara en la propiedad estática Negocio, como en el
    // resto de tipos, por si algún día la tabla no coincidiera
    [Table(Tablas.SALIDAOBRA + "_" + Sufijo.TIPO, Schema = Esquemas.LOGISTICA)]
    public class TipoDeSalidaDeObraDtm : TipoConFlujoDtm, IPermisoDeInterventor
    {
        public TipoDeSalidaDeObraDtm Padre { get; set; }
        public int IdPermisoInterventor { get; set; }
        public PermisoDtm PermisoDeInterventor { get; set; }

        public new EstadoDeUnaSalidaDeObraDtm Estado { get; set; }

        public override IEstado iEstado => Estado;
        public static new enumNegocio Negocio => enumNegocio.SalidaObra;
    }

    public static partial class ModeloDeSalidaDeObra
    {
        internal static void EstadosDeUnaSalidaDeObra(ModelBuilder modelBuilder)
        {
            ApiDeEstado.DefinirCampos<EstadoDeUnaSalidaDeObraDtm>(modelBuilder);
        }

        internal static void TransicionesDeUnaSalidaDeObra(ModelBuilder modelBuilder)
        {
            ApiDeTransicion.DefinirCampos<TransicionesDeUnaSalidaDeObraDtm, EstadoDeUnaSalidaDeObraDtm>(modelBuilder);
        }

        internal static void AccionesDeUnaSalidaDeObra(ModelBuilder modelBuilder)
        {
            ApiDeAccionDeTrn.DefinirCampos<AccionesDeUnaSalidaDeObraDtm, TransicionesDeUnaSalidaDeObraDtm>(modelBuilder);
        }

        internal static void TipoDeSalidaDeObra(ModelBuilder modelBuilder)
        {
            ApiTipoDeElementoDtm.DefinirCamposDelTipoElementoDtm<TipoDeSalidaDeObraDtm>(modelBuilder);

            modelBuilder.Entity<TipoDeSalidaDeObraDtm>().Property(x => x.IdEstado).HasColumnType(IDominio.INT).HasColumnName(ICampos.ID_ESTADO).IsRequired();

            ApiDeRegistroDtm.DefinirFk<TipoDeSalidaDeObraDtm>(modelBuilder, nameof(TipoDeSalidaDeObraDtm.Padre), nameof(TipoDeSalidaDeObraDtm.IdPadre), ICampos.ID_PADRE, unico: false);
            ApiDeRegistroDtm.DefinirFk<TipoDeSalidaDeObraDtm>(modelBuilder, nameof(TipoDeSalidaDeObraDtm.Estado), nameof(TipoDeSalidaDeObraDtm.IdEstado), ICampos.ID_ESTADO, unico: false);
        }
    }
}
