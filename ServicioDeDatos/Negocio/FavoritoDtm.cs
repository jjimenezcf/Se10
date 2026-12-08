using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using Utilidades;

namespace ServicioDeDatos.Negocio
{
    // Elemento de un flujo que un usuario ha marcado como favorito. No hay clave ajena al elemento porque su tabla depende del negocio
    [Table(Tablas.FAVORITOS, Schema = Esquemas.NEGOCIO)]
    public class FavoritoDtm : RegistroDtm, ITieneCampoNegocio
    {
        public int IdUsuario { get; set; }
        public UsuarioDtm Usuario { get; set; }
        public int IdNegocio { get; set; }
        public NegocioDtm Negocio { get; set; }
        public int IdElemento { get; set; }
    }

    public static partial class ModeloDeNegocio
    {
        public static void Favoritos(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<FavoritoDtm>().Property(p => p.IdElemento).HasColumnName(ICampos.ID_ELEMENTO).HasColumnType(IDominio.INT).IsRequired();
            ApiDeRegistroDtm.DefinirCampoFk<FavoritoDtm>(modelBuilder, nameof(FavoritoDtm.Usuario), nameof(FavoritoDtm.IdUsuario), ICampos.ID_USUARIO, requerida: true, unico: false);
            DefinirCampoNegocio<FavoritoDtm>(modelBuilder, unico: false);

            modelBuilder.Entity<FavoritoDtm>()
               .HasIndex(p => new { p.IdUsuario, p.IdNegocio, p.IdElemento })
               .IsUnique(true)
               .HasDatabaseName($"I_{Tablas.FAVORITOS}_{ICampos.ID_USUARIO}_{ICampos.ID_NEGOCIO}_{ICampos.ID_ELEMENTO}");
        }
    }

}
