
namespace EntornoSe {

    export let Historial: HistorialSe.HistorialDeNavegacion = undefined;

    export function IniciarEntorno() {
        AjustarDivs();
        ArbolDeMenu.InicializarChincheta();


        let estaElModuloCargado = typeof Crud !== 'undefined';
        if (estaElModuloCargado && Definido(Crud.Consultor))
            return;

        if (!Registro.HayUsuarioDeConexion())
            Registro.RegistrarUsuarioDeConexion(this)
                .then((usuarioConectado: Registro.UsuarioDeConexion) => {
                    ArbolDeMenu.SolicitarArbolDeMenu('id-contenedor-menu');
                }
                )
                .catch(() => {
                    MensajesSe.Apilar(MensajesSe.enumTipoMensaje.error, "Error al leer el usuario de conexión");
                });
        else
            ArbolDeMenu.SolicitarArbolDeMenu('id-contenedor-menu');
    }

    export function AjustarDivs() {
        let { modalMenu, estadoMenu }: { modalMenu: HTMLDivElement; estadoMenu: HTMLElement; } = ArbolDeMenu.ObtenerDatosMenu();
        if (Definido(estadoMenu) && estadoMenu.getAttribute(atMenu.abierto) === literal.true)
            modalMenu.style.height = `${AlturaDelMenu().toString()}px`;

        if (Definido(Crud.crudMnt)) {
            if (Crud.crudMnt.EsCrud) {
                // Crud.crudMnt.PosicionarGrid();
            }
            if (Crud.crudMnt.ModoTrabajo === enumModoTrabajo.creando) {

            }
        }
    }

    export function AjustarModalesAbiertas(): void {

    }


    export function InicializarHistorial() {
        Historial = new HistorialSe.HistorialDeNavegacion();
    }

    export function PushRestrictores(paginaDestino: string, datos: Tipos.Restrictor[]): void {
        let estadoPaginaDestino: HistorialSe.EstadoPagina = EntornoSe.Historial.ObtenerEstado(paginaDestino);
        estadoPaginaDestino.Agregar(ltrClaveDeEstado.restrictoresDeUnPost, datos);
        estadoPaginaDestino.Guardar();
    }

    export function PushPaginaOrigen(paginaDestino: string, paginaOrigen: string): void {
        let estadoPaginaDestino: HistorialSe.EstadoPagina = EntornoSe.Historial.ObtenerEstado(paginaDestino);
        estadoPaginaDestino.Agregar(ltrClaveDeEstado.paginaOrigen, paginaOrigen);
        estadoPaginaDestino.Guardar();
    }

    export function AbrirPestana(url: string, validar: boolean = true): Promise<void> {
        return new Promise<void>((resolve, reject) => {
            if (validar && !Registro.UrlValidada(url)) {
                validarUrl(url)
                    .then(() => {
                        window.open(url, '_blank');
                        resolve();
                    })
                    .catch((error) => {
                        alert(error.message);
                        reject(error);
                    });
            }
            else {
                window.open(url, '_blank', 'noopener,noreferrer');
                resolve();
            }
        });
    }

    export function DescargarArchivo(url) {
        fetch(url)
            .then(response => response.blob())
            .then(blob => {
                const a = document.createElement('a');
                const url = window.URL.createObjectURL(blob);
                a.href = url;
                a.download = 'archivo_descargado'; // Puedes ajustar el nombre del archivo si es necesario
                document.body.appendChild(a);
                a.click();
                window.URL.revokeObjectURL(url);
                document.body.removeChild(a);
            })
            .catch(error => console.error('Error al descargar el archivo:', error));
    }

    export async function NavegarAUrl(url) {
        if (!Registro.UrlValidada(url))
            try {
                await validarUrl(url);
            }
            catch (error) {
                alert(error.message);
                return;
            }
        window.location.href = url;
    }

    export function NuevaVentana(url: string, width: number, height: number) {
        window.open(url, '_blank', `width=${width},height=${height}`);
    }

    async function validarUrl(url: string) {
        PonerCapa();
        try {
            if (url.includes('/Crud')) {
                const response = await fetch(url, { method: 'GET' });

                if (!response.ok || response.status !== 200) {
                    let errorMessage = `Página '${url}' no disponible`;

                    if (response.status === 900) {
                        errorMessage = `Modulo no activo`;
                    } else if (response.status === 404) {
                        errorMessage = `Recurso no encontrado: '${url}'`;
                    } else if (response.status === 500) {
                        errorMessage = `Error interno del servidor al acceder a '${url}'`;
                    }

                    throw new Error(errorMessage);
                }
            }
            Registro.UrlValida(url);
        }
        catch (error) {
            MensajesSe.Error("validarUrl", error);
        }
        finally {
            QuitarCapa();
        }
    }

    export function Sumit(form: HTMLFormElement) {
        form.submit();
    }

    export function Llamador(): string {
        var callerName;
        try { throw new Error(); }
        catch (e) {
            var re = /(\w+)@|at (\w+) \(/g, st = e.stack, m;
            re.exec(st), m = re.exec(st);
            callerName = m[1] || m[2];
        }
        return callerName;
    };

    function ContenedoresDeMenus() {
        let menuUltimosRegistros: HTMLDivElement = document.getElementById('contenedor-menu-ultimos-registros') as HTMLDivElement;
        let menuUltimosAccesos: HTMLDivElement = document.getElementById('contenedor-menu-ultimos-accesos') as HTMLDivElement;
        let menuFavoritos: HTMLDivElement = document.getElementById('contenedor-menu-favoritos') as HTMLDivElement;
        let menuAbout: HTMLDivElement = document.getElementById('contenedor-menu-about') as HTMLDivElement;
        let menuMisFiltros: HTMLDivElement = document.getElementById('contenedor-menu-misfiltros') as HTMLDivElement;
        return { menuUltimosAccesos, menuFavoritos, menuAbout, menuUltimosRegistros, menuMisFiltros };
    }

    function cerrarMenusFlotantes() {

        ocultarElementosFavoritos();

        let estaElModuloCargado = typeof Crud !== 'undefined';
        if (estaElModuloCargado && Definido(Crud.crudMnt)) {
            if (Crud.crudMnt.EstoyEditandoConsultando) {
                ApiDeMenuFlotante.CerrarMf(Crud.crudMnt.crudDeEdicion.PanelDeEditar);
            }
            else if (Crud.crudMnt.EstoyEnMantenimiento) {
                ApiDeMenuFlotante.CerrarMf(Crud.crudMnt.ContenedorDeLosMenusDelCrud);
            }
            else if (Crud.crudMnt.ModoTrabajo === enumModoTrabajo.historial) {
                ApiDeMenuFlotante.CerrarMf(Crud.crudMnt.crudHistorial.PanelDeHistorial);
            }
            else if (Crud.crudMnt.EstoyCreando) {
                ApiDeMenuFlotante.CerrarMf(Crud.crudMnt.crudDeCreacion.PanelDeCrear);
            }
        }
    }
    function ocultarElementosFavoritos() {
        const menu = document.getElementById('contenedor-menu-elementos-favoritos') as HTMLDivElement;
        if (menu) ApiControl.IncluirCss(menu, ltrCss.PanelDeControl.Menu.Oculto);
    }

    function urlDeFavoritos(accion: string, parametros: Record<string, string> = {}): string {
        return `/${ltrControladores.Entorno.ArbolDeMenu}/${accion}?${new URLSearchParams(parametros)}`;
    }

    async function pedirFavoritos(url: string, method: string = 'GET'): Promise<any> {
        const response = await fetch(url, { method: method });
        if (!response.ok)
            throw new Error(`Error HTTP: ${response.status} - ${response.statusText}`);

        const resultado = await response.json();
        if (resultado['estado'] !== 'Ok')
            throw new Error(resultado['mensaje']);
        return resultado;
    }

    export async function MostrarElementosFavoritos(): Promise<void> {
        const menu = document.getElementById('contenedor-menu-elementos-favoritos') as HTMLDivElement;
        const abrir = menu.classList.contains(ltrCss.PanelDeControl.Menu.Oculto);
        ArbolDeMenu.CerrarMenu();
        cerrarMenusFlotantes();
        OcultarMenusRapidos();
        if (!abrir) return;

        try {
            const resultado = await pedirFavoritos(urlDeFavoritos(Ajax.EndPoint.Entorno.ArbolMenu.LeerFavoritos));
            document.getElementById('elementos-favoritos-menu-1').innerHTML = resultado['html'];
            ApiControl.ExcluirCss(menu, ltrCss.PanelDeControl.Menu.Oculto);
        } catch (error) {
            MensajesSe.Error('MostrarElementosFavoritos', error.message);
        }
    }

    function pintarEstrella(boton: HTMLButtonElement, marcado: boolean) {
        boton.classList.toggle('es-favorito', marcado);
        boton.title = marcado ? 'Quitar de favoritos' : 'Marcar como favorito';
    }

    // estrella en la columna de selección del grid
    export function MarcarFilaComoFavorita(fila: HTMLDivElement, marcada: boolean): void {
        const celda = fila.querySelector(`[${atControl.propiedad}="${ltrMantenimiento.CheckDeSeleccion}"].div-td`) as HTMLDivElement;
        if (!celda) return;

        const estrella = celda.querySelector('img.estrella-de-favorito');
        if (marcada && !estrella) {
            const imagen = document.createElement('img');
            imagen.className = 'estrella-de-favorito';
            imagen.src = '/images/MisFavoritos.svg';
            imagen.title = 'Favorito';
            celda.append(imagen);
        }
        else if (!marcada && estrella)
            estrella.remove();
    }

    // al marcar o desmarcar en la edición, la fila del grid ya leída ha de reflejarlo sin volver a buscar
    function marcarFilasDelGrid(idElemento: string, marcada: boolean) {
        if (typeof Crud === 'undefined' || !Definido(Crud.crudMnt)) return;

        document.getElementById(Crud.crudMnt.IdGrid)?.querySelectorAll(`[${atControl.idDelElemento}="${idElemento}"]`)
            .forEach(fila => MarcarFilaComoFavorita(fila as HTMLDivElement, marcada));
    }

    // se llama cada vez que se carga un elemento en el panel de edición
    export async function PintarFavorito(panel: HTMLDivElement, idElemento: number): Promise<void> {
        const boton = panel.querySelector('button.boton-favorito') as HTMLButtonElement;
        if (!boton) return;

        boton.setAttribute('id-elemento', idElemento.toString());
        pintarEstrella(boton, false);
        try {
            const resultado = await pedirFavoritos(urlDeFavoritos(Ajax.EndPoint.Entorno.ArbolMenu.EsFavorito, { idNegocio: boton.getAttribute('id-negocio'), idElemento: idElemento.toString() }));
            // mientras llegaba la respuesta se ha podido pasar a otro elemento
            if (boton.getAttribute('id-elemento') === idElemento.toString())
                pintarEstrella(boton, resultado['datos'] === true);
        } catch (error) {
            MensajesSe.Error('PintarFavorito', error.message);
        }
    }

    export async function CambiarFavorito(boton: HTMLButtonElement): Promise<void> {
        const idElemento = boton.getAttribute('id-elemento');
        if (!idElemento || boton.disabled) return;

        const marcar = !boton.classList.contains('es-favorito');
        boton.disabled = true;
        try {
            await pedirFavoritos(urlDeFavoritos(Ajax.EndPoint.Entorno.ArbolMenu.CambiarFavorito, { idNegocio: boton.getAttribute('id-negocio'), idElemento: idElemento, marcar: marcar.toString() }), 'POST');
            if (boton.getAttribute('id-elemento') === idElemento)
                pintarEstrella(boton, marcar);
            marcarFilasDelGrid(idElemento, marcar);
            ocultarElementosFavoritos();
        } catch (error) {
            MensajesSe.Error('CambiarFavorito', error.message);
        } finally {
            boton.disabled = false;
        }
    }

    // papelera del menú de favoritos: quita el favorito del usuario, lo saca de la lista y refleja el cambio en la estrella del grid y de la edición
    export async function QuitarFavorito(icono: HTMLElement, evento: Event): Promise<void> {
        evento.stopPropagation();
        const idNegocio = icono.getAttribute('id-negocio');
        const idElemento = icono.getAttribute('id-elemento');
        try {
            await pedirFavoritos(urlDeFavoritos(Ajax.EndPoint.Entorno.ArbolMenu.CambiarFavorito, { idNegocio: idNegocio, idElemento: idElemento, marcar: 'false' }), 'POST');

            const lista = icono.closest('ul');
            icono.closest('li')?.remove();
            marcarFilasDelGrid(idElemento, false);
            document.querySelectorAll<HTMLButtonElement>(`button.boton-favorito[id-negocio="${idNegocio}"][id-elemento="${idElemento}"]`)
                .forEach(boton => pintarEstrella(boton, false));

            if (!lista || lista.children.length === 0)
                ocultarElementosFavoritos();
        } catch (error) {
            MensajesSe.Error('QuitarFavorito', error.message);
        }
    }

    export function MostarMisFiltros(): void {
        let { menuUltimosAccesos, menuFavoritos, menuAbout, menuUltimosRegistros, menuMisFiltros }:
            { menuUltimosAccesos: HTMLDivElement; menuFavoritos: HTMLDivElement; menuAbout: HTMLDivElement; menuUltimosRegistros: HTMLDivElement; menuMisFiltros: HTMLDivElement; }
            = ContenedoresDeMenus();
        ArbolDeMenu.CerrarMenu();
        cerrarMenusFlotantes();
        if (!menuMisFiltros.classList.contains(ltrCss.PanelDeControl.Menu.Oculto))
            ApiControl.IncluirCss(menuMisFiltros, ltrCss.PanelDeControl.Menu.Oculto);
        else {
            ApiControl.IncluirCss(menuUltimosAccesos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuFavoritos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuAbout, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuUltimosRegistros, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.ExcluirCss(menuMisFiltros, ltrCss.PanelDeControl.Menu.Oculto);
        }
    }


    export function MostarUltimosRegistros(): void {
        let { menuUltimosAccesos, menuFavoritos, menuAbout, menuUltimosRegistros, menuMisFiltros }:
            { menuUltimosAccesos: HTMLDivElement; menuFavoritos: HTMLDivElement; menuAbout: HTMLDivElement; menuUltimosRegistros: HTMLDivElement; menuMisFiltros: HTMLDivElement; }
            = ContenedoresDeMenus();
        ArbolDeMenu.CerrarMenu();
        cerrarMenusFlotantes();
        if (!menuUltimosRegistros.classList.contains(ltrCss.PanelDeControl.Menu.Oculto))
            ApiControl.IncluirCss(menuUltimosRegistros, ltrCss.PanelDeControl.Menu.Oculto);
        else {
            ApiControl.IncluirCss(menuUltimosAccesos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuFavoritos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuAbout, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuMisFiltros, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.ExcluirCss(menuUltimosRegistros, ltrCss.PanelDeControl.Menu.Oculto);
        }
    }

    export function MostarUltimosAccesos(): void {
        let { menuUltimosAccesos, menuFavoritos, menuAbout, menuUltimosRegistros, menuMisFiltros }:
            { menuUltimosAccesos: HTMLDivElement; menuFavoritos: HTMLDivElement; menuAbout: HTMLDivElement; menuUltimosRegistros: HTMLDivElement; menuMisFiltros: HTMLDivElement; }
            = ContenedoresDeMenus();
        ArbolDeMenu.CerrarMenu();
        cerrarMenusFlotantes();
        if (!menuUltimosAccesos.classList.contains(ltrCss.PanelDeControl.Menu.Oculto))
            ApiControl.IncluirCss(menuUltimosAccesos, ltrCss.PanelDeControl.Menu.Oculto);
        else {
            ApiControl.IncluirCss(menuFavoritos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuAbout, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuUltimosRegistros, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuMisFiltros, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.ExcluirCss(menuUltimosAccesos, ltrCss.PanelDeControl.Menu.Oculto);
        }
    }
    export function MostarOcultarFavoritos(): void {
        let { menuUltimosAccesos, menuFavoritos, menuAbout, menuUltimosRegistros, menuMisFiltros }:
            { menuUltimosAccesos: HTMLDivElement; menuFavoritos: HTMLDivElement; menuAbout: HTMLDivElement; menuUltimosRegistros: HTMLDivElement; menuMisFiltros: HTMLDivElement; }
            = ContenedoresDeMenus();
        ArbolDeMenu.CerrarMenu();
        cerrarMenusFlotantes();
        if (!menuFavoritos.classList.contains(ltrCss.PanelDeControl.Menu.Oculto))
            ApiControl.IncluirCss(menuFavoritos, ltrCss.PanelDeControl.Menu.Oculto);
        else {
            ApiControl.IncluirCss(menuAbout, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuUltimosRegistros, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuUltimosAccesos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuMisFiltros, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.ExcluirCss(menuFavoritos, ltrCss.PanelDeControl.Menu.Oculto);
        }
    }

    export async function SeleccionarIa(opcion: HTMLAnchorElement) {
        const liElemento = opcion.parentElement as HTMLLIElement;

        if (!liElemento) {
            console.error('No se pudo encontrar el elemento <li> padre.');
            return;
        }
        const iaSeleccionada = liElemento.getAttribute('name');

        const url = `/${ltrControladores.Entorno.Menus}/${Ajax.EndPoint.Entorno.Menu.SeleccionarIa}`;
        try {
            const response = await fetch(url, {
                method: 'POST',
                headers: {
                    'Content-Type': 'application/json',
                },
                body: ParametroIa(iaSeleccionada), // Envía los datos como JSON
                keepalive: true
            });

            // La propiedad 'ok' es verdadera si el estado HTTP está entre 200-299.
            if (!response.ok) {
                MensajesSe.Error('SeleccionarIa', `Error HTTP: ${response.status} - ${response.statusText}`);
                return; // Detiene la ejecución si hay un error HTTP.
            }

            // Lee el cuerpo de la respuesta como JSON para verificar si el servidor
            // procesó la petición correctamente (true) o hubo un error (false).
            const exito = await response.json();

            if (exito['estado'] === 'Ok') {
                // Actualiza el DOM solo si el servidor confirma que todo fue bien.
                const opcionesSeleccionadas = document.querySelectorAll('.' + ltrCss.ia.Seleccionada) as NodeListOf<HTMLAnchorElement>;
                opcionesSeleccionadas.forEach(elemento => {
                    ApiControl.ExcluirCss(elemento, ltrCss.ia.Seleccionada);
                });

                ApiControl.IncluirCss(opcion, ltrCss.ia.Seleccionada);
                OcultarMenusRapidos();

                let estaElModuloCargado = typeof Crud !== 'undefined';
                if (estaElModuloCargado && Definido(Crud.crudMnt) && Crud.crudMnt.ModoTrabajo === enumModoTrabajo.creando) {
                    const aElemento = liElemento.querySelector('a');
                    let nombreIaTexto = '';
                    if (aElemento) {
                        nombreIaTexto = aElemento.textContent;
                        nombreIaTexto = aElemento.textContent.trim();
                    }
                    Crud.crudMnt.crudDeCreacion.ResetearIa(nombreIaTexto);
                };

            } else {
                // Manejar el caso donde el servidor devuelve 'false'.
                MensajesSe.Error('SeleccionarIa', exito['mensaje']);
            }
        } catch (error) {
            // Capturar errores de red o errores al procesar el JSON.
            console.error('Error en fetch:', error);
            MensajesSe.Error('SeleccionarIa', 'Ha ocurrido un error de conexión o de procesamiento de datos.');
        }
    }

    function ParametroIa(iaSeleccionada: string) {
        let parametros: Array<Parametro> = new Array<Parametro>();
        parametros.push(new Parametro(ltrPropiedades.Entorno.Menu.iaSeleccionada, iaSeleccionada));


        return JSON.stringify(parametros);
    }


    export function MostarOcultarAbout(): void {
        let { menuUltimosAccesos, menuFavoritos, menuAbout, menuUltimosRegistros, menuMisFiltros }:
            { menuUltimosAccesos: HTMLDivElement; menuFavoritos: HTMLDivElement; menuAbout: HTMLDivElement; menuUltimosRegistros: HTMLDivElement; menuMisFiltros: HTMLDivElement; }
            = ContenedoresDeMenus();
        ArbolDeMenu.CerrarMenu();
        cerrarMenusFlotantes();
        if (!menuAbout.classList.contains(ltrCss.PanelDeControl.Menu.Oculto))
            ApiControl.IncluirCss(menuAbout, ltrCss.PanelDeControl.Menu.Oculto);
        else {
            ApiControl.IncluirCss(menuFavoritos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuUltimosRegistros, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuUltimosAccesos, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.ExcluirCss(menuAbout, ltrCss.PanelDeControl.Menu.Oculto);
            ApiControl.IncluirCss(menuMisFiltros, ltrCss.PanelDeControl.Menu.Oculto);
        }
    }


    export function OcultarMenusRapidos(): void {
        let { menuUltimosAccesos, menuFavoritos, menuAbout, menuUltimosRegistros, menuMisFiltros }:
            { menuUltimosAccesos: HTMLDivElement; menuFavoritos: HTMLDivElement; menuAbout: HTMLDivElement; menuUltimosRegistros: HTMLDivElement; menuMisFiltros: HTMLDivElement; }
            = ContenedoresDeMenus();
        ocultarElementosFavoritos();
        ApiControl.IncluirCss(menuFavoritos, ltrCss.PanelDeControl.Menu.Oculto);
        ApiControl.IncluirCss(menuUltimosRegistros, ltrCss.PanelDeControl.Menu.Oculto);
        ApiControl.IncluirCss(menuUltimosAccesos, ltrCss.PanelDeControl.Menu.Oculto);
        ApiControl.IncluirCss(menuAbout, ltrCss.PanelDeControl.Menu.Oculto);
        ApiControl.IncluirCss(menuMisFiltros, ltrCss.PanelDeControl.Menu.Oculto);
    }

    export function CambiarPassword(): void {
        Modales.SolicitarModal(ltrModal.PanelDeControl.CambiarPassword);
        MostarOcultarFavoritos();
    }

    export function MiUsuario(): void {
        Modales.SolicitarModal(ltrModal.PanelDeControl.MiUsuario);
        MostarOcultarFavoritos();
    }
    
    export function SubirCertificado(): void {
        Modales.SolicitarModal(ltrModal.PanelDeControl.SubirCertificado);
        MostarOcultarFavoritos();
    }

    export function AbrirModalIa(): void {
        Modales.SolicitarModal(ltrModal.PanelDeControl.ia);
    }

    export function AbrirModalMiUsuario(): void {
        Modales.SolicitarModal(ltrModal.PanelDeControl.MiUsuario);
    }

    export function MiCalendario(): void {
        let urlBase: string = window.location.origin;
        let url: string = `${urlBase}/${Ajax.Entorno.Agenda.visor.controlador}/${Ajax.Entorno.Agenda.visor.crud}`;
        NavegarAUrl(url);
    }

    export function Logout(): void {
        let urlBase: string = window.location.origin;
        let url: string = `${urlBase}/${Ajax.Entorno.Acceso.controlador}/${Ajax.Entorno.Acceso.Logout}`;
        NavegarAUrl(url);
    }

    export function DescargarDeclaracionResponsable(): void {

        ApiDePeticiones.ValidarExisteDeclaracionResponsable(this)
            .then((peticion) => {
                let urlBase: string = window.location.origin;
                let url: string = `${urlBase}/${Ajax.Ventas.Facturas.controlador}/${Ajax.Ventas.Facturas.accion.DescargarDeclaracionResponsable}`;
                NavegarAUrl(url);
            })
            .catch((peticion) => ApiDePeticiones.EmitirError(peticion))
            .finally(() => MostarOcultarAbout());
    }

    export function NavegarAtras(): void {
        if (document.referrer.includes(`/${ltrControladores.Entorno.Acceso}/${ltrVistas.Entorno.Conectar}`))
            location.href = document.referrer.replace(`/${ltrControladores.Entorno.Acceso}/${ltrVistas.Entorno.Conectar}`, '');
        else
            window.history.back();
    }

    // una pestaña abierta para ir directamente a una acción (p.e. crear una calle desde una dirección) no tiene a dónde volver:
    // se cierra y el usuario queda en la pestaña desde la que se abrió (con su modal o panel tal como estaba)
    export function CerrarPestanaONavegarAtras(): void {
        if (window.history.length <= 1) {
            window.close();
            if (!window.closed) NavegarAtras();
        }
        else
            NavegarAtras();
    }

    export function MiCorreoApiKey(): void {
        let urlBase: string = window.location.origin;
        let url: string = `${urlBase}/${Ajax.Entorno.MiCorreo.controlador}/${Ajax.Entorno.MiCorreo.crudApiKey}`;
        NavegarAUrl(url);
    }

    export async function MiCorreo(): Promise<void> {
        ApiDePeticiones.PedirAccesoAlCorreo(this)
            .then((peticion) => EntornoSe.DespuesDePedirAccesoAlCorreo(peticion))
            .catch((peticion) => ApiDePeticiones.EmitirError(peticion))
            .finally(() => MostarOcultarFavoritos());

    }

    export function DespuesDePedirAccesoAlCorreo(peticion: ApiDeAjax.DescriptorAjax): any {
        var url = peticion.resultado.datos;
        EntornoSe.AbrirPestana(url);
    }

    export async function Fichar(): Promise<void> {
        const obtenerPosicion = (): Promise<GeolocationPosition | null> => {
            return new Promise((resolve) => {
                if (!navigator.geolocation) return resolve(null);
                navigator.geolocation.getCurrentPosition(
                    (pos) => resolve(pos),
                    () => resolve(null),
                    { timeout: 10000 }
                );
            });
        };

        const posicion = await obtenerPosicion();
        const lat = posicion?.coords.latitude;
        const lon = posicion?.coords.longitude;

        ApiDePeticiones.Fichar(this, lat, lon)
            .then((peticion) => EntornoSe.DespuesDeFichar(peticion))
            .catch((peticion) => ApiDePeticiones.EmitirError(peticion))
            .finally(() => MostarOcultarFavoritos());
    }

    export function DespuesDeFichar(peticion: ApiDeAjax.DescriptorAjax): any {
        //var url = peticion.resultado.datos;
        ApiLocalStorage.CambiarTextoFichada()
        //window.location.reload();
        //EntornoSe.AbrirPestana(url)
    }

    export function AbrirVista(controlador: string, accion: string, parametros: string, event: KeyboardEvent | MouseEvent): string {
        PonerCapa();
        EntornoSe.OcultarMenusRapidos();
        let urlBase: string = window.location.origin;
        let pagina: string = `${urlBase}/${controlador}/${accion}${(accion.indexOf('?') > 0 ? '&' : '?')}origen=menu`;
        let url: string = `${pagina}${IsNullOrEmpty(parametros) ? '' : `&${parametros.replace('|', '&')}`}`;
        try {
            if (accion === Ajax.Entorno.ArbolMenu.Inicializar)
                Registro.EliminarArbolDeMenu();

            if (Definido(parametros) && parametros.indexOf('guid=0') >= 0)
                url = url.replace('guid=0', 'guid=' + generarUUID());

            if (!Definido(event) || !event['ctrlKey'])
                EntornoSe.NavegarAUrl(url);
            else
                EntornoSe.AbrirPestana(url);
            return url;
        }
        catch {
            MensajesSe.EmitirExcepcion("EntornoSe", "Error al abrir la url:" + url);
        }
        finally {
            QuitarCapa();
        }
    }
}