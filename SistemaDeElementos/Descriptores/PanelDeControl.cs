using GestorDeElementos;
using GestorDeElementos.Extensores;
using GestoresDeNegocio.Entorno;
using GestoresDeNegocio.Negocio;
using ModeloDeDto.Entorno;
using MVCSistemaDeElementos.Controllers;
using ServicioDeDatos;
using ServicioDeDatos.Entorno;
using ServicioDeDatos.Negocio;
using ServicioDeDatos.Seguridad;
using System;
using System.Collections.Generic;
using System.Linq;
using Utilidades;
using UtilidadesParaIu;

namespace MVCSistemaDeElementos.Descriptores
{
    public static class ltrPanelDeControl
    {
        public const string UltimosMenusAccedidos = "[ultimosMenusAccedidos]";
        public const string IdUltimosMenusAccedidos = "ultimos-accesos-menu-1";
        public const string UltimosRegistros = "[ultimosMenusRegistros]";
        public const string IdUltimosRegistros = "ultimos-registros-menu-1";

    }

    public static class ltrPanelDeControlModales
    {
        public const string SubirCertificado = "subir-certificado";
        public const string MiUsuario = "mi-usuario";
        public const string CambiarPassword = "cambiar-password";
        public const string Ia = "ia";

    }

    public class PanelDeControl : ControlHtml
    {

        ContextoSe Contexto { get; }
        string CuerpoHtml { get; }

        public PanelDeControl(ContextoSe contexto, string id, string cuerpoHtml)
        : this(contexto, id)
        {
            CuerpoHtml = cuerpoHtml;
        }
        public PanelDeControl(ContextoSe contexto, string id)
        : base(null, id, "", "", "", null, resetearListaDeIds: true)
        {
            Contexto = contexto;
        }

        public override string RenderControl()
        {
            return RenderPagina(Contexto, CuerpoHtml.IsNullOrEmpty() ? RenderCuerpo() : CuerpoHtml);
        }

        public string RenderModalMiUsuario()
        {
            var idHtml = $"modal-{ltrPanelDeControlModales.MiUsuario}";
            var eventos = $"Crud.{enumGestorDeEventos.EventosModalDeEdicion}";
            Dictionary<string, object> otros = new Dictionary<string, object>();

            otros[EventosModal.TrasAbrir] = $"javascript: {enumNameSpaceTs.ApiDePassword}.{enumFunctionTs.InicializarModalMiUsuario}('{idHtml}')";
            var htmlModal = RenderizarModal(enumTipoDeModal.ModalMiUsuario,
                idHtml: idHtml
                , controlador: nameof(UsuariosController)
                , tituloH2: "Datos del usuario"
                , cuerpo: DescriptorDeEdicion<MiUsuarioDto>.RenderContenedorDeEdicionCuerpo(this, typeof(MiUsuarioDto), idHtml, nameof(UsuariosController), null, null)
                , idOpcion: $"{idHtml}-modificar"
                , opcion: "Modificar"
                , accion: $"Javascript: {enumNameSpaceTs.ApiDePassword}.{enumFunctionTs.CambiarDatosUsuario}('{idHtml}')"
                , cerrar: $"{eventos}('{eventosDeEdicion.CerrarModal}','{idHtml}')"
                , navegador: ""
                , claseBoton: enumCssOpcionMenu.DeElemento
                , permisosNecesarios: enumModoDeAccesoDeDatos.Consultor
                , otrosAtributos: otros);

            return htmlModal;
        }

        public string RenderModalCambiarPassword()
        {
            var idHtml = $"modal-{ltrPanelDeControlModales.CambiarPassword}";
            var eventos = $"Crud.{enumGestorDeEventos.EventosModalDeEdicion}";
            Dictionary<string, object> otros = new Dictionary<string, object>();

            otros[EventosModal.TrasAbrir] = $"javascript: {enumNameSpaceTs.ApiDePassword}.{enumFunctionTs.InicializarModalCambiarPassword}('{idHtml}')";
            var htmlModal = RenderizarModal(enumTipoDeModal.ModalCambiarPassword,
                idHtml: idHtml
                , controlador: nameof(UsuariosController)
                , tituloH2: "Cambiar la password"
                , cuerpo: DescriptorDeEdicion<CambiarPasswordDto>.RenderContenedorDeEdicionCuerpo(this, typeof(CambiarPasswordDto), idHtml, nameof(UsuariosController), null, null)
                , idOpcion: $"{idHtml}-cambiar"
                , opcion: "Cambiar"
                , accion: $"Javascript: {enumNameSpaceTs.ApiDePassword}.{enumFunctionTs.CambiarPassword}('{idHtml}')"
                , cerrar: $"{eventos}('{eventosDeEdicion.CerrarModal}','{idHtml}')"
                , navegador: ""
                , claseBoton: enumCssOpcionMenu.DeElemento
                , permisosNecesarios: enumModoDeAccesoDeDatos.Consultor
                , otrosAtributos: otros);

            return htmlModal;
        }

        public string RenderModalSubirCertificado()
        {
            var idHtml = $"modal-{ltrPanelDeControlModales.SubirCertificado}";
            var eventos = $"{enumNameSpaceTs.Crud}.{enumGestorDeEventos.EventosModalDeEdicion}";

            Dictionary<string, object> otros = new Dictionary<string, object>();
            otros[EventosModal.TrasAbrir] = $"javascript: {enumNameSpaceTs.ApiDeCertificados}.{enumFunctionTs.InicializarModalMiCertificado}('{idHtml}')";
            var htmlModal = RenderizarModal(enumTipoDeModal.ModalMiCertificado,
                idHtml: idHtml
                , controlador: nameof(UsuariosController)
                , tituloH2: "Subir mi certificado"
                , cuerpo: DescriptorDeEdicion<MiCertificadoDto>.RenderContenedorDeEdicionCuerpo(this, typeof(MiCertificadoDto), idHtml, nameof(UsuariosController), null, null)
                , idOpcion: $"{idHtml}-subir"
                , opcion: "Subir"
                , accion: $"Javascript: {enumNameSpaceTs.ApiDeCertificados}.{enumFunctionTs.SubirMiCertificado}('{idHtml}')"
                , cerrar: $"{eventos}('{eventosDeEdicion.CerrarModal}','{idHtml}')"
                , navegador: ""
                , claseBoton: enumCssOpcionMenu.DeElemento
                , permisosNecesarios: enumModoDeAccesoDeDatos.Consultor
                , otrosAtributos: otros);

            return htmlModal;
        }

        public string RenderModalIa()
        {
            var htmlModal = $"modal-{ltrPanelDeControlModales.Ia}";

            return htmlModal;
        }

        public static string RenderPagina(ContextoSe contexto, string cuerpo, string claseAdicional = null)
        {
            var paginaDeConsulta = claseAdicional == enumCssCuerpo.CuerpoSoloConsulta.Render();
            var pagina = $@"
            <div class='{enumCssPanelDeControl.Pagina.Render()}'>
                  <div id='cabecera-de-pagina' class='{enumCssPanelDeControl.Cabecera.Render()}'>
                    {(paginaDeConsulta ? RenderCabeceraDeConsulta(contexto) : RenderCabeceraDePagina(contexto))}
                  </div>
                  <div id='cuerpo-de-pagina'  class='{enumCssCuerpo.Cuerpo.Render()}{(claseAdicional.IsNullOrEmpty() ? "" : $" {claseAdicional}")}'>
                    {cuerpo}
                  </div>
                  <div id = 'pie-de-pagina' class='{enumCssPanelDeControl.Pie.Render()}'>                     
                    {RenderPieDePagina(contexto)}
                  </div>
            </div>

            <div id='CapaDeBloqueo' class='{enumCssPanelDeControl.SinCapaDeBloqueo.Render()}'>
               <span id=""TextoContador""></span>
            </div>
            ";
            return pagina;
        }

        private static string RenderCabeceraDePagina(ContextoSe contexto)
        {
            var cabeceraDePagina = $@"
             <div class='{enumCssPanelDeControl.CabeceraMenu.Render()}'>

                <img id='id-chincheta-menu'
                    src='/images/menu/chincheta.svg' alt='fijar menú' title='fijar el menú'
                    class='{enumCssPanelDeControl.ChinchetaMenu.Render()}'
                    onclick='ArbolDeMenu.AlternarChincheta()' />

               <img id ='id-menu'
                    src='/images/menu/bars-solid.svg' alt='desplegar menú' 
                    class='{enumCssPanelDeControl.BotonDeMenu.Render()} {enumCssPanelDeControl.Icono.Render()}'
                    modal-menu='id-modal-menu'
                    onclick='ArbolDeMenu.MostrarMenu()'
                    menu-abierto='false' />  

                <input id='id-producto' type='text' value='Sistema de elementos'
                    onclick='ArbolDeMenu.MostrarMenu()'
                    readonly />
                <input id='id-producto-corto' type='text' value='SE10'
                    onclick='ArbolDeMenu.MostrarMenu()'
                    readonly />
            </div>
            <div class='{enumCssPanelDeControl.CabeceraSeparador.Render()}'></div>
            <!-- Button Container: Favoritos & About -->
            <div class='{enumCssPanelDeControl.ContenedorMenuDerecho.Render()}'>
                <!-- Mis filtros Button -->
                {MenuDeMisFiltros(contexto)}
                <!-- Elementos favoritos Button -->
                {MenuDeElementosFavoritos()}
                <!-- Ultimos registros Button -->
                {MenuDeUltimosRegistros(contexto)}
                <!-- Ultimos accesos Button -->
                {MenuDeUltimosAccesos(contexto)}
                <!-- Favoritos Button -->
                {MenuDeFavoritos(contexto)}
                <!-- About Button with Menu -->
                {MenuDeAbout(contexto)}
            </div> 
            ";

            return cabeceraDePagina;
        }

        private static string RenderCabeceraDeConsulta(ContextoSe contexto)
        {
            var cabeceraDePagina = $@"
             <div class='{enumCssPanelDeControl.CabeceraMenu.Render()}'>
               <img id ='id-menu'
                    src='/images/menu/bars-solid.svg' alt='desplegar menú' 
                    class='{enumCssPanelDeControl.BotonDeMenu.Render()} {enumCssPanelDeControl.Icono.Render()}'
                    modal-menu='id-modal-menu'
                    menu-abierto='false' />    

                <input id='id-producto' type='text' value='Sistema de elementos'
                       readonly />
                <input id='id-producto-corto' type='text' value='SE10'
                       readonly />
            </div>
            <div class='{enumCssPanelDeControl.CabeceraSeparador.Render()}'></div>
            <div class='{enumCssPanelDeControl.ContenedorMenuDerecho.Render()}'>
            </div> 
            ";

            return cabeceraDePagina;
        }

        private static string MenuDeUltimosRegistros(ContextoSe contexto)
        {
            var menu = CabeceraDeMenu(id: "opcion-registros", clase: enumCssPanelDeControl.BotonUltimosRegistros.Render(), onclick: "EntornoSe.MostarUltimosRegistros()", imagen: "UltimosRegistros.png", ayuda: "últimos registros") +
                 $@"<div id='contenedor-menu-ultimos-registros'  class='{enumCssPanelDeControl.MenuOculto.Render()} {enumCssPanelDeControl.MenuUltimosRegistros.Render()}' >     
                      {ltrPanelDeControl.UltimosRegistros}            
                    </div>";


            var registros = GestorDeAccesosRecientes.LeerAccesosRecientes(contexto, enumClaseDeAcceso.Registros);
            var opciones = $@"<ul id='{ltrPanelDeControl.IdUltimosRegistros}'>
                                  {string.Join(Environment.NewLine, registros.Select(accesos => accesos.OpcionHtml))}
                              </ul>";

            menu = menu.Replace(ltrPanelDeControl.UltimosRegistros, opciones);

            return menu;
        }

        private static string MenuDeMisFiltros(ContextoSe contexto)
        {
            var misfiltros = GestorDePlantillasDeFiltrado.LeerFiltrosDeUsuario(contexto).OrderBy(f => f.Negocio);
            var negocios = misfiltros.Select(f => f.Negocio).Distinct().ToList();
            var li = string.Empty;
            foreach (var negocio in negocios)
            {
                var icono = misfiltros.First(f => f.Negocio == negocio).Enumerado.Icono();
                li = li + $"<li class='{enumCssPanelDeControl.OpcionMisFiltros.Render()}' title='filtros definidos para: {negocio}'>" +
                              $"<a href='#' class='{enumCssFavoritos.OpcionEnlace.Render()}'>" +
                                $"<img src='/images/menu/{icono}' class='{enumCssFavoritos.OpcionImagen.Render()}' alt='{negocio}'/>" +
                                negocio +
                              "</a>" +
                              $"<ul class='{enumCssPanelDeControl.SubmenuMisFiltros.Render()}'>" +
                                "[filtrosPorNegocio]" +
                              "</ul>" +
                           "</li>";

                var innerHtml = string.Empty;
                foreach (var filtro in misfiltros.Where(f => f.Negocio == negocio))
                {
                    innerHtml += RenderFiltro(filtro);
                }

                li = li.Replace("[filtrosPorNegocio]", innerHtml);
            }
            var menu = CabeceraDeMenu(id: "opcion-mis-filtros", clase: enumCssPanelDeControl.BotonMisFiltros.Render(), onclick: $"{enumNameSpaceTs.EntornoSe}.{enumFunctionTs.MostarMisFiltros}()", imagen: "MisFiltros.png", ayuda: "mis filtros") +
                $@"                   <div id='contenedor-menu-misfiltros' class='{enumCssPanelDeControl.MenuOculto.Render()} {enumCssPanelDeControl.MenuMisFiltros.Render()}' >
                                      <ul id='misfiltros-menu-1'>
                                       {li}
                                      </ul>
                               </div>";
            return menu;
        }

        // la lista se pide al desplegar el menú (ver EntornoSe.MostrarElementosFavoritos): la página se cachea por usuario y aquí quedaría anticuada
        private static string MenuDeElementosFavoritos() =>
            CabeceraDeMenu(id: "opcion-elementos-favoritos", clase: enumCssPanelDeControl.BotonUltimosRegistros.Render(), onclick: $"{enumNameSpaceTs.EntornoSe}.{enumFunctionTs.MostrarElementosFavoritos}()", imagen: "MisFavoritos.svg", ayuda: "elementos favoritos") +
            $@"<div id='contenedor-menu-elementos-favoritos' class='{enumCssPanelDeControl.MenuOculto.Render()} {enumCssPanelDeControl.MenuUltimosRegistros.Render()}'>
                 <ul id='elementos-favoritos-menu-1'></ul>
              </div>";

        private static string RenderFiltro(MisFiltros filtro)
        {
            //window.location.href='{url}'
            var idHtml = $"{filtro.Enumerado}-{filtro.Id}";
            var opcionHtml =
            $@"<li  title=¨{filtro.Enumerado.Singular()}: {filtro.Nombre}¨>{Environment.NewLine}" +
            $@"  <a>{Environment.NewLine}" +
            $@"    <input id='{idHtml}' type='button' class='{enumCssArbolDeMenu.MenuOpcion.Render()}' value='{filtro.Nombre}' " +
            $@"     onclick=¨{enumNameSpaceTs.EntornoSe}.{enumFunctionTs.AbrirVista}('{filtro.Url.Split('/')[0]}', '{filtro.Url.Split('/')[1]}', 'MiFiltro={filtro.Id}',event)¨ />{Environment.NewLine}" +
            $@"  </a>" +
            $@"</li>{Environment.NewLine}";

            return opcionHtml.Replace("¨", "\""); ;
        }

        private static string MenuDeAbout(ContextoSe contexto)
        {
            var iaUsada = ExtensorDeUsuarios.IaUsada(contexto);
            var ias = VariableDeMenu.Ias();
            var iasOpciones = "";
            foreach (var ia in ias)
            {
                var clase = enumCssMenuFlotante.IaDisponible.Render();
                if (iaUsada.Enumerado == ia.Enumerado)
                {
                    clase = clase + " " + enumCssMenuFlotante.IaSeleccionada.Render();
                }

                iasOpciones += CrearOpcion(ia.Nombre, $"{enumNameSpaceTs.EntornoSe}.{enumFunctionTs.SeleccionarIa}(this)", "Seleccione la IA que desea usar", nombre: ia.Enumerado.ToString(), claseHref: clase);
            }

            iasOpciones =
                "<li class='{enumCssPanelDeControl.OpcionIa.Render()}' title='Seleccione la IA que desea usar'>" +
                   "<a href='#'>IA</a>" +
                   "<ul class='{enumCssPanelDeControl.SubmenuIa.Render()}'>" +
                      iasOpciones +
                   "</ul>" +
                "</li>";

            // Opción DashBoard: icono papelera via CSS (igual que el resto del menú)
            var opcionDashboard =
                $"<li class='{enumCssPanelDeControl.OpcionResetearDashboard.Render()}' title='Resetear el panel de control'>" +
                $"<a href='#' onclick='{enumNameSpaceTs.PanelDeControl}.{enumFunctionTs.ResetearDashBoard}(); return false'>" +
                "DashBoard" +
                "</a>" +
                "</li>";

            var menu = CabeceraDeMenu(id: "opcion-about", clase: enumCssPanelDeControl.BotonAbout.Render(), onclick: $"{enumNameSpaceTs.EntornoSe}.{enumFunctionTs.MostarOcultarAbout}()", imagen: "About.png", ayuda: "información y cerrar") +
                $@"                <div id='contenedor-menu-about' class='{enumCssPanelDeControl.MenuOculto.Render()} {enumCssPanelDeControl.MenuAbout.Render()}' >
                                    <ul id='about-menu-1'>
                                       {opcionDashboard}
                                       {iasOpciones}
                                        <hr>
                                       {CrearOpcion("Veri*fatu", $"{enumNameSpaceTs.EntornoSe}.{enumFunctionTs.DescargarDeclaracionResponsable}()", "Descargar declaración responsable", claseLi: enumCssPanelDeControl.OpcionVerifactu.Render())}
                                       {CrearOpcion("Logout", $"{enumNameSpaceTs.EntornoSe}.{enumFunctionTs.Logout}()", "Cerrar sesión", claseLi: enumCssPanelDeControl.OpcionLogout.Render())}
                                   </ul>
                               </div>";
            return menu;
        }

        private static string MenuDeUltimosAccesos(ContextoSe contexto)
        {
            var menu = CabeceraDeMenu(id: "opcion-ultimos", clase: enumCssPanelDeControl.BotonUltimosAccesos.Render(), onclick: "EntornoSe.MostarUltimosAccesos()", imagen: "UltimosAccesos3.png", ayuda: "últimos accesos") +
                 $@"<div id='contenedor-menu-ultimos-accesos'  class='{enumCssPanelDeControl.MenuOculto.Render()} {enumCssPanelDeControl.MenuUltimosAccesos.Render()}' >     
                      {ltrPanelDeControl.UltimosMenusAccedidos}            
                    </div>";


            var accesos = GestorDeAccesosRecientes.LeerAccesosRecientes(contexto, enumClaseDeAcceso.Menu);
            var opciones = $@"<ul id='{ltrPanelDeControl.IdUltimosMenusAccedidos}'>
                                  {string.Join(Environment.NewLine, accesos.Select(accesos => accesos.OpcionHtml))}
                              </ul>";

            menu = menu.Replace(ltrPanelDeControl.UltimosMenusAccedidos, opciones);

            return menu;
        }

        private static string MenuDeFavoritos(ContextoSe contexto)
        {
            var buzones = ExtensorDeSociedades.PermisosDeBuzones(contexto);
            var menuDeBuzones = ApiDePermisos.TieneAlgunPermiso(contexto, buzones)
                ? CrearOpcion(opcion: "Correo de entrada", evento: "EntornoSe.MiCorreo()", "Acceder al correo del sistema", imagen: "Correo.svg") : "";

            bool? hayFichada = ExtensorDeTrabajadores.HayFichadas(contexto);

            var menuDeFichada = hayFichada is not null
                ? (bool)hayFichada
                ? CrearOpcion(opcion: "Fichar salida", evento: "EntornoSe.Fichar()", "Fichar la salida", imagen: "Agenda_1.svg")
                : CrearOpcion(opcion: "Fichar entrada", evento: "EntornoSe.Fichar()", "Fichar la entrada", imagen: "Agenda_1.svg")
                : "";

            var url = ApiDeArchivos.SolicitarDescargarArchivo(enumNegocio.Usuario, contexto.Usuario.Id, contexto.Usuario.IdArchivo.Entero());
            var menu = CabeceraDeMenu(id: "opcion-favoritos", clase: enumCssPanelDeControl.BotonFavoritos.Render(), onclick: "EntornoSe.MostarOcultarFavoritos()", imagen: "Favoritos.png", ayuda: "mis datos") +
                $@"<div id='contenedor-menu-favoritos'  class='{enumCssPanelDeControl.MenuOculto.Render()} {enumCssPanelDeControl.MenuFavoritos.Render()}' >
                        <ul id='favoritos-menu-1'>
                           {CrearOpcion($"Datos de {contexto.Usuario.Nombre}", "EntornoSe.MiUsuario()", "Cambiar datos del usuario", imagen: url)}
                           {CrearOpcion("Cambiar contraseña", "EntornoSe.CambiarPassword()", "Cambiar mi contraseña en el SE", imagen: "Candado.svg")}
                           {menuDeBuzones}
                           {CrearOpcion("Mi certificado", "EntornoSe.SubirCertificado()", "Subir mi certificado personal para firmar documentos", imagen: "Certificado.svg")}
                           {CrearOpcion("Mi calendario", "EntornoSe.MiCalendario()", "Ver mi agenda", imagen: "Agenda.svg")}
                           {menuDeFichada}
                       </ul>
                   </div>";
            return menu;

            //{ CrearOpcion("Preguntar", "EntornoSe.AbrirModalIa()", "Conversar con la Ia")}
        }
        private static string CabeceraDeMenu(string id, string clase, string onclick, string imagen, string ayuda)
        {
            return $@"<button id='{id}' class='{clase}' onclick='{onclick}' title='{ayuda}'>
                         <img src='/images/{imagen}' alt='Favoritos' style='width:32px;height:32px;' />
                     </button>";
        }

        private static string CrearOpcion(string opcion, string evento, string ayuda, string claseLi = "", string claseHref = "", string nombre = "", string imagen = "")
        {
            var esDescarga = imagen.StartsWith($"/{enumControladoresSistemaDocumental.Archivos}/{enumAccionesSistemaDocumental.epDescargarThumsnail}");

            var img = imagen.IsNullOrEmpty() ? "" : $"<img src= {(esDescarga ? imagen : $"'/images/menu/{imagen}'")} class='{enumCssFavoritos.OpcionImagen.Render()}' alt='{opcion}'>";
            var claseEnlace = imagen.IsNullOrEmpty() ? "" : "class='{enumCssFavoritos.OpcionEnlace.Render()}' ";
            return $@"<li {(nombre.IsNullOrEmpty()
                ? ""
                : $"name='{nombre}' ")}{(claseLi.IsNullOrEmpty() ? ""
                                         : $"class='{claseLi}' ")}title='{ayuda}'><a href='#' {claseEnlace}onclick='{evento}; return false' {(claseHref.IsNullOrEmpty() ? ""
                                         : $"class='{claseHref}' ")}>{img}{opcion}</a></li>";
        }

        private static string RenderPieDePagina(ContextoSe contexto)
        {
            var piePagina = $@"
            <div class='{enumCssPanelDeControl.PieMensaje.Render()}'>
                <div class='{enumCssPanelDeControl.PieMensajeHistorial.Render()}'>
                    <img id='id-abrir-historial'
                         src='/images/menu/bars-solid.svg'
                         class='{enumCssPanelDeControl.BotonDeMenu.Render()} {enumCssPanelDeControl.Icono.Render()}'
                         modal-menu='id-modal-historial'
                         onclick='MensajesSe.MostrarMensajes()'
                         historial-abierto='false' />
                </div>
                <div class='{enumCssPanelDeControl.PieMensajeContenedor.Render()}'>
                    <input id='Mensaje' readonly value='' />
                </div>
                <div class='{enumCssPanelDeControl.PieMensajeBorrado.Render()}'>
                    <img id='id-borrar-mensaje'
                         src='/images/menu/papelera.svg'
                         style='width:32px; height:22px; '
                         class='{enumCssPanelDeControl.BotonDeMenu.Render()}'
                         onclick='MensajesSe.Sacar()' />
                </div>
                <div class='{enumCssPanelDeControl.PieMensajeAyuda.Render()}'>
                    <img id='id-manual-de-la-vista'
                         src='/images/menu/ayuda.svg'
                         style='width:32px; height:22px; '
                         class='{enumCssPanelDeControl.BotonDeMenu.Render()}'
                         title='Manual de esta vista'
                         onclick='ApiDeArchivos.MostrarManualDeLaVista()' />
                </div>
            </div>
            <div class='{enumCssPanelDeControl.PieConexion.Render()}'>
                <div class='{enumCssPanelDeControl.PieConexionDatos.Render()}'>
                    <input id='i-pie-conexion-datos' readonly value='{contexto.DatosDeConexion.ServidorWeb} - {contexto.DatosDeConexion.ServidorBd}.{contexto.DatosDeConexion.Bd}' />
                </div>
                <div class='{enumCssPanelDeControl.PieConexionUsuario.Render()}'>
                    <input id='i-pie-conexion-usuario' readonly value='Version:{contexto.DatosDeConexion.Version} - Usuario: {contexto.DatosDeConexion.Login}' />
                </div>
            </div>
            ";

            return piePagina;
        }

        private static string RenderCuerpo()
        {
            return $@"
            <div id='panel-graficas' class='{enumCssPanelDeControl.PanelDeGraficas.Render()}'></div>
            <script>
                window.addEventListener('load', function() {{ PanelDeControl.Inicializar(); }});
            </script>";
        }
    }
}
