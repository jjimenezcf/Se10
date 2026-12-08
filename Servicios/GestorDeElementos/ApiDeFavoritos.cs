using Gestor.Errores;
using GestorDeElementos.Extensores;
using Microsoft.EntityFrameworkCore;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Negocio;
using System.Collections.Generic;
using System.Linq;
using Utilidades;

namespace GestorDeElementos
{
    public class ElementoFavorito
    {
        public enumNegocio Negocio { get; set; }
        public int IdElemento { get; set; }
        public string Referencia { get; set; }
        public string Nombre { get; set; }
        public string Url { get; set; }
    }

    // Favoritos del usuario conectado. La lectura está cacheada por usuario y sólo se vacía al marcar o desmarcar uno
    public static class ApiDeFavoritos
    {
        public static void Guardar(ContextoSe contexto, enumNegocio negocio, int idElemento)
        {
            if (!negocio.UsaFlujo())
                GestorDeErrores.Emitir($"Sólo se pueden marcar como favoritos los elementos de un flujo");

            if (ApiDePermisos.LeerModoDeAcceso(contexto, negocio, idElemento) == ServicioDeDatos.Seguridad.enumModoDeAccesoDeDatos.SinPermiso)
                GestorDeErrores.Emitir($"No tiene acceso al elemento que quiere marcar como favorito");

            if (!EsFavorito(contexto, negocio, idElemento))
            {
                contexto.Set<FavoritoDtm>().Add(new FavoritoDtm
                {
                    IdUsuario = contexto.DatosDeConexion.IdUsuario,
                    IdNegocio = negocio.IdNegocio(),
                    IdElemento = idElemento
                });
                contexto.SaveChanges();
            }

            EliminarCache(contexto);
        }

        public static void Eliminar(ContextoSe contexto, enumNegocio negocio, int idElemento)
        {
            var idUsuario = contexto.DatosDeConexion.IdUsuario;
            var idNegocio = negocio.IdNegocio();
            contexto.Set<FavoritoDtm>().Where(f => f.IdUsuario == idUsuario && f.IdNegocio == idNegocio && f.IdElemento == idElemento).ExecuteDelete();
            EliminarCache(contexto);
        }

        public static bool EsFavorito(ContextoSe contexto, enumNegocio negocio, int idElemento) =>
            Leer(contexto, negocio).Any(f => f.IdElemento == idElemento);

        // ordenados por negocio y referencia
        public static List<ElementoFavorito> Leer(ContextoSe contexto, enumNegocio negocio = enumNegocio.No_Definido)
        {
            var cache = ServicioDeCaches.Obtener(CacheDe.Negocio_Favorito);
            var indice = contexto.DatosDeConexion.IdUsuario.ToString();
            if (!cache.ContainsKey(indice))
                cache[indice] = LeerDeLaBd(contexto);

            var favoritos = (List<ElementoFavorito>)cache[indice];
            return negocio == enumNegocio.No_Definido ? favoritos : favoritos.Where(f => f.Negocio == negocio).ToList();
        }

        private static List<ElementoFavorito> LeerDeLaBd(ContextoSe contexto)
        {
            var idUsuario = contexto.DatosDeConexion.IdUsuario;
            var resultado = new List<ElementoFavorito>();
            foreach (var favorito in contexto.Set<FavoritoDtm>().Where(f => f.IdUsuario == idUsuario).ToList())
            {
                var negocio = NegociosDeSe.ToEnumerado(favorito.IdNegocio);
                var elemento = (IElementoDtm)negocio.LeerRegistro(contexto, favorito.IdElemento, errorSiNoHay: false);
                // el elemento se ha podido borrar después de marcarlo
                if (elemento is null) continue;

                resultado.Add(new ElementoFavorito
                {
                    Negocio = negocio,
                    IdElemento = favorito.IdElemento,
                    Referencia = elemento.Referencia(contexto),
                    Nombre = elemento.Nombre,
                    Url = $"/{negocio.UrlDeEdicion(contexto, favorito.IdElemento)}"
                });
            }
            return resultado.OrderBy(f => f.Negocio.Singular()).ThenBy(f => f.Referencia).ToList();
        }

        private static void EliminarCache(ContextoSe contexto) =>
            ServicioDeCaches.EliminarElemento(CacheDe.Negocio_Favorito, contexto.DatosDeConexion.IdUsuario.ToString());
    }
}
