using ServicioDeDatos;
using Gestor.Errores;
using GestoresDeNegocio.Logistica;
using ModeloDeDto.Logistica;
using ServicioDeDatos.Logistica;
using GestorDeElementos;
using System.Collections.Generic;
using ServicioDeDatos.Seguridad;
using Utilidades;

namespace MVCSistemaDeElementos.Controllers
{
    // Grid de sobrantes de la edición de la salida de obra: sólo se leen; se crean con la acción Devolver de la línea y se anulan con la acción
    // Anular del grid (ver SalidasDeObraController.epDevolverSobrante y epAnularSobrante)
    public class SobrantesDeObraController : EntidadController<ContextoSe, SobranteDeObraDtm, SobranteDeObraDto>
    {
        public SobrantesDeObraController(GestorDeSobrantesDeObra gestor, GestorDeErrores gestorDeErrores)
         : base
         (
           gestor,
           gestorDeErrores
         )
        {
        }

        protected override IEnumerable<SobranteDeObraDto> LeerElementos(int posicion, int cantidad, List<ClausulaDeFiltrado> filtros, List<ClausulaDeOrdenacion> orden, Dictionary<string, object> opcionesDeMapeo)
        {
            var restrictor = ApiController.ObtenerNegocioYelemento(filtros);
            if (ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.SalidaObra, restrictor.idElemento) == enumModoDeAccesoDeDatos.SinPermiso)
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso al elemento del negocio: {enumNegocio.SalidaObra.Singular()}");

            return GestorDeSobrantesDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementos(posicion, cantidad, filtros, orden, opcionesDeMapeo);
        }

        protected override SobranteDeObraDto LeerPorId(int id, Dictionary<string, object> parametros)
        {
            return GestorDeSobrantesDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementoPorId(id, parametros);
        }
    }
}
