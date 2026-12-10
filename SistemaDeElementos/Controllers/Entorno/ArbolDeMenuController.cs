using Gestor.Errores;
using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Entorno;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ModeloDeDto.Entorno;
using MVCSistemaDeElementos.Controllers;
using ServicioDeDatos;
using ServicioDeDatos.Elemento;
using ServicioDeDatos.Entorno;
using SistemaDeElementos.Inicializador;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using Utilidades;

namespace SistemaDeElementos.Controllers.Entorno
{
    public class ArbolDeMenuController : EntidadController<ContextoSe, ArbolDeMenuDtm, ArbolDeMenuDto>
    {

        public ArbolDeMenuController(GestorDeArbolDeMenu gestor, GestorDeErrores gestorDeErrores)
        : base(gestor, gestorDeErrores)
        {
        }

        //END-POINT: Desde ArbolDeMenu.ts
        public JsonResult epSolicitarMenuHtml(string parametrosJson)
        {
            var r = new ResultadoHtml();
            ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);
            var parametros = Utilidades.ExtensorDeJson.ToDiccionarioDeParametros(parametrosJson);

            try
            {
                var cache = ServicioDeCaches.Obtener(CacheDe.ArbolDeMenu);
                if (!cache.ContainsKey(DatosDeConexion.Login))
                {
                    var procesadas = new List<int>();
                    List<ArbolDeMenuDto> menu = ((GestorDeArbolDeMenu)_GestorDeElementos).LeerArbolDeMenu(DatosDeConexion.Login);
                    var menuHtml =
                    @$"
                    <ul id='id_menuraiz' class=¨{enumCssArbolDeMenu.MenuContenido.Render()}¨>
                       {RenderOpcionesMenu(menu, procesadas, idMenuPadre: 0, estructuraPlana: Contexto.DatosDeConexion.EsClienteWeb)}
                    </ul>
                    ";
                    cache[DatosDeConexion.Login] = menuHtml.Replace("¨", "\"");
                }
                r.Html = (string)cache[DatosDeConexion.Login];
                r.Estado = enumEstadoPeticion.Ok;
                r.Datos = DatosDeConexion.Login;
            }
            catch (Exception e)
            {
                r.Estado = enumEstadoPeticion.Error;
                r.Consola = GestorDeErrores.Detalle(e);
                r.Mensaje = "No se ha podido leer el menú";
            }
            return new JsonResult(r);
        }

        private static string RenderOpcionesMenu(List<ArbolDeMenuDto> opcionesMenu, List<int> procesadas, int idMenuPadre, bool estructuraPlana)
        {
            var menuHtml = "";
            foreach (ArbolDeMenuDto fDto in opcionesMenu)
            {
                if (procesadas.Contains(fDto.Id))
                    continue;

                menuHtml = menuHtml + RenderMenu(funcion: fDto, procesadas, idMenuPadre, estructuraPlana);
                procesadas.Add(fDto.Id);
            }
            return menuHtml;
        }

        private static string RenderMenu(ArbolDeMenuDto funcion, List<int> procesadas, int idMenuPadre, bool estructuraPlana)
        {
            if (funcion.IdVistaMvc != null)
            {
                var opcionHtml = RenderAccionMenu(funcion);
                return opcionHtml;
            }
            if (estructuraPlana) return "";

            var subMenuHtml = funcion.Submenus != null ? RenderOpcionesMenu(funcion.Submenus, procesadas, funcion.Id, estructuraPlana) : "";

            var idMenuHtml = $"id_menu_{funcion.Id}";
            var idMenuPadreHtml = $"id_menu_{idMenuPadre}";
            var liHtml =
            $@"
            <li>
                <a style=¨display: flex; padding-top: 2px;padding-bottom: 2px;¨>
                  <img src=¨/images/menu/{funcion.Icono}¨ style=¨margin-top: 6px;margin-right: 0px; width: 20px; height: 20px;¨ alt=¨{funcion.Nombre}¨ />
                  <input id='{funcion.Id}' type='button' class='{enumCssArbolDeMenu.MenuOpcion.Render()}' value='{funcion.Nombre}' style=¨padding-left: 3px;¨ onclick =¨ArbolDeMenu.MenuPulsado('{idMenuHtml}')¨ />
                </a>
                <ul id=¨{idMenuHtml}¨ name=¨menu¨ menu-padre=¨{idMenuPadreHtml}¨ menu-plegado=¨true¨>
                  subMenuHtml
                </ul>
            </li>
            ";

            return liHtml.Replace("subMenuHtml", subMenuHtml);
        }

        private static string RenderAccionMenu(ArbolDeMenuDto funcion)
        {
            var idHtml = $"{funcion.VistaMvc.Id}";
            var opcionHtml =
            $@"<li  title=¨{funcion.Descripcion}¨>{Environment.NewLine}" +
            $@"  <a style=¨display: flex; padding-top: 2px;padding-bottom: 2px;¨>{Environment.NewLine}" +
            $@"    <img src=¨/images/menu/{funcion.Icono}¨ style=¨margin-top: 6px;margin-right: 0px; width: 20px; height: 20px;¨  alt=¨{funcion.Nombre}¨/>" +
            $@"    <input id='{idHtml}' type='button' class='{enumCssArbolDeMenu.MenuOpcion.Render()}' value='{funcion.Nombre}' style=¨padding-left: 3px;¨ onclick =¨{enumNameSpaceTs.ArbolDeMenu}.OpcionSeleccionada('{idHtml}','{funcion.VistaMvc.Controlador}','{funcion.VistaMvc.Accion}','{funcion.Parametros}', event)¨ />{Environment.NewLine}" +
            $@"  </a>" +
            $@"</li>{Environment.NewLine}";

            return opcionHtml.Replace("¨", "\""); ;
        }

        private static string RenderAccesoRegistro(enumNegocio negocio, int id, string referencia, string nombre, string icono, string url)
        {
            //window.location.href='{url}'
            var idHtml = $"{negocio}-{id}";
            var opcionHtml =
            $@"<li  title=¨{negocio.Singular()}: {nombre}¨>{Environment.NewLine}" +
            $@"  <a style=¨display: flex; padding-top: 2px;padding-bottom: 2px;¨>{Environment.NewLine}" +
            $@"    <img src=¨/images/menu/{icono}¨ style=¨margin-top: 6px;margin-right: 0px; width: 20px; height: 20px;¨  alt=¨{referencia}¨/>" +
            $@"    <input id='{idHtml}' type='button' class='{enumCssArbolDeMenu.MenuOpcion.Render()}' value='{referencia}' style=¨padding-left: 3px;¨ onclick =¨{enumNameSpaceTs.ArbolDeMenu}.UrlSeleccionada('{url}', event)¨ />{Environment.NewLine}" +
            $@"  </a>" +
            $@"</li>{Environment.NewLine}";

            return opcionHtml.Replace("¨", "\""); ;
        }

        [Authorize]
        public IActionResult InicializarEntorno()
        {
            var r = new Resultado();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Contexto.Mapeador, HttpContext);

                if (!Contexto.SePuedeParametrizar())
                    GestorDeErrores.Emitir("Esta opción sólo se permite a parametrizadores");

                ServicioDeCaches.EliminarTodas();
                InicializarEntornoInternal(Contexto);
                ViewBag.Mensaje = "Maestros inicializados";
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                Contexto.RegistrarConEnvio(asunto: $"Error al {nameof(InicializarEntorno)}", error: GestorDeErrores.Detalle(e));
            }
            finally
            {
                ServicioDeCaches.EliminarTodas();
            }
            return VistaDelPanelDeControl(Contexto);
        }

        internal static void InicializarEntornoInternal(ContextoSe contexto)
        {
            InzNegocios.DefinirNegocios(contexto);
            InzVistas.DefinirVistas(contexto);
            InzMenus.DefinirMenus(contexto);
            global::Inicializador.SistemaDocumental.InzArchivadores.DefinirArchivadores(contexto);
            InzRolesFuncionales.DefinirRoles(contexto);
            InzMaestrosTecnicos.AccionesMt(contexto);
            InzTrabajos.SometerTrabajos(contexto);
        }

        [HttpPost]
        public JsonResult epGuardarMenuAccedido(int idUsuario)
        {
            var r = new Resultado();
            Contexto.IniciarTraza(GetType().Name + "_" + nameof(epGuardarMenuAccedido));
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);

                var body = ApiController.LeerBody(HttpContext);
                var usuario = Contexto.SeleccionarPorId<UsuarioDtm>(idUsuario);
                var idVista = body.parametros.LeerValor(ltrParametrosEp.IdVista, 0);
                var parametros = body.parametros.LeerValor(ltrParametrosEp.Parametros, "");
                List<ArbolDeMenuDto> menu = ((GestorDeArbolDeMenu)_GestorDeElementos).LeerArbolDeMenu(DatosDeConexion.Login);
                var funcion = parametros.IsNullOrEmpty()
                    ? menu.FirstOrDefault(opciones => opciones.IdVistaMvc == idVista && opciones.Parametros is null)
                    : menu.FirstOrDefault(opciones => opciones.IdVistaMvc == idVista && opciones.Parametros == parametros.ToString());
                if (funcion is not null)
                {
                    var opcionHtml = RenderAccionMenu(funcion);
                    var urlAccedida = body.parametros.LeerValor(ltrParametrosEp.urlAccedida, "");
                    GestorDeAccesosRecientes.GuardarMenuAccedido(Contexto, idMenu: funcion.Id, idVista, parametros, opcionHtml, urlAccedida);
                    r.Datos = null;
                }
                else
                {
                    r.Datos = null;
                }
                r.Consola = $"Opción de menú guardada correctamente";
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                ApiController.PrepararError(e, r, $"error al guardar la opción de menu accedida");
            }
            finally
            {
                Contexto.CerrarTraza();
            }
            return new JsonResult(r);
        }


        //END-POINT: Desde EntornoSe.ts
        public JsonResult epLeerFavoritos()
        {
            var r = new ResultadoHtml();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);
                var favoritos = ApiDeFavoritos.Leer(Contexto);
                r.Html = favoritos.Count == 0
                    ? "<li><a>No tiene elementos favoritos</a></li>"
                    : string.Join(Environment.NewLine, favoritos.Select(RenderFavorito));
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                ApiController.PrepararError(e, r, $"error al leer los favoritos");
            }
            return new JsonResult(r);
        }

        public JsonResult epEsFavorito(int idNegocio, int idElemento)
        {
            var r = new Resultado();
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);
                r.Datos = ApiDeFavoritos.EsFavorito(Contexto, NegociosDeSe.ToEnumerado(idNegocio), idElemento);
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                ApiController.PrepararError(e, r, $"error al comprobar si es un favorito");
            }
            return new JsonResult(r);
        }

        [HttpPost]
        public JsonResult epCambiarFavorito(int idNegocio, int idElemento, bool marcar)
        {
            var r = new Resultado();
            Contexto.IniciarTraza(GetType().Name + "_" + nameof(epCambiarFavorito));
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);
                var negocio = NegociosDeSe.ToEnumerado(idNegocio);
                if (marcar)
                    ApiDeFavoritos.Guardar(Contexto, negocio, idElemento);
                else
                    ApiDeFavoritos.Eliminar(Contexto, negocio, idElemento);
                r.Datos = marcar;
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                ApiController.PrepararError(e, r, $"error al {(marcar ? "marcar" : "desmarcar")} el favorito");
            }
            finally
            {
                Contexto.CerrarTraza();
            }
            return new JsonResult(r);
        }

        private static string RenderFavorito(ElementoFavorito favorito)
        {
            var referencia = WebUtility.HtmlEncode(favorito.Referencia);
            var hint = WebUtility.HtmlEncode($"{favorito.Negocio.Singular()}: {favorito.Nombre}");
            var idNegocio = NegociosDeSe.IdNegocio(favorito.Negocio);
            // el icono del negocio se convierte en una papelera al pasar el ratón por encima: al pulsarla se quita de los favoritos
            return
            $@"<li title=""{hint}"">" +
            $@"  <a style=""display: flex; padding-top: 2px;padding-bottom: 2px;"">" +
            $@"    <span class=""{enumCssFavoritos.Icono.Render()}"" title=""Quitar de favoritos"" id-negocio=""{idNegocio}"" id-elemento=""{favorito.IdElemento}"" onclick=""{enumNameSpaceTs.EntornoSe}.QuitarFavorito(this, event)"">" +
            $@"      <img class=""{enumCssFavoritos.IconoDelNegocio.Render()}"" src=""/images/menu/{favorito.Negocio.Icono()}"" alt=""{favorito.Negocio.Singular()}""/>" +
            $@"      <img class=""{enumCssFavoritos.IconoDePapelera.Render()}"" src=""/images/menu/papelera.svg"" alt=""Quitar de favoritos""/>" +
            $@"    </span>" +
            $@"    <input type=""button"" class=""{enumCssArbolDeMenu.MenuOpcion.Render()}"" value=""{referencia}"" style=""padding-left: 3px;"" onclick=""{enumNameSpaceTs.ArbolDeMenu}.UrlSeleccionada('{favorito.Url}', event)"" />" +
            $@"  </a>" +
            $@"</li>";
        }

        [HttpPost]
        public JsonResult epGuardarRegistroAccedido(int idUsuario)
        {
            var r = new Resultado();
            Contexto.IniciarTraza(GetType().Name + "_" + nameof(epGuardarRegistroAccedido));
            try
            {
                ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);

                var body = ApiController.LeerBody(HttpContext);
                var usuario = Contexto.SeleccionarPorId<UsuarioDtm>(idUsuario);
                var idVista = body.parametros.LeerValor(ltrParametrosEp.IdVista, 0);
                var urlAccedida = body.parametros.LeerValor(ltrParametrosEp.urlAccedida, "");
                var idElemento = body.parametros.LeerValor(ltrParametrosEp.idElemento, 0);
                var negocio = body.parametros.LeerValor(ltrParametrosEp.enumNegocio, enumNegocio.No_Definido);
                var esGenerica = urlAccedida.Contains(enumVistasNegocio.CrudDeEstados, StringComparison.CurrentCultureIgnoreCase) ||
                                 urlAccedida.Contains(enumVistasNegocio.CrudDeTransiciones, StringComparison.CurrentCultureIgnoreCase) ||
                                 urlAccedida.Contains(enumVistasNegocio.CrudDeAccionesDeTransicion, StringComparison.CurrentCultureIgnoreCase);
                if (negocio != enumNegocio.No_Definido && !esGenerica)
                {
                    var registro = negocio.LeerRegistro(Contexto, idElemento);
                    var referencia = ((IElementoDtm)registro).Referencia(Contexto);
                    var opcionHtml = RenderAccesoRegistro(negocio, idElemento, referencia, ((INombre)registro).Nombre, negocio.Icono(), urlAccedida);
                    GestorDeAccesosRecientes.GuardarRegistroAccedido(Contexto, $"{negocio}: {referencia}", idVista, registro.Id.ToString(), opcionHtml, urlAccedida);
                }
                r.Datos = null;
                r.Consola = $"Acceso a registro guardado correctamente";
                r.Estado = enumEstadoPeticion.Ok;
            }
            catch (Exception e)
            {
                ApiController.PrepararError(e, r, $"error al guardar el acceso al registro");
            }
            finally
            {
                Contexto.CerrarTraza();
            }
            return new JsonResult(r);
        }
    }
}
