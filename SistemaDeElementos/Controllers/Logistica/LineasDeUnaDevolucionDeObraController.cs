using ServicioDeDatos;
using Gestor.Errores;
using GestoresDeNegocio.Logistica;
using ModeloDeDto.Logistica;
using ServicioDeDatos.Logistica;
using Microsoft.AspNetCore.Mvc;
using GestorDeElementos;
using System;
using System.Collections.Generic;
using System.Linq;
using ServicioDeDatos.Seguridad;
using Utilidades;

namespace MVCSistemaDeElementos.Controllers
{
    public class LineasDeUnaDevolucionDeObraController : EntidadController<ContextoSe, LineaDeUnaDevolucionDeObraDtm, LineaDeUnaDevolucionDeObraDto>
    {
        public LineasDeUnaDevolucionDeObraController(GestorDeLineasDeUnaDevolucionDeObra gestor, GestorDeErrores gestorDeErrores)
         : base
         (
           gestor,
           gestorDeErrores
         )
        {
        }

        public override JsonResult epCrearRelacion(int idNegocio, string elementoJson) =>
        ApiController.PersistirElemento(new GestorDeLineasDeUnaDevolucionDeObra(Contexto, Contexto.Mapeador), elementoJson, HttpContext, AntesDeEjecutar_CrearLinea);

        private ParametrosDeNegocio AntesDeEjecutar_CrearLinea(LineaDeUnaDevolucionDeObraDto elemento)
        {
            return new ParametrosDeNegocio(enumTipoOperacion.Insertar);
        }

        public JsonResult epBorrarRelacionPorId(int id, string parametrosJson) =>
        ApiController.BorrarPorId(new GestorDeLineasDeUnaDevolucionDeObra(Contexto, Contexto.Mapeador), id, parametrosJson, HttpContext, AntesDeEjecutar_BorrarPorId);

        // Las líneas se leen desde la edición de la devolución de obra (restringidas por la devolución) o desde la del expediente (span
        // "Devoluciones al almacén": las recibidas desde su obra, ver DescriptorDeExpedientes): se exige acceso al elemento que restringe
        protected override IEnumerable<LineaDeUnaDevolucionDeObraDto> LeerElementos(int posicion, int cantidad, List<ClausulaDeFiltrado> filtros, List<ClausulaDeOrdenacion> orden, Dictionary<string, object> opcionesDeMapeo)
        {
            var porExpediente = filtros.FirstOrDefault(x => x.Clausula.Equals(ltrDeUnaDevolucionDeObra.FiltroPorExpediente, StringComparison.CurrentCultureIgnoreCase));
            if (porExpediente is not null)
            {
                if (ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.Expediente, porExpediente.Valor.Entero()) == enumModoDeAccesoDeDatos.SinPermiso)
                    GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso al elemento del negocio: {enumNegocio.Expediente.Singular()}");
                return GestorDeLineasDeUnaDevolucionDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementos(posicion, cantidad, filtros, orden, opcionesDeMapeo);
            }

            var restrictor = ApiController.ObtenerNegocioYelemento(filtros);
            var idTipo = Contexto.SeleccionarPorId<DevolucionDeObraDtm>(restrictor.idElemento).IdTipo;
            ApiDeDetalles.ValidarUsaDetalleDe(enumNegocio.DevolucionObra, Contexto, idTipo, typeof(LineaDeUnaDevolucionDeObraDtm));

            var modoAcceso = ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.DevolucionObra, restrictor.idElemento);
            if (modoAcceso == enumModoDeAccesoDeDatos.SinPermiso)
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso al elemento del negocio: {enumNegocio.DevolucionObra.Singular()}");

            return GestorDeLineasDeUnaDevolucionDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementos(posicion, cantidad, filtros, orden, opcionesDeMapeo);
        }

        protected override LineaDeUnaDevolucionDeObraDto LeerPorId(int id, Dictionary<string, object> parametros)
        {
            return GestorDeLineasDeUnaDevolucionDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementoPorId(id, parametros);
        }
    }
}
