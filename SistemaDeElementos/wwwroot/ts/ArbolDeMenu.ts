namespace ArbolDeMenu {

    export function ObtenerDatosMenu(): { modalMenu: HTMLDivElement; estadoMenu: HTMLElement } {
        let estadoMenu: HTMLImageElement = document.getElementById('id-menu') as HTMLImageElement;
        let modalMenu: HTMLDivElement = undefined;
        if (!Definido(estadoMenu)) {
            EntornoSe.NavegarAtras();
        }
        else {
            let idModalMenu: string = estadoMenu.getAttribute('modal-menu');
            modalMenu = document.getElementById(idModalMenu) as HTMLDivElement;
        }
        return { modalMenu, estadoMenu };
    }

    export function MostrarMenu() {
        let { modalMenu, estadoMenu }: { modalMenu: HTMLDivElement; estadoMenu: HTMLElement; } = ObtenerDatosMenu();
        if (!Definido(modalMenu))
            return;

        // fijado a la izquierda: el menú no se oculta, ni al pulsar el icono ni al elegir una opción
        if (EstaFijado()) {
            EntornoSe.OcultarMenusRapidos();
            return;
        }

        var menuAbierto = estadoMenu.getAttribute(atMenu.abierto);
        if (NoDefinido(menuAbierto) || menuAbierto === literal.false) {
            estadoMenu.setAttribute(atMenu.abierto, literal.true);
            modalMenu.style.display = ltrStyle.display.block;
            modalMenu.style.height = `${AlturaDelMenu().toString()}px`;
            RestaurarAnchoDelMenu(modalMenu);
            EntornoSe.OcultarMenusRapidos();
        }
        else {
            CerrarMenu();
        }
    }

    const claveAnchoDelMenu: string = 'se-ancho-menu';
    const anchoDelBordeDeRestablecer: number = 16;
    let observadorDelAncho: ResizeObserver = undefined;

    // El menú ajusta su ancho al contenido (seMenu.css). Si el usuario lo ensancha arrastrando la esquina,
    // el navegador fija style.width: ese ancho se guarda en localStorage y se aplica al volver a abrir el menú.
    function RestaurarAnchoDelMenu(modalMenu: HTMLDivElement): void {
        try {
            const ancho: string = localStorage.getItem(claveAnchoDelMenu);
            if (ancho)
                modalMenu.style.width = ancho;
        }
        catch { /* sin localStorage el menú se ajusta al contenido */ }

        if (observadorDelAncho !== undefined || typeof ResizeObserver === 'undefined')
            return;

        // Doble clic en el borde derecho (donde se arrastra): se olvida el ancho y el menú vuelve a ajustarse al contenido
        modalMenu.addEventListener('dblclick', (event: MouseEvent) => {
            if (EstaFijado())
                return;
            const borde: DOMRect = modalMenu.getBoundingClientRect();
            if (event.clientX < borde.right - anchoDelBordeDeRestablecer)
                return;
            event.preventDefault();
            modalMenu.style.width = '';
            try {
                localStorage.removeItem(claveAnchoDelMenu);
            }
            catch { /* nada que olvidar */ }
        });

        observadorDelAncho = new ResizeObserver(() => {
            const ancho: string = modalMenu.style.width;
            if (!ancho || modalMenu.style.display === ltrStyle.display.none)
                return;
            try {
                localStorage.setItem(claveAnchoDelMenu, ancho);
            }
            catch { /* no se puede recordar el ancho */ }
        });
        observadorDelAncho.observe(modalMenu);
    }

    export function CerrarMenu(): void {
        if (EstaFijado())
            return;
        let { modalMenu, estadoMenu }: { modalMenu: HTMLDivElement; estadoMenu: HTMLElement; } = ObtenerDatosMenu();
        estadoMenu.setAttribute(atMenu.abierto, literal.false);
        modalMenu.style.display = ltrStyle.display.none;
    }

    // ── Menú fijado (chincheta): se incrusta a la izquierda del cuerpo con un separador arrastrable. Solo en web ──

    const claveMenuFijado: string = 'se-menu-fijado';
    const claveAnchoDelMenuFijado: string = 'se-ancho-menu-fijado';
    const claveMenusDesplegados: string = 'se-menus-desplegados';
    const claveScrollDelMenu: string = 'se-scroll-menu';
    const claseMenuFijado: string = 'menu-fijado';
    const variableAnchoDelMenuFijado: string = '--ancho-menu-fijado';
    const anchoMinimoDelMenuFijado: number = 200;
    let consultaDeMovil: MediaQueryList = undefined;

    function EstaFijado(): boolean {
        return document.body.classList.contains(claseMenuFijado);
    }

    function PermiteFijar(): boolean {
        return !EsDispositvoMovil() && !Registro.EsMovil();
    }

    export function InicializarChincheta(): void {
        const chincheta: HTMLElement = document.getElementById('id-chincheta-menu');
        if (!Definido(chincheta) || consultaDeMovil !== undefined)
            return;

        CrearSeparador();
        document.getElementById('id-modal-menu').addEventListener('scroll', (event: Event) => {
            if (EstaFijado())
                sessionStorage.setItem(claveScrollDelMenu, (event.target as HTMLElement).scrollTop.toString());
        });

        // al pasar a móvil el menú vuelve a ser modal; la preferencia se conserva para cuando vuelva a ser web
        consultaDeMovil = window.matchMedia('(max-width: 768px)');
        consultaDeMovil.addEventListener('change', AplicarChincheta);
        AplicarChincheta();
    }

    export function AlternarChincheta(): void {
        if (!PermiteFijar())
            return;

        const fijar: boolean = !EstaFijado();
        localStorage.setItem(claveMenuFijado, fijar ? literal.true : literal.false);

        if (fijar) {
            EntornoSe.OcultarMenusRapidos();
            GuardarMenusDesplegados();
            AplicarChincheta();
            return;
        }

        // deja de estar fijado: sigue abierto, pero como modal
        Desfijar();

        const { modalMenu } = ObtenerDatosMenu();
        modalMenu.style.height = `${AlturaDelMenu().toString()}px`;
        RestaurarAnchoDelMenu(modalMenu);
    }

    function AplicarChincheta(): void {
        const chincheta: HTMLElement = document.getElementById('id-chincheta-menu');
        const permite: boolean = PermiteFijar();
        chincheta.style.display = permite ? '' : ltrStyle.display.none;

        if (!permite || localStorage.getItem(claveMenuFijado) !== literal.true) {
            if (EstaFijado()) {
                Desfijar();
                CerrarMenu();
            }
            return;
        }

        const { modalMenu, estadoMenu } = ObtenerDatosMenu();
        const restaurarPaneles = ApiVisorDeArchivos.RecordarAnchoDePanelesDerechos();
        PonerChincheta(true);
        PonerAnchoDelMenuFijado(Number(localStorage.getItem(claveAnchoDelMenuFijado)) || 300);
        document.body.classList.add(claseMenuFijado);
        estadoMenu.setAttribute(atMenu.abierto, literal.true);
        modalMenu.style.width = '';
        modalMenu.style.display = ltrStyle.display.block;
        restaurarPaneles();
    }

    function PonerChincheta(fijada: boolean): void {
        const chincheta = document.getElementById('id-chincheta-menu') as HTMLImageElement;
        chincheta.src = fijada ? '/images/menu/chincheta-fijada.svg' : '/images/menu/chincheta.svg';
        chincheta.title = fijada ? 'soltar el menú' : 'fijar el menú';
    }

    function Desfijar(): void {
        const restaurarPaneles = ApiVisorDeArchivos.RecordarAnchoDePanelesDerechos();
        document.body.classList.remove(claseMenuFijado);
        PonerChincheta(false);
        restaurarPaneles();
    }

    function PonerAnchoDelMenuFijado(ancho: number): number {
        const anchoValido: number = Math.round(Math.max(anchoMinimoDelMenuFijado, Math.min(ancho, window.innerWidth / 2)));
        document.body.style.setProperty(variableAnchoDelMenuFijado, `${anchoValido}px`);
        return anchoValido;
    }

    function CrearSeparador(): void {
        const separador: HTMLDivElement = document.createElement('div');
        separador.id = 'id-separador-menu';
        separador.className = 'separador-menu';
        separador.title = 'Arrastre para redimensionar';
        document.body.appendChild(separador);

        separador.addEventListener('pointerdown', (inicio: PointerEvent) => {
            inicio.preventDefault();
            separador.setPointerCapture(inicio.pointerId);
            let ancho: number = document.getElementById('id-modal-menu').offsetWidth;

            // se recuerdan al empezar: los paneles de la derecha conservan su ancho y cede la parte izquierda
            const restaurarPaneles = ApiVisorDeArchivos.RecordarAnchoDePanelesDerechos();
            const arrastrar = (event: PointerEvent) => {
                ancho = PonerAnchoDelMenuFijado(event.clientX);
                restaurarPaneles();
            };
            const soltar = () => {
                separador.removeEventListener('pointermove', arrastrar);
                separador.removeEventListener('lostpointercapture', soltar);
                localStorage.setItem(claveAnchoDelMenuFijado, ancho.toString());
            };
            separador.addEventListener('pointermove', arrastrar);
            separador.addEventListener('lostpointercapture', soltar);
        });
    }

    // al elegir una opción se cambia de página: se recuerda qué ramas estaban desplegadas para dejar el menú como estaba
    function GuardarMenusDesplegados(): void {
        const desplegados = document.querySelectorAll(`#id-contenedor-menu ul[${atMenu.plegado}='${literal.false}']`);
        sessionStorage.setItem(claveMenusDesplegados, JSON.stringify(Array.from(desplegados).map(menu => menu.id)));
    }

    function RestaurarMenusDesplegados(): void {
        if (localStorage.getItem(claveMenuFijado) !== literal.true || !PermiteFijar())
            return;

        const ids: string[] = JSON.parse(sessionStorage.getItem(claveMenusDesplegados) || '[]');
        for (const id of ids) {
            const menu = document.getElementById(id) as HTMLMenuElement;
            if (menu)
                desplegarMenu(menu);
        }
        document.getElementById('id-modal-menu').scrollTop = Number(sessionStorage.getItem(claveScrollDelMenu));
    }

    export async function OpcionSeleccionada(idVistaMvc: string, controlador: string, accion: string, parametros: string, event: KeyboardEvent | MouseEvent) {
        const target = event.target as HTMLElement;
        let dentroDeUl = false;
        if (target) {
            let elem: HTMLElement | null = target;
            while (elem) {
                if (elem.id === ltrMenus.PanelDeControl.UltimosMenu) {
                    dentroDeUl = true;
                    break;
                }
                elem = elem.parentElement;
            }
        }

        if (!dentroDeUl) {
            MostrarMenu();
        }
        let url = EntornoSe.AbrirVista(controlador, accion, parametros, event);
        await GuardarMenuAccedido(idVistaMvc, parametros, url);
    }

    export async function UrlSeleccionada(url: string, event: KeyboardEvent | MouseEvent) {
        PonerCapa();
        EntornoSe.OcultarMenusRapidos();
        try {
            if (!Definido(event) || !event['ctrlKey'])
                EntornoSe.NavegarAUrl(url);
            else
                EntornoSe.AbrirPestana(url);
        }
        finally {
            QuitarCapa();
        }
    }

    export function MenuPulsado(id_menu_pulsado: string) {
        let menuHtmlPulsado: HTMLMenuElement = document.getElementById(id_menu_pulsado) as HTMLMenuElement;


        if (menuHtmlPulsado.getAttribute(atMenu.plegado) == literal.false) {
            plegarMenu(menuHtmlPulsado);
            GuardarMenusDesplegados();
            return;
        }

        desplegarMenu(menuHtmlPulsado);

        let padreHtml: HTMLElement = menuHtmlPulsado.parentElement;
        while (padreHtml !== null) {
            if (padreHtml.constructor.toString().indexOf("HTMLUListElement") > 0)
                desplegarMenu(padreHtml as HTMLMenuElement);
            padreHtml = padreHtml.parentElement;
        }

        GuardarMenusDesplegados();
    }

    export function SolicitarArbolDeMenu(idContenedorMenu: string): void {
        if (!Registro.HayArbolDeMenu()) {
            ApiDePeticiones.SolicitarArbolDelMenu(this, idContenedorMenu, new Array<Parametro>)
                .then((peticion) => DespuesDeSolitarMenu(peticion))
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }
        else {
            var htmlContenedorMenu = document.getElementById(idContenedorMenu);
            htmlContenedorMenu.innerHTML = Registro.ObtenerArbolDeMenu();
            RestaurarMenusDesplegados();
        }


    }

    function DespuesDeSolitarMenu(peticion: ApiDeAjax.DescriptorAjax): void {
        let idContenedorMenu: string = peticion.DatosDeEntrada["idContenedorMenu"]
        var htmlContenedorMenu = document.getElementById(`${idContenedorMenu}`);
        if (!htmlContenedorMenu) {
            MensajesSe.Apilar(MensajesSe.enumTipoMensaje.error, `No se ha localizado el contenedor ${idContenedorMenu}`);
            return;
        }
        htmlContenedorMenu.innerHTML = (peticion.resultado as ApiDeAjax.ResultadoHtml).html;
        Registro.GuardarArbolDeMenu(htmlContenedorMenu.innerHTML);
        RestaurarMenusDesplegados();
    }


    function desplegarMenu(menuHtml: HTMLMenuElement) {
        menuHtml.style.display = ltrStyle.display.block;
        menuHtml.compact = false;
        menuHtml.setAttribute(atMenu.plegado, literal.false);
    }

    function plegarMenu(menuHtml: HTMLMenuElement) {
        menuHtml.style.display = ltrStyle.display.none;
        menuHtml.compact = true;
        menuHtml.setAttribute(atMenu.plegado, literal.true);
    }

    //function desplegarMenu(menuHtml: HTMLMenuElement) {
    //    menuHtml.style.display = 'block';
    //    menuHtml.classList.remove('menu-plegado');
    //    menuHtml.classList.add('menu-desplegado');
    //    menuHtml.setAttribute('data-plegado', 'false');
    //}

    //function plegarMenu(menuHtml: HTMLMenuElement) {
    //    menuHtml.style.display = 'none';
    //    menuHtml.classList.remove('menu-desplegado');
    //    menuHtml.classList.add('menu-plegado');
    //    menuHtml.setAttribute('data-plegado', 'true');
    //}


}

namespace Modales {

    export function SolicitarModal(idModal: string): void {
        const idContenedor: string = `contenedor-${idModal}`;
        let contenedor: HTMLDivElement = document.getElementById(idContenedor) as HTMLDivElement;
        if (IsNullOrEmpty(contenedor.innerHTML)) {
            let modal = contenedor.querySelector('div') as HTMLDivElement;
            ApiPanel.AbrirModal(modal);
            return;
        }

        ApiDePeticiones.SolicitarModal(this, idContenedor, idModal, new Array<Parametro>)
            .then((peticion) => DespuesDeSolitarModal(peticion))
            .catch((peticion) => ApiDePeticiones.EmitirError(peticion));


        function DespuesDeSolitarModal(peticion: ApiDeAjax.DescriptorAjax): void {
            let idContenedor: string = peticion.DatosDeEntrada["idContenedor"];
            var contenedor: HTMLDivElement = document.getElementById(`${idContenedor}`) as HTMLDivElement;
            if (!contenedor) {
                MensajesSe.Apilar(MensajesSe.enumTipoMensaje.error, `No se ha localizado el contenedor ${idContenedor}`);
                return;
            }
            contenedor.innerHTML = (peticion.resultado as ApiDeAjax.ResultadoHtml).html;
            let modal = contenedor.querySelector('div') as HTMLDivElement;
            ApiPanel.AbrirModal(modal);
        }
    }


}






