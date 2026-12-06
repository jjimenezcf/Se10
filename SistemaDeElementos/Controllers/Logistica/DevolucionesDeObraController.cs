using ServicioDeDatos;
using Gestor.Errores;
using Microsoft.AspNetCore.Mvc;
using MVCSistemaDeElementos.Descriptores;
using System;
using System.Collections.Generic;
using Utilidades;
using ServicioDeDatos.Seguridad;
using ServicioDeDatos.Logistica;
using ModeloDeDto.Logistica;
using GestoresDeNegocio.Logistica;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using Inicializador.Logistica;
using GestoresDeNegocio.SistemaDocumental;
using ModeloDeDto.SistemaDocumental;

namespace MVCSistemaDeElementos.Controllers
{
    public class DevolucionesDeObraController : EntidadController<ContextoSe, DevolucionDeObraDtm, DevolucionDeObraDto>
    {
        public DevolucionesDeObraController(GestorDeDevolucionesDeObra gestorDeDevolucionesDeObra, GestorDeErrores gestorDeErrores)
         : base
         (
           gestorDeDevolucionesDeObra,
           gestorDeErrores
         )
        {
        }

        // "Imprimir seleccionado": si no hay más plantillas que la estándar se imprime directamente el documento de cada devolución
        // seleccionada; si las hay, se abre la modal para elegir y al aceptar se llama a Imprimir (como en SalidasDeObraController)
        protected override dynamic ProcesarOpcionMf(enumNegocio negocio, string opcion, Dictionary<string, object> parametros)
        {
            switch (opcion)
            {
                case eventosDeMf.Ddo_ModalDeImprimir:
                    var ids = (List<int>)parametros[ltrParametrosEp.ids];
                    var plantillas = new ServicioDePlantillas(Contexto, enumNegocio.DevolucionObra, ids).Plantillas();
                    if (!plantillas.Abrir)
                        ImprimirDevoluciones(ids);
                    return plantillas;
            }
            return base.ProcesarOpcionMf(negocio, opcion, parametros);
        }

        protected override bool Imprimir(int idNegocio, Dictionary<string, object> parametros)
        {
            if (base.Imprimir(idNegocio, parametros))
                return true;

            var plantilla = parametros.LeerValor<string>(ltrParametrosEp.Plantilla);
            if (plantilla != EstandarPlt.Estandard)
                return false;

            ImprimirDevoluciones(new List<int> { (int)parametros.LeerValor<long>(ltrParametrosEp.idElemento) });
            return true;
        }

        private void ImprimirDevoluciones(List<int> ids)
        {
            foreach (var id in ids)
                GestorDeDevolucionesDeObra.ImprimirDevolucion(Contexto, Contexto.SeleccionarPorId<DevolucionDeObraDtm>(id));
        }

        public IActionResult CrudDevolucionesDeObra()
        {
            ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Contexto.Mapeador, HttpContext);

            var modo = ModoDescriptor.Mantenimiento;
            var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{modo}-{typeof(DescriptorDeDevolucionesDeObra).FullName}";
            var cache = ServicioDeCaches.Obtener(CacheDe.RenderCrud);
            try
            {
                if (cache.ContainsKey(indice))
                {
                    ViewBag.DatosDeConexion = DatosDeConexion;
                    var destino = $"../{enumNameSpaceTs.Logistica}/{nameof(CrudDevolucionesDeObra)}";
                    return base.View(destino, new DescriptorDeDevolucionesDeObra(Contexto, (string)cache[indice]));
                }
                else
                {
                    var descriptor = DescriptorDeCrud<DevolucionDeObraDto>.CrearDescriptor(Contexto, modo, () => new DescriptorDeDevolucionesDeObra(Contexto, modo));
                    return ViewCrud(descriptor);
                }
            }
            catch (Exception e)
            {
                return RenderizarErrorDe(indice, e);
            }
        }

        //------------------------------------------------------------------------------------------------------------- acciones

        // Lee la devolución de la que se ejecuta la acción, exige permiso de gestor y valida la versión leída en pantalla (RowVersion, la añade
        // el cliente al llamar desde la edición)
        private DevolucionDeObraDtm LeerDevolucionParaGestionar(Dictionary<string, object> parametros, int idDevolucion, string accion)
        {
            if (idDevolucion == 0)
                GestorDeErrores.Emitir($"Ha de indicar la {enumNegocio.DevolucionObra.Singular(true)}");
            if (!ApiDePermisos.LeerModoDeAcceso(Contexto, enumNegocio.DevolucionObra, idDevolucion).HayPermisosDe(enumModoDeAccesoDeDatos.Gestor))
                GestorDeErrores.Emitir($"El usuario {Contexto.DatosDeConexion.Login} no tiene permiso de gestor sobre la {enumNegocio.DevolucionObra.Singular(true)}, no puede {accion}");

            var devolucion = Contexto.SeleccionarPorId<DevolucionDeObraDtm>(idDevolucion, usarLaCache: false);
            var rowVersion = parametros.LeerValor<string>(nameof(DevolucionDeObraDtm.RowVersion), null);
            if (!rowVersion.IsNullOrEmpty())
                devolucion.ValidarRowId(Contexto, rowVersion, releer: false);
            return devolucion;
        }

        private int IdDevolucionDeLaLinea(int idLinea)
        {
            if (idLinea == 0)
                GestorDeErrores.Emitir("Ha de indicar la línea");
            return Contexto.SeleccionarPorId<LineaDeUnaDevolucionDeObraDtm>(idLinea).IdElemento;
        }

        private JsonResult EjecutarAccion(string parametrosJson, string nombre, string error, Func<Dictionary<string, object>, (object datos, string consola)> accion)
        {
            var r = new Resultado();
            Contexto.IniciarTraza(GetType().Name + "_" + nombre);
            var tran = Contexto.IniciarTransaccion();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);
                var parametros = parametrosJson.ToDiccionarioDeParametros();
                var (datos, consola) = accion(parametros);
                r.Datos = datos;
                r.Consola = consola;
                r.Estado = enumEstadoPeticion.Ok;
                Contexto.Commit(tran);
            }
            catch (Exception e)
            {
                Contexto.Rollback(tran);
                ApiController.PrepararError(e, r, error);
            }
            finally
            {
                Contexto.CerrarTraza();
            }
            return new JsonResult(r);
        }

        // Opción "Recibir" del menú de edición: recibe todo lo pendiente y cierra la devolución (ver ExtensorDeDevolucionesDeObra.RecibirTodo)
        public JsonResult epRecibir(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epRecibir), "Error al recibir la devolución de obra.", parametros =>
        {
            var idDevolucion = (int)parametros.LeerValor<long>(ltrParametrosEp.idElemento, 0);
            var devolucion = LeerDevolucionParaGestionar(parametros, idDevolucion, "recibirla");
            devolucion = ExtensorDeDevolucionesDeObra.RecibirTodo(Contexto, devolucion);
            return (devolucion.Id, $"Se ha recibido y cerrado la {enumNegocio.DevolucionObra.Singular(true)} '{devolucion.Referencia}'");
        });

        // Check "Recibir" de una línea: entra toda la línea en el almacén a la fecha de recepción (ver ExtensorDeDevolucionesDeObra.RecibirLinea)
        public JsonResult epRecibirLinea(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epRecibirLinea), "Error al recibir la línea.", parametros =>
        {
            var idLinea = (int)parametros.LeerValor<long>(ltrDeUnaDevolucionDeObra.IdLinea, 0);
            LeerDevolucionParaGestionar(parametros, IdDevolucionDeLaLinea(idLinea), "recibir la línea");
            var devolucion = ExtensorDeDevolucionesDeObra.RecibirLinea(Contexto, idLinea);
            return (devolucion.Id, "Se ha recibido la línea");
        });

        // Anular la recepción de una línea recibida (ver ExtensorDeDevolucionesDeObra.AnularRecepcionDeLinea)
        public JsonResult epAnularRecepcion(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epAnularRecepcion), "Error al anular la recepción de la línea.", parametros =>
        {
            var idLinea = (int)parametros.LeerValor<long>(ltrDeUnaDevolucionDeObra.IdLinea, 0);
            LeerDevolucionParaGestionar(parametros, IdDevolucionDeLaLinea(idLinea), "anular la recepción");
            var devolucion = ExtensorDeDevolucionesDeObra.AnularRecepcionDeLinea(Contexto, idLinea);
            return (devolucion.Id, "Se ha anulado la recepción de la línea, que vuelve a estar pendiente");
        });

        // Lo que hay de un material en la obra de un expediente a una fecha (la de devolución de la cabecera; sin fecha, hoy) y el precio medio
        // al que entraría en el almacén: lo pide la modal de las líneas al elegir el material, para proponer la cantidad y mostrar el precio de
        // entrada (ver GestorDeDevolucionesDeObra.ObtenerStockyPmp y Logistica.Ddo_LeerStockYPmp)
        public JsonResult epObtenerStockyPmp(string parametrosJson) => EjecutarAccion(parametrosJson, nameof(epObtenerStockyPmp), "Error al leer lo que hay del material en la obra.", parametros =>
        {
            var idExpediente = (int)parametros.LeerValor<long>(nameof(DevolucionDeObraDtm.IdExpediente), 0);
            var idUnitario = (int)parametros.LeerValor<long>(nameof(LineaDeUnaDevolucionDeObraDtm.IdUnitario), 0);
            var fecha = parametros.LeerValor<DateTime?>(nameof(LineaDeUnaDevolucionDeObraDto.DevueltaEl), null);
            var (stock, pmp) = GestorDeDevolucionesDeObra.Gestor(Contexto, Contexto.Mapeador).ObtenerStockyPmp(idExpediente, idUnitario, fecha);
            return (new { Stock = stock, Pmp = pmp, Fecha = (fecha ?? DateTime.Today).Date }, null);
        });

        public IActionResult MaestrosDeDevolucionesDeObra()
        {
            var r = new Resultado();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);

                if (!Contexto.SePuedeParametrizar())
                    GestorDeErrores.Emitir("Esta opción sólo se permite a parametrizadores");

                InzDevolucionesDeObra.ModeloDeDevolucionesDeObra(Contexto);
                ViewBag.Mensaje = "Maestros inicializados";
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                return RenderMensaje($"No se ha podido inicializar los maestros.{Environment.NewLine}{GestorDeErrores.Detalle(e)}");
            }
            finally
            {
                ServicioDeCaches.EliminarTodas();
            }
            return VistaDelPanelDeControl(Contexto);
        }
    }
}
