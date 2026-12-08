using Gestor.Errores;
using GestorDeElementos;
using GestoresDeNegocio.Guarderias;
using Microsoft.AspNetCore.Mvc;
using ModeloDeDto.Guarderias;
using MVCSistemaDeElementos.Descriptores;
using ServicioDeDatos;
using ServicioDeDatos.Guarderias;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Terceros;
using System;
using System.Collections.Generic;
using Utilidades;

namespace MVCSistemaDeElementos.Controllers
{
    // Declaraciones del modelo 233 (gastos en guarderías): se consultan, se generan con un trabajo sometido y, una vez presentadas en la AEAT,
    // se les asocia el CSV y el justificante (ver DescriptorModelo233)
    public class Modelo233Controller : EntidadController<ContextoSe, Modelo233Dtm, Modelo233Dto>
    {
        public Modelo233Controller(GestorDelModelo233 gestorDelModelo233, GestorDeErrores gestorDeErrores)
         : base
         (
           gestorDelModelo233,
           gestorDeErrores
         )
        {
        }

        public IActionResult CrudModelo233()
        {
            ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Contexto.Mapeador, HttpContext);

            var modo = ModoDescriptor.Consulta;
            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{modo}-{typeof(DescriptorModelo233).FullName}";
            var cache = ServicioDeCaches.Obtener(CacheDe.RenderCrud);
            try
            {
                if (cache.ContainsKey(indice))
                {
                    ViewBag.DatosDeConexion = DatosDeConexion;
                    var destino = $"../{enumNameSpaceTs.Guarderias}/{nameof(CrudModelo233)}";
                    return base.View(destino, new DescriptorModelo233(Contexto, (string)cache[indice]));
                }
                else
                {
                    var descriptor = DescriptorDeCrud<Modelo233Dto>.CrearDescriptor(Contexto, modo, () => new DescriptorModelo233(Contexto, modo));
                    return ViewCrud(descriptor);
                }
            }
            catch (Exception e)
            {
                return RenderizarErrorDe(indice, e);
            }
        }

        // Somete el trabajo de crear la declaración del modelo 233 de la sociedad y el ejercicio indicados (ver TrabajosDeGuarderia)
        public JsonResult epCrearModelo233(string parametrosJson)
        {
            var r = new Resultado();
            Dictionary<string, object> parametros = parametrosJson.ToDiccionarioDeParametros();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);

                var idSociedad = (int)parametros.LeerValor<long>(nameof(CrearModelo233Dto.IdSociedad), 0);
                if (idSociedad <= 0)
                    GestorDeErrores.Emitir("Ha de seleccionar en el filtro la sociedad declarante");
                var ejercicio = (int)parametros.LeerValor<long>(nameof(CrearModelo233Dto.Ejercicio), 0);
                if (ejercicio <= 0)
                    GestorDeErrores.Emitir("Ha de indicar el ejercicio a declarar");

                TrabajosDeGuarderia.SometerCrearModelo233(Contexto, idSociedad, ejercicio);

                r.Mensaje = $"Trabajo de creación del modelo 233 del ejercicio {ejercicio} sometido correctamente";
                r.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor.Render();
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                ApiController.PrepararError(e, r, "No ha podido someter la creación del modelo 233.");
            }
            return new JsonResult(r);
        }

        // Asocia a la declaración el CSV y el justificante (pdf) de su presentación en la AEAT; a partir de ese momento no se puede regenerar
        public JsonResult epAsociarCsvAlModelo233(string parametrosJson)
        {
            var r = new Resultado();
            Dictionary<string, object> parametros = parametrosJson.ToDiccionarioDeParametros();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);

                var id = (int)parametros.LeerValor<long>(ltrParametrosEp.id);
                var csv = parametros.LeerValor<string>(nameof(CSVModelo233Dto.CSV), "");
                var idJustificante = (int)parametros.LeerValor<long>(nameof(CSVModelo233Dto.IdJustificante), 0);

                var modelo = ((GestorDelModelo233)_GestorDeElementos).AsociarCsvYJustificante(id, csv, idJustificante);
                var sociedad = Contexto.SeleccionarPorId<SociedadDtm>(modelo.IdSociedad);

                r.Mensaje = $"CSV y justificante asociados a la declaración '{GestorDelModelo233.Nombre(sociedad, modelo.Ejercicio)}'";
                r.ModoDeAcceso = enumModoDeAccesoDeDatos.Consultor.Render();
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                ApiController.PrepararError(e, r, "No se ha podido asociar el CSV y el justificante.");
            }
            return new JsonResult(r);
        }

        // Descarga el fichero de la declaración o su justificante; sólo para quien consulta la sociedad
        public IActionResult epDescargarArchivoDelModelo233(int id, bool justificante)
        {
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);

                var modelo = Contexto.SeleccionarPorId<Modelo233Dtm>(id, usarLaCache: false);
                GestorDelModelo233.ValidarConsultor(Contexto, Contexto.SeleccionarPorId<SociedadDtm>(modelo.IdSociedad));

                var idArchivo = justificante ? modelo.IdJustificante : modelo.IdArchivo;
                if (idArchivo is null)
                    GestorDeErrores.Emitir(justificante ? "La declaración no tiene justificante, no se ha presentado" : "La declaración no tiene fichero");

                return DescargarArchivo((int)idArchivo, auditarDescarga: true, errorSiNoEsta: true);
            }
            catch (Exception e)
            {
                return RenderMensaje(e.Message);
            }
        }
    }
}
