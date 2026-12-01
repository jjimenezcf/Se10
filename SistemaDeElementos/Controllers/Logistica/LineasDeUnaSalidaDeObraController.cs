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
    public class LineasDeUnaSalidaDeObraController : EntidadController<ContextoSe, LineaDeUnaSalidaDeObraDtm, LineaDeUnaSalidaDeObraDto>
    {
        public LineasDeUnaSalidaDeObraController(GestorDeLineasDeUnaSalidaDeObra gestor, GestorDeErrores gestorDeErrores)
         : base
         (
           gestor,
           gestorDeErrores
         )
        {
        }

        public override JsonResult epCrearRelacion(int idNegocio, string elementoJson) =>
        ApiController.PersistirElemento(new GestorDeLineasDeUnaSalidaDeObra(Contexto, Contexto.Mapeador), elementoJson, HttpContext, AntesDeEjecutar_CrearLinea);

        private ParametrosDeNegocio AntesDeEjecutar_CrearLinea(LineaDeUnaSalidaDeObraDto elemento)
        {
            return new ParametrosDeNegocio(enumTipoOperacion.Insertar);
        }

        public JsonResult epBorrarRelacionPorId(int id, string parametrosJson) =>
        ApiController.BorrarPorId(new GestorDeLineasDeUnaSalidaDeObra(Contexto, Contexto.Mapeador), id, parametrosJson, HttpContext, AntesDeEjecutar_BorrarPorId);

        // Las líneas se leen desde la edición de la salida de obra (restringidas por la salida) o desde la del expediente (span "Entregas de
        // almacén": las servidas a su obra, ver DescriptorDeExpedientes): se exige acceso al elemento que restringe
        protected override IEnumerable<LineaDeUnaSalidaDeObraDto> LeerElementos(int posicion, int cantidad, List<ClausulaDeFiltrado> filtros, List<ClausulaDeOrdenacion> orden, Dictionary<string, object> opcionesDeMapeo)
        {
            var porExpediente = filtros.FirstOrDefault(x => x.Clausula.Equals(ltrDeUnaSalidaDeObra.FiltroPorExpediente, StringComparison.CurrentCultureIgnoreCase));
            if (porExpediente is not null)
            {
                if (ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.Expediente, porExpediente.Valor.Entero()) == enumModoDeAccesoDeDatos.SinPermiso)
                    GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso al elemento del negocio: {enumNegocio.Expediente.Singular()}");
                return GestorDeLineasDeUnaSalidaDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementos(posicion, cantidad, filtros, orden, opcionesDeMapeo);
            }

            var restrictor = ApiController.ObtenerNegocioYelemento(filtros);
            var idTipo = Contexto.SeleccionarPorId<SalidaDeObraDtm>(restrictor.idElemento).IdTipo;
            ApiDeDetalles.ValidarUsaDetalleDe(enumNegocio.SalidaObra, Contexto, idTipo, typeof(LineaDeUnaSalidaDeObraDtm));

            var modoAcceso = ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.SalidaObra, restrictor.idElemento);
            if (modoAcceso == enumModoDeAccesoDeDatos.SinPermiso)
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene acceso al elemento del negocio: {enumNegocio.SalidaObra.Singular()}");

            return GestorDeLineasDeUnaSalidaDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementos(posicion, cantidad, filtros, orden, opcionesDeMapeo);
        }

        protected override LineaDeUnaSalidaDeObraDto LeerPorId(int id, Dictionary<string, object> parametros)
        {
            return GestorDeLineasDeUnaSalidaDeObra.Gestor(Contexto, Contexto.Mapeador).LeerElementoPorId(id, parametros);
        }
    }
}
