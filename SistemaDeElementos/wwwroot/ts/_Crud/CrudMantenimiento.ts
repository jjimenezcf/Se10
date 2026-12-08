namespace Crud {


    interface Navigator {
        sendBeacon(url: string, data?: BodyInit): boolean;
    }
    export let crudMnt: CrudMnt = null;

    export let Consultor: CrudEdicion = null;

    export function ModoTrabajo(): string {
        return Definido(crudMnt) ? crudMnt.ModoTrabajo : Definido(Consultor) ? Consultor.ModoTrabajo : ModoAcceso.ModoDeAccesoDeDatos.SinPermiso;
    }

    export class EstadoDeEspan {
        IdDelEspan: string;
        Abierto: boolean;

        constructor(id: string, abierto: boolean) {
            this.IdDelEspan = id;
            this.Abierto = abierto;
        }
    }

    export class PlantillaDeFiltrado {
        Id: string;
        Plantilla: string;

        constructor(id: string, plantilla: string) {
            this.Id = id;
            this.Plantilla = plantilla;
        }
    }


    export class CrudMnt extends GridDeDatos {
        public crudDeCreacion: CrudCreacion;
        public crudDeEdicion: CrudEdicion;

        public crudHistorial: CrudHistorial;

        private _idModalBorrar: string;
        private _idHistorial: string;
        private _Guid: any;
        public ModalMostrarDirecion: string = null;

        private _MostrandoTotales: boolean;
        public get MostrandoTotales(): boolean {
            return this._MostrandoTotales;
        }
        private set MostrandoTotales(valor: boolean) {
            this._MostrandoTotales = valor;
        }

        private _MostrandoArchivos: boolean;
        public get MostrandoArchivos(): boolean {
            return this._MostrandoArchivos;
        }
        private set MostrandoArchivos(valor: boolean) {
            this._MostrandoArchivos = valor;
        }

        public get HayHistorial(): boolean {
            return Definido(document.getElementById('crud_historialdto_historial'));
        }

        public get OpcionTransitar(): boolean {
            return Definido(document.getElementById(ltrMenus.IdsDeOpcionesMf.idTransitar)) && !this.EsHistorial;
        }

        public get Guid(): any {
            return this._Guid;
        }

        public get SoloConGrid(): boolean {
            return this.crudDeCreacion === undefined && this.crudDeEdicion === undefined;
        }

        private _siempreEnConsulta: boolean
        public get SiempreEnConsulta(): boolean {
            return this.SoloConGrid || this._siempreEnConsulta || this._errorAlLeerDatosParaInicializarVista;
        }

        private _capaConVinculados: boolean
        public get CapaConVinculados(): boolean {
            return this._capaConVinculados || this._errorAlLeerDatosParaInicializarVista;
        }

        private _errorAlLeerDatosParaInicializarVista: boolean;
        public get LeerDatosParaInicializarVista(): boolean {
            return this._errorAlLeerDatosParaInicializarVista;
        }

        private _iaUsada: string
        public get IaUsada(): enumIa {
            switch (this._iaUsada) {
                case enumIa.IaApyHub.toString(): return enumIa.IaApyHub;
                case enumIa.IaPerplexity.toString(): return enumIa.IaPerplexity;
            }
            MensajesSe.Error("IaUsada", `El enumerado para la Ia '${this.IaUsada}' no está definido`);
        }

        private _usaTotalizador: boolean
        public get UsaTotalizador(): boolean {
            return this._usaTotalizador;
        }

        private _usaDirecciones: boolean
        public get UsaDirecciones(): boolean {
            return this._usaDirecciones;
        }

        private _permitirFichas: boolean
        public get PermitirFichas(): boolean {
            return this._permitirFichas;
        }

        private _usaPrioridad: boolean
        public get UsaPrioridad(): boolean {
            return this._usaPrioridad;
        }

        private _botonVistaDeFichas = null;
        public get BotonVistaDeFichas(): HTMLElement {
            if (!Definido(this._botonVistaDeFichas)) {
                this._botonVistaDeFichas = this.Cuerpo.querySelector('.' + ltrCss.crud.grid.AlternarVistaFichas) as HTMLElement
            }
            return this._botonVistaDeFichas as HTMLElement
        }

        private _iconoVistaDeFichas = null;
        public get IconoVistaDeFichas(): HTMLElement {
            if (!Definido(this._iconoVistaDeFichas) && Definido(this.BotonVistaDeFichas)) {
                this._iconoVistaDeFichas = this.BotonVistaDeFichas.querySelector('img') as HTMLElement
            }
            return this._iconoVistaDeFichas as HTMLElement
        }


        private _tamanoDelVisor: number
        public get TamanoDelVisor(): number {
            return this._tamanoDelVisor;
        }
        public set TamanoDelVisor(tamano: number) {
            this._tamanoDelVisor = Numero(tamano) === 0 ? 300 : tamano;
        }

        private _visorDeDetalle = null;
        public get VisorDeDetalle(): HTMLDivElement {
            if (!Definido(this._visorDeDetalle)) {
                this._visorDeDetalle = document.querySelector('.' + ltrCss.crud.menuDeDetalle) as HTMLDivElement
            }
            return this._visorDeDetalle as HTMLDivElement
        }

        public get EstaVisualizandoUnSeleccionado(): boolean {
            if (!Definido(this.VisorDeDetalle))
                return false;
            if (this.InfoSelector.Seleccionados.length !== 1)
                return false;
            return !this.VisorDeDetalle.classList.contains(ltrCss.crud.mostrarDetalle);
        }

        private _contenedorDeTablaConGraficos = null;
        public get ContenedorDeTablaConGraficos(): HTMLDivElement {
            if (!Definido(this._contenedorDeTablaConGraficos)) {
                this._contenedorDeTablaConGraficos = document.querySelector('.' + ltrCss.crud.grid.TablaConGraficos) as HTMLDivElement
            }
            return this._contenedorDeTablaConGraficos as HTMLDivElement
        }

        private _contenedorDeTabla = null;
        private get RawContenedorDeTabla(): HTMLDivElement {
            if (!Definido(this._contenedorDeTabla)) {
                this._contenedorDeTabla = document.querySelector('.' + ltrCss.crud.grid.ContenedorTabla) as HTMLDivElement
            }
            return this._contenedorDeTabla as HTMLDivElement
        }
        // Para el splitter, los visores de archivo y todo lo que ya maneja el pane
        // izquierdo de 'contenedor-tabla-con-graficos' vía esta propiedad, es transparente
        // si lo que se ve es la tabla, el tablero de fichas o el árbol: se les da el que esté visible.
        public get ContenedorDeTabla(): HTMLDivElement {
            if (Definido(this._contenedorDeFichas) && !this._contenedorDeFichas.classList.contains(ltrCss.divNoVisible))
                return this._contenedorDeFichas;
            if (this._vistaDeArbolActiva && Definido(this._arbol))
                return this._arbol.Contenedor;
            return this.RawContenedorDeTabla;
        }

        private _contenedorDeGraficos = null;
        public get ContenedorDeGraficos(): HTMLDivElement {
            if (!Definido(this._contenedorDeGraficos)) {
                this._contenedorDeGraficos = document.querySelector('.' + ltrCss.crud.grid.Graficos) as HTMLDivElement
            }
            return this._contenedorDeGraficos as HTMLDivElement
        }

        public get EstaElDtoEnEdicion(): boolean {
            return this.crudDeEdicion.ContenedorDeDatosPrincipales.parentElement === this.crudDeEdicion.PadreContenedorDeDatosPrincipales
        }

        public get EstaElPanelDeArchivosEnEdicion(): boolean {
            return this.PanelDeArchivos.parentElement === this.PadreDelPanelDeArchivos;
        }

        private _splitter = null;
        public get Splitter(): HTMLDivElement {
            if (!Definido(this._splitter)) {
                this._splitter = document.querySelector('.' + ltrCss.crud.grid.Splitter) as HTMLDivElement
            }
            return this._splitter as HTMLDivElement
        }

        private _modoAccesoAlNegocio: ModoAcceso.enumModoDeAccesoDeDatos;
        public get ModoAccesoAlNegocio(): ModoAcceso.enumModoDeAccesoDeDatos {
            return this._modoAccesoAlNegocio;
        }
        public set ModoAccesoAlNegocio(modoDeAcceso: ModoAcceso.enumModoDeAccesoDeDatos) {
            this._modoAccesoAlNegocio = modoDeAcceso;
        }
        public get Cuerpo(): HTMLDivElement {
            return document.getElementById(ltrMantenimiento.idCuerpoDePagina) as HTMLDivElement;
        };

        public get MenuLista(): HTMLSelectElement {
            return document.getElementById(this.IdCuerpoCabecera + '_zona-menu-otras') as HTMLSelectElement;
        }

        private modoTrabajo: string;
        public get ModoTrabajo(): string {
            return this.modoTrabajo;
        }
        public set ModoTrabajo(modo: string) {
            this.modoTrabajo = modo;
        }

        private _mapIndicadores: Map<string, any> = undefined;
        public get MapIndicadores(): Map<string, any> {
            return this._mapIndicadores;
        }

        public get EstoyCreando(): boolean {
            return this.ModoTrabajo === enumModoTrabajo.creando;
        }

        public get EstoyConsultando(): boolean {
            return this.ModoTrabajo === enumModoTrabajo.consultando ||
                (ApiPanel.EsVisible(this.crudDeEdicion.PanelDeEditar) &&
                    (this.ModoTrabajo === enumModoTrabajo.transitando || this.ModoTrabajo === enumModoTrabajo.enviandoCorreo) &&
                    ModoAcceso.EsConsultor(this.ModoAccesoAlNegocio) ||
                    this.crudDeEdicion.EstaCancelada ||
                    this.crudDeEdicion.EstaTerminada ||
                    this.crudDeEdicion.EstaDeBaja);
        }

        public get EstoyEditandoConsultando(): boolean {
            return (this.ModoTrabajo === enumModoTrabajo.editando || this.ModoTrabajo === enumModoTrabajo.consultando) ||
                (ApiPanel.EsVisible(this.crudDeEdicion.PanelDeEditar) &&
                    (this.ModoTrabajo === enumModoTrabajo.transitando || this.ModoTrabajo === enumModoTrabajo.enviandoCorreo) &&
                    ModoAcceso.EsConsultor(this.ModoAccesoAlNegocio));
        }

        public get EstoyEnMantenimiento(): boolean {
            return this.ModoTrabajo === enumModoTrabajo.mantenimiento;
        }

        public get EstoyEditando(): boolean {
            return this.ModoTrabajo === enumModoTrabajo.editando ||
                (ApiPanel.EsVisible(this.crudDeEdicion.PanelDeEditar) &&
                    (this.ModoTrabajo === enumModoTrabajo.transitando || this.ModoTrabajo === enumModoTrabajo.enviandoCorreo) &&
                    ModoAcceso.EsGestor(this.ModoAccesoAlNegocio) &&
                    !this.crudDeEdicion.EstaCancelada &&
                    !this.crudDeEdicion.EstaTerminada &&
                    !this.crudDeEdicion.EstaDeBaja &&
                    !this.SiempreEnConsulta);
        }

        public get SeEstanPidiendoDatos(): boolean {
            return ApiPanel.HayModalAbierta(this.Cuerpo, enumTipoDeModal.ModalParaPedirDatos);
        }

        public get SeEstanCreandoVinculos(): boolean {
            return ApiPanel.HayModalAbierta(this.Cuerpo, enumTipoDeModal.ModalDeCrearVinculo);
        }

        private abriendoModalDeTransitar = false;
        protected get VoyATransitarDesdeEdicion(): boolean {
            return this.abriendoModalDeTransitar && this.EstoyEditandoConsultando;
        }

        private paraqueNavegar: string = null;

        public get ParaqueNavegar(): string {
            if (this.paraqueNavegar === null) {

                this.paraqueNavegar = ObtenerParametroUrl(ltrClaveDeEstado.paraqueNavegar, null, false);
                if (Definido(this.paraqueNavegar))
                    return this.paraqueNavegar;

                if (!this.VengoDeUnPost) {
                    console.log("NO Vengo de un post")
                    if (!this.Estado.Contiene(ltrClaveDeEstado.paraqueNavegar)) {

                        this.paraqueNavegar = undefined;
                    }
                }
                else {
                    console.log("Vengo de un post")
                }

                if (this.paraqueNavegar === null) {

                    if (!this.Estado.Contiene(ltrClaveDeEstado.paraqueNavegar)) {
                        console.log("Viniendo de un post no tengo definido para que navego")
                        this.paraqueNavegar = undefined;
                    }
                    else {
                        this.paraqueNavegar = this.Estado.Sacar(ltrClaveDeEstado.paraqueNavegar);
                        console.log("se define navegar para: " + this.paraqueNavegar)
                    }
                }
            }
            else {
                console.log("Navegar estaba definido para: " + this.paraqueNavegar)
            }
            return this.paraqueNavegar;
        }

        public get VengoDeUnPost(): boolean {
            if (this.PeticionDeMenu)
                return false;
            return !IsNullOrEmpty(this.Estado.Obtener(ltrClaveDeEstado.paginaOrigen));
        }

        private _peticionDeMenu: boolean | null = null;

        public get PeticionDeMenu(): boolean | null {
            if (this._peticionDeMenu === null) {
                this.actualizarPeticionDeMenu();
            }
            return this._peticionDeMenu;
        }

        private actualizarPeticionDeMenu(): void {
            ObtenerParametroUrlAsync(ltrParametrosUrl.origenDePeticion, enumOrigenDeNavegacion.noDefinido, false, (resultado) => {
                this._peticionDeMenu = resultado === enumOrigenDeNavegacion.menu;
            }
            );
        }

        public get HayQueIrACrear(): boolean {
            return this.ParaqueNavegar === enumParaQueNavegar.crear;
        }

        public get ModalMostrarTotales(): HTMLDivElement {
            return document.getElementById(this.IdCrud + '-' + ltrMenus.eventosDeMf.Comun.Totalizador_Mostrar) as HTMLDivElement;
        }

        public get PadreDelPanelDeTotales(): HTMLDivElement {
            const padre = this.ModalMostrarTotales;
            return padre?.querySelector('.' + ltrCss.Modal.ContenidoCuerpo) as HTMLDivElement;
        }

        private _panelDeTotales: HTMLDivElement = null;
        public get PanelDeTotales(): HTMLDivElement {
            if (this._panelDeTotales === null) {
                const padre = this.PadreDelPanelDeTotales;
                this._panelDeTotales = padre?.querySelector('.' + ltrCss.Modal.ContenedorEdicionCuerpo) as HTMLDivElement;
            }
            return this._panelDeTotales;
        }


        public get PadreDelPanelDeArchivos(): HTMLDivElement {
            return this.crudDeEdicion.PanelDeEditar.querySelector('.' + ltrCss.crud.panelDeEdicion.ContenedorDelVisorDeArchivoConHistorial) as HTMLDivElement;
        }

        private _panelDeArchivos: HTMLDivElement = null;
        public get PanelDeArchivos(): HTMLDivElement {
            if (this._panelDeArchivos === null) {
                const padre = this.PadreDelPanelDeArchivos;
                this._panelDeArchivos = padre?.querySelector('.' + ltrCss.crud.panelDeEdicion.ContenedorVisor) as HTMLDivElement;
            }
            return this._panelDeArchivos;
        }

        public get ContenedorDelVisor(): HTMLDivElement {
            return this.EstoyCreando
                ? this.crudDeCreacion.ContenedorDelVisor
                : this.EstoyEnMantenimiento
                    ? this.PanelDeArchivos
                    : this.crudDeEdicion.ContenedorDelVisor;
        }

        protected get ModalDeBorrado(): HTMLDivElement {
            return document.getElementById(this._idModalBorrar) as HTMLDivElement;
        }

        protected get ModalDeExportacion(): HTMLDivElement {
            let idModal: string = this.IdCuerpoCabecera;
            idModal = idModal.replace(ltrTipoControl.Mantenimiento, '');
            idModal = idModal + ltrTipoControl.pnlExportacion; // 'panel-exportacion';
            return document.getElementById(idModal) as HTMLDivElement;
        }

        protected get ModalDeEnviarCorreo(): HTMLDivElement {
            let idModal: string = this.IdCuerpoCabecera;
            idModal = idModal.replace(ltrTipoControl.Mantenimiento, '');
            idModal = idModal + ltrTipoControl.pnlEnviarCorreo; // 'panel-enviar-correo';
            return document.getElementById(idModal) as HTMLDivElement;
        };

        protected get ModalDeOcultarColumnas(): HTMLDivElement {
            let idModal: string = this.IdCuerpoCabecera;
            idModal = idModal.replace('_' + ltrTipoControl.Mantenimiento, '');
            idModal = idModal + '-ocultar-columnas'; // 'panel-enviar-correo';
            return document.getElementById(idModal) as HTMLDivElement;
        };

        protected get ModalDeTransitar(): HTMLDivElement {
            let idModal: string = this.IdCuerpoCabecera;
            idModal = idModal.replace(ltrTipoControl.Mantenimiento, '');
            idModal = idModal + ltrTipoControl.pnlTransitar;
            return document.getElementById(idModal) as HTMLDivElement;
        };

        protected get ModalDeImprimir(): HTMLDivElement {
            let idModal: string = this.IdCuerpoCabecera;
            idModal = idModal.replace(ltrTipoControl.Mantenimiento, '');
            idModal = idModal + ltrTipoControl.pnlImprimir;
            return document.getElementById(idModal) as HTMLDivElement;
        };

        public get ModalParaCrearFiltro(): HTMLDivElement { return document.getElementById(this.IdCrud + '-' + ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_GuardarPlantillaFiltrado) as HTMLDivElement; }
        public get ModalParaEliminarFiltro(): HTMLDivElement { return document.getElementById(this.IdCrud + '-' + ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_EliminarPlantillaFiltrado) as HTMLDivElement; }


        protected get ModalDeEnviarCorreo_DivDeElementos(): HTMLDivElement {
            return document.getElementById(`${this.ModalDeEnviarCorreo.id}_elementos_ref`) as HTMLDivElement;
        };

        public IdDeModalCrearVincoloCon(negocio: string): string {
            return `${this.crudDeEdicion.PanelDeEditar.id}-${negocio}-${enumPostfijoTipoModal.ModalDeCrearVinculo}`.toLowerCase();
        }

        public ModalDeFiltrado(nombreDadoEnElDescriptor: string): string {
            return `modal-filtro-${this.IdCuerpoCabecera}_filtro.${nombreDadoEnElDescriptor}`.toLowerCase();
        }

        public ModalesDeSeleccion: Array<ModalSeleccion> = new Array<ModalSeleccion>();
        private _modalesDeSeleccionPorId: Map<string, ModalSeleccion> = new Map<string, ModalSeleccion>();
        public ModalesParaRelacionar: Array<ModalParaRelacionar> = new Array<ModalParaRelacionar>();
        public ModalesParaImputar: Array<ModalParaImputar> = new Array<ModalParaImputar>();
        public ModalesParaConsultarRelaciones: Array<ModalParaConsultarRelaciones> = new Array<ModalParaConsultarRelaciones>();
        public ModalesParaSeleccionar: Array<ModalParaSeleccionar> = new Array<ModalParaSeleccionar>();

        public get OpcionesGenerales(): NodeListOf<HTMLButtonElement> {
            return this.ZonaDeMenu.querySelectorAll(`input[${atOpcionDeMenu.clase}="${enumCssOpcionMenu.DeVista}"]`) as NodeListOf<HTMLButtonElement>;
        }

        public get PanelDto(): HTMLDivElement {
            if (Crud.crudMnt.EstoyCreando) {
                return this.crudDeCreacion.PanelDeCrear;
            }
            if (Crud.crudMnt.EstoyEditandoConsultando) {
                return this.crudDeEdicion.PanelDeEditar;
            }
            return undefined;
        }

        public get Titulo(): string {
            return Definido(this.ContenedorDeLosMenusDelCrud) ? this.ContenedorDeLosMenusDelCrud.querySelector(`div.${ltrCss.crud.contenedorTitulo}`).innerHTML.trim() : "";
        }

        private _descriptor: string = undefined;
        public get Descriptor(): string {
            if (!Definido(this._descriptor)) {
                this._descriptor = this.CuerpoCabecera.getAttribute(Ajax.Param.descriptor);
            }
            return this._descriptor;
        }

        private _vista: string = undefined;
        public get VistaMvc(): string {
            if (!Definido(this._vista)) {
                this._vista = this.CuerpoCabecera.getAttribute(Ajax.Param.VistaMvc);
            }
            return this._vista;
        }

        constructor(idPanelMnt: string, idModalDeBorrado: string) {
            super(idPanelMnt);
            this._idModalBorrar = idModalDeBorrado;
            this._idHistorial = 'crud_historialdto_historial';
            this._Guid = generarUUID();

            if (this.HayHistorial) {
                this.crudHistorial = new Crud.CrudHistorial(this, this._idHistorial);
            }
        }

        public MostrarDirecciones(): void {

            if (this.InfoSelector.IdsSeleccionados.length === 0) {
                MensajesSe.Info("ha de seleccionar los elementos de los que quiere ver su dirección");
                return;
            }

            const parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(Ajax.Param.idsDeElementos, this.InfoSelector.IdsSeleccionados));
            ApiDePeticiones.LeerDirecciones(this, this.Controlador, parametros).
                then((peticion) => {
                    this.DespuesDeLeerDirecciones(peticion);

                })
                .catch((peticion) => {
                    ApiDePeticiones.EmitirError(peticion);
                });
        }

        private DespuesDeLeerDirecciones(peticion: ApiDeAjax.DescriptorAjax) {
            const filas: Array<any> = peticion.resultado.datos;
            if (!filas || filas.length === 0) {
                MensajesSe.Info("no hay direcciones a mostrar");
                return;
            }

            const ltrChincheta = ltrPropiedades.Callejero.Chincheta;
            const direcciones: Array<GestorDeMapas.IDireccionEstructurada> = filas.map(fila => {
                const tipoDeVia = ObtenerPropiedad(fila, ltrChincheta.TipoDeVia, '');
                const nombreCalle = ObtenerPropiedad(fila, ltrChincheta.Calle, '');
                const numero = ObtenerPropiedad(fila, ltrChincheta.Numero, '');
                const calleCompleta = [tipoDeVia, nombreCalle, numero].filter(v => !IsNullOrEmpty(v)).join(' ');
                const direccion = {
                    calle: calleCompleta,
                    municipio: ObtenerPropiedad(fila, ltrChincheta.Municipio, ''),
                    provincia: ObtenerPropiedad(fila, ltrChincheta.Provincia, ''),
                    cp: ObtenerPropiedad(fila, ltrChincheta.Cp, ''),
                    pais: ObtenerPropiedad(fila, ltrChincheta.Pais, ''),
                    calificador: ObtenerPropiedad(fila, ltrChincheta.Calificador, ''),
                    informacion: ObtenerPropiedad(fila, ltrChincheta.Informacion, ''),
                    href: ObtenerPropiedad(fila, ltrChincheta.hRef, ''),
                } as GestorDeMapas.IDireccionEstructurada;
                return direccion;
            });

            if (!this.ModalMostrarDirecion)
                this.ModalMostrarDirecion = GestorDeMapas.ConstruirModalParaMostrarDirecion();

            GestorDeMapas.MostrarChinchetasEnElMapa(this.ModalMostrarDirecion, direcciones);
        }

        public AntesDeSalir() {
            PonerCapa();
            try {
                this.AccionesAntesDeSalir();

                this.Estado.Sacar(ltrClaveDeEstado.filtrosUrl);
                this.Estado.Guardar();
                EntornoSe.Historial.Persistir();
            }
            catch (error) {
                MensajesSe.MostraExcepcion(error, "AntesDeSalir", MensajesSe.enumTipoMensaje.error);
            }
            finally {
                QuitarCapa();
            }
        }

        protected GuardarEstadosDeExpansores(): void {
            if (this.IdNegocio == 0)
                return null;

            let parametros: Array<Parametro> = new Array<Parametro>();
            let datosDeEntrada: Array<Parametro> = new Array<Parametro>();

            let datosParaGuardar = ApiDelCrud.EstadosDeLosExpansores(this.crudDeEdicion.PanelDeEditar);
            parametros.push(new Parametro(Ajax.Param.datosPeticion, datosParaGuardar));

            ApiDePeticiones.ProcesarPeticion(this, this.Controlador, this.IdNegocio, ltrMenus.eventosDeMf.Comun.GuardarEstadosDeExpansores, parametros, datosDeEntrada)
                .then((peticion) => {
                    this.DespuesDeGuardarEstadosDeExpansores(peticion);
                })
                .catch((peticion) => {
                    ApiDePeticiones.EmitirError(peticion);
                });
        }

        private DespuesDeGuardarEstadosDeExpansores(peticion: ApiDeAjax.DescriptorAjax) {
        }

        public AccionesAntesDeSalir(): void {
            super.AccionesAntesDeSalir();
            MapearAlDiccionario.Filtros(this.PanelFiltro, this.Estado);
        }

        public RestrictorPor(propiedad: string): Tipos.Restrictor {
            let restrictores: Tipos.Restrictor[] = this.Estado.Obtener(ltrClaveDeEstado.restrictoresUrl) as Tipos.Restrictor[];
            if (NoDefinido(restrictores))
                return undefined;
            return restrictores.find(restrictor => restrictor.Propiedad === propiedad.toLocaleLowerCase());
        }

        public HayRestrictorPor(propiedad: string): boolean {
            return Definido(this.RestrictorPor(propiedad));
        }

        public MostrarOcultarVisorDeDetalle(): void {
            if (!Definido(this.VisorDeDetalle)) return;

            if (this.InfoSelector.Seleccionados.length === 0 || EsDispositvoMovil()) {
                this.OcultarPanelDeGraficos();
                return;
            }

            if (this.InfoSelector.Seleccionados.length === 1 && this.VisorDeDetalle.classList.contains(ltrCss.crud.mostrarDetalle)) {
                ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarDetalle);
                this.EditarEnPanelDeGraficos(true);
                return;
            }


            if (this.EstaVisualizandoUnSeleccionado && Definido(this.PanelDeTotales) && !this.MostrandoTotales && !this.MostrandoArchivos) {
                this.MostrarDatosTotales();
                return;
            }

            if (this.VisorDeDetalle.classList.contains(ltrCss.crud.mostrarDetalle)) {
                ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarDetalle);
                this.EditarEnPanelDeGraficos(true);
            }
            else {

                if (this.InfoSelector.Seleccionados.length === 1) {
                    if (this.MostrandoArchivos) {
                        this.OcultarPanelDeGraficos();
                        return;
                    }
                    this.PonerElPanelDeArchivosEnElVisorDeGraficos();
                    return;
                }

                this.OcultarPanelDeGraficos();
                return;
            }
        }

        public OcultarVisorDeDetalle(): void {
            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.ocultarDetalle);
            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarArchivos);
            if (!Definido(this.VisorDeDetalle))
                return;
            if (ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarDetalle)) {
                this.OcultarPanelDeGraficos();
            }
        }

        public EditarEnPanelDeGraficos(mostrarDto: boolean): void {
            if (this.modoTrabajo !== enumModoTrabajo.mantenimiento || !Definido(this.ContenedorDeTablaConGraficos) || EsDispositvoMovil())
                return;

            if (this.VisorDeDetalle?.classList.contains(ltrCss.crud.mostrarDetalle)) {
                if (this.InfoSelector.Seleccionados.length > 1 && Definido(this.PanelDeTotales)) {
                    ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
                }
                else {
                    ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
                }
                return;
            }

            if (this.MostrandoArchivos && this.InfoSelector.Seleccionados.length > 1) {
                if (Definido(this.PanelDeTotales))
                    this.MostrarDatosTotales();
                else
                    this.OcultarPanelDeGraficos();
                return;
            }

            if (this.InfoSelector.Seleccionados.length > 0 && mostrarDto) {
                this.MostrarPanelDeGraficos(this.InfoSelector.Seleccionados.length);

                if (this.InfoSelector.Seleccionados.length === 1) {
                    if (!this.MostrandoTotales) {
                        this.MostrarDatosPrincipales(this.InfoSelector.IdsSeleccionados[0])
                    }
                    else
                        this.MostrarDatosTotales();
                }
                else {
                    this.MostrarDatosTotales();
                }
            }
            else {
                this.OcultarPanelDeGraficos();
            }
        }

        // además de no estar oculto ha de tener sitio: al anular la selección (o buscar, o estrechar la ventana) sólo se ensancha
        // la parte izquierda hasta ocuparlo todo (OcultarContenedorDeGraficos) y el panel se queda sin ancho
        private get PanelDeGraficosAbierto(): boolean {
            return Definido(this.ContenedorDeGraficos) && !this.ContenedorDeGraficos.classList.contains(ltrCss.divNoVisible)
                && Definido(this.Splitter) && !this.Splitter.classList.contains(ltrCss.divNoVisible)
                && this.ContenedorDeTabla.parentElement.clientWidth - this.ContenedorDeTabla.offsetWidth >= 100;
        }

        private MostrarPanelDeGraficos(cantidad: number) {
            if (!Definido(this.VisorDeDetalle))
                return;

            if (!this.VisorDeDetalle.classList.contains(ltrCss.crud.mostrarDetalle) && cantidad === 0) {
                this.OcultarPanelDeGraficos();
                return;
            }

            // en cualquier vista (tabla, fichas o árbol), con el panel ya abierto se respeta el ancho que tenga (p.ej. el dejado con el splitter)
            // al pasar a otro elemento
            const respetarElAncho = this.PanelDeGraficosAbierto;
            ApiControl.ExcluirCss(this.ContenedorDeGraficos, ltrCss.divNoVisible);
            ApiControl.ExcluirCss(this.Splitter, ltrCss.divNoVisible);
            if (!respetarElAncho)
                ApiVisorDeArchivos.MostrarContenedorDeGraficos();

            if (cantidad === 1) {
                if (!this.MostrandoTotales) {
                    this.PonerElPanelDeArchivosEnEdicion();
                    this.PonerElDtoEnElVisorDeGraficos();
                }
                return;
            }

            if (!Definido(this.PadreDelPanelDeTotales)) {

                if (Definido(this.PanelDeArchivos)) {
                    this.PonerElPanelDeArchivosEnElVisorDeGraficos();
                    return;
                }

                this.OcultarVisorDeDetalle();
                return;
            }
            this.PonerElDtoEnEdicion();

            //if (this.PadreDelPanelDeTotales === this.PanelDeTotales.parentElement)
            //    this.ContenedorDeGraficos.appendChild(this.PanelDeTotales);
        }

        private OcultarPanelDeGraficos() {

            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.ocultarDetalle);
            ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarDetalle);
            if (this.InfoSelector.Seleccionados.length > 1 && Definido(this.PanelDeTotales))
                ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
            else {
                ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
                ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarArchivos);
            }

            if (ApiControl.IncluirCss(this.ContenedorDeGraficos, ltrCss.divNoVisible)) {
                ApiControl.IncluirCss(this.Splitter, ltrCss.divNoVisible);
                this.PonerElPanelDeTotalesEnEdicion();
                this.PonerElPanelDeArchivosEnEdicion();
                ApiVisorDeArchivos.OcultarContenedorDeGraficos();
            }
        }

        protected MostrarDatosPrincipales(id: number) {
            const parametros: Array<Parametro> = this.crudDeEdicion.ParametrosParaLeerElementoPorId();
            ApiDePeticiones.LeerElementoPorId(this, this.Controlador, id, parametros, id)
                .then((peticion) => this.MapearDatosPrincipales(peticion))
                .catch((peticion) => this.SiHayErrorAlLeerElemento(peticion));
        }

        private async MostrarDatosTotales() {
            if (!Definido(this.PanelDeTotales))
                return;

            this.PonerElPanelDeTotalesEnElVisorDeGraficos();

            try {
                ApiPanel.BlanquearControlesDeIU(this.PanelDeTotales);
                const filtros: Array<Parametro> = new Array<Parametro>();
                const clausulas = this.ObtenerFiltrosParaLasSeleccionadas();
                filtros.push(new Parametro(Ajax.Param.filtro, clausulas));
                const peticion = await ApiDePeticiones.Totales(this, this.Controlador, 0, -1, filtros);
                const totales = peticion.resultado.datos;
                MapearAlPanel.ElObjeto(this.PanelDeTotales, totales, ModoAcceso.enumModoDeAccesoDeDatos.Consultor);

                const contenedorControles = this.PanelDeTotales;
                if (Definido(contenedorControles))
                    ApiDeGraficos.InsertarGraficaDeTotales(contenedorControles, this.ContenedorDeGraficos);

                this.MostrandoTotales = true;
            }
            catch (error) {
                this.MostrandoTotales = false;
                MensajesSe.MostraExcepcion(error)
                this.OcultarVisorDeDetalle();
            }
        }


        private async MostrarArchivos() {
            if (!Definido(this.PanelDeArchivos))
                return;

            this.PonerElPanelDeArchivosEnElVisorDeGraficos();

            try {
                ApiPanel.BlanquearControlesDeIU(this.PanelDeTotales);
                const filtros: Array<Parametro> = new Array<Parametro>();
                const clausulas = this.ObtenerFiltrosParaLasSeleccionadas();
                filtros.push(new Parametro(Ajax.Param.filtro, clausulas));
                const peticion = await ApiDePeticiones.Totales(this, this.Controlador, 0, -1, filtros);
                const totales = peticion.resultado.datos;
                MapearAlPanel.ElObjeto(this.PanelDeTotales, totales, ModoAcceso.enumModoDeAccesoDeDatos.Consultor);

                const contenedorControles = this.PanelDeTotales;
                if (Definido(contenedorControles))
                    ApiDeGraficos.InsertarGraficaDeTotales(contenedorControles, this.ContenedorDeGraficos);

                this.MostrandoTotales = true;
            }
            catch (error) {
                this.MostrandoTotales = false;
                MensajesSe.MostraExcepcion(error)
                this.OcultarVisorDeDetalle();
            }
        }

        private PonerElPanelDeTotalesEnElVisorDeGraficos() {
            this.PonerElDtoEnEdicion();
            this.PonerElPanelDeArchivosEnEdicion();

            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarDetalle);
            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
            if (this.InfoSelector.Seleccionados.length === 1)
                ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarArchivos);
            else
                ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.ocultarDetalle);

            if (this.PadreDelPanelDeTotales === this.PanelDeTotales.parentElement)
                this.ContenedorDeGraficos.appendChild(this.PanelDeTotales);

            ApiControl.ExcluirCss(this.ContenedorDeGraficos, ltrCss.crud.grid.ScrollHorizontalEnGraficos);
        }


        private PonerElPanelDeArchivosEnElVisorDeGraficos() {
            this.PonerElDtoEnEdicion();
            if (this.ContenedorDeGraficos === this.PanelDeTotales?.parentElement) {
                this.PadreDelPanelDeTotales.appendChild(this.PanelDeTotales);
                this.ContenedorDeGraficos.innerText = "";
            }
            this.MostrandoTotales = false;
            this.MostrandoArchivos = true;
            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarDetalle);
            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
            ApiControl.ExcluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarArchivos);
            ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.ocultarDetalle);

            if (this.PadreDelPanelDeArchivos === this.PanelDeArchivos.parentElement)
                this.ContenedorDeGraficos.appendChild(this.PanelDeArchivos);
            ApiControl.ExcluirCss(this.PanelDeArchivos, ltrCss.divNoVisible);
            this.crudDeEdicion.InicializarSoloArchivos(this.InfoSelector.IdsSeleccionados[0]);

            ApiControl.ExcluirCss(this.ContenedorDeGraficos, ltrCss.crud.grid.ScrollHorizontalEnGraficos);
        }

        private PonerElDtoEnElVisorDeGraficos() {
            this.MostrandoTotales = false;
            this.MostrandoArchivos = false;
            if (this.ContenedorDeGraficos === this.PanelDeTotales?.parentElement) {
                this.PadreDelPanelDeTotales.insertBefore(this.PanelDeTotales, this.PadreDelPanelDeTotales.appendChild(this.PanelDeTotales));
                this.ContenedorDeGraficos.innerText = "";
            }

            if (this.EstaElDtoEnEdicion)
                this.ContenedorDeGraficos.appendChild(this.crudDeEdicion.ContenedorDeDatosPrincipales);

            if (Definido(this.PanelDeTotales))
                ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.mostrarTotales);
            else
                ApiControl.IncluirCss(this.VisorDeDetalle, ltrCss.crud.ocultarDetalle);

            this.ActualizarScrollHorizontalDeGraficos();
        }

        // table_propiedad es el contenedor que renderiza los datos del elemento seleccionado
        // (DescriptorDeTabla.htmlRenderObjetoVacio). Si no cabe entero en div-graficos -p.ej.
        // porque el tablero de fichas se quedó con el 50% del ancho- se activa scroll horizontal.
        private ActualizarScrollHorizontalDeGraficos(): void {
            const tablaPropiedad = this.ContenedorDeGraficos?.querySelector('[name="table_propiedad"]') as HTMLElement;
            if (Definido(tablaPropiedad) && tablaPropiedad.scrollWidth > this.ContenedorDeGraficos.clientWidth)
                ApiControl.IncluirCss(this.ContenedorDeGraficos, ltrCss.crud.grid.ScrollHorizontalEnGraficos);
            else
                ApiControl.ExcluirCss(this.ContenedorDeGraficos, ltrCss.crud.grid.ScrollHorizontalEnGraficos);
        }

        protected PonerElDtoEnEdicion() {
            if (!this.EstaElDtoEnEdicion)
                this.crudDeEdicion.PadreContenedorDeDatosPrincipales.appendChild(this.crudDeEdicion.ContenedorDeDatosPrincipales);
        }


        public PonerElPanelDeArchivosEnEdicion() {
            this.MostrandoArchivos = false;
            if (!this.EstaElPanelDeArchivosEnEdicion)
                this.PadreDelPanelDeArchivos.appendChild(this.PanelDeArchivos);
        }

        private PonerElPanelDeTotalesEnEdicion() {
            this.MostrandoTotales = false;
            if (this.ContenedorDeGraficos === this.PanelDeTotales?.parentElement) {
                this.PadreDelPanelDeTotales.appendChild(this.PanelDeTotales);
                this.ContenedorDeGraficos.innerText = "";
            }
        }

        private MapearDatosPrincipales(peticion: ApiDeAjax.DescriptorAjax,) {
            const modo = ModoAcceso.Parsear(peticion.resultado.modoDeAcceso);
            if (modo === ModoAcceso.enumModoDeAccesoDeDatos.SinPermiso) {
                MensajesSe.Info("El usuario conectado no tiene permiso al elemento editado");
                this.OcultarPanelDeGraficos();
                return;
            }
            ApiPanel.BlanquearControlesDeIU(crudMnt.ContenedorDeGraficos, false);

            MapearAlPanel.ElObjeto(crudMnt.ContenedorDeGraficos, peticion.resultado.datos, ModoAcceso.enumModoDeAccesoDeDatos.Consultor, new Array<string>());

            this.DespuesDeMapearDatosPrincipales(peticion);

            // aquí llega el detalle real del elemento (TransicionesDisponibles/
            // MostrarModalParaAvanzar/IdTransicionParaDevolver/MostrarModalParaDevolver, que
            // solo se calculan al leer un elemento individual). Se cachea siempre, esté o no
            // activo el tablero de fichas en este momento: si luego se cambia de vista sin
            // cambiar de selección, ActualizarControlesDeTransicionDeFichas ya lo tiene
            // disponible sin esperar a una segunda petición.
            if (this.InfoSelector.Cantidad === 1) {
                this._detalleRealSeleccion = peticion.resultado.datos;
            }

            if (this._vistaDeFichasActiva && Definido(this._contenedorDeFichas) && this.InfoSelector.Cantidad === 1) {
                const tarjeta = this._contenedorDeFichas.querySelector<HTMLDivElement>(`[data-id="${this.InfoSelector.IdsSeleccionados[0]}"]`);
                if (Definido(tarjeta)) this.InicializarFicha(tarjeta, peticion.resultado.datos, true);
            }
        }

        // hook para que un negocio concreto (p.ej. Calles) añada contenido extra en
        // div-graficos justo tras mapear los datos principales de la fila seleccionada;
        // vacío por defecto, no afecta al resto de cruds.
        protected DespuesDeMapearDatosPrincipales(peticion: ApiDeAjax.DescriptorAjax): void {
        }

        private SiHayErrorAlLeerElemento(peticion: ApiDeAjax.DescriptorAjax) {
            this.OcultarPanelDeGraficos();
            if (peticion instanceof Error) {
                // no ha fallado la petición sino el código que pinta el elemento leído: se muestra la excepción real
                console.error(peticion);
                MensajesSe.Error("SiHayErrorAlLeerElemento", `Error al mostrar el elemento leído: ${(peticion as Error).message}`, (peticion as Error).stack);
                return;
            }
            if (Definido(peticion.resultado))
                MensajesSe.Error("SiHayErrorAlLeerElemento", peticion.resultado.mensaje, peticion.resultado.consola);
            else
                MensajesSe.Error("SiHayErrorAlLeerElemento", 'error al acceder a los datos', "No se ha podido resolver la petición para obtener los datos");
        }

        private EstadosDeExpansores() {
            let parametros: Array<Parametro> = new Array<Parametro>();
            let datosParaGuardar = ApiDelCrud.EstadosDeLosExpansores(this.crudDeEdicion.PanelDeEditar);
            parametros.push(new Parametro(Ajax.Param.datosPeticion, datosParaGuardar));
            return JSON.stringify(parametros);
        }

        private DisposicionDelEncolumnado() {
            let parametros: Array<Parametro> = new Array<Parametro>();
            let datosParaGuardar = ApiDeGrid.DisposicionDelEncolumnado(this.Tabla);
            parametros.push(new Parametro(Ajax.Param.datosPeticion, datosParaGuardar));
            return JSON.stringify(parametros);
        }

        private OrdenacionDelResultado() {
            let parametros: Array<Parametro> = new Array<Parametro>();
            let datosParaGuardar = ApiDeGrid.OrdenacionDelResultado(this.Ordenacion);
            parametros.push(new Parametro(Ajax.Param.datosPeticion, datosParaGuardar));
            return JSON.stringify(parametros);
        }

        private TamanoDelEncolumnado() {
            let parametros: Array<Parametro> = new Array<Parametro>();
            let datosParaGuardar = ApiDeGrid.TamanoDelEncolumnado(this.Tabla);
            parametros.push(new Parametro(Ajax.Param.datosPeticion, datosParaGuardar));
            return JSON.stringify(parametros);
        }


        public Inicializar(idPanelMnt: string) {
            this.Inicializando = true;
            try {
                if (Registro.EsClienteWeb()) {
                    Crud.crudMnt.ContenedorDeLosMenusDelCrud.classList.add('div-mnt-menu-contenedor-clienteWeb')
                    var ContenedorMenuCabeceraEdicion = Crud.crudMnt.crudDeEdicion.PanelDeEditar.querySelector('.contenedor-edicion-cabecera');
                    if (Definido(ContenedorMenuCabeceraEdicion)) {
                        ContenedorMenuCabeceraEdicion.classList.add('contenedor-edicion-cabecera-clienteWeb');
                    }
                    ApiControl.BloquearOpcionDeMenuPorNombre(Crud.crudMnt.ZonaDeMenu, ltrMenus.BarraDeMenu.Nuevo);
                    ApiPanel.OcultarPanel(Crud.crudMnt.ContenedorMenuDeFiltro);
                    ApiPanel.OcultarPanel(Crud.crudMnt.ContenedorMenuContextual);
                    ApiPanel.OcultarPanel(Crud.crudMnt.ContenedorMenuDeRelacion);
                }

                if (IsNullOrEmpty(idPanelMnt))
                    idPanelMnt = this.IdCuerpoCabecera;

                super.Inicializar(idPanelMnt);
                this.Estado.Agregar(ltrClaveDeEstado.guid, this.Guid);
                var seguirRetrocediendo = this.Estado.Sacar(ltrClaveDeEstado.SeguirRetrocediendo);
                if (seguirRetrocediendo)
                    EntornoSe.NavegarAtras();
                this.ModoTrabajo = enumModoTrabajo.mantenimiento;
                this.InicializarCrud();
            }
            catch (error) {
                this.Estado.Guardar();
                MensajesSe.Error("Inicializando el crud", `Error al inicializar el crud ${this.IdCuerpoCabecera}`, error.message);
            }
            finally {
                this.Inicializando = false;
            }
        }

        public async GuardarSituacionDeEspanes() {
            const params1 = {
                [Ajax.Param.idNegocio]: Encriptar(literal.ClaveDeEncriptacion, this.IdNegocio),
                [Ajax.Param.idVista]: Encriptar(literal.ClaveDeEncriptacion, this.IdVista),
                [Ajax.Param.peticion]: Encriptar(literal.ClaveDeEncriptacion, ltrMenus.eventosDeMf.Comun.GuardarEstadosDeExpansores)
            };
            const url1 = `/${this.Controlador}/${Ajax.EndPoint.ProcesarPeticion}?${new URLSearchParams(params1)}`;
            await fetch(url1, {
                method: 'POST',
                body: this.EstadosDeExpansores(),
                keepalive: true
            });
        }

        public async GuardarSituacionDeColumnas() {
            const params2 = {
                [Ajax.Param.idNegocio]: Encriptar(literal.ClaveDeEncriptacion, this.IdNegocio),
                [Ajax.Param.idVista]: Encriptar(literal.ClaveDeEncriptacion, this.IdVista),
                [Ajax.Param.peticion]: Encriptar(literal.ClaveDeEncriptacion, ltrMenus.eventosDeMf.Comun.DisposicionDelEncolumnado)
            };
            const url2 = `/${this.Controlador}/${Ajax.EndPoint.ProcesarPeticion}?${new URLSearchParams(params2)}`;
            await fetch(url2, {
                method: 'POST',
                body: this.DisposicionDelEncolumnado(),
                keepalive: true
            });
        }

        public async GuardarOrdenacionDelResultado() {
            // sin negocio (grids de consulta) se guarda por la vista, si la hay
            const sinNegocio = !Definido(this.EnumeradoDeNegocio) || this.EnumeradoDeNegocio == enumNegocio.No_Definido;
            if (!this.EsCrud || (sinNegocio && !(this.IdVista > 0)))
                return;

            const params2 = {
                [Ajax.Param.idNegocio]: Encriptar(literal.ClaveDeEncriptacion, this.IdNegocio),
                [Ajax.Param.idVista]: Encriptar(literal.ClaveDeEncriptacion, this.IdVista),
                [Ajax.Param.peticion]: Encriptar(literal.ClaveDeEncriptacion, ltrMenus.eventosDeMf.Comun.OrdenacionDelResultado)
            };
            const url2 = `/${this.Controlador}/${Ajax.EndPoint.ProcesarPeticion}?${new URLSearchParams(params2)}`;
            await fetch(url2, {
                method: 'POST',
                body: this.OrdenacionDelResultado(),
                keepalive: true
            });
        }

        public async GuardarTamanoDeColumnas() {
            const params2 = {
                [Ajax.Param.idNegocio]: Encriptar(literal.ClaveDeEncriptacion, this.IdNegocio),
                [Ajax.Param.idVista]: Encriptar(literal.ClaveDeEncriptacion, this.IdVista),
                [Ajax.Param.peticion]: Encriptar(literal.ClaveDeEncriptacion, ltrMenus.eventosDeMf.Comun.TamanoDelEncolumnado)
            };
            const url2 = `/${this.Controlador}/${Ajax.EndPoint.ProcesarPeticion}?${new URLSearchParams(params2)}`;
            await fetch(url2, {
                method: 'POST',
                body: this.TamanoDelEncolumnado(),
                keepalive: true
            });
        }

        protected Expansor_InyectarAccesoIA(): void {
            ApiPreguntasIa.InyectarAccesoIA(this);
        }

        public Expansor_ModalPreguntarIA(): void {
            ApiPreguntasIa.AbrirModal(this);
        }

        public LanzarPregunta(texto: string): void {
            ApiPreguntasIa.LanzarPregunta(this, texto);
        }

        private InicializarCrud(): void {
            ApiDelCrud.CambiarPanelActivoDelCrud(this.modoTrabajo);
            this.InicializarPanelDeFiltro(this.PanelFiltro);
            this.InicializarModalesDeFiltrado();

            if (!Registro.EsMovil()) {
                ApiVisorDeArchivos.ConfigurarEventosDeCambioDelAnchoContenedorDeTablaConGraficos();
            }
            ApiVisorDeArchivos.OcultarContenedorDeGraficos();

            if (Definido(this.ZonaDeMenu)) {
                ApiDeInicializacion.InicializarOpcionesDeMenu(this.ZonaDeMenu);
                ApiDeInicializacion.InicializarOpcionesDeMenuDeElemento(this.ZonaDeMenu);
            }

            ApiDeMenuFlotante.InicializarMenuFlotante(this.ContenedorMenuIndividual, ltrMenus.enumOrigen.crud, enumCssOpcionMenu.DeElemento, ModoAcceso.enumModoDeAccesoDeDatos.SinPermiso);
            if (Registro.EsClienteWeb())
                ApiDeMenuFlotante.AplicarClienteWeb(Crud.crudMnt.ContenedorMenuIndividual, 0);
            else
                ApiDeMenuFlotante.AplicarBaja(ltrMenus.enumOrigen.crud, this.ContenedorMenuIndividual, false, ModoAcceso.enumModoDeAccesoDeDatos.SinPermiso);

            ApiDeMenuFlotante.InicializarMenuFlotante(this.ContenedorMenuDeRelacion, ltrMenus.enumOrigen.crud, enumCssOpcionMenu.DeElemento, ModoAcceso.enumModoDeAccesoDeDatos.SinPermiso);
            ApiDeMenuFlotante.AplicarBaja(ltrMenus.enumOrigen.crud, this.ContenedorMenuDeRelacion, false, ModoAcceso.enumModoDeAccesoDeDatos.SinPermiso);

            //inyectarBotonPegarFecha();

            if (this.ModoAccesoAlNegocio === undefined) {
                var parametros = new Array<Parametro>();
                parametros.push(new Parametro(Ajax.Param.modo, enumModoTrabajo.mantenimiento))
                parametros.push(new Parametro(ltrPropiedades.Negocio.PlantillaDeFiltrado.Vista, this.Titulo))
                parametros.push(new Parametro(Ajax.Param.descriptor, this.Descriptor))
                this._errorAlLeerDatosParaInicializarVista = false;
                ApiDePeticiones.LeerDatosParaInicializarVista(this, this.Controlador, this.NombreDeNegocio, parametros)
                    .then((peticion) => {
                        this.DespuesDeLeerDatosParaInicializarVista(peticion)
                    })
                    .catch((peticion) => {
                        this.ErrorAlLeerModoAccesoAlNegocio(peticion);
                    }
                    );
            }
            else {
                ModoAcceso.AplicarModoDeAccesoALasOpcionesDelNegocio(this.OpcionesGenerales, this.ModoAccesoAlNegocio);
                this.DespuesDeInicializarCrud(this.ModoAccesoAlNegocio);
                this.CargarGrid();
            }
        }

        private IndicarSiHayFiltrosEnAlgunaModal(): void {
            if (this.HayQueIrACrear) return;
            let divs: NodeListOf<HTMLDivElement> = this.Cuerpo.querySelectorAll(`div[${atControl.tipoModal}=${enumTipoDeModal.ModalDeFiltrado}`) as NodeListOf<HTMLDivElement>;
            for (let i: number = 0; i < divs.length; i++)
                this.IndicaSiHayFiltros(divs[i]);
        }

        private InicializarModalesDeFiltrado(): void {
            let divs: NodeListOf<HTMLDivElement> = this.Cuerpo.querySelectorAll(`div[${atControl.tipoModal}=${enumTipoDeModal.ModalDeFiltrado}`) as NodeListOf<HTMLDivElement>;
            for (let i: number = 0; i < divs.length; i++)
                this.InicializarPanelDeFiltro(divs[i]);
        }

        public InicializarControlesDeFiltro(div: HTMLDivElement): void {
            this.InicializarPanelDeFiltro(div);
        }

        protected InicializarPanelDeFiltro(div: HTMLDivElement): void {
            ApiDeInicializacion.InicializarEditores(div);
            ApiDeInicializacion.InicializarListasDeElementos(div);
            ApiDeInicializacion.InicializarListasDinamicas(div);
            ApiDeInicializacion.InicializarSelectoresDeFecha(div);
            ApiDeInicializacion.InicializarEntreFechas(div);
            ApiDeInicializacion.Checkes(div);
            ApiDeInicializacion.ListasDeValores(div, false);
            this.InicializarSelectores(div);
            ApiDeCriterioDeTexto.Inicializar(div);
        }

        protected EditarRegistro() {
            let parametros: Array<Parametro> = this.DefinirParametrosParaCargarElGrid(atGrid.accion.buscar);
            let datosDeEntrada = new DatosPeticionNavegarGrid(this, atGrid.accion.buscar, 0);
            ApiDePeticiones.CargarGrid(this, this.Navegador.Controlador, atGrid.accion.buscar, 0, this.Navegador.Cantidad, datosDeEntrada, parametros)
                .then((peticion) => {
                    this.InicializarRestrictoresDeFiltradoSegunId(peticion.resultado.datos.total == 1 ? peticion.resultado.datos.registros[0] : undefined);
                    this.DatosDelGrid.InicializarCache();
                    this.CrearFilaDelIdEnElGrid(peticion);
                })
                .catch((peticion) => this.SiHayErrorAlCargarElGrid(peticion));
        }

        private _vistaDeFichasActiva: boolean = false;
        public get VistaDeFichasActiva(): boolean {
            return this._vistaDeFichasActiva;
        }
        private _contenedorDeFichas: HTMLDivElement = null;

        private _vistaDeArbolActiva: boolean = false;
        public get VistaDeArbolActiva(): boolean {
            return this._vistaDeArbolActiva;
        }
        private _arbol: VistaDeArbol = null;
        private _ordenDelArbol: string = ltrOrdenesDelArbol[0];

        // si splitter/div-graficos ya estaban visibles (selección con detalle abierto) antes
        // de pulsar por primera vez el botón de fichas. Al volver a la tabla: si esto es false
        // se fuerza a ocultarlos de nuevo (aunque EditarEnPanelDeGraficos los haya vuelto a
        // mostrar por haber una ficha seleccionada); si es true, se dejan como estén.
        private _graficosVisiblesAntesDeAlternarFichas: boolean = false;

        // El botón alterna entre: Tabla -> Fichas por Estado -> Fichas por Tipo ->
        // (si UsaPrioridad) Fichas por Prioridad -> (si UsaProveedor) Fichas por Proveedor -> Árbol -> Tabla.
        // Los pasos entre agrupaciones de fichas no recargan del servidor, solo reagrupan la
        // misma colección ya leída.
        protected _propiedadDeAgrupacionDeFichas: string = ltrModoPresentacion.estado;
        private _ultimosRegistrosDeFichas: any[] = null;

        // detalle real (LeerPorIdParaEditar) del último elemento único leído vía
        // MostrarDatosPrincipales, tanto desde la tabla como desde una ficha; se usa para
        // habilitar bien los botones de transición aunque se cambie de vista entre medias
        private _detalleRealSeleccion: any = null;

        // modo de presentación (grid, fichas por estado o fichas por tipo) guardado para
        // este usuario y negocio; se lee al inicializar el crud y se aplica tras cargar los datos
        private _modoDePresentacionGuardado: string = enumModoDePresentacion.Grid;

        // secuencia de agrupaciones que recorre el botón de alternar vista de fichas
        private static readonly _secuenciaDeAgrupacionesDeFichas = [
            ltrModoPresentacion.estado,
            ltrModoPresentacion.tipo,
            ltrModoPresentacion.prioridad,
            ltrModoPresentacion.proveedor,
            ltrModoPresentacion.cliente
        ];

        private get ModoDePresentacionActual(): string {
            if (this._vistaDeArbolActiva) return enumModoDePresentacion.Arbol;
            if (!this._vistaDeFichasActiva) return enumModoDePresentacion.Grid;
            switch (this._propiedadDeAgrupacionDeFichas) {
                case ltrModoPresentacion.tipo: return enumModoDePresentacion.FichasPorTipo;
                case ltrModoPresentacion.prioridad: return enumModoDePresentacion.FichasPorPrioridad;
                case ltrModoPresentacion.proveedor: return enumModoDePresentacion.FichasPorProveedor;
                case ltrModoPresentacion.cliente: return enumModoDePresentacion.FichasPorCliente;
                default: return enumModoDePresentacion.FichasPorEstado;
            }
        }

        // devuelve la siguiente propiedad de agrupación del ciclo de fichas, o null si toca
        // pasar al árbol (fin del ciclo, o el negocio nusaproo soporta el siguiente paso)
        protected SiguientePropiedadDeAgrupacionDeFichas(actual: string): string {
            if (actual === ltrModoPresentacion.estado)
                return ltrModoPresentacion.tipo;
            if (actual === ltrModoPresentacion.tipo && this._usaPrioridad)
                return ltrModoPresentacion.prioridad;
            return null;
        }

        public AlternarVistaDeFichas(): void {
            if (this._vistaDeArbolActiva) {
                this.DesactivarVistaDeArbol();
            }
            else if (this._vistaDeFichasActiva) {
                const siguiente = this.SiguientePropiedadDeAgrupacionDeFichas(this._propiedadDeAgrupacionDeFichas);
                if (Definido(siguiente)) {
                    // se repinta la misma colección ya leída, sin recargar del servidor
                    this._propiedadDeAgrupacionDeFichas = siguiente;
                    this.PintarFichas(this._ultimosRegistrosDeFichas);
                    this.ActualizarTituloDeVistaDeFichas();
                }
                else {
                    this.OcultarLasFichas();
                    this.ActivarVistaDeArbol();
                }
            }
            else {
                this.ActivarVistaDeFichas(ltrModoPresentacion.estado);
            }
            this.GuardarModoYOrdenDelArbol();
        }

        // el orden de los niveles del árbol va con el modo, para recordarlo aunque se esté en otra vista
        private GuardarModoYOrdenDelArbol(): void {
            const orden = this._ordenDelArbol === ltrOrdenesDelArbol[0] ? '' : `${ltrSeparadorDelOrdenDelArbol}${this._ordenDelArbol}`;
            this.GuardarModoDePresentacion(`${this.ModoDePresentacionActual}${orden}`);
        }

        // activa la vista de fichas y carga los datos, agrupando desde el principio por la
        // propiedad indicada; se usa tanto al pulsar el botón (siempre 'estado') como al
        // aplicar, tras inicializar el crud, el modo guardado (que puede ser cualquiera)
        private ActivarVistaDeFichas(propiedadDeAgrupacionInicial: string): void {
            this._vistaDeFichasActiva = true;
            this._propiedadDeAgrupacionDeFichas = propiedadDeAgrupacionInicial;
            if (Definido(this.IconoVistaDeFichas)) ApiControl.IncluirCss(this.IconoVistaDeFichas, ltrCss.crud.grid.AlternarVistaFichasPulsada);

            this.RecordarLosGraficosVisibles();
            this.OcultarLaTabla();
            this.ActualizarTituloDeVistaDeFichas();
            this.AjustarOpcionesDelGrid();
            this.CargarFichas();
        }

        // snapshot de cómo estaban splitter/div-graficos justo antes de salir de la tabla,
        // para poder restaurar ese estado al volver a ella (ver VolverALaTabla)
        private RecordarLosGraficosVisibles(): void {
            this._graficosVisiblesAntesDeAlternarFichas = Definido(this.ContenedorDeGraficos)
                && !this.ContenedorDeGraficos.classList.contains(ltrCss.divNoVisible);
        }

        private OcultarLaTabla(): void {
            ApiControl.IncluirCss(this.RawContenedorDeTabla, ltrCss.divNoVisible);
            if (Definido(this.Splitter)) ApiControl.IncluirCss(this.Splitter, ltrCss.divNoVisible);
            if (Definido(this.ContenedorDeGraficos)) ApiControl.IncluirCss(this.ContenedorDeGraficos, ltrCss.divNoVisible);
        }

        private OcultarLasFichas(): void {
            this._vistaDeFichasActiva = false;
            this._propiedadDeAgrupacionDeFichas = ltrModoPresentacion.estado;
            if (Definido(this._contenedorDeFichas)) ApiControl.IncluirCss(this._contenedorDeFichas, ltrCss.divNoVisible);
        }

        // el árbol ocupa el sitio de la tabla; la paginación del grid no le aplica
        private ActivarVistaDeArbol(): void {
            this._vistaDeArbolActiva = true;
            if (Definido(this.IconoVistaDeFichas)) ApiControl.IncluirCss(this.IconoVistaDeFichas, ltrCss.crud.grid.AlternarVistaFichasPulsada);
            this.OcultarLaTabla();
            this.MostrarOcultarPaginacion(false);
            this.ActualizarTituloDeVistaDeFichas();
            this.AjustarOpcionesDelGrid();
            // el árbol no sabe mostrar sólo las seleccionadas, y con ello activo no se volvería a buscar
            if (this.EstaMostrandoLasSeleccionadas)
                this.MenuGrid_MostrarSoloSeleccionadas(this);

            if (!Definido(this._arbol)) {
                this._arbol = new VistaDeArbol(this, this._ordenDelArbol, (orden: string) => {
                    this._ordenDelArbol = orden;
                    this.GuardarModoYOrdenDelArbol();
                });
                this.ContenedorDeTablaConGraficos.insertBefore(this._arbol.Contenedor, this.Splitter);
                this.PonerElOrdenDelArbolEnElPie();
            }
            ApiControl.ExcluirCss(this._arbol.Contenedor, ltrCss.divNoVisible);
            ApiControl.ExcluirCss(this._arbol.Selector, ltrCss.divNoVisible);
            ApiVisorDeArchivos.OcultarContenedorDeGraficos();
            if (this.InfoSelector.Cantidad > 0)
                this.MostrarLaSeleccionEnElPanel();
            this._arbol.Refrescar();
        }

        private DesactivarVistaDeArbol(): void {
            this._vistaDeArbolActiva = false;
            if (Definido(this._arbol)) {
                ApiControl.IncluirCss(this._arbol.Contenedor, ltrCss.divNoVisible);
                ApiControl.IncluirCss(this._arbol.Selector, ltrCss.divNoVisible);
            }
            this.MostrarOcultarPaginacion(true);
            this.VolverALaTabla();
        }

        // del navegador del pie se mantienen sus botones; los div son la cantidad a leer y el cambio de página
        private MostrarOcultarPaginacion(mostrar: boolean): void {
            const navegador = this.Cuerpo.querySelector<HTMLElement>('.' + ltrCss.crud.grid.NavegadorDelPie);
            if (!Definido(navegador)) return;
            navegador.querySelectorAll<HTMLElement>(':scope > div').forEach((div) => {
                if (mostrar)
                    ApiControl.ExcluirCss(div, ltrCss.divNoVisible);
                else
                    ApiControl.IncluirCss(div, ltrCss.divNoVisible);
            });
        }

        // el orden de los niveles del árbol ocupa en el pie el sitio de la paginación
        private PonerElOrdenDelArbolEnElPie(): void {
            const navegador = this.Cuerpo.querySelector<HTMLElement>('.' + ltrCss.crud.grid.NavegadorDelPie);
            if (Definido(navegador)) navegador.append(this._arbol.Selector);
        }

        // deshabilita en el menú de opciones del pie las que no tienen efecto en la vista que se está mostrando:
        // seleccionar todo marca las filas de la tabla, resetear columnas es de la tabla y el árbol lee por ramas
        private AjustarOpcionesDelGrid(): void {
            const navegador = this.Cuerpo.querySelector<HTMLElement>('.' + ltrCss.crud.grid.NavegadorDelPie);
            if (!Definido(navegador)) return;

            const sinTabla = this._vistaDeFichasActiva || this._vistaDeArbolActiva;
            const opciones: [string, boolean][] = [
                [ltrCss.crud.grid.OpcionSeleccionarTodo, sinTabla],
                [ltrCss.crud.grid.OpcionResetearColumnas, sinTabla],
                [ltrCss.crud.grid.OpcionSoloSeleccionadas, this._vistaDeArbolActiva]
            ];
            opciones.forEach(([claseDeLaOpcion, deshabilitar]) => {
                const opcion = navegador.parentElement.querySelector<HTMLElement>('.' + claseDeLaOpcion)?.parentElement;
                if (!Definido(opcion)) return;
                if (deshabilitar)
                    ApiControl.IncluirCss(opcion, ltrCss.crud.grid.OpcionDelGridDeshabilitada);
                else
                    ApiControl.ExcluirCss(opcion, ltrCss.crud.grid.OpcionDelGridDeshabilitada);
            });
        }

        // anular la selección desmarca las filas de la tabla: hay que desmarcar también las fichas y los nodos del árbol
        public MenuGrid_DeselecionarTodasLasFilas(grid: GridDeDatos = null) {
            super.MenuGrid_DeselecionarTodasLasFilas(grid);
            if (Definido(grid) && grid !== this) return;

            if (Definido(this._contenedorDeFichas)) {
                this._contenedorDeFichas.querySelectorAll<HTMLElement>('.' + ltrCss.crud.grid.TarjetaFichaSeleccionada)
                    .forEach((tarjeta) => ApiControl.ExcluirCss(tarjeta, ltrCss.crud.grid.TarjetaFichaSeleccionada));
                this.ActualizarControlesDeTransicionDeFichas();
            }
            if (Definido(this._arbol)) this._arbol.MarcarSeleccionados();
        }

        public RefrescarArbol(): void {
            if (Definido(this._arbol)) this._arbol.Refrescar();
        }

        // click en un elemento del árbol: como en las fichas, sin control reemplaza la selección y con control la amplía
        public AlternarSeleccionDesdeElArbol(registro: any, ctrlKey: boolean): void {
            const id = Numero(ObtenerPropiedad(registro, 'id', 0));
            const yaSeleccionado = this.InfoSelector.IdsSeleccionados.indexOf(id) >= 0;

            if (!ctrlKey) {
                this.DeseleccionarTodasLasFichas();
                if (yaSeleccionado) {
                    this.EditarEnPanelDeGraficos(false);
                    return;
                }
            }
            else if (yaSeleccionado) {
                this.QuitarDelSelector(this, id);
                this.EditarEnPanelDeGraficos(this.InfoSelector.Cantidad > 0);
                return;
            }

            this.AnadirAlInfoSelector(this, new Elemento(registro, 'nombre'));
            this.MostrarLaSeleccionEnElPanel();
        }

        public EditarDesdeElArbol(registro: any): void {
            this.DeseleccionarTodasLasFichas();
            this.AnadirAlInfoSelector(this, new Elemento(registro, 'nombre'));
            this.IraEditar();
        }

        // 'mostrarDetalle' presente en VisorDeDetalle significa que el panel está OCULTO
        // (ver EstaVisualizandoUnSeleccionado): se simula la pulsación del botón para que se
        // despliegue; si ya estaba visible, basta con refrescarlo
        private MostrarLaSeleccionEnElPanel(): void {
            const visorOculto = !Definido(this.VisorDeDetalle) || this.VisorDeDetalle.classList.contains(ltrCss.crud.mostrarDetalle);
            if (visorOculto)
                EventosDelMantenimiento(ltrEventos.Mnt.MostrarOcultarVisorDeDetalle, undefined);
            else
                this.EditarEnPanelDeGraficos(true);
        }

        private DesactivarVistaDeFichas(): void {
            this.OcultarLasFichas();
            this.VolverALaTabla();
        }

        private VolverALaTabla(): void {
            if (Definido(this.IconoVistaDeFichas)) ApiControl.ExcluirCss(this.IconoVistaDeFichas, ltrCss.crud.grid.AlternarVistaFichasPulsada);
            ApiControl.ExcluirCss(this.RawContenedorDeTabla, ltrCss.divNoVisible);
            if (Definido(this.Splitter)) ApiControl.IncluirCss(this.Splitter, ltrCss.divNoVisible);
            if (Definido(this.ContenedorDeGraficos)) ApiControl.IncluirCss(this.ContenedorDeGraficos, ltrCss.divNoVisible);
            this.ActualizarTituloDeVistaDeFichas();
            this.AjustarOpcionesDelGrid();

            // si se seleccionaron fichas estando en el tablero, sus filas en la tabla
            // todavía no están marcadas (la tabla no se repinta al cambiar de vista)
            this.SincronizarMarcasDeLaTablaConElInfoSelector();

            // ContenedorDeTabla ya resuelve de nuevo al div-grid-tabla real: primero lo deja
            // al ancho máximo y luego, si había algo seleccionado (p.ej. veníamos de
            // seleccionar una ficha), EditarEnPanelDeGraficos vuelve a mostrar
            // splitter+gráficos con el 60/40 habitual.
            ApiVisorDeArchivos.OcultarContenedorDeGraficos();
            if (EsDispositvoMovil())
                return;
            this.EditarEnPanelDeGraficos(this.InfoSelector.Cantidad > 0);

            // si splitter/div-graficos no estaban visibles antes de entrar en fichas, se
            // fuerza a que sigan ocultos aunque EditarEnPanelDeGraficos los haya mostrado por
            // haber una ficha seleccionada; si sí estaban visibles, se dejan como han quedado.
            // Se reutiliza OcultarPanelDeGraficos (no un ocultado manual) porque además de
            // esconder splitter/graficos y recalcular el ancho, sincroniza el botón
            // menu-de-detalle (quita menu-de-detalle-visible, pone menu-de-detalle-oculto) para
            // que no se quede mostrando "visible" mientras el panel está realmente oculto.
            if (!this._graficosVisiblesAntesDeAlternarFichas) {
                this.OcultarPanelDeGraficos();
            }
        }

        // el title inicial ya lo renderiza el servidor con el plural correcto del negocio
        // ("Ver <plural> en tablero por estado"); se reutiliza esa misma palabra para
        // recomponer el title en cada cambio de modo, sin tener que exponerla aparte al cliente
        private _pluralParaTituloDeFichas: string = undefined;
        private ObtenerPluralParaTituloDeFichas(): string {
            if (!Definido(this._pluralParaTituloDeFichas)) {
                const tituloActual = Definido(this.BotonVistaDeFichas) ? this.BotonVistaDeFichas.getAttribute('title') : '';
                const coincidencia = /^Ver (.+) en/.exec(tituloActual || '');
                this._pluralParaTituloDeFichas = Definido(coincidencia) ? coincidencia[1] : '';
            }
            return this._pluralParaTituloDeFichas;
        }

        private TextoDePropiedadDeAgrupacion(propiedad: string): string {
            switch (propiedad) {
                case ltrModoPresentacion.tipo: return 'tipo';
                case ltrModoPresentacion.prioridad: return 'prioridad';
                case ltrModoPresentacion.proveedor: return 'proveedor';
                case ltrModoPresentacion.cliente: return 'cliente';
                default: return 'estado';
            }
        }

        // el title del botón siempre anuncia a qué modo se pasará en la siguiente pulsación
        private ActualizarTituloDeVistaDeFichas(): void {
            if (!Definido(this.BotonVistaDeFichas)) return;

            const plural = this.ObtenerPluralParaTituloDeFichas();
            let titulo: string = `Ver ${plural} en grid`;
            if (!this._vistaDeArbolActiva) {
                const siguiente = this._vistaDeFichasActiva
                    ? this.SiguientePropiedadDeAgrupacionDeFichas(this._propiedadDeAgrupacionDeFichas)
                    : ltrModoPresentacion.estado;
                titulo = Definido(siguiente)
                    ? `Ver ${plural} en tablero por ${this.TextoDePropiedadDeAgrupacion(siguiente)}`
                    : `Ver ${plural} en árbol`;
            }
            this.BotonVistaDeFichas.setAttribute('title', titulo);
        }

        private SincronizarMarcasDeLaTablaConElInfoSelector(): void {
            const idsSeleccionados = this.InfoSelector.IdsSeleccionados;

            const celdasId = this.ChecksDeSeleccion;
            for (let j = 0; j < celdasId.length; j++) {
                const seleccionada = idsSeleccionados.indexOf(Numero(celdasId[j].value)) >= 0;
                const idCheck = celdasId[j].id.replace(`.${atControl.id}`, `.${ltrMantenimiento.CheckDeSeleccion}`);
                const check = document.getElementById(idCheck) as HTMLInputElement;
                if (!Definido(check) || check.checked === seleccionada) continue;

                if (seleccionada)
                    ApiDeGrid.MarcarFila(check);
                else
                    ApiDeGrid.DesmarcarFila(check);
            }
        }

        private CargarFichas(): void {
            let parametros: Array<Parametro> = this.DefinirParametrosParaCargarElGrid(atGrid.accion.buscar);
            let datosDeEntrada = new DatosPeticionNavegarGrid(this, atGrid.accion.buscar, 0);
            ApiDePeticiones.CargarGrid(this, this.Navegador.Controlador, atGrid.accion.buscar, 0, this.Navegador.Cantidad, datosDeEntrada, parametros)
                .then((peticion) => {
                    this._ultimosRegistrosDeFichas = peticion.resultado.datos.registros;
                    this.PintarFichas(this._ultimosRegistrosDeFichas);
                })
                .catch((peticion) => this.SiHayErrorAlCargarElGrid(peticion));
        }

        // índice (1-20) dentro de la paleta fila-estado-N / texto-fila-estado-N para un id de
        // estado o de tipo; 0 si no hay id (no se pinta color)
        private IndiceDeColorPorId(id: number): number {
            return id > 0 ? (id % 20) + 1 : 0;
        }

        // clases de color (sin el prefijo borde-/texto-) que trae PrioridadGrid para el
        // registro, ya sin la clase de forma/fondo del semáforo del grid
        public ClasesDeColorDePrioridad(registro: any): string[] {
            const prioridadGrid: string = ObtenerPropiedad(registro, 'PrioridadGrid', '');
            return prioridadGrid.split(ltrSimbolos.separadorDeCss).filter((clase) => clase && clase !== ltrCss.SemaforoEnGrid);
        }

        public PintarFichas(registros: any[]): void {
            // puede llegar null/undefined si se aplica el modo guardado al iniciar el crud y
            // todavía no hay datos cargados (o si el negocio no tiene registros)
            if (!Definido(registros)) registros = [];

            if (!Definido(this._contenedorDeFichas)) {
                this._contenedorDeFichas = document.createElement('div');
                ApiControl.IncluirCss(this._contenedorDeFichas, ltrCss.crud.grid.VistaFichas);
                // se inserta antes del splitter, en el lugar de div-grid-tabla, para que al
                // seleccionar una ficha el splitter y div-graficos puedan mostrarse a su derecha
                this.ContenedorDeTablaConGraficos.insertBefore(this._contenedorDeFichas, this.Splitter);
            }
            this._contenedorDeFichas.innerHTML = '';
            ApiControl.ExcluirCss(this._contenedorDeFichas, ltrCss.divNoVisible);

            const propiedadDeAgrupacion = this._propiedadDeAgrupacionDeFichas;
            const grupos = new Map<string, any[]>();
            registros.forEach((r) => {
                const clave = ObtenerPropiedad(r, propiedadDeAgrupacion, '');
                if (!grupos.has(clave)) grupos.set(clave, []);
                grupos.get(clave).push(r);
            });

            const idsSeleccionados = this.InfoSelector.IdsSeleccionados;

            // por Estado las columnas se ordenan por DeProceso.OrdenEstado (orden del flujo:
            // las de orden menor quedan más a la izquierda); por Prioridad, de más a menos prioritaria;
            // en el resto de agrupaciones, alfabéticamente.
            const gruposOrdenados = [...grupos.entries()].sort((a, b) => {
                if (propiedadDeAgrupacion === ltrModoPresentacion.prioridad) return ltrOrdenDePrioridades.indexOf(a[0]) - ltrOrdenDePrioridades.indexOf(b[0]);
                if (propiedadDeAgrupacion !== ltrModoPresentacion.estado) return a[0].localeCompare(b[0]);
                const ordenA = Numero(ObtenerPropiedad(a[1][0], ltrPropiedades.Elemento.DeProceso.OrdenEstado, 0));
                const ordenB = Numero(ObtenerPropiedad(b[1][0], ltrPropiedades.Elemento.DeProceso.OrdenEstado, 0));
                return ordenA - ordenB;
            });

            let primeraTarjeta: HTMLDivElement = null;
            let primerRegistro: any = null;

            gruposOrdenados.forEach(([clave, tareas]) => {
                const columna = document.createElement('div');
                ApiControl.IncluirCss(columna, ltrCss.crud.grid.ColumnaFichas);

                const cabecera = document.createElement('div');
                ApiControl.IncluirCss(cabecera, ltrCss.crud.grid.CabeceraColumnaFichas);
                cabecera.textContent = `${clave} (${tareas.length})`;
                columna.append(cabecera);

                tareas.forEach((t) => {
                    const tarjeta = document.createElement('div');
                    ApiControl.IncluirCss(tarjeta, ltrCss.crud.grid.TarjetaFicha);
                    const id = Numero(ObtenerPropiedad(t, 'id', 0));
                    tarjeta.dataset.id = String(id);
                    if (idsSeleccionados.indexOf(id) >= 0) ApiControl.IncluirCss(tarjeta, ltrCss.crud.grid.TarjetaFichaSeleccionada);

                    if (!Definido(primeraTarjeta)) {
                        primeraTarjeta = tarjeta;
                        primerRegistro = t;
                    }

                    // se calculan una sola vez para reutilizarlos tanto en el borde de la
                    // tarjeta como en el color del texto de los campos Estado/Tipo/Prioridad
                    const indiceColorEstado = this.IndiceDeColorPorId(Numero(ObtenerPropiedad(t, ltrPropiedades.Elemento.DeProceso.IdEstado, 0)));
                    const indiceColorTipo = this.IndiceDeColorPorId(Numero(ObtenerPropiedad(t, ltrPropiedades.Elemento.ConTipo.IdTipo, 0)));
                    const clasesDeColorDePrioridad = this._usaPrioridad ? this.ClasesDeColorDePrioridad(t) : [];

                    if (propiedadDeAgrupacion !== ltrModoPresentacion.estado) {
                        // el encolumnado ya agrupa por tipo/prioridad/proveedor, así que el
                        // borde siempre se colorea por el estado del registro.
                        if (indiceColorEstado > 0) ApiControl.IncluirCss(tarjeta, `${ltrCss.filaEstado}-${indiceColorEstado}`);
                    }
                    else if (this._usaPrioridad) {
                        // no se reutiliza tal cual la clase del semáforo (pintaría también el
                        // fondo/forma del círculo del grid); solo se toma el color para el borde.
                        clasesDeColorDePrioridad.forEach((clase) => ApiControl.IncluirCss(tarjeta, `borde-${clase}`));
                    }
                    else {
                        // encolumnado por estado y sin prioridad: el borde se colorea por tipo.
                        if (indiceColorTipo > 0) ApiControl.IncluirCss(tarjeta, `${ltrCss.filaEstado}-${indiceColorTipo}`);
                    }

                    // mismo title que ya recibe la fila equivalente en CrearCuerpoDeLaTabla
                    const detalle = ObtenerPropiedad(t, ltrPropiedades.Elemento.Descripcion, '');
                    if (detalle) tarjeta.setAttribute('title', detalle);

                    const cg = document.createElement('div');
                    cg.textContent = `CG: ${ObtenerPropiedad(t, 'cg', '')}`;
                    tarjeta.append(cg);

                    if (propiedadDeAgrupacion !== ltrModoPresentacion.tipo) {
                        const tipo = document.createElement('div');
                        tipo.textContent = `Tipo: ${ObtenerPropiedad(t, 'tipo', '')}`;
                        if (indiceColorTipo > 0) ApiControl.IncluirCss(tipo, `${ltrCss.textoFilaEstado}-${indiceColorTipo}`);
                        tarjeta.append(tipo);
                    }

                    // por Estado la cabecera de columna ya identifica el estado (o no
                    // aplica); por Prioridad y por Proveedor no, así que se añade como campo propio.
                    if (propiedadDeAgrupacion !== ltrModoPresentacion.estado) {
                        const estado = document.createElement('div');
                        estado.textContent = `Estado: ${ObtenerPropiedad(t, ltrPropiedades.Elemento.DeProceso.Estado, '')}`;
                        if (indiceColorEstado > 0) ApiControl.IncluirCss(estado, `${ltrCss.textoFilaEstado}-${indiceColorEstado}`);
                        tarjeta.append(estado);
                    }

                    const nombre = document.createElement('div');
                    nombre.textContent = ObtenerPropiedad(t, 'nombre', '');
                    tarjeta.append(nombre);

                    // por Prioridad ya se agrupa por prioridad en la cabecera de columna, así que
                    // no se repite; en el resto de agrupaciones se muestra bajo el nombre si aplica.
                    if (this._usaPrioridad && propiedadDeAgrupacion !== ltrModoPresentacion.prioridad) {
                        const prioridad = document.createElement('div');
                        prioridad.textContent = `Prioridad: ${ObtenerPropiedad(t, 'Prioridad', '')}`;
                        clasesDeColorDePrioridad.forEach((clase) => ApiControl.IncluirCss(prioridad, `texto-${clase}`));
                        tarjeta.append(prioridad);
                    }

                    // el segundo click de un doble click no alterna la selección (la quitaría): lo resuelve el doble click
                    tarjeta.addEventListener('click', (event: MouseEvent) => {
                        if (event.detail > 1) return;
                        this.AlternarSeleccionDeFicha(tarjeta, t, event.ctrlKey);
                    });
                    tarjeta.addEventListener('dblclick', (event: MouseEvent) => this.EditarFicha(tarjeta, t, event));
                    columna.append(tarjeta);
                });

                this._contenedorDeFichas.append(columna);
            });

            // Primero deja div-vista-fichas al ancho máximo (igual que hace la app con
            // div-grid-tabla cuando no hay selección). OcultarPanelDeGraficos solo repite este
            // cálculo si detecta un cambio de estado en el splitter/gráficos, así que se hace
            // aquí para no depender de ese detalle. Si el panel está abierto (repintado tras
            // editar, transitar, filtrar o cambiar de agrupación) se respeta su ancho.
            if (!this.PanelDeGraficosAbierto)
                ApiVisorDeArchivos.OcultarContenedorDeGraficos();

            if (this.InfoSelector.Cantidad === 0) {
                // si no quedó nada seleccionado (primera carga, o se filtró/recargó sin
                // selección previa), se selecciona automáticamente la primera ficha de la
                // primera columna, igual que si el usuario hubiera hecho click en ella
                // (SeleccionarFicha ya se encarga de mostrar el panel correspondiente).
                if (Definido(primeraTarjeta))
                    this.SeleccionarFicha(primeraTarjeta, primerRegistro);
            }
            else {
                // venías con selección de la tabla (una o varias): se muestra el panel con
                // el mismo mecanismo robusto que usa una selección manual por click. Si se
                // llamara directamente a EditarEnPanelDeGraficos con el visor oculto, este
                // se limita a anotar internamente si tocaría totales y no lo despliega.
                this.MostrarLaSeleccionEnElPanel();
            }

            // las tarjetas se han reconstruido de cero: si había fichas seleccionadas hay que
            // volver a insertarles los botones de transitar
            this.ActualizarControlesDeTransicionDeFichas();
        }

        // Doble click en una ficha: como en el grid (ver ManejadorDelClickEnElGrid), queda seleccionada sólo ella y se va a su edición.
        // Los enlaces de transitar y de observaciones de la ficha seleccionada tienen su propio click
        private EditarFicha(tarjeta: HTMLDivElement, registro: any, event: MouseEvent): void {
            if ((event.target as HTMLElement).closest('.' + ltrCss.crud.grid.AccionesFicha))
                return;
            this.DeseleccionarTodasLasFichas();
            ApiControl.IncluirCss(tarjeta, ltrCss.crud.grid.TarjetaFichaSeleccionada);
            this.AnadirAlInfoSelector(this, new Elemento(registro, 'nombre'));
            this.IraEditar();
        }

        private AlternarSeleccionDeFicha(tarjeta: HTMLDivElement, registro: any, ctrlKey: boolean): void {
            const id = Numero(ObtenerPropiedad(registro, 'id', 0));
            const yaSeleccionada = tarjeta.classList.contains(ltrCss.crud.grid.TarjetaFichaSeleccionada);

            if (!ctrlKey) {
                // sin control: la ficha pinchada reemplaza a la selección anterior
                this.DeseleccionarTodasLasFichas();
                if (yaSeleccionada) {
                    // era la única seleccionada: al reemplazar la selección por sí misma, queda deseleccionada
                    this.EditarEnPanelDeGraficos(false);
                    return;
                }
                this.SeleccionarFicha(tarjeta, registro);
                return;
            }

            // con control: añade o quita solo la pinchada, conservando el resto de la selección
            if (yaSeleccionada) {
                ApiControl.ExcluirCss(tarjeta, ltrCss.crud.grid.TarjetaFichaSeleccionada);
                this.QuitarDelSelector(this, id);
                this.EditarEnPanelDeGraficos(this.InfoSelector.Cantidad > 0);
                this.ActualizarControlesDeTransicionDeFichas();
                return;
            }

            this.SeleccionarFicha(tarjeta, registro);
        }

        private SeleccionarFicha(tarjeta: HTMLDivElement, registro: any): void {
            ApiControl.IncluirCss(tarjeta, ltrCss.crud.grid.TarjetaFichaSeleccionada);
            this.AnadirAlInfoSelector(this, new Elemento(registro, 'nombre'));
            this.MostrarLaSeleccionEnElPanel();
            this.ActualizarControlesDeTransicionDeFichas();
        }

        private DeseleccionarTodasLasFichas(): void {
            if (Definido(this._contenedorDeFichas)) {
                const seleccionadas = this._contenedorDeFichas.querySelectorAll<HTMLElement>('.' + ltrCss.crud.grid.TarjetaFichaSeleccionada);
                seleccionadas.forEach((tarjeta) => ApiControl.ExcluirCss(tarjeta, ltrCss.crud.grid.TarjetaFichaSeleccionada));
            }
            const idsSeleccionados = [...this.InfoSelector.IdsSeleccionados];
            idsSeleccionados.forEach((id) => this.QuitarDelSelector(this, id));
            this.ActualizarControlesDeTransicionDeFichas();
        }

        private ActualizarControlesDeTransicionDeFichas(): void {
            if (!Definido(this._contenedorDeFichas)) return;

            // se quitan de todas las tarjetas: se reconstruyen según la selección actual
            const acciones = this._contenedorDeFichas.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.grid.AccionesFicha);
            acciones.forEach((accion) => accion.remove());

            const seleccionados = this.InfoSelector.Seleccionados;
            if (seleccionados.length === 0) return;

            // solo se puede transitar si todas las fichas seleccionadas están en el mismo
            // estado, ya que todas van a transitar a la vez al mismo estado destino
            const idEstadoPatron = ObtenerPropiedad(seleccionados[0].Registro, ltrPropiedades.Elemento.DeProceso.IdEstado);
            const mismoEstado = seleccionados.every((elemento) =>
                ObtenerPropiedad(elemento.Registro, ltrPropiedades.Elemento.DeProceso.IdEstado) === idEstadoPatron);
            if (!mismoEstado) return;

            // con una única ficha seleccionada usamos el detalle real (TransicionesDisponibles/
            // MostrarModalParaAvanzar), que solo se calcula al leer el elemento individual
            // (GestorDeElementos.cs, LeerPorIdParaEditar). _detalleRealSeleccion lo cachea
            // MapearDatosPrincipales para el id actualmente seleccionado; si no coincide el id
            // (selección distinta, o aún no ha llegado la respuesta) se usa el registro "plano"
            // del listado y se trata como si no hubiera detalle real todavía.
            const idUnicoSeleccionado = seleccionados.length === 1 ? seleccionados[0].Id : undefined;
            const hayDetalleReal = Definido(idUnicoSeleccionado) && Definido(this._detalleRealSeleccion) &&
                Numero(ObtenerPropiedad(this._detalleRealSeleccion, literal.id, -1)) === idUnicoSeleccionado;

            const registroDeReferencia = hayDetalleReal ? this._detalleRealSeleccion : seleccionados[0].Registro;
            seleccionados.forEach((elemento) => {
                const tarjeta = this._contenedorDeFichas.querySelector<HTMLDivElement>(`[data-id="${elemento.Id}"]`);
                if (Definido(tarjeta)) this.InicializarFicha(tarjeta, registroDeReferencia, hayDetalleReal);
            });
        }

        private InicializarFicha(tarjeta: HTMLDivElement, registroDeReferencia: any, conDetalleReal: boolean): void {
            // si ya se habían insertado (p.ej. al refrescar con el detalle real tras
            // MapearDatosPrincipales), se quitan y se reconstruyen desde cero
            const anteriores = tarjeta.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.grid.AccionesFicha);
            anteriores.forEach((accion) => accion.remove());

            const acciones = document.createElement('div');
            ApiControl.IncluirCss(acciones, ltrCss.crud.grid.AccionesFicha);

            const enlaceObservacion = document.createElement('a');
            ApiControl.IncluirCss(enlaceObservacion, ltrCss.crud.grid.BotonObservacionFicha);
            const imgObservacion = document.createElement('img');
            ApiControl.IncluirCss(imgObservacion, ltrCss.crud.panelDeEdicion.Acciones.Observacion);
            imgObservacion.title = 'Añadir observación';
            enlaceObservacion.append(imgObservacion);
            enlaceObservacion.addEventListener('click', (event: MouseEvent) => {
                event.preventDefault();
                event.stopPropagation();
                this.NuevaObservacionDesdeFicha();
            });

            const enlaceDevolver = document.createElement('a');
            const imgDevolver = document.createElement('img');
            ApiControl.IncluirCss(imgDevolver, ltrCss.crud.panelDeEdicion.Acciones.Devolver);
            enlaceDevolver.append(imgDevolver);
            enlaceDevolver.addEventListener('click', (event: MouseEvent) => {
                event.preventDefault();
                event.stopPropagation();
                this.TransitarDevolverDesdeFicha(registroDeReferencia, conDetalleReal);
            });

            const enlaceAvanzar = document.createElement('a');
            const imgAvanzar = document.createElement('img');
            ApiControl.IncluirCss(imgAvanzar, ltrCss.crud.panelDeEdicion.Acciones.Avanzar);
            enlaceAvanzar.append(imgAvanzar);
            enlaceAvanzar.addEventListener('click', (event: MouseEvent) => {
                event.preventDefault();
                event.stopPropagation();
                this.TransitarAvanzarDesdeFicha(registroDeReferencia, conDetalleReal);
            });

            // izquierda: solo devolver. derecha: observación y avanzar agrupados
            const grupoDerecha = document.createElement('div');
            ApiControl.IncluirCss(grupoDerecha, ltrCss.crud.grid.AccionesFichaGrupo);
            grupoDerecha.append(enlaceObservacion, enlaceAvanzar);

            acciones.append(enlaceDevolver, grupoDerecha);
            tarjeta.append(acciones);

            // Devolver: igual que Avanzar, solo con selección única hay detalle real
            // (IdTransicionParaDevolver/MostrarModalParaDevolver); con varias seleccionadas se
            // deja siempre habilitado y decide el modal.
            if (!conDetalleReal) {
                ApiControl.HabilitarRef(enlaceDevolver);
                imgDevolver.title = 'Devolver';
            } else {
                const idTransicionParaDevolver = ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.IdTransicionParaDevolver, 0);
                if (!Definido(idTransicionParaDevolver)) {
                    ApiControl.DeshabilitarRef(enlaceDevolver);
                    imgDevolver.title = '';
                } else {
                    ApiControl.HabilitarRef(enlaceDevolver);
                    const transicionParaDevolver = ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.TransicionParaDevolver, 0);
                    imgDevolver.title = Definido(transicionParaDevolver) ? `${transicionParaDevolver}` : 'Devolver';
                }
            }

            if (!conDetalleReal) {
                ApiControl.HabilitarRef(enlaceAvanzar);
                imgAvanzar.title = 'Transitar';
                return;
            }

            const transicionesDisponibles = Numero(ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.TransicionesDisponibles, 0));
            if (transicionesDisponibles === 0) {
                ApiControl.DeshabilitarRef(enlaceAvanzar);
                imgAvanzar.title = '';
                return;
            }

            ApiControl.HabilitarRef(enlaceAvanzar);
            const transicionAplicable = ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.TransicionAplicable, 0);
            imgAvanzar.title = Definido(transicionAplicable) ? `${transicionAplicable}` : 'Transitar';
        }

        private TransitarAvanzarDesdeFicha(registroDeReferencia: any, conDetalleReal: boolean): void {
            const idTransicionAplicable = Numero(ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.IdTransicionAplicable, 0));

            if (conDetalleReal) {
                const transicionesDisponibles = Numero(ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.TransicionesDisponibles, 0));
                const mostrarModalParaAvanzar = ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.MostrarModalParaAvanzar, false);

                if (transicionesDisponibles === 1 && !mostrarModalParaAvanzar) {
                    this.TransitarDirectoDesdeFicha(idTransicionAplicable);
                    return;
                }
            }

            this.TransitarDesdeFicha(idTransicionAplicable);
        }

        private TransitarDevolverDesdeFicha(registroDeReferencia: any, conDetalleReal: boolean): void {
            const idTransicionParaDevolver = Numero(ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.IdTransicionParaDevolver, 0));

            if (conDetalleReal) {
                const mostrarModalParaDevolver = ObtenerPropiedad(registroDeReferencia, ltrPropiedades.Elemento.DeProceso.MostrarModalParaDevolver, false);
                if (!mostrarModalParaDevolver) {
                    this.TransitarDirectoDesdeFicha(idTransicionParaDevolver);
                    return;
                }
            }

            this.TransitarDesdeFicha(idTransicionParaDevolver);
        }

        // mismo mecanismo que NuevaObservacion en GestorDeEventos.ts (rama sin editor, la que
        // usa el menú flotante en modo mantenimiento): AbrirModalDeRelacionParaCrear con el
        // primer seleccionado. No exportada en GestorDeEventos.ts, así que se replica aquí en
        // vez de importarla.
        private NuevaObservacionDesdeFicha(): void {
            if (this.InfoSelector.Cantidad === 0) return;
            const idModal = `${this.crudDeEdicion.PanelDeEditar.id}-observaciones-${enumPostfijoTipoModal.ModalDeCrearRelacion}`;
            ApiDelCrud.AbrirModalDeRelacionParaCrear(idModal, atControl.idElemento.toLowerCase()
                , this.InfoSelector.Seleccionados[0].Id
                , this.InfoSelector.Seleccionados[0].Texto
                , this.IdNegocio
                , this.NombreDeNegocio);
        }

        private TransitarDesdeFicha(idTransicion: number): void {
            if (this.InfoSelector.Cantidad === 0) return;
            this.ModalTransitar_Abrir(this.InfoSelector.IdsSeleccionados[0], idTransicion);
        }

        private TransitarDirectoDesdeFicha(idTransicion: number): void {
            if (this.InfoSelector.Cantidad === 0) return;

            const idElemento = this.InfoSelector.IdsSeleccionados[0];
            const idEstado = ObtenerPropiedad(this.InfoSelector.LeerElemento(0).Registro, ltrPropiedades.Elemento.DeProceso.IdEstado);

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(ltrPropiedades.Negocio.idNegocio, this.IdNegocio));
            parametros.push(new Parametro(ltrPropiedades.Elemento.IdElemento, idElemento));
            parametros.push(new Parametro(ltrPropiedades.Transiciones.Origen, idEstado));
            parametros.push(new Parametro(Ajax.Param.idTransicion, idTransicion));

            ApiDePeticiones.Transitar(this, this.Controlador, Ajax.EndPoint.Transitar, parametros, new Array<Parametro>())
                .then((peticion) => this.DespuesDeTransitar(peticion))
                .catch((peticion) => {
                    ApiDePeticiones.EmitirError(peticion);
                    if (!this.EstoyEditandoConsultando) {
                        this.MenuGrid_DeselecionarTodasLasFilas();
                        this.CargarGrid();
                    }
                });
        }


        private TrasRestaurar(): void {
            if (this.Estado.Obtener(ltrClaveDeEstado.EditarAlVolver)) {
                this.Estado.Quitar(ltrClaveDeEstado.EditarAlVolver);
                this.Estado.Guardar();
                this.IraEditar();
            }
        }

        public PosicionarPanelesDelCuerpo(): void {
            if (this.ModoTrabajo === enumModoTrabajo.mantenimiento) {
                //this.PosicionarFiltro();
                //this.PosicionarGrid();
            }
        }

        public PosicionarFiltro(): void {
            this.PanelFiltro.style.position = 'fixed';
            let posicionFiltro: number = this.PosicionFiltro();
            this.PanelFiltro.style.top = `${posicionFiltro}px`;

            let bloques = this.PanelFiltro.getElementsByClassName('cuerpo-datos-filtro-bloque') as HTMLCollectionOf<HTMLDivElement>;
            let alturaDeBloques = 0;
            for (let i = 0; i < bloques.length; i++) {
                alturaDeBloques = alturaDeBloques + bloques[i].getBoundingClientRect().height;
            }
            let alturaCalculada: number = AlturaFormulario() * 20 / 100;
            this.PanelFiltro.style.height = alturaDeBloques < alturaCalculada
                ? `${alturaDeBloques}px`
                : `${alturaCalculada}px`;
        }

        private PosicionFiltro(): number {
            let alturaCabeceraPnlControl: number = AlturaCabeceraPnlControl();
            let alturaCabeceraMnt: number = this.CuerpoCabecera.getBoundingClientRect().height;
            return alturaCabeceraPnlControl + alturaCabeceraMnt;
        }


        public DespuesDeAplicarUnRestrictor(restrictor: Tipos.Restrictor): void {
            //método para sobrecargar que analiza el tipo de restrictor aplicado y obtirnr información de si se ha de restringir o mapear más información
            //P.eje: Al mapear una provincia al filtro de municipios, mapear el país
        }

        private InicializarSelectores(div: HTMLDivElement) {
            let selectores: NodeListOf<HTMLSelector> = div.querySelectorAll(`input[${atControl.tipo}="${ltrTipoControl.SelectorDeFiltro}"]`) as NodeListOf<HTMLSelector>;
            selectores.forEach((selector) => {
                let idModal: string = selector.getAttribute(atSelectorDeFiltro.idModal);
                let modal: ModalSeleccion = this._modalesDeSeleccionPorId.get(idModal);
                if (!modal) {
                    modal = new ModalSeleccion(idModal);
                    this._modalesDeSeleccionPorId.set(idModal, modal);
                    this.ModalesDeSeleccion.push(modal);
                }
                modal.InicializarModalDeSeleccion();
            });
        }

        private DespuesDeLeerDatosParaInicializarVista(peticion: ApiDeAjax.DescriptorAjax) {
            let mantenimiento: CrudMnt = peticion.llamador as CrudMnt;
            let modoDeAccesoAlNegocio = ModoAcceso.Parsear(peticion.resultado.modoDeAcceso);
            mantenimiento.ModoAccesoAlNegocio = modoDeAccesoAlNegocio;
            let estadosDelLosExpansores: Array<EstadoDeEspan> = ObtenerPropiedad(peticion.resultado.datos, ltrMantenimiento.Espanes, new Array<EstadoDeEspan>());
            if (estadosDelLosExpansores.length > 0) {
                this.AplicarExpansores(estadosDelLosExpansores);
            }
            if (Definido(this.ZonaDeMenu))
                ModoAcceso.AplicarModoDeAccesoALasOpcionesDelNegocio(mantenimiento.OpcionesGenerales, modoDeAccesoAlNegocio);
            if (Definido(this.ContenedorMenuContextual))
                ApiDeMenuFlotante.InicializarMenuFlotante(this.ContenedorMenuContextual, ltrMenus.enumOrigen.crud, enumCssOpcionMenu.DeVista, modoDeAccesoAlNegocio);
            if (Definido(this.ContenedorMenuDeFiltro))
                ApiDeMenuFlotante.InicializarMenuFlotante(this.ContenedorMenuDeFiltro, ltrMenus.enumOrigen.crud, enumCssOpcionMenu.DeVista, modoDeAccesoAlNegocio);

            let plantillasDeFiltrado: Array<PlantillaDeFiltrado> = ObtenerPropiedad(peticion.resultado.datos, ltrMantenimiento.Filtros, new Array<PlantillaDeFiltrado>());
            for (let i: number = 0; Definido(plantillasDeFiltrado) && i < plantillasDeFiltrado.length; i++) {
                ApiDeFiltro.IncluirPlantillaDeFiltrado(plantillasDeFiltrado[i]);
            }

            this._mapIndicadores = ObtenerPropiedad(peticion.resultado.datos, ltrMantenimiento.Indicadores, new Map<string, any>()) as Map<string, any>;
            //let mapIndicadores = new Map<string, any>(Object.entries(indicadores));
            if (this._mapIndicadores.size > 0) {
                this.AplicarIndicadores(this._mapIndicadores);
            }
            mantenimiento.DespuesDeInicializarCrud(modoDeAccesoAlNegocio);
        }

        protected AplicarIndicadores(mapIndicadores: Map<string, any>): void {

            this._capaConVinculados = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.CapaConVinculados);
            this._siempreEnConsulta = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.SiempreEnConsulta);
            this.TamanoDelVisor = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.TamanoDelVisor);
            this._iaUsada = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.IaUsada);
            this._usaTotalizador = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.UsaTotalizador);
            this._usaDirecciones = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.UsaDirecciones);

            // tamaño máximo de un archivo que se sube o se anexa (CFG_ARCHIVOS_MAXIMO_TAMAÑO): lo valida ApiDeArchivos antes de subirlo
            ApiDeArchivos.TamanoMaximoEnBytes = Numero(mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.ArchivosMaximoTamano));

            this._permitirFichas = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.PermitirFichas);
            if (this._permitirFichas && Definido(this.BotonVistaDeFichas)) {
                ApiControl.ExcluirCss(this.BotonVistaDeFichas, ltrCss.divNoVisible);
            }

            this._usaPrioridad = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.UsaPrioridades);

            let modoGuardado: string = mapIndicadores.get(ltrPropiedades.Entorno.Vista.Indicadores.ModoDePresentacion);
            const [modo, ordenDelArbol] = (Definido(modoGuardado) ? modoGuardado : enumModoDePresentacion.Grid).split(ltrSeparadorDelOrdenDelArbol);
            this._modoDePresentacionGuardado = modo;
            if (ltrOrdenesDelArbol.indexOf(ordenDelArbol) >= 0) this._ordenDelArbol = ordenDelArbol;
        }

        // secuencia de modos que recorre el botón de alternar vista de fichas
        private static readonly _secuenciaDeModosDePresentacion = [
            enumModoDePresentacion.FichasPorEstado,
            enumModoDePresentacion.FichasPorTipo,
            enumModoDePresentacion.FichasPorPrioridad,
            enumModoDePresentacion.FichasPorProveedor,
            enumModoDePresentacion.FichasPorCliente
        ];

        // aplica, tras cargar los datos del grid, el modo de presentación (fichas por estado,
        // tipo, prioridad o proveedor) que el usuario tenía guardado para este negocio la
        // última vez. Se activa la vista de fichas directamente en la agrupación objetivo (no
        // simulando varias pulsaciones del botón: cada pulsación de estado->tipo->... repinta de
        // forma síncrona la última colección leída, que todavía no existe la primera vez).
        private AplicarModoDePresentacionAlIniciar(): void {
            if (!this._permitirFichas || this._modoDePresentacionGuardado === enumModoDePresentacion.Grid)
                return;

            if (this._modoDePresentacionGuardado === enumModoDePresentacion.Arbol) {
                this.RecordarLosGraficosVisibles();
                this.ActivarVistaDeArbol();
                return;
            }

            const pasos = CrudMnt._secuenciaDeModosDePresentacion.indexOf(this._modoDePresentacionGuardado);
            if (pasos < 0) return;

            this.ActivarVistaDeFichas(CrudMnt._secuenciaDeAgrupacionesDeFichas[pasos]);
        }

        protected AplicarExpansores(estadosDelLosExpansores: Array<EstadoDeEspan>): void {
            let idEspanDelDto = ObtenerPropiedad(estadosDelLosExpansores[0], ltrEdicion.IdDelEspan);
            let espanDelDto = document.getElementById(this.crudDeEdicion.PanelDeEditar.id + '-dp') as HTMLDivElement;
            if (idEspanDelDto === espanDelDto.id) {
                ApiDelCrud.ExpandirContraer(espanDelDto, estadosDelLosExpansores[0]);
            }

            let detalles: NodeListOf<HTMLDivElement> = this.crudDeEdicion.PanelDeEditar.querySelectorAll(`.${ltrCss.Detalle.Contenedor}`) as NodeListOf<HTMLDivElement>;
            for (var i = 0; i < detalles.length; i++) {
                ApiDelCrud.AnalizarSiExpandirContraer(detalles[i], estadosDelLosExpansores);
            }

            let ampliaciones: NodeListOf<HTMLDivElement> = this.crudDeEdicion.PanelDeEditar.querySelectorAll(`.${ltrCss.Ampliacion.Contenedor}`) as NodeListOf<HTMLDivElement>;
            for (var i = 0; i < ampliaciones.length; i++) {
                ApiDelCrud.AnalizarSiExpandirContraer(ampliaciones[i], estadosDelLosExpansores);
            }

            let bloques: NodeListOf<HTMLDivElement> = this.crudDeEdicion.PanelDeEditar.querySelectorAll(`.${ltrCss.Bloque.Contenedor}`) as NodeListOf<HTMLDivElement>;
            for (var i = 0; i < bloques.length; i++) {
                ApiDelCrud.AnalizarSiExpandirContraer(bloques[i], estadosDelLosExpansores);
            }
        }

        protected ErrorAlLeerModoAccesoAlNegocio(peticion: ApiDeAjax.DescriptorAjax): void {
            try {
                ApiDeAjax.ErrorTrasPeticion("Leer modo de acceso al negocio", peticion);
            }
            finally {
                this._errorAlLeerDatosParaInicializarVista = true;
                this._siempreEnConsulta = true;
                ApiControl.BloquearMenu(this.Cuerpo);
            }
        }


        protected iniciarArrastre(event: MouseEvent, columna: HTMLDivElement) {
            event.preventDefault();
            event.stopPropagation();

            if (!columna.classList.contains(ltrCss.crud.columna)) return;

            // console.log('comienzo arrastre ' + columna.id);
            this.columnaQueEstoyArrastrando = columna;
            this.posicionInicialX = event.clientX;
            this.columnaQueEstoyArrastrando.classList.add(ltrCss.crud.arrastrando);
        }

        protected arrastrar(event: MouseEvent) {
            event.preventDefault();
            event.stopPropagation();

            if (Definido(this.columnaQueEstoyArrastrando)) {
                this.desplazamientoX = event.clientX - this.posicionInicialX;
            }
            else if (Definido(this.tituloQueEstoyMoviendo)) {
                this.MoviendoColumna(event);
            }
        }

        protected detenerArrastre(event: MouseEvent) {
            event.preventDefault();
            event.stopPropagation();

            if (!Definido(this.columnaQueEstoyArrastrando)) return;
            if (!this.columnaQueEstoyArrastrando.classList.contains(ltrCss.crud.columna)) return;

            //console.log('termino arrastre ' + this.columnaQueEstoyArrastrando.id + ', incremeto: ' + this.desplazamientoX);
            try {
                ApiDeGrid.ModificarTamano(this.Tabla, this.columnaQueEstoyArrastrando, this.desplazamientoX);
            }
            finally {
                this.LimpiarEstadoArrastre(event);
                this.GuardarTamanoDeColumnas();
            }
        }


        protected IniciarMoverColumna(event: MouseEvent, titulo: HTMLDivElement) {
            event.preventDefault();
            event.stopPropagation();
            this.tituloQueEstoyMoviendo = titulo;

            // Crear el tooltip si no existe
            this.toolTipMoviendose = document.getElementById('columnaMoviendose');
            if (!this.toolTipMoviendose) {
                this.toolTipMoviendose = document.createElement('div');
                this.toolTipMoviendose.id = 'columnaMoviendose';
                this.toolTipMoviendose.style.position = 'absolute';
                this.toolTipMoviendose.style.display = 'none';
                this.toolTipMoviendose.style.backgroundColor = '#fff';
                this.toolTipMoviendose.style.border = '1px solid #ccc';
                this.toolTipMoviendose.style.padding = '5px';
                this.toolTipMoviendose.style.zIndex = '1000';
                document.body.appendChild(this.toolTipMoviendose);
            }

            // Configurar el contenido del tooltip
            this.toolTipMoviendose.innerText = titulo.title || titulo.innerText; // Usa el title o el texto del elemento
            this.toolTipMoviendose.style.display = 'block'; // Mostrar el tooltip
        }

        protected MoviendoColumna(event: MouseEvent) {

            if (this.moviendomeEncimaDe) this.moviendomeEncimaDe.classList.remove(ltrCss.crud.tituloResaltado);
            if (!this.tituloQueEstoyMoviendo)
                return;

            // Actualizar la posición del tooltip

            if (this.toolTipMoviendose) {
                this.toolTipMoviendose.style.left = `${event.pageX + 10}px`; // Ajusta la posición del tooltip
                this.toolTipMoviendose.style.top = `${event.pageY + 10}px`; // Ajusta la posición del tooltip
            }

            const controlSobreElQueSeArrastra = event.currentTarget;
            let tituloSobreElQueMeMuevo: HTMLDivElement | undefined;

            if (controlSobreElQueSeArrastra instanceof HTMLAnchorElement) {
                tituloSobreElQueMeMuevo = (controlSobreElQueSeArrastra as HTMLAnchorElement).parentElement as HTMLDivElement;
            } else if (controlSobreElQueSeArrastra instanceof HTMLDivElement) {
                tituloSobreElQueMeMuevo = (controlSobreElQueSeArrastra as HTMLDivElement);
            }

            if (tituloSobreElQueMeMuevo.classList.contains(ltrCss.crud.tituloColumna) && tituloSobreElQueMeMuevo.id != this.tituloQueEstoyMoviendo.id) {
                this.moviendomeEncimaDe = tituloSobreElQueMeMuevo;
                tituloSobreElQueMeMuevo.classList.add(ltrCss.crud.tituloResaltado);
            }
        }


        protected PosicionarColumna(event: MouseEvent) {
            event.preventDefault();
            event.stopPropagation();


            try {
                if (!Definido(this.moviendomeEncimaDe))
                    return;

                const controlSobreElQueSeSuelta = event.currentTarget;
                let tituloSobreElQueSeSuelta: HTMLDivElement | undefined;
                if (controlSobreElQueSeSuelta instanceof HTMLAnchorElement) {
                    tituloSobreElQueSeSuelta = (controlSobreElQueSeSuelta as HTMLAnchorElement).parentElement as HTMLDivElement;
                } else if (controlSobreElQueSeSuelta instanceof HTMLDivElement) {
                    tituloSobreElQueSeSuelta = (controlSobreElQueSeSuelta as HTMLDivElement);
                }

                if (Definido(this.moviendomeEncimaDe)) this.moviendomeEncimaDe.classList.remove(ltrCss.crud.tituloResaltado);
                if (Definido(tituloSobreElQueSeSuelta) && tituloSobreElQueSeSuelta.classList.contains(ltrCss.crud.tituloColumna)) {
                    this.PosicionarLaColumna(this.tituloQueEstoyMoviendo.id, tituloSobreElQueSeSuelta.id);
                    this.GuardarSituacionDeColumnas();
                }
            } finally {
                this.LimpiarEstadoArrastre(event);
            }
        }


        protected DespuesDeInicializarCrud(modoAccesoAlNegocio: ModoAcceso.enumModoDeAccesoDeDatos) {
            try {

                var cabecera = this.Tabla.querySelector<HTMLDivElement>('.' + ltrCss.crud.thead);
                const columnas = cabecera.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.columna);

                for (let i = 1; i < columnas.length; i++) {
                    const columna = columnas[i];
                    columna.addEventListener('mousedown', (event) => this.iniciarArrastre(event, columna));
                    columna.addEventListener('mousemove', (event) => this.arrastrar(event));
                    columna.addEventListener('mouseup', (event) => this.detenerArrastre(event));
                }

                const titulos = cabecera.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.tituloColumna);
                for (let i = 1; i < titulos.length; i++) {
                    const titulo = titulos[i];
                    titulo.addEventListener('mousedown', (event) => this.IniciarMoverColumna(event, titulo));
                    titulo.addEventListener('mousemove', (event) => this.arrastrar(event));
                    titulo.addEventListener('mouseup', (event) => this.PosicionarColumna(event));
                }
                // Agregar evento mouseleave a la cabecera
                cabecera.addEventListener('mouseleave', (event) => this.LimpiarEstadoArrastre(event));

                this.Estado.ExtraerParametrosDeLaUrl();
                if (this.VengoDeUnPost) {
                    MapearAlCrud.FiltrosPasadosEnEstado(this);
                    MapearAlCrud.RestrictoresPasadosEnEstado(this);
                }
                MapearAlCrud.FiltrosDeLaUrl(this);
                MapearAlCrud.RestrictoresDeLaUrl(this);
                this.IndicarSiHayFiltrosEnAlgunaModal();
                let idEnLaUrl = ObtenerParametroUrl(ltrParametrosUrl.id, 0, false);
                if (this.Navegador.EsRestauracion) {
                    if (this.Grid.getAttribute(atGrid.cargando) != 'S') {
                        this.RestaurarPagina();
                    }
                }
                else {
                    if (idEnLaUrl > 0) {
                        ApiControl.OcultarOpcionDeMenuPorNombre(this.ZonaDeMenu, ltrMenus.BarraDeMenu.Nuevo);
                        ApiControl.OcultarOpcionDeMenuPorNombre(this.ZonaDeMenu, ltrMenus.BarraDeMenu.Borrar);
                        this.EditarRegistro();
                    }
                    else {
                        if (this.HayQueIrACrear) this.IraCrear();
                        else {
                            const parametros = ObtenerParametrosDeLaUrl()
                            if (parametros.find(p => p.clave === ltrParametrosUrl.miFiltro)) {
                                let miFiltro = ObtenerParametroUrl(ltrParametrosUrl.miFiltro, 0, false);
                                this.CargarGrid().then(() => {
                                    this.ProcesarOpcionMf(this.IdNegocio, `${ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla}_${miFiltro}`, true);
                                    this.AplicarModoDePresentacionAlIniciar();
                                });
                            }
                            else if (parametros.find(p => p.clave === ltrParametrosUrl.origenDePeticion && p.valor?.toLowerCase() === 'paneldecontrol')) {
                                const guidParam = parametros.find(p => p.clave === Ajax.Param.guidDeFiltros);
                                if (guidParam?.valor) {
                                    const filtros = ApiPreguntasIa.LeerFiltrosPorGuid(guidParam.valor);
                                    if (filtros) this.FiltrosPrecomputados = filtros;
                                }
                                this.CargarGrid().then(() => this.AplicarModoDePresentacionAlIniciar());
                            }
                            else {
                                for (let i = 0; i < parametros.length; i++) {
                                    const control = ApiControl.BuscarControl(this.PanelFiltro, parametros[i].clave, false);
                                    if (control && control instanceof HTMLSelectElement) {
                                        MapearAlControl.ListaDeValores(control, parametros[i].valor)
                                    }
                                }
                                this.CargarGrid().then(() => {
                                    this.AplicarModoDePresentacionAlIniciar();
                                    this.IrACrearSiNoHayElementos();
                                });
                            }
                        }
                    }
                }
            }
            finally {
                this.Estado.Guardar();
                ApiDeArchivos.ConfigurarDragAndDrop();
                this.OcultarMostrarFiltro();
            }
        }

        public ObtenerGrid(idModal: string): GridDeDatos {

            if (this.modoTrabajo === enumModoTrabajo.historial || (this.HayHistorial && this.EstoyEditandoConsultando))
                return this.crudHistorial;

            if (IsNullOrEmpty(idModal))
                return this;

            let grid: GridDeDatos = this.ModalDeSeleccionAsociada(idModal);
            if (Definido(grid))
                return grid;

            grid = this.ModalParaSeleccionAsociada(idModal);
            if (Definido(grid))
                return grid;

            grid = this.ModalParaConsultarRelacionesAsociada(idModal);
            if (Definido(grid))
                return grid;

            grid = this.ModalParaRelacionesAsociada(idModal);
            if (Definido(grid))
                return grid;

            grid = this.ModalParaImputarAsociada(idModal);
            if (Definido(grid))
                return grid;

            MensajesSe.EmitirMensajeDeExcepcion("ObtenerGrid", `Se busca la modal con id ${idModal} y no se ha encontrado`);
        }

        private ModalParaImputarAsociada(idModal: string): ModalParaImputar {
            for (let i: number = 0; i < this.ModalesParaImputar.length; i++) {
                let modal: ModalParaImputar = this.ModalesParaImputar[i];
                if (modal.IdModal === idModal)
                    return modal as ModalParaImputar;
            }
            return undefined;
        }

        private ModalParaRelacionesAsociada(idModal: string): ModalParaRelacionar {
            for (let i: number = 0; i < this.ModalesParaRelacionar.length; i++) {
                let modal: ModalParaRelacionar = this.ModalesParaRelacionar[i];
                if (modal.IdModal === idModal)
                    return modal as ModalParaRelacionar;
            }
            return undefined;
        }

        private ModalParaConsultarRelacionesAsociada(idModal: string): ModalParaConsultarRelaciones {
            for (let i: number = 0; i < this.ModalesParaConsultarRelaciones.length; i++) {
                let modal: ModalParaConsultarRelaciones = this.ModalesParaConsultarRelaciones[i];
                if (modal.IdModal === idModal)
                    return modal as ModalParaConsultarRelaciones;
            }
            return undefined;
        }

        private ModalParaSeleccionAsociada(idModal: string): ModalParaSeleccionar {
            for (let i: number = 0; i < this.ModalesParaSeleccionar.length; i++) {
                let modal: ModalParaSeleccionar = this.ModalesParaSeleccionar[i];
                if (modal.IdModal === idModal)
                    return modal as ModalParaSeleccionar;
            }
            return undefined;
        }

        private ModalDeSeleccionAsociada(idModal: string): ModalSeleccion {
            for (let i: number = 0; i < this.ModalesDeSeleccion.length; i++) {
                let modal: ModalSeleccion = this.ModalesDeSeleccion[i];
                if (modal.IdModal === idModal)
                    return modal as ModalSeleccion;
            }
            return undefined;
        }

        public ObtenerModalDeSeleccion(idModal: string): ModalSeleccion {
            for (let i: number = 0; i < this.ModalesDeSeleccion.length; i++) {
                let modal: ModalSeleccion = this.ModalesDeSeleccion[i];
                if (modal.IdModal === idModal)
                    return modal;
            }
            return undefined;
        }

        public ObtenerModalParaRelacionar(idModal: string): ModalParaRelacionar {
            for (let i: number = 0; i < this.ModalesParaRelacionar.length; i++) {
                let modal: ModalParaRelacionar = this.ModalesParaRelacionar[i];
                if (modal.IdModal === idModal)
                    return modal;
            }

            let modal: ModalParaRelacionar = new ModalParaRelacionar(this, idModal);
            this.ModalesParaRelacionar.push(modal);
            return modal;
        }

        public ObtenerModalParaImputar(idModal: string): ModalParaImputar {
            for (let i: number = 0; i < this.ModalesParaImputar.length; i++) {
                let modal: ModalParaImputar = this.ModalesParaImputar[i];
                if (modal.IdModal === idModal)
                    return modal;
            }

            let modal: ModalParaImputar = new ModalParaImputar(this, idModal);
            this.ModalesParaImputar.push(modal);
            return modal;
        }
        public ObtenerModalParaConsultarRelaciones(idModal: string): ModalParaConsultarRelaciones {
            for (let i: number = 0; i < this.ModalesParaConsultarRelaciones.length; i++) {
                let modal: ModalParaConsultarRelaciones = this.ModalesParaConsultarRelaciones[i];
                if (modal.IdModal === idModal)
                    return modal;
            }

            let modal: ModalParaConsultarRelaciones = new ModalParaConsultarRelaciones(this, idModal);
            this.ModalesParaConsultarRelaciones.push(modal);
            return modal;
        }

        public AbrirModalParaRelacionar(idModalParaRelacionar: string) {
            let modal: ModalParaRelacionar = this.ObtenerModalParaRelacionar(idModalParaRelacionar);
            if (modal === undefined)
                throw new Error(`Modal ${idModalParaRelacionar} no definida`);

            modal.AbrirModalDeRelacion();
        }

        public AbrirModalParaImputar(idModalParaImputar: string) {
            let modal: ModalParaImputar = this.ObtenerModalParaImputar(idModalParaImputar);
            if (modal === undefined)
                throw new Error(`Modal ${idModalParaImputar} no definida`);

            modal.AbrirModalParaImputar();
        }
        public AbrirModalParaConsultarRelaciones(idModalParaConsultar: string) {

            if (this.InfoSelector.Cantidad != 1)
                throw new Error("Debe seleccionar un elemento para poder consultar las relaciones");


            let modal: ModalParaConsultarRelaciones = this.ObtenerModalParaConsultarRelaciones(idModalParaConsultar);
            if (modal === undefined)
                throw new Error(`Modal ${idModalParaConsultar} no definida`);

            modal.AbrirModalParaConsultarRelaciones(this.InfoSelector.LeerElemento(0));
        }

        public ModalDeBorrado_Abrir() {
            if (this.InfoSelector.Cantidad == 0)
                throw new Error(`Debe seleccionar el elemento a borrar, ha seleccionado ${this.InfoSelector.Cantidad}`);

            this.modalDeBorrardo_Abrir();
        }

        private modalDeBorrardo_Abrir(): void {
            if (this.SoloConGrid) return;
            this.ModoTrabajo = enumModoTrabajo.borrando;
            //this.ModalDeBorrado.style.display = ltrStyle.display.block;
            //EntornoSe.AjustarModalesAbiertas();
            ApiPanel.AbrirModal(this.ModalDeBorrado);
            let mensaje: HTMLInputElement = document.getElementById(`${this._idModalBorrar}-mensaje`) as HTMLInputElement;
            if (this.InfoSelector.Cantidad > 1) {
                mensaje.value = "Seguro desea borrar todos los elementos seleccionados";
            }
            else {
                mensaje.value = "Seguro desea borrar el elemento seleccionado";
            }
        }

        public ModalDeBorrado_Borrar() {
            ApiDePeticiones.BorrarPorIds(this, this.Navegador.Controlador, this.InfoSelector.IdsSeleccionados, this.ParametrosOpcionalesBorrar())
                .then((peticion) => this.DespuesDeBorrar(peticion))
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }

        protected ParametrosOpcionalesBorrar(): Array<Parametro> {
            return new Array<Parametro>();
        }

        protected DespuesDeBorrar(peticion: ApiDeAjax.DescriptorAjax) {
            let mantenimiento: CrudMnt = peticion.llamador as CrudMnt;
            mantenimiento.ModoTrabajo = enumModoTrabajo.mantenimiento;
            mantenimiento.ModalDeBorrado_Cerrar();
            mantenimiento.InfoSelector.QuitarTodos();
            mantenimiento.CargarGrid();
        }


        public ModalDeBorrado_Cerrar() {
            this.ModoTrabajo = enumModoTrabajo.mantenimiento;
            ApiPanel.CerrarModal(this.ModalDeBorrado);
        }

        public IraEditar() {
            if (this.SoloConGrid) return;
            ApiDeMenuFlotante.CerrarMf(this.ContenedorDeLosMenusDelCrud);
            if (this.InfoSelector.Cantidad == 0) {
                MensajesSe.Error("IraEditar", "Debe marcar el elemento a editar");
                return;
            }
            this.crudDeEdicion.ComenzarEdicion(this.InfoSelector);
        }

        public IraHistorial(grabar: boolean = true) {
            if (this.SoloConGrid) return;
            ApiDeMenuFlotante.CerrarMf(this.ContenedorDeLosMenusDelCrud);
            if (this.InfoSelector.Cantidad == 0) {
                MensajesSe.Error("IraHistorial", "Debe marcar el proceso del que ver el historial");
                return;
            }

            if (this.EstoyEditando && this.crudDeEdicion.HayCambiosPendientes && grabar) {
                let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
                datosDeEntrada.push(new Parametro(ltrOperacion.AccionTrasGuardar, () => this.IraHistorial(false)));
                this.crudDeEdicion.Modificar(ltrOperacion.ModificarPorId, null, datosDeEntrada);
                return;
            }

            if (Registro.EsMovil() && this.EstoyEditandoConsultando) {
                this.crudHistorial.MostrarHistorial(this.crudDeEdicion.ElementoEditado);
                return;
            }

            const divDelVisor = this.crudDeEdicion.VisorDelHistorial;
            const divDelCuerpoDelHistorial = this.crudHistorial.ContenedorDelCuerpo;
            const divOpcionesHistorial = this.crudHistorial.ContenedorDelPie;


            if (this.EstoyEditandoConsultando && Definido(divDelVisor)) {

                if (this.crudDeEdicion.EstoyMostrandoHistorial) {
                    this.crudDeEdicion.MostrarOcultarHistorial();
                } else {
                    this.crudDeEdicion.MostrarHistorial();
                    this.crudDeEdicion.EstoyMostrandoHistorial = true;
                }

                if (divDelCuerpoDelHistorial.parentElement !== divDelVisor) {
                    divDelVisor.appendChild(divDelCuerpoDelHistorial);
                    this.crudDeEdicion.MenuDelHistorial.appendChild(divOpcionesHistorial);
                    this.crudDeEdicion.PanelDeEditar.appendChild(this.crudHistorial.ModalDeSucesos);
                }

                this.crudHistorial.MostrarHistorialEnEdicion(this.crudDeEdicion.ElementoEditado);
            }
            else {
                if (this.crudHistorial.EstaEnEdicion) {
                    this.crudHistorial.ContenedorDeLaCabecera.after(divDelCuerpoDelHistorial);
                    divDelCuerpoDelHistorial.after(divOpcionesHistorial);
                    divOpcionesHistorial.after(this.crudHistorial.ModalDeSucesos);
                }
                this.crudHistorial.MostrarHistorial(this.InfoSelector.Seleccionados[0]);
            }
        }

        public CerrarModalDeEdicion() {
            this.crudDeEdicion.EjecutarAcciones(ltrEventos.Edicion.Cerrar, null);
        }

        public ModificarElemento(idModal: string) {
            let modal: HTMLDivElement = Definido(idModal) ? document.getElementById(idModal) as HTMLDivElement : null;
            this.crudDeEdicion.EjecutarAcciones(ltrEventos.ModalEdicion.Modificar, modal);
        }

        public IraCrear() {
            if (this.SoloConGrid) return;
            this.crudDeCreacion.ComenzarCreacion();
        }

        // Si la url trae nuevosivacio=1 y, con los filtros/restrictores de la url aplicados, no hay ningún elemento, pasa directamente al modo
        // nuevo (los restrictores ya están mapeados en el panel de creación). Sólo si el usuario puede crear
        private IrACrearSiNoHayElementos(): void {
            if (ObtenerParametroUrl(ltrParametrosUrl.nuevoSiVacio, '', false) !== '1')
                return;
            if (this.Navegador.Total > 0)
                return;
            if (!EsTrue(this.CuerpoCabecera.getAttribute(atMantenimiento.permiteCrear)))
                return;
            this.IraCrear();
        }

        public CrearElemento() {
            this.crudDeCreacion.EjecutarAcciones(ltrEventos.Creacion.Crear);
        }

        public CerrarModalDeCreacion() {
            this.crudDeCreacion.EjecutarAcciones(ltrEventos.Creacion.Cerrar);
        }

        public CerrarModalDeFiltro(modal: HTMLDivElement): void {
            ApiPanel.OcultarModal(modal);
            this.IndicaSiHayFiltros(modal);
        }

        // deja los controles de la modal con su valor por defecto, sin cerrarla ni aplicar el filtro
        public LimpiarModalDeFiltro(modal: HTMLDivElement): void {
            this.InicializarControlesDeFiltro(modal);
            this.IndicaSiHayFiltros(modal);
        }


        public ModalDeTotales_TrasAbrir(modal: HTMLDivElement): void {

            var encolumnado = ApiDeGrid.Encolumnado(this.FilaCabecara);
            var html = ApiDeGrid.CrearHTMLParaOcultar(encolumnado);
            var div = document.getElementById(`contenedor_creacion_cuerpo_${this.IdCuerpoCabecera.replace('_mantenimiento', '')}-ocultar-columnas`);
            div.innerHTML = html;
        }

        public ModalDeTotales_Cerrar(modal: HTMLDivElement): void {
            ApiPanel.OcultarModal(modal);
        }


        // Icono de la cabecera de la columna de selección del grid: abre el panel para elegir las columnas visibles (en el servidor esta
        // opción no hace nada, ver BaseController.ProcesarOpcionMf); al abrirse se cumplimenta en ModalDeOcultarColumnas_TrasAbrir
        public AbrirPanelDeColumnas(): void {
            ApiPanel.AbrirModalDeDatos(`${this.IdCrud}-${ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_OcultarColumnas}`);
        }

        public ModalDeOcultarColumnas_TrasAbrir(modal: HTMLDivElement): void {

            var encolumnado = ApiDeGrid.Encolumnado(this.FilaCabecara);
            var html = ApiDeGrid.CrearHTMLParaOcultar(encolumnado);
            var div = document.getElementById(`contenedor_creacion_cuerpo_${this.IdCuerpoCabecera.replace('_mantenimiento', '')}-ocultar-columnas`);
            div.innerHTML = html;
        }

        public ModalDeOcultarColumnas_Aceptar(modal: HTMLDivElement): void {
            this.ModalDeOcultarColumnas_GuardarColumnasDelGrid(modal);
        }


        protected ModalDeOcultarColumnas_GuardarColumnasDelGrid(modal: HTMLDivElement): void {
            if (EsDispositvoMovil())
                return null;

            let parametros: Array<Parametro> = new Array<Parametro>();
            let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
            datosDeEntrada.push(new Parametro(Ajax.Modal.parametro, modal));
            let datosParaGuardar = ApiDeGrid.VisibilidadDeColumnas(modal);
            parametros.push(new Parametro(Ajax.Param.datosPeticion, datosParaGuardar));

            // sin negocio (grids de consulta) las columnas se guardan por la vista
            ApiDePeticiones.ProcesarPeticion(this, this.Controlador, this.IdNegocio, ltrMenus.eventosDeMf.Comun.GuardarColumnasDelGrid, parametros, datosDeEntrada, this.IdVista)
                .then((peticion) => {
                    this.DespuesDeGuardarColumnasDelGrid(peticion);
                })
                .catch((peticion) => {
                    ApiDePeticiones.EmitirError(peticion);
                });
        }

        private DespuesDeGuardarColumnasDelGrid(peticion: ApiDeAjax.DescriptorAjax) {
            var modal = ObtenerPropiedad(peticion.DatosDeEntrada, Ajax.Modal.parametro);
            try {
                ApiPanel.OcultarModal(modal);
                ApiDeGrid.AplicarVisibilidad(crudMnt.Tabla, modal);
            }
            finally {
                crudMnt.Tabla.setAttribute(atGrid.RecalcularPorcentajes, literal.true)
                crudMnt.AplicarTamanosAlEncolumnado();
                crudMnt.FilaCabecara = undefined;
            }
        }

        public ModalDeOcultarColumnas_Cerrar(modal: HTMLDivElement): void {
            ApiPanel.OcultarModal(modal);
            this.ModalDeOcultarColumnas_Resetear();
        }

        public ModalDeOcultarColumnas_Resetear(): void {
            let parametros: Array<Parametro> = new Array<Parametro>();
            let datosDeEntrada: Array<Parametro> = new Array<Parametro>();

            ApiDePeticiones.ProcesarPeticion(this, this.Controlador, this.IdNegocio, ltrMenus.eventosDeMf.Comun.EliminarColumnasDelGrid, parametros, datosDeEntrada, this.IdVista)
                .then((peticion) => {
                    PonerCapa();
                    window.location.reload();
                })
                .catch((peticion) => {
                    QuitarCapa();
                    ApiDePeticiones.EmitirError(peticion);
                });
        }

        public ModalDePedirDatos_TrasAbrir(modal: HTMLDivElement): void {
            var tipoctrl = ApiControl.BuscarListaDinamicaPorPropiedad(modal, ltrPropiedades.Elemento.ConTipo.Tipo)
            if (Definido(tipoctrl)) ApiDelCrud.Neg_Tras_Blanquear_CtrlTipo(tipoctrl);
            if (modal.id == (this.ModalEnviarElemento?.id ?? '')) {
                var restrictor = ApiControl.BuscarRestrictor(modal, ltrPropiedades.Elemento.IdElemento, ltrTipoControl.restrictorDeEdicion);
                let elemento = this.ElementoAEnviar;
                MapearAlControl.Restrictor(restrictor, elemento.id, elemento.texto);
                this.MostrarAdjuntosDeEnviarElemento(modal, elemento);
            }
        }

        // Div 'Adjuntos' de la modal de enviar elemento, como último hijo de la tabla de controles del Dto (table-enviarelementodto-nuevo);
        // no es una propiedad del Dto, se crea la primera vez que se abre la modal
        private AdjuntosDeEnviarElemento(modal: HTMLDivElement): HTMLDivElement {
            let adjuntos = modal.querySelector(`div.${ltrCss.EnviarElemento.Adjuntos}`) as HTMLDivElement;
            if (Definido(adjuntos)) return adjuntos;

            adjuntos = document.createElement('div');
            adjuntos.id = `${modal.id}-adjuntos`;
            ApiControl.IncluirCss(adjuntos, ltrCss.EnviarElemento.Adjuntos);

            let tabla = modal.querySelector(`#${ltrCss.EnviarElemento.IdDeLaTabla}`) as HTMLElement;
            if (!Definido(tabla))
                MensajesSe.EmitirMensajeDeExcepcion('AdjuntosDeEnviarElemento', `No se localiza la tabla '${ltrCss.EnviarElemento.IdDeLaTabla}' de la modal de enviar elemento`);
            tabla.appendChild(adjuntos);
            return adjuntos;
        }

        // Pone en 'Adjuntos' el enlace al elemento que se envía: el que el servicio de envío añade al cuerpo del correo (mismo formato que CompartirElemento)
        private MostrarAdjuntosDeEnviarElemento(modal: HTMLDivElement, elemento: { id: number, texto: string }): void {
            let adjuntos = this.AdjuntosDeEnviarElemento(modal);
            adjuntos.textContent = '';

            let titulo = document.createElement('label');
            titulo.textContent = 'Adjuntos';
            titulo.title = 'Enlaces que se añaden al final del correo';
            adjuntos.appendChild(titulo);

            const url = new URL(window.location.origin + window.location.pathname);
            url.searchParams.set('Id', elemento.id.toString());
            let enlace = document.createElement('a');
            enlace.href = url.toString();
            enlace.target = '_blank';
            enlace.textContent = elemento.texto;
            let fila = document.createElement('div');
            fila.appendChild(enlace);
            adjuntos.appendChild(fila);
        }

        // Elemento que envía la modal de enviar elemento: el que se está editando si la edición está abierta (se abre desde el botón junto a una
        // lista de usuarios, ver CrudEdicion.AnadirBotonesDeEnviarElemento) y, si no, el único seleccionado en el grid (ver GridDeDatos.EnviarElemento)
        private get ElementoAEnviar(): { id: number, texto: string } {
            if (this.EdicionAbierta) {
                let editado = this.crudDeEdicion.ElementoEditado;
                return { id: editado.Id, texto: editado.Texto };
            }
            return { id: this.InfoSelector.IdsSeleccionados[0], texto: this.InfoSelector.TextosSeleccionados[0] };
        }

        // Abre la modal de enviar elemento desde la edición, con el usuario indicado (el de la lista junto a la que se pulsó) como receptor
        public ModalEnviarElemento_AbrirDesdeEdicion(idUsuario: number, textoUsuario: string): void {
            let modal = this.ModalEnviarElemento;
            this.ModalDePedirDatos_TrasAbrir(modal);
            if (idUsuario > 0)
                MapearAlControl.ListaDinamica(ApiControl.BuscarListaDinamicaPorPropiedad(modal, ltrPropiedades.Entorno.EnviarElemento.Usuario), idUsuario, textoUsuario);
            ApiPanel.AbrirModal(modal);
        }

        public ModalDePedirDatos_Cerrar(modal: HTMLDivElement): void {
            ApiPanel.OcultarModal(modal);
        }

        public ModalDeMensaje_Cerrar(modal: HTMLDivElement): void {
            ApiPanel.OcultarModal(modal);
        }

        // Añade a la petición la versión (RowVersion) del elemento que se está editando (ver CrudEdicion.AnadirRowId)
        public AnadirRowId(parametros: Array<Parametro>): void {
            this.crudDeEdicion.AnadirRowId(parametros);
        }

        // La edición de un elemento está abierta, tanto si se puede modificar (editando) como si es de sólo consulta (consultando),
        // a diferencia de EstoyEditando, que en sólo consulta es falso
        public get EdicionAbierta(): boolean {
            return Definido(this.crudDeEdicion) && ApiPanel.EsVisible(this.crudDeEdicion.PanelDeEditar);
        }

        public get ModalEnviarCorreoExterno(): HTMLDivElement {
            return document.getElementById(`${this.IdCrud}-${ltrMenus.eventosDeMf.Comun.EnviarCorreoExterno}`) as HTMLDivElement;
        }

        private get ListaDeArchivosParaEnviar(): HTMLDivElement {
            let modal = this.ModalEnviarCorreoExterno;
            let lista = modal.querySelector(`div.${ltrCss.EnviarPorCorreo.ListaDeArchivos}`) as HTMLDivElement;
            if (Definido(lista)) return lista;

            // la lista depende del elemento, no es una propiedad del Dto: se añade al cuerpo de la modal, tras los controles del Dto
            let cuerpo = modal.querySelector(`div.${ltrCss.Modal.ContenedorEdicionCuerpo}`) as HTMLDivElement;
            let contenedor = document.createElement('div');
            let titulo = document.createElement('label');
            titulo.textContent = 'Archivos a enviar (se añade al cuerpo un enlace de descarga por cada uno marcado)';
            // en una sola línea, lo que no cabe se corta con '...': el texto completo queda en el title
            titulo.title = titulo.textContent;
            ApiControl.IncluirCss(titulo, ltrCss.EnviarPorCorreo.TituloDeLaLista);
            contenedor.appendChild(titulo);
            lista = document.createElement('div');
            ApiControl.IncluirCss(lista, ltrCss.EnviarPorCorreo.ListaDeArchivos);
            contenedor.appendChild(lista);
            cuerpo.appendChild(contenedor);
            return lista;
        }

        // Se abre desde el botón del correo de la edición (ver CrudEdicion.AnadirBotonDeEnviarPorCorreo)
        public ModalEnviarCorreoExterno_Abrir(correo: string, idElemento: number): void {
            let modal = this.ModalEnviarCorreoExterno;
            ApiPanel.BlanquearControlesDeIU(modal);
            modal.setAttribute(atModal.idElemento1, idElemento.toString());
            ApiControl.MapearEditor(modal, ltrPropiedades.Entorno.EnviarCorreoExterno.Para, correo);
            let lista = this.ListaDeArchivosParaEnviar;
            lista.innerHTML = '';

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(Ajax.Param.idNegocio, this.IdNegocio));
            parametros.push(new Parametro(ltrPropiedades.Entorno.EnviarCorreoExterno.IdElemento, idElemento));
            ApiDePeticiones.EjecutarPeticion(this, ltrControladores.SisDoc.Archivos, Ajax.Archivos.accion.LeerAnexadosDirectos, parametros, new Array<Parametro>())
                .then((peticion) => {
                    let archivos: Array<any> = peticion.resultado.datos;
                    // sin archivos anexados no hay nada que marcar: se oculta el bloque entero (título y lista); el panel se
                    // reutiliza para otros elementos, así que se vuelve a mostrar si los tiene
                    lista.parentElement.style.display = archivos.length === 0 ? 'none' : '';
                    for (let archivo of archivos) {
                        let fila = document.createElement('label');
                        let check = document.createElement('input');
                        check.type = 'checkbox';
                        check.value = ObtenerPropiedad(archivo, literal.id);
                        fila.appendChild(check);
                        fila.appendChild(document.createTextNode(ObtenerPropiedad(archivo, literal.nombre)));
                        lista.appendChild(fila);
                    }
                    ApiPanel.AbrirModal(modal);
                })
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }

        private ModalEnviarCorreoExterno_Enviar(modal: HTMLDivElement): void {
            let parametros: Array<Parametro> = new Array<Parametro>();
            ApiPanel.MapearControlesDesdeElPanelALaListaDeParametros(modal, parametros);
            parametros.push(new Parametro(Ajax.Param.idNegocio, this.IdNegocio));
            parametros.push(new Parametro(ltrPropiedades.Entorno.EnviarCorreoExterno.IdElemento, Numero(modal.getAttribute(atModal.idElemento1))));
            let marcados = Array.from(this.ListaDeArchivosParaEnviar.querySelectorAll('input[type=checkbox]:checked') as NodeListOf<HTMLInputElement>);
            parametros.push(new Parametro(Ajax.Param.ids, marcados.map(check => Numero(check.value))));
            ApiDePeticiones.EjecutarPeticion(this, ltrControladores.Entorno.Correos, Ajax.EndPoint.Entorno.Correos.EnviarCorreoExterno, parametros, new Array<Parametro>())
                .then((peticion) => {
                    MensajesSe.Info(peticion.resultado.mensaje);
                    this.ModalDePedirDatos_Cerrar(modal);
                    // el envío deja una traza en el elemento
                    this.crudDeEdicion?.RecargarGridDeTrazas();
                })
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }

        // Canal (WHATSAPP, TELEGRAM, SMS) y modo (CLIENTE, SERVIDOR) de los mensajes a un teléfono: los fijan las variables del sistema
        // CFG_Mensajeria_Canal y CFG_Mensajeria_Modo. Se piden al servidor una sola vez, al pintar el primer botón junto al teléfono, y se
        // recuerdan en ConfiguracionDeMensajesWeb; no viajan en el html del crud porque éste puede estar cacheado
        private peticionDeConfiguracionDeMensajesWeb: Promise<any>;
        public ConfiguracionDeMensajesWeb: { canal: string, modo: string };

        public LeerConfiguracionDeMensajesWeb(): Promise<{ canal: string, modo: string }> {
            if (!Definido(this.peticionDeConfiguracionDeMensajesWeb)) {
                this.peticionDeConfiguracionDeMensajesWeb = ApiDePeticiones.EjecutarPeticion(this, ltrControladores.Entorno.MensajesWeb, Ajax.EndPoint.Entorno.MensajesWeb.LeerConfiguracionDeMensajesWeb, new Array<Parametro>(), new Array<Parametro>())
                    .then((peticion) => {
                        this.ConfiguracionDeMensajesWeb = {
                            canal: ObtenerPropiedad(peticion.resultado.datos, ltrPropiedades.Entorno.EnviarMensajeWeb.Canal),
                            modo: ObtenerPropiedad(peticion.resultado.datos, ltrPropiedades.Entorno.EnviarMensajeWeb.Modo)
                        };
                        return this.ConfiguracionDeMensajesWeb;
                    })
                    .catch((peticion) => {
                        // variable mal definida: se avisa y se vuelve a intentar en la siguiente edición
                        this.peticionDeConfiguracionDeMensajesWeb = undefined;
                        ApiDePeticiones.EmitirError(peticion);
                        return undefined;
                    });
            }
            return this.peticionDeConfiguracionDeMensajesWeb;
        }

        public get ModalEnviarMensajeWeb(): HTMLDivElement {
            return document.getElementById(`${this.IdCrud}-${ltrMenus.eventosDeMf.Comun.EnviarMensajeWeb}`) as HTMLDivElement;
        }

        // Se abre desde el botón del teléfono de la edición (ver CrudEdicion.AnadirBotonDeEnviarMensajeWeb)
        public ModalEnviarMensajeWeb_Abrir(telefono: string, idElemento: number): void {
            let modal = this.ModalEnviarMensajeWeb;
            ApiPanel.BlanquearControlesDeIU(modal);
            modal.setAttribute(atModal.idElemento1, idElemento.toString());
            ApiControl.MapearEditor(modal, ltrPropiedades.Entorno.EnviarMensajeWeb.Para, telefono);
            ApiPanel.AbrirModal(modal);
        }

        // El servidor valida el teléfono, deja la traza y, según el modo:
        //  - SERVIDOR: envía el mensaje, no hay nada más que hacer.
        //  - CLIENTE: devuelve en Url el enlace que abre la aplicación del canal con el mensaje escrito. Con WhatsApp y Telegram (https) la
        //    ventana se abre antes de la petición, mientras dura el clic del usuario, porque si se abre al volver la respuesta el navegador la
        //    puede bloquear como ventana emergente; si la petición falla o no hay enlace se cierra. El enlace sms: se abre en la propia
        //    página (el sistema abre la aplicación de mensajes). Telegram no permite precargar el texto: se copia al portapapeles.
        private ModalEnviarMensajeWeb_Enviar(modal: HTMLDivElement): void {
            let parametros: Array<Parametro> = new Array<Parametro>();
            ApiPanel.MapearControlesDesdeElPanelALaListaDeParametros(modal, parametros);
            parametros.push(new Parametro(Ajax.Param.idNegocio, this.IdNegocio));
            parametros.push(new Parametro(ltrPropiedades.Entorno.EnviarMensajeWeb.IdElemento, Numero(modal.getAttribute(atModal.idElemento1))));

            let canal = this.ConfiguracionDeMensajesWeb?.canal;
            let esCliente = this.ConfiguracionDeMensajesWeb?.modo === ltrPropiedades.Entorno.EnviarMensajeWeb.ModoCliente;
            let copiarElTexto = esCliente && canal === ltrPropiedades.Entorno.EnviarMensajeWeb.CanalTelegram;
            if (copiarElTexto) {
                try {
                    navigator.clipboard?.writeText(ObtenerPropiedad(parametros, ltrPropiedades.Entorno.EnviarMensajeWeb.Mensaje, ''))?.catch(() => { });
                } catch { }
            }
            let ventana = esCliente && canal !== ltrPropiedades.Entorno.EnviarMensajeWeb.CanalSms ? window.open('', '_blank') : null;

            ApiDePeticiones.EjecutarPeticion(this, ltrControladores.Entorno.MensajesWeb, Ajax.EndPoint.Entorno.MensajesWeb.EnviarMensajeWeb, parametros, new Array<Parametro>())
                .then((peticion) => {
                    let enlace: string = ObtenerPropiedad(peticion.resultado.datos, ltrPropiedades.Entorno.EnviarMensajeWeb.Url, null);
                    if (IsNullOrEmpty(enlace))
                        ventana?.close();
                    else if (enlace.toLowerCase().startsWith('http')) {
                        if (Definido(ventana)) ventana.location.href = enlace;
                        else window.open(enlace, '_blank');
                    }
                    else {
                        ventana?.close();
                        window.location.href = enlace;
                    }
                    MensajesSe.Info(peticion.resultado.mensaje + (copiarElTexto && !IsNullOrEmpty(enlace) ? '. El texto se ha copiado al portapapeles, péguelo en el chat' : ''));
                    this.ModalDePedirDatos_Cerrar(modal);
                    // el envío deja una traza en el elemento
                    this.crudDeEdicion?.RecargarGridDeTrazas();
                })
                .catch((peticion) => {
                    ventana?.close();
                    ApiDePeticiones.EmitirError(peticion);
                });
        }

        public ModalDePedirDatos_Aceptar(modal: HTMLDivElement): void {
            if (modal.id === (this.ModalEnviarCorreoExterno?.id ?? '')) {
                this.ModalEnviarCorreoExterno_Enviar(modal);
                return;
            }

            if (modal.id === (this.ModalEnviarMensajeWeb?.id ?? '')) {
                this.ModalEnviarMensajeWeb_Enviar(modal);
                return;
            }

            // se comprueba antes que la edición: la modal de enviar elemento también se abre desde la edición (ver ModalEnviarElemento_AbrirDesdeEdicion)
            if (modal.id === (this.ModalEnviarElemento?.id ?? '')) {
                let parametros: Array<Parametro> = this.ModalEnviarElemento_LeerParametros(modal);
                ApiDePeticiones.EnviarCorreo(this, this.Controlador, parametros)
                    .then((peticion) => {
                        MensajesSe.Info(peticion.resultado.mensaje);
                    })
                    .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
            }
            else if (this.modoTrabajo === enumModoTrabajo.editando)
                this.crudDeEdicion.Recargar();
            else if (this.modoTrabajo === enumModoTrabajo.mantenimiento) {
                if (modal.id === this.ModalParaCrearFiltro.id)
                    this.GuardarPlantillaFiltrado();
                else if (modal.id === this.ModalParaEliminarFiltro.id)
                    this.EliminarPlantillaFiltrado();
                else
                    this.CargarGrid();
            }
            else if (this.modoTrabajo == enumModoTrabajo.creando) {
                if (modal.id === this.crudDeCreacion.ModalParaCrearPlantilla.id)
                    this.crudDeCreacion.GuardarPlantillaCreacion();
                else if (modal.id === this.crudDeCreacion.ModalParaEliminarPlantilla.id)
                    this.crudDeCreacion.EliminarPlantillaCreacion();
            }

            this.ModalDePedirDatos_Cerrar(modal);
        }


        private ModalEnviarElemento_LeerParametros(modal: HTMLDivElement): Array<Parametro> {
            let parametros: Array<Parametro> = new Array<Parametro>();

            let receptor: string = ApiControl.BuscarListaDinamicaPorPropiedad(modal, ltrPropiedades.Entorno.EnviarElemento.Usuario).getAttribute(atListasDinamicas.idSeleccionado);
            let usuarios: Array<string> = ToLista(receptor, ',');

            let asunto: string = ApiControl.BuscarEditor(modal, ltrPropiedades.Entorno.EnviarElemento.Asunto).value;
            let cuerpo: string = ApiControl.BuscarAreaDeTexto(modal, ltrPropiedades.Entorno.EnviarElemento.Cuerpo).value;

            let adjuntos: Array<Tipos.ElementoDtoSimple> = [];
            let elemento = this.ElementoAEnviar;
            let adjunto = new Tipos.ElementoDtoSimple(this.Dto, elemento.id, elemento.texto);
            adjuntos.push(adjunto);

            parametros.push(new Parametro(Ajax.Param.nombreDeNegocio, this.NombreDeNegocio));
            parametros.push(new Parametro('usuarios', usuarios));
            parametros.push(new Parametro('puestos', ''));
            parametros.push(new Parametro('asunto', asunto));
            parametros.push(new Parametro('cuerpo', cuerpo));
            parametros.push(new Parametro('adjuntos', adjuntos));
            parametros.push(new Parametro('otorgarGestor', ApiControl.BuscarCheck(modal, ltrPropiedades.Entorno.EnviarElemento.OtorgarGestor).checked));
            return parametros;
        }
        private InicializarRestrictoresDeFiltradoSegunId(objeto: any): void {
            if (!Definido(objeto)) return;
            let restrictores: NodeListOf<HTMLInputElement> = this.PanelFiltro.querySelectorAll(`input[${atControl.tipo}="${ltrTipoControl.restrictorDeFiltro}"]`) as NodeListOf<HTMLInputElement>;
            for (let i = 0; i < restrictores.length; i++) {
                let idPropiedad = restrictores[i].getAttribute(atControl.propiedad);
                let valor = ObtenerPropiedad(objeto, idPropiedad, 0);
                let texto = ObtenerPropiedad(objeto, idPropiedad.slice(2), "");
                let restrictor = MapearAlFiltro.MapearRestrictor(this.PanelFiltro, idPropiedad.toLowerCase(), valor, texto, false);
                MapearAlDiccionario.UnRestrictor(restrictor as HTMLInputElement, this.Estado);
            }
        }

        private IndicaSiHayFiltros(modal: HTMLDivElement) {
            let referenciaDeFiltrado = modal.getAttribute(atModal.referenciaDeFiltrado);
            let referencia = document.getElementById(referenciaDeFiltrado) as HTMLAnchorElement;
            if (!Definido(referencia))
                return;
            // la cantidad se muestra junto a la etiqueta de la referencia mediante css (::after con attr(filtros-activos))
            let cantidad: number = this.ContarFiltros(modal);
            if (cantidad > 0) {
                referencia.classList.add(ltrCss.modalesDeFiltro.conFiltro);
                referencia.setAttribute(atModal.filtrosActivos, cantidad.toString());
            }
            else {
                referencia.classList.remove(ltrCss.modalesDeFiltro.conFiltro);
                referencia.removeAttribute(atModal.filtrosActivos);
            }
        }

        public HayFiltros(modal: HTMLDivElement): boolean {
            return this.ContarFiltros(modal) > 0;
        }

        public ContarFiltros(modal: HTMLDivElement): number {
            return ApiPanel.ContarEditoresConValor(modal, ltrTipoControl.Editor)
                + ApiPanel.ContarEditoresConValor(modal, ltrTipoControl.ConEditor)
                + ApiPanel.ContarRestrictoresDeFiltroConValor(modal)
                + ApiPanel.ContarListasDinamicasConValor(modal)
                + ApiPanel.ContarListasDeElementosConValor(modal)
                + ApiPanel.ContarListasDeValoresConValor(modal)
                + ApiPanel.ContarFiltroEntreFechasConValor(modal)
                + ApiPanel.ContarFiltroEntreImportesConValor(modal)
                + ApiPanel.ContarFiltroEntreRangosConValor(modal);
        }

        public RestaurarPagina(): void {
            this.Navegador.EsRestauracion = false;
            let cantidad: number = this.Navegador.Cantidad;
            let pagina: number = this.Navegador.NumeroDePaginaDelGrid;
            let posicion: number = 0;
            let accion: string = atGrid.accion.buscar;
            if (pagina > 1) {
                posicion = (pagina - 1) * cantidad;
                accion = atGrid.accion.restaurar;
            }

            let parametros: Array<Parametro> = this.DefinirParametrosParaCargarElGrid(accion);
            let datosDeEntrada = new DatosPeticionNavegarGrid(this, accion, posicion);
            ApiDePeticiones.CargarGrid(this, this.Navegador.Controlador, accion, posicion, cantidad, datosDeEntrada, parametros)
                .then((peticion) => {
                    this.DatosDelGrid.InicializarCache();
                    this.CrearFilasEnElGrid(peticion);
                    this.TrasRestaurar();
                })
                .catch((peticion) => this.SiHayErrorAlCargarElGrid(peticion));
        }

        public CambiarValorDelSelector(idSelector: string) {
            var htmlSelector: HTMLSelector = <HTMLSelector>document.getElementById(idSelector);

            let modal: ModalSeleccion = crudMnt.ObtenerModalDeSeleccion(htmlSelector.getAttribute(atSelectorDeFiltro.idModal));
            if (IsNullOrEmpty(htmlSelector.value))
                modal.InicializarModalDeSeleccion();
            else
                modal.TextoSelectorCambiado();
        }

        private ValidarRestrictorDeFiltrado(): boolean {
            let restrictoresDeFiltro: NodeListOf<HTMLInputElement> = this.PanelFiltro.querySelectorAll(`input[${atControl.tipo}="${ltrTipoControl.restrictorDeFiltro}"]`) as NodeListOf<HTMLInputElement>;
            if (restrictoresDeFiltro.length == 0)
                return false;
            return true;
        }

        public EstaElFiltroOculto(): boolean {
            return Definido(this.ExpandirFiltro) ? !EsMayorDeCero(this.ExpandirFiltro.value) : false;
        }

        public OcultarMostrarFiltro(): void {
            if (!this.EstaElFiltroOculto()) {
                this.OcultarFiltro();
            }
            else {
                this.MostrarFiltro();
            }
        }

        public MostrarFiltro(): void {
            if (!Definido(this.ExpandirFiltro))
                return;
            this.ExpandirFiltro.value = "1";
            ApiPanel.MostrarPanel(this.PanelFiltro);
            this.EtiquetaMostrarOcultarFiltro.innerText = "Ocultar filtro";
            this.EtiquetaMostrarOcultarFiltro.title = "Ocultar filtro";
            ApiControl.ExcluirCss(this.EtiquetaMostrarOcultarFiltro, ltrCss.crud.filtro.oculto);
            EntornoSe.AjustarDivs();
        }


        public OcultarFiltro(): void {
            if (!Definido(this.ExpandirFiltro))
                return;
            ApiPanel.OcultarPanel(this.PanelFiltro);
            this.ExpandirFiltro.value = "0";
            this.EtiquetaMostrarOcultarFiltro.innerText = "Mostrar filtro";
            this.EtiquetaMostrarOcultarFiltro.title = "Mostrar filtro";
            ApiControl.IncluirCss(this.EtiquetaMostrarOcultarFiltro, ltrCss.crud.filtro.oculto);
            this.PosicionarPanelesDelCuerpo();
        }

        public OcultarMostrarBloque(idHtmlBloque: string): void {
            let extensor: HTMLInputElement = document.getElementById(`expandir.${idHtmlBloque}.input`) as HTMLInputElement;
            if (EsMayorDeCero(extensor.value)) {
                extensor.value = "0";
                ApiPanel.OcultarPanel(document.getElementById(`${idHtmlBloque}`) as HTMLDivElement);
            }
            else {
                extensor.value = "1";
                ApiPanel.MostrarPanel(document.getElementById(`${idHtmlBloque}`) as HTMLDivElement);
            }
            this.PosicionarPanelesDelCuerpo();
        }

        public OcultarMostrarExpansor(idHtmlDetalle: string): void {
            ApiDelCrud.OcultarMostrarExpansor(idHtmlDetalle);
            this.PosicionarPanelesDelCuerpo();
        }

        public ModalImprimir_Abrir(idElemento: number, plantillas: Array<PlantillaDeImpresion>): void {
            ApiPanel.BlanquearControlesDeIU(this.ModalDeImprimir, true);
            this.ModalDeImprimir.setAttribute(atControl.idElemento, idElemento.toString());
            let selector = ApiControl.BuscarListaDeValores(this.ModalDeImprimir, ltrPropiedades.SisDoc.PlantillasDisponibles.IdPlantilla);
            MapearAlControl.MapearObjetoEnListaDeValores(selector, plantillas, ltrPropiedades.SisDoc.PlantillasDisponibles.IdPlantilla,
                ltrPropiedades.SisDoc.PlantillasDisponibles.Plantilla,
                new Array<string>(ltrPropiedades.SisDoc.PlantillasDisponibles.Clase),
                false
            );
            //this.ModalDeImprimir.style.display = ltrStyle.display.block;

            ApiPanel.AbrirModal(this.ModalDeImprimir);
        }

        public ModalImprimir_Cerrar() {
            if (!this.crudDeEdicion.PanelDeEditar.classList.contains(ltrCss.divNoVisible)) {
                this.ModoTrabajo = enumModoTrabajo.editando;
            }
            else {
                this.ModoTrabajo = enumModoTrabajo.mantenimiento;
            }
            ApiPanel.CerrarModal(this.ModalDeImprimir);
        }

        public ModalImprimir_Imprimir(guardar: boolean = false): void {

            if (!guardar) {
                this.ModalImprimir_AntesDeImprimir();
                let parametros: Array<Parametro> = this.ModalImprimir_ParametrosDeImprimir();
                let datosDeEntrada = new Array<Parametro>();
                ApiDePeticiones.Imprimir(this, this.Controlador, parametros, datosDeEntrada)
                    .then((peticion) => this.DespuesDeImprimir(peticion))
                    .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
                return;
            }

            this.crudDeEdicion.Modificar(ltrOperacion.ModificoParaImprimir);
        }

        DespuesDeImprimir(peticion: ApiDeAjax.DescriptorAjax): any {
            let crud = peticion.llamador as CrudMnt;

            if (crud.EstoyEditandoConsultando) {
                let funcion = crud.crudDeEdicion.IdArchivoMostrado == 0 ? (peticion) => crud.crudDeEdicion.AlTerminarDeLeerArchivos(peticion) : null;

                ApiDeArchivos.MostrarArchivosAnexados(crud.crudDeEdicion.PanelDeArchivos.id, crud.NombreDeNegocio, crud.crudDeEdicion.Id, funcion);
            }
            else {
                crud.MenuGrid_DeselecionarTodasLasFilas();
                crud.CargarGrid();
            }

            crud.ModalImprimir_Cerrar();
        }

        protected ModalImprimir_ParametrosDeImprimir(): Parametro[] {
            //idNegocio, idElemento, idPlantilla, Plantilla

            let parametros: Array<Parametro> = new Array<Parametro>();

            parametros.push(new Parametro(ltrPropiedades.Negocio.idNegocio, this.IdNegocio));

            if (this.EstoyEditandoConsultando)
                parametros.push(new Parametro(ltrPropiedades.Elemento.IdElemento, Numero(this.crudDeEdicion.Registro[literal.id])));
            else
                parametros.push(new Parametro(ltrPropiedades.Elemento.IdElemento, Numero(this.ModalDeImprimir.getAttribute(atControl.idElemento))));

            let plantilla: HTMLSelectElement = ApiControl.BuscarControl(this.ModalDeImprimir, ltrPropiedades.SisDoc.PlantillasDisponibles.IdPlantilla, true) as HTMLSelectElement;
            parametros.push(new Parametro(ltrPropiedades.SisDoc.PlantillasDisponibles.IdPlantilla, Numero(plantilla.selectedOptions[0].value)));
            parametros.push(new Parametro(ltrPropiedades.SisDoc.PlantillasDisponibles.Plantilla, plantilla.selectedOptions[0].label));
            parametros.push(new Parametro(ltrPropiedades.SisDoc.PlantillasDisponibles.Clase, plantilla.selectedOptions[0].getAttribute(ltrPropiedades.SisDoc.PlantillasDisponibles.Clase)));

            return parametros;
        }

        protected ModalImprimir_AntesDeImprimir() {
            let plantilla: HTMLSelectElement = ApiControl.BuscarControl(this.ModalDeImprimir, ltrPropiedades.SisDoc.PlantillasDisponibles.IdPlantilla, true) as HTMLSelectElement;
            let opcion: HTMLOptionElement = plantilla.selectedOptions[0];
            //if (opcion.index === 0)
            //    MensajesSe.EmitirExcepcion("Al solicitar imprimir", "Debe indicar que plantilla usar");
        }

        protected ModalTransitar_AntesDeTransitar() {
            let transiciones: HTMLSelectElement = ApiControl.BuscarControl(this.ModalDeTransitar, atControl.transiciones, true) as HTMLSelectElement;
            let opcion: HTMLOptionElement = transiciones.selectedOptions[0];
            if (opcion.index === 0)
                MensajesSe.EmitirExcepcion("Al solicitar transitar", "Debe indicar que transición ejecutar");

            let datos = OpcionesDeLasListas.ObtenerObjeto(transiciones); // JSON.parse(opcion.getAttribute(atControl.objeto));
            let conObservacion = ObtenerPropiedad(datos, "conObservacion", false);
            if (conObservacion) {
                let detalle: HTMLTextAreaElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Detalle, true) as HTMLTextAreaElement;
                if (IsNullOrEmpty(detalle.value))
                    MensajesSe.EmitirExcepcion("Al solicitar transitar", "Debe indicar el detalle de porque ejecuta esta transición");
            }
        }

        public ModalTransitar_Transitar(guardar: boolean = false): void {

            this.ModalTransitar_AntesDeTransitar();
            let parametros: Array<Parametro> = this.ModalTransitar_ParametrosDeTransitar();
            let datosDeEntrada = new Array<Parametro>();
            if (!guardar) {
                ApiDePeticiones.Transitar(this, this.Controlador, Ajax.EndPoint.Transitar, parametros, datosDeEntrada)
                    .then((peticion) => this.DespuesDeTransitar(peticion))
                    .catch((peticion) => {
                        ApiDePeticiones.EmitirError(peticion);
                        // si falla a mitad de una transición (p.ej. en una multiselección de
                        // fichas/filas), se recarga y repinta para reflejar el estado real,
                        // en vez de dejar la ficha/fila con datos ya desactualizados
                        if (!this.EstoyEditandoConsultando) {
                            this.MenuGrid_DeselecionarTodasLasFilas();
                            this.CargarGrid();
                            this.ModalTransitar_Cerrar();
                        }
                    });
                return;
            }

            //this.crudDeEdicion.Modificar(ltrOperacion.ModificoParaTransitar, parametros);
            this.crudDeEdicion.TransitarTrasModificar(parametros);
        }

        protected DespuesDeTransitar(peticion: ApiDeAjax.DescriptorAjax): any {
            let crud = peticion.llamador as CrudMnt;

            if (crud.EstoyEditandoConsultando) {
                crud.crudDeEdicion.Recargar();
                crud.ModalTransitar_Cerrar();
            }
            else {
                var check = this.ObtenerCheckDelSeleccionado(crud.InfoSelector.IdsSeleccionados[0]);
                crud.InfoSelector.Quitar(crud.InfoSelector.IdsSeleccionados[0]);
                ApiDeGrid.DesmarcarFila(check);
                if (crud.InfoSelector.IdsSeleccionados.length > 0)
                    crud.ModalTransitar_Transitar(false)
                else {
                    crud.MenuGrid_DeselecionarTodasLasFilas();
                    crud.CargarGrid();
                    crud.ModalTransitar_Cerrar();
                }
            }
        }

        protected ModalTransitar_ParametrosDeTransitar(): Parametro[] {
            let parametros: Array<Parametro> = new Array<Parametro>();

            parametros.push(new Parametro(ltrPropiedades.Negocio.idNegocio, this.IdNegocio));
            let idSeleccionado = this.ModoTrabajo === enumModoTrabajo.mantenimiento && this.InfoSelector.Seleccionados.length > 0
                ? this.InfoSelector.IdsSeleccionados[0]
                : Numero(this.ModalDeTransitar.getAttribute(atControl.idElemento));

            parametros.push(new Parametro(ltrPropiedades.Elemento.IdElemento, idSeleccionado));

            let origen: HTMLInputElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Origen, true) as HTMLInputElement;
            parametros.push(new Parametro(ltrPropiedades.Transiciones.Origen, Numero(origen.getAttribute(atRestrictor.idRestrictor))));

            let transiciones: HTMLSelectElement = ApiControl.BuscarControl(this.ModalDeTransitar, atControl.transiciones, true) as HTMLSelectElement;
            let opcion: HTMLOptionElement = transiciones.selectedOptions[0];
            parametros.push(new Parametro(Ajax.Param.idTransicion, Numero(opcion.value)));

            let asunto: HTMLInputElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Asunto, true) as HTMLInputElement;
            parametros.push(new Parametro(ltrPropiedades.Transiciones.Asunto, asunto.value));

            let detalle: HTMLTextAreaElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Detalle, true) as HTMLTextAreaElement;
            parametros.push(new Parametro(ltrPropiedades.Transiciones.Detalle, detalle.value));

            let usuario: HTMLInputElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Usuarios, true) as HTMLInputElement;
            parametros.push(new Parametro(ltrPropiedades.Transiciones.Usuarios, Numero(usuario.getAttribute(atListasDinamicas.idSeleccionado))));

            let archivo: HTMLInputElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Archivo, true) as HTMLInputElement;
            parametros.push(new Parametro(ltrPropiedades.Transiciones.Archivo, Numero(archivo.getAttribute(atArchivo.idArchivo))));

            return parametros;
        }

        public ModalTransitar_Seleccionar() {
            let transiciones: HTMLSelectElement = ApiControl.BuscarControl(this.ModalDeTransitar, atControl.transiciones, true) as HTMLSelectElement;
            //let opcion: HTMLOptionElement = transiciones.selectedOptions[0];

            let detalle: HTMLTextAreaElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Detalle, true) as HTMLTextAreaElement;
            detalle.value = '';

            let datos = OpcionesDeLasListas.ObtenerObjeto(transiciones);// JSON.parse(opcion.getAttribute(atControl.objeto));
            let conObservacion = ObtenerPropiedad(datos, "conObservacion", false);
            let titulo = ObtenerPropiedad(datos, "asunto", "");
            let asunto: HTMLInputElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Asunto, true) as HTMLInputElement;
            if (Definido(titulo)) {
                MapearAlControl.MapearEditor(asunto, 0, titulo, conObservacion, false);
            }
            else {
                ApiControl.BlanquearEditor(asunto, false);
            }
        }

        public ModalTransitar_Abrir(idElemento: number, idDeTransicionPorFijar: number = 0) {
            ApiPanel.BlanquearControlesDeIU(this.ModalDeTransitar, false);
            this.abriendoModalDeTransitar = true;
            let modoActual = this.ModoTrabajo;
            try {

                let estado: HTMLInputElement = ApiControl.BuscarControl(this.ModalDeTransitar, ltrPropiedades.Transiciones.Origen, true) as HTMLInputElement;
                if (this.ModoTrabajo === enumModoTrabajo.mantenimiento && this.InfoSelector.Seleccionados.length > 1) {
                    this.ModalTransitar_Transitar_AbrirEnMultiseleccion(estado);
                }
                else {
                    this.ModalTransitar_AbrirNormal(idElemento, estado);
                }
                let transiciones: HTMLSelectElement = ApiControl.BuscarControl(this.ModalDeTransitar, atControl.transiciones, true) as HTMLSelectElement;

                let filtros: Array<ClausulaDeFiltrado> = new Array<ClausulaDeFiltrado>();
                filtros.push(new ClausulaDeFiltrado(ltrPropiedades.Transiciones.Origen, atCriterio.igual, estado.getAttribute(atControl.restrictor)));
                filtros.push(new ClausulaDeFiltrado(ltrPropiedades.Transiciones.DelSistema, atCriterio.igual, false));

                ApiDeInicializacion.RecargarListaDeElementos(transiciones, filtros, idDeTransicionPorFijar);
                this.ModoTrabajo = enumModoTrabajo.transitando;
                ApiPanel.AbrirModal(this.ModalDeTransitar);
            }
            finally {
                this.ModoTrabajo = modoActual;
                this.abriendoModalDeTransitar = false;
            }
        }

        public ModalTransitar_AbrirNormal(idElemento: number, estado: HTMLInputElement): void {
            this.ModalDeTransitar.setAttribute(atControl.idElemento, idElemento.toString());

            if (this.VoyATransitarDesdeEdicion) {
                MapearAlControl.Restrictor(estado, this.crudDeEdicion.IdEstado, this.crudDeEdicion.EstadoActual);
            }
            else {
                MapearAlControl.Restrictor(estado, this.InfoSelector.LeerElemento(0).Registro.idEstado, this.InfoSelector.LeerElemento(0).Registro.estado);
            }

        }

        public ModalTransitar_Transitar_AbrirEnMultiseleccion(estado: HTMLInputElement): void {
            this.ModalDeTransitar.removeAttribute(atControl.idElemento);
            MapearAlControl.Restrictor(estado, this.InfoSelector.LeerElemento(0).Registro.idEstado, this.InfoSelector.LeerElemento(0).Registro.estado);
        }

        public ModalTransitar_Cerrar() {
            if (!this.crudDeEdicion.PanelDeEditar.classList.contains(ltrCss.divNoVisible)) {
                this.ModoTrabajo = enumModoTrabajo.editando;
            }
            else {
                this.ModoTrabajo = enumModoTrabajo.mantenimiento;
            }
            //this.ModalDeEnviarCorreo_DivDeElementos.innerHTML = "";
            ApiPanel.CerrarModal(this.ModalDeTransitar);
        }


        public ModalEnviarCorreo_Abrir(grabar: boolean = true) {

            if (this.EstoyEditando && this.crudDeEdicion.HayCambiosPendientes && grabar) {
                let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
                datosDeEntrada.push(new Parametro(ltrOperacion.AccionTrasGuardar, () => this.ModalEnviarCorreo_Abrir(false)));
                this.crudDeEdicion.Modificar(ltrOperacion.ModificarPorId, null, datosDeEntrada);
                return;
            }

            this.ModoTrabajo = enumModoTrabajo.enviandoCorreo;

            //this.ModalDeEnviarCorreo.style.display = ltrStyle.display.block;
            //EntornoSe.AjustarModalesAbiertas();

            ApiPanel.AbrirModal(this.ModalDeEnviarCorreo);

            ApiControl.BuscarEditor(this.ModalDeEnviarCorreo, ltrPropiedades.Sometidos.Correo.Asunto).value = "";
            ApiControl.BuscarAreaDeTexto(this.ModalDeEnviarCorreo, ltrPropiedades.Sometidos.Correo.CuerpoMensaje).value = "";

            for (let i = 0; i < this.InfoSelector.Cantidad; i++)
                ApiPanel.CrearEnlaceAlElemento(this.ModalDeEnviarCorreo_DivDeElementos, this.InfoSelector.LeerElemento(i));

        }

        public ModalEnviarCorreo_Cerrar() {
            if (!this.crudDeEdicion.PanelDeEditar.classList.contains(ltrCss.divNoVisible))
                this.ModoTrabajo = enumModoTrabajo.editando;
            else
                this.ModoTrabajo = enumModoTrabajo.mantenimiento;

            ApiControl.BuscarEditor(this.ModalDeEnviarCorreo, ltrPropiedades.Sometidos.Correo.Asunto).value = "";
            ApiControl.BuscarAreaDeTexto(this.ModalDeEnviarCorreo, ltrPropiedades.Sometidos.Correo.CuerpoMensaje).value = "";

            this.ModalDeEnviarCorreo_DivDeElementos.innerHTML = "";
            ApiPanel.CerrarModal(this.ModalDeEnviarCorreo);
        }

        public ModalEnviarCorreo_Enviar(): void {
            let parametros: Array<Parametro> = this.ModalEnviarCorreo_ParametrosDeEnviarCorreos();
            ApiDePeticiones.EnviarCorreo(this, this.Controlador, parametros)
                .then((peticion) => this.DespuesDeEnviarCorreo(peticion))
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }

        public DespuesDeEnviarCorreo(peticion: ApiDeAjax.DescriptorAjax): any {
            MensajesSe.Info(peticion.resultado.mensaje);
            peticion.llamador.ModalEnviarCorreo_Cerrar();

            if ((peticion.llamador as CrudMnt).EstoyEditando)
                (peticion.llamador as CrudMnt).crudDeEdicion.RecargarGridDeTrazas();
        }


        public ModalEnviarCorreo_ParametrosDeEnviarCorreos(): Array<Parametro> {
            let parametros: Array<Parametro> = new Array<Parametro>();
            let idPuestos: string = this.ModalDeEnviarCorreo.id + '_selector-puestos_editor';
            let idUsuarios: string = this.ModalDeEnviarCorreo.id + '_selector-usuario_editor';
            let idAsunto: string = this.ModalDeEnviarCorreo.id + '_asunto';
            let idCuerpo: string = this.ModalDeEnviarCorreo.id + '_mensaje';
            let idAjuntos: string = this.ModalDeEnviarCorreo.id + '_elementos_ref';

            let idsDeUsuarios: string = (document.getElementById(idUsuarios) as HTMLInputElement).getAttribute(atSelectorDeElementos.Seleccionados);
            let usuarios: Array<string> = ToLista(idsDeUsuarios, ',');

            let idsDePuestos: string = (document.getElementById(idPuestos) as HTMLInputElement).getAttribute(atSelectorDeElementos.Seleccionados);
            let puestos: Array<string> = ToLista(idsDePuestos, ',');

            if (puestos.length == 0 && usuarios.length == 0)
                throw new Error("Al menos debe definir un receptor");

            let asunto: string = (document.getElementById(idAsunto) as HTMLInputElement).value;
            let cuerpo: string = (document.getElementById(idCuerpo) as HTMLInputElement).value;

            if (IsNullOrEmpty(asunto))
                throw new Error("Debe indicar el asunto");

            let divAdjuntos: HTMLDivElement = (document.getElementById(idAjuntos) as HTMLDivElement);
            let adjuntos: Array<Tipos.ElementoDtoSimple> = [];
            let refAdjuntos = divAdjuntos.querySelectorAll("a");
            for (let i: number = 0; i < refAdjuntos.length; i++) {
                let adjunto = new Tipos.ElementoDtoSimple(this.Dto, Numero(refAdjuntos[i].getAttribute(atControl.idElemento)), refAdjuntos[i].text);
                adjuntos.push(adjunto);
            }


            parametros.push(new Parametro(Ajax.Param.nombreDeNegocio, this.NombreDeNegocio));
            parametros.push(new Parametro('usuarios', usuarios));
            parametros.push(new Parametro('puestos', puestos));
            parametros.push(new Parametro('asunto', asunto));
            parametros.push(new Parametro('cuerpo', cuerpo));
            parametros.push(new Parametro('adjuntos', adjuntos));
            return parametros;
        }

        public ObtenerModalParaSeleccionar(idModal: string): ModalParaSeleccionar {
            for (let i: number = 0; i < this.ModalesParaSeleccionar.length; i++) {
                let modal: ModalParaSeleccionar = this.ModalesParaSeleccionar[i];
                if (modal.IdModal === idModal)
                    return modal;
            }

            var modalAbierta = ApiDelCrud.ModalAbierta(); {
                if (modalAbierta) for (let i: number = 0; i < this.ModalesParaSeleccionar.length; i++) {
                    let modal: ModalParaSeleccionar = this.ModalesParaSeleccionar[i];
                    if (modal.IdModal === modalAbierta.id)
                        return modal;
                }

            }

            let modal: ModalParaSeleccionar = new ModalParaSeleccionar(this, idModal);
            this.ModalesParaSeleccionar.push(modal);
            return modal;
        }

        public ObtenerFocoEnSelector(idSelector: string) {
            let selector: HTMLDivElement = ApiPanel.ObtenerSelector(idSelector);
            let editor: HTMLInputElement = ApiPanel.ObtenerEditorAsociadoAlSelector(selector);
            editor.setAttribute(atSelectorDeElementos.ValorAlEntrar, editor.value);
        }

        public PerderElFocoEnUnSelectorDesdeUnaModal(idModalQueSeAbre: string, idModalQueSeCierra: string, idSelector: string) {
            let selector: HTMLDivElement = ApiPanel.ObtenerSelector(idSelector);
            let editor: HTMLInputElement = ApiPanel.ObtenerEditorAsociadoAlSelector(selector);
            let valorAlEntrar = editor.getAttribute(atSelectorDeElementos.ValorAlEntrar);
            if (editor.value === valorAlEntrar || IsNullOrEmpty(editor.value))
                return;
            selector.setAttribute(atSelectorDeElementos.CerrarAutomaticamente, 'S');
            this.AbrirModalParaSeleccionarDesdeUnaModal(idModalQueSeAbre, idModalQueSeCierra, idSelector);
        }

        public AbrirModalParaSeleccionarDesdeUnaModal(idModalQueSeAbre: string, idModalQueSeCierra: string, idSelector: string) {

            ApiPanel.OcultarModalPorId(idModalQueSeCierra);

            let modal: ModalParaSeleccionar = this.ObtenerModalParaSeleccionar(idModalQueSeAbre);
            if (NoDefinido(modal))
                throw new Error(`Modal ${idModalQueSeAbre} no definida`);

            let selector: HTMLDivElement = ApiPanel.ObtenerSelector(idSelector);

            selector.setAttribute(atSelectorDeElementos.ModalPadre, idModalQueSeCierra);

            modal.AbrirModalParaSeleccionar(selector);
        }

        public ModalExportacion_Abrir() {
            this.ModoTrabajo = enumModoTrabajo.exportando;
            ApiPanel.AbrirModal(this.ModalDeExportacion);
            this.ModalExportacion_AjustarCheckDeMostradas();
            if (this.IdNegocio > 0) {
                ApiDePeticiones.ProcesarPeticion(this, ltrControladores.Negocio.PlantillasDeExportacion, this.IdNegocio, ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_LeerDatosParaExportacion, new Array<Parametro>(), new Array<Parametro>())
                    .then((peticion) => {
                        this.DespuesDeLeerDatosParaExportacion(peticion);
                    })
                    .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
            }
            else {
                var id = this.ModalDeExportacion.id + '_cuerpo_destino';
                var div = document.getElementById(id) as HTMLDivElement;
                ApiPanel.OcultarPanel(div)
            }
        }

        // Si hay filas marcadas se exportan sólo esas (el servidor ignora filtro y paginación), así que el check
        // 'Las mostradas' no tiene efecto: se rotula 'Las seleccionadas', se marca, se deshabilita y se resalta.
        // Sin filas marcadas se restaura su estado original.
        private ModalExportacion_AjustarCheckDeMostradas(): void {
            const check = document.getElementById(this.ModalDeExportacion.id + '_mostradas') as HTMLInputElement;
            if (!Definido(check)) return;

            const etiqueta = this.ModalDeExportacion.querySelector<HTMLLabelElement>(`label[for="${check.id}"]`);
            const contenedor = check.parentElement;
            const claseResaltado = 'exportacion-seleccionadas';
            const haySeleccion = this.InfoSelector.Cantidad > 0;
            const yaAjustado = check.dataset.etiquetaOriginal !== undefined;

            if (haySeleccion) {
                if (!yaAjustado) {
                    check.dataset.etiquetaOriginal = Definido(etiqueta) ? etiqueta.textContent : '';
                    check.dataset.marcadoOriginal = check.checked ? 'true' : 'false';
                }
                if (Definido(etiqueta)) etiqueta.textContent = `Las seleccionadas (${this.InfoSelector.Cantidad})`;
                check.checked = true;
                check.disabled = true;
                check.title = 'Se exportarán sólo las filas seleccionadas';
                if (Definido(contenedor)) contenedor.classList.add(claseResaltado);
                return;
            }

            if (!yaAjustado) return;
            if (Definido(etiqueta)) etiqueta.textContent = check.dataset.etiquetaOriginal;
            check.checked = check.dataset.marcadoOriginal === 'true';
            check.disabled = false;
            check.removeAttribute('title');
            if (Definido(contenedor)) contenedor.classList.remove(claseResaltado);
            delete check.dataset.etiquetaOriginal;
            delete check.dataset.marcadoOriginal;
        }

        protected DespuesDeLeerDatosParaExportacion(peticion: ApiDeAjax.DescriptorAjax) {
            var plantillas = ApiControl.BuscarListaDeElementos(peticion.llamador.ModalDeExportacion, ltrPropiedades.Negocio.PlantillaDeExportacion.Plantilla);
            var cgs = ApiControl.BuscarListaDeElementos(peticion.llamador.ModalDeExportacion, ltrPropiedades.Negocio.PlantillaDeExportacion.IdCg);
            ApiControl.QuitarOpcionesDeLalista(plantillas);
            ApiControl.QuitarOpcionesDeLalista(cgs);
            MapearAlControl.MapearElementosEnLaLista(plantillas.id, 0, ObtenerPropiedad(peticion.resultado.datos, ltrPropiedades.Negocio.PlantillaDeExportacion.listaDePlantillas));
            MapearAlControl.MapearElementosEnLaLista(cgs.id, 0, ObtenerPropiedad(peticion.resultado.datos, ltrPropiedades.Negocio.PlantillaDeExportacion.listaDeCgs));
        }

        public ModalExportacion_Cerrar() {
            this.ModoTrabajo = enumModoTrabajo.mantenimiento;
            ApiPanel.CerrarModal(this.ModalDeExportacion);
        }

        public ModalExportacion_SalirDeListaDeCorreos(): void {
            let idCorreos: string = this.ModalDeExportacion.id + '_correos';
            let correos: HTMLInputElement = document.getElementById(idCorreos) as HTMLInputElement;
            if (!IsNullOrEmpty(correos.value)) {
                ApiControl.AnularError(correos);
                let lista = correos.value.split(';');
                let correoMalo: string = this.ValidarListaDeCorreos(lista);
                if (!IsNullOrEmpty(correoMalo)) {
                    ApiControl.MarcarError(correos);
                    throw Error(`El correo ${correoMalo} no es válido`);
                }
            }
        }

        private ValidarListaDeCorreos(lista: Array<string>): string {
            for (let i: number = 0; i < lista.length; i++) {
                if (!EsCorreoValido(lista[i].trim())) {
                    return lista[i].trim();
                }
            }
            return '';
        }

        public ModalExportacion_CheckSometerPulsado(): void {
            let idCheck: string = this.ModalDeExportacion.id + '_sometido';
            let idCorreos: string = this.ModalDeExportacion.id + '_correos';
            let check: HTMLInputElement = document.getElementById(idCheck) as HTMLInputElement;
            let correos: HTMLInputElement = document.getElementById(idCorreos) as HTMLInputElement;
            if (check.checked) {
                ApiControl.DesbloquearEditor(correos);
                correos.value = Registro.UsuarioConectado().mail;
            }
            else {
                ApiControl.BlanquearEditor(correos);
                ApiControl.BloquearInput(correos);
            }

        }

        public ModalExportacion_Exportar(): void {
            let parametros: Array<Parametro> = this.ParametrosDeExportacion();
            var plantilla = ApiControl.BuscarListaDeElementos(this.ModalDeExportacion, ltrPropiedades.Negocio.PlantillaDeExportacion.Plantilla);
            var controlador = plantilla.getAttribute(atListasDeElemento.Controlador);
            ApiDePeticiones.Exportar(this, this.Controlador, this.IdNegocio, Numero(plantilla.selectedOptions[0].value), parametros)
                .then((peticion) => this.DespuesDeExportar(peticion))
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }


        public ParametrosDeExportacion(): Array<Parametro> {
            let parametros: Array<Parametro> = new Array<Parametro>();
            let idMostradas: string = this.ModalDeExportacion.id + '_mostradas';
            let mostradas: boolean = (document.getElementById(idMostradas) as HTMLInputElement).checked;
            let posicion = 0;
            let cantidad = -1;
            if (mostradas) {
                cantidad = this.Navegador.Cantidad;
                posicion = this.Navegador.Posicion;
                posicion = posicion - cantidad;
                if (posicion < 0) posicion = 0;
            }
            parametros.push(new Parametro(Ajax.Param.nombreDeNegocio, this.NombreDeNegocio));
            parametros.push(new Parametro(Ajax.Param.posicion, posicion));
            parametros.push(new Parametro(Ajax.Param.cantidad, cantidad));
            parametros.push(new Parametro(Ajax.Param.Exportacion.Sometido, true));
            parametros.push(new Parametro(Ajax.Param.Exportacion.Receptores, ""));
            parametros.push(new Parametro(Ajax.Param.filtro, this.ObtenerFiltros(ltrOperacion.Exportar)));
            parametros.push(new Parametro(Ajax.Param.orden, this.ObtenerOrdenacion()));
            parametros.push(new Parametro(Ajax.Param.ColumnasOpcionales, JSON.stringify(this.ObtenerColumnasOpcionales())));
            parametros.push(new Parametro(Ajax.Param.seleccionados, JSON.stringify(this.InfoSelector.IdsSeleccionados ?? [])));

            //Datos para el archivador a crear
            let idArchivador: string = this.ModalDeExportacion.id + '_' + ltrPropiedades.Negocio.PlantillaDeExportacion.NombreArchivador;
            let archivador: HTMLInputElement = document.getElementById(idArchivador) as HTMLInputElement;
            let idMotivo: string = this.ModalDeExportacion.id + '_' + ltrPropiedades.Negocio.PlantillaDeExportacion.DescripcionArchivador;
            let motivo: HTMLTextAreaElement = document.getElementById(idMotivo) as HTMLTextAreaElement;
            var cgs = ApiControl.BuscarListaDeElementos(this.ModalDeExportacion, ltrPropiedades.Negocio.PlantillaDeExportacion.IdCg);
            parametros.push(new Parametro(ltrPropiedades.Elemento.ConCg.IdCg, Numero(cgs.selectedOptions[0].value)));
            parametros.push(new Parametro(ltrPropiedades.Negocio.PlantillaDeExportacion.NombreArchivador, archivador.value));
            parametros.push(new Parametro(ltrPropiedades.Negocio.PlantillaDeExportacion.DescripcionArchivador, motivo.value));

            return parametros;
        }

        public DespuesDeExportar(peticion: ApiDeAjax.DescriptorAjax): any {
            if (Definido(peticion.resultado.datos))
                ApiDeArchivos.DescargarArchivo(null, peticion.resultado.datos);
            this.ModalExportacion_Cerrar();
        }

        public EjecutarAccion(accion: string, persistir: boolean = true): void {

            if (this.modoTrabajo === enumModoTrabajo.editando && this.crudDeEdicion.HayCambiosPendientes && persistir) {
                let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
                datosDeEntrada.push(new Parametro(ltrOperacion.AccionTrasGuardar, () => this.EjecutarAccion(accion, false)));
                this.crudDeEdicion.Modificar(ltrOperacion.ModificarPorId, null, datosDeEntrada);
                return;
            }

            let datosDeEntrada: Array<Parametro> = new Array<Parametro>();

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(ltrPropiedades.Negocio.idNegocio, this.IdNegocio));

            let id = this.modoTrabajo === enumModoTrabajo.mantenimiento ? this.InfoSelector.Seleccionados[0].Id : this.crudDeEdicion.ElementoEditado.Id;

            ApiDePeticiones.EjecutarAccion(this, this.Controlador, accion, id, parametros, datosDeEntrada)
                .then((peticion: ApiDeAjax.DescriptorAjax) => this.Recargar(peticion))
                .catch((peticion: ApiDeAjax.DescriptorAjax) => ApiDePeticiones.EmitirError(peticion));
        }

        public Recargar(peticion: ApiDeAjax.DescriptorAjax): any {
            let crud: CrudMnt = peticion.llamador as CrudMnt;
            if (crud.modoTrabajo == enumModoTrabajo.mantenimiento)
                crud.RestaurarPagina();
            else
                crud.crudDeEdicion.Recargar();
        }

        public AbrirModalDePermisos(idModalDePermisos: string): void {
            let modal: HTMLDivElement = document.getElementById(idModalDePermisos) as HTMLDivElement;

            let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
            datosDeEntrada.push(new Parametro('modal', modal));

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(ltrPropiedades.Negocio.idNegocio, this.IdNegocio));

            let id = this.modoTrabajo === enumModoTrabajo.mantenimiento ? this.InfoSelector.Seleccionados[0].Id : this.crudDeEdicion.ElementoEditado.Id;

            ApiDePeticiones.LeerElementoPorId(this, Ajax.Permisos.controlador, id, parametros, datosDeEntrada)
                .then((peticion: ApiDeAjax.DescriptorAjax) => this.MapearPermisos(peticion))
                .catch((peticion: ApiDeAjax.DescriptorAjax) => ApiDePeticiones.EmitirError(peticion));
        }
        public MapearPermisos(peticion: ApiDeAjax.DescriptorAjax): any {
            let modal: HTMLDivElement = peticion.DatosDeEntrada[0].valor as HTMLDivElement;
            MapearAlPanel.ElObjeto(modal, peticion.resultado.datos, ModoAcceso.enumModoDeAccesoDeDatos.Consultor);
            ApiPanel.AbrirModal(modal);
        }


        public ProcesarOpcionMf(idNegocio: number, opcion: string, esContextual: boolean): void {
            if (opcion === ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_BlanquearFiltros) {
                ApiDelCrud.BlanquearFiltros();
                return;
            }
            if (opcion.startsWith(`${ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla}${ltrSimbolos.subrayado}`)) {
                let parametros: Array<Parametro> = new Array<Parametro>();
                let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
                datosDeEntrada.push(new Parametro(ltrMenus.opcion, opcion));

                ApiDePeticiones.ProcesarPeticion(this, ltrControladores.Negocio.PlantillasDeFiltrado, idNegocio, opcion, parametros, datosDeEntrada)
                    .then((peticion) => {
                        this.DespuesDeProcesarPeticion(peticion);
                    })
                    .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
                return;
            }
            super.ProcesarOpcionMf(idNegocio, opcion, esContextual);
        }

        public IncluirParametrosParaProcesarOpcionMf(opcion, esContextual: boolean, parametros: Parametro[], datosDeEntrada: Array<Parametro>): void {
            super.IncluirParametrosParaProcesarOpcionMf(opcion, esContextual, parametros, datosDeEntrada);
            parametros.push(new Parametro(ltrPropiedades.Negocio.PlantillaDeFiltrado.Vista, this.Titulo));

            if (opcion === ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_EliminarPlantillaFiltrado || opcion === ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_GuardarPlantillaFiltrado)
                datosDeEntrada.push(new Parametro(literal.controlador, ltrControladores.Negocio.PlantillasDeFiltrado));
        }

        public DespuesDeProcesarPeticion(peticion: ApiDeAjax.DescriptorAjax): boolean {
            let opcion: string = ObtenerPropiedad(peticion.DatosDeEntrada, ltrMenus.opcion);
            if (opcion.startsWith(`${ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla}${ltrSimbolos.subrayado}`)) {
                peticion.llamador.AplicarPlantillaDeFiltrado(peticion.llamador, peticion.resultado.datos);
            }
            peticion.llamador.IndicarSiHayFiltrosEnAlgunaModal();
            peticion.llamador.CargarGrid();
            return super.DespuesDeProcesarOpcionMf(peticion);

        }

        public AplicarPlantillaDeFiltrado(crud: CrudMnt, filtros: any) {
            var valor = ObtenerPropiedad(filtros, ltrPropiedades.Negocio.PlantillaDeFiltrado.Valor);
            crud.InicializarPanelDeFiltro(crud.PanelFiltro);
            crud.InicializarModalesDeFiltrado();
            let ordenado: boolean = false;
            this.Ordenacion.Clonar(new Tipos.Ordenacion());

            //en los valor puede venir también las columnas que ha de mostrar, el tamano y orden de las columnas

            let bloques: Diccionario<Array<Tipos.Filtro> | Tipos.Ordenacion | Array<ApiDeGrid.VisibilidadDeColumna> | Array<ApiDeGrid.DisposicionDeColumna> | Array<ApiDeGrid.TamanoDeColumna>> = JsonToDiccionario(valor);
            try {
                for (let i: number = 0; i < bloques.Elementos; i++) {
                    let bloque = bloques.Elemento(i);
                    if (bloque.clave === ltrPropiedades.Negocio.PlantillaDeFiltrado.OrdenacionGuardada) {
                        let ordenacion = bloque.valor as Tipos.Ordenacion;
                        this.Ordenacion.Clonar(Tipos.DeserializarOrdenacion(ordenacion));
                        ordenado = true;
                    }
                    else if (bloque.clave === ltrPropiedades.Negocio.PlantillaDeFiltrado.GuardarColumnasDelGrid) {
                        let visibilidad = bloque.valor as Array<ApiDeGrid.VisibilidadDeColumna>;
                        for (var v = 0; v < visibilidad.length; v++) {
                            ApiDeGrid.OcultarMostrarColumna(this.Tabla, visibilidad[v].Propiedad, visibilidad[v].Visible);
                        }
                    }
                    else if (bloque.clave === ltrPropiedades.Negocio.PlantillaDeFiltrado.DisposicionDelEncolumnado) {
                        let disposicion = bloque.valor as Array<ApiDeGrid.DisposicionDeColumna>;
                        ApiDeGrid.AplicarDisposicionDelEncolumnado(this.Tabla, disposicion);

                    }
                    else if (bloque.clave === ltrPropiedades.Negocio.PlantillaDeFiltrado.TamanoDelEncolumnado) {
                        let tamanos = bloque.valor as Array<ApiDeGrid.TamanoDeColumna>;
                        ApiDeGrid.AplicarTamanosALaTabla(this.Tabla, tamanos);

                    }
                    else for (let j = 0; j < (bloque.valor as Array<Tipos.Filtro>).length; j++) {
                        var filtro = bloque.valor[j];
                        ApiDeFiltro.MapearFiltrosPasados(Tipos.ClonarFiltro(filtro as Tipos.Filtro));
                    }
                }
                if (!ordenado) this.ResetearOrdenacion();
            }
            finally {
                this.FilaCabecara = undefined;
                this.AplicarTamanosAlEncolumnado();
                crudMnt.GuardarTamanoDeColumnas();
            }
        }

        public DespuesDeProcesarOpcionMf(peticion: ApiDeAjax.DescriptorAjax): boolean {

            let opcion: string = ObtenerPropiedad(peticion.DatosDeEntrada, ltrMenus.opcion);

            if (opcion == ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_OcultarColumnas) {
                let idModal = crudMnt.IdCrud + '-' + opcion;
                ApiPanel.AbrirModalDeDatos(idModal);
                return true;
            }
            if (opcion == ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_GuardarPlantillaFiltrado) {
                let idModal = crudMnt.IdCrud + '-' + opcion;
                ApiPanel.AbrirModalDeDatos(idModal);
                return true;
            }
            if (opcion == ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_EliminarPlantillaFiltrado) {
                let idModal = crudMnt.IdCrud + '-' + opcion;
                var modal = ApiPanel.AbrirModalDeDatos(idModal);
                var lista = ApiControl.BuscarListaDeElementos(modal, ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla);
                ApiControl.QuitarOpcionesDeLalista(lista);
                MapearAlControl.MapearElementosEnLaLista(lista.id, 0, peticion.resultado.datos);
                return true;
            }

            return super.DespuesDeProcesarOpcionMf(peticion);
        }

        public async MostrarPanelDeTotales(controlador: string) {

            this.OcultarVisorDeDetalle();
            const panelEstabaEnGraficos = this.ContenedorDeGraficos === this.PanelDeTotales.parentElement;
            if (panelEstabaEnGraficos)
                this.PadreDelPanelDeTotales.insertBefore(this.PanelDeTotales, this.PadreDelPanelDeTotales.appendChild(this.PanelDeTotales));

            const modal: HTMLDivElement = this.ModalMostrarTotales;
            if (!Definido(modal)) MensajesSe.EmitirMensajeDeExcepcion('MostrarPanelDeTotales', `la modal para mostrar totales no está definida`);
            ApiPanel.BlanquearControlesDeIU(modal);
            const filtros: Array<Parametro> = new Array<Parametro>();
            filtros.push(new Parametro(Ajax.Param.filtro, this.ObtenerFiltros(ltrOperacion.CargarDatos)));
            var totales = await ApiDelCrud.Totales(controlador, 0, -1, filtros);
            MapearAlPanel.ElObjeto(modal, totales, ModoAcceso.enumModoDeAccesoDeDatos.Consultor);
            const infoDeTotales = ApiControl.BuscarEditor(modal, ltrPropiedades.Negocio.Totales.Comun.Procesados);
            AsignarValor(infoDeTotales, ObtenerPropiedad(totales, ltrPropiedades.Negocio.Totales.Comun.Procesados))
            if (panelEstabaEnGraficos) {
                const contenedorControles = this.PanelDeTotales;
                if (Definido(contenedorControles))
                    ApiDeGraficos.InsertarGraficaDeTotales(contenedorControles, null);
            }
            ApiPanel.AbrirModal(modal);
        }


        public GuardarPlantillaFiltrado(): void {
            let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(Ajax.Param.datosPeticion, this.DefinirPlantillaDeFiltrado()));
            parametros.push(new Parametro(ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla, ApiControl.BuscarEditor(this.ModalParaCrearFiltro, ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla).value.trim()));
            parametros.push(new Parametro(ltrPropiedades.Negocio.PlantillaDeFiltrado.Vista, this.Titulo));
            ApiDePeticiones.ProcesarPeticion(this, ltrControladores.Negocio.PlantillasDeFiltrado, this.IdNegocio, ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_GuardarPlantillaFiltrado, parametros, datosDeEntrada)
                .then((peticion) => this.DespuesDeGuardarPlantillaFiltrado(peticion))
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }

        DespuesDeGuardarPlantillaFiltrado(peticion: ApiDeAjax.DescriptorAjax): any {
            ApiDeFiltro.IncluirPlantillaDeFiltrado(peticion.resultado.datos);
        }

        public EliminarPlantillaFiltrado(): void {
            let datosDeEntrada: Array<Parametro> = new Array<Parametro>();
            let parametros: Array<Parametro> = new Array<Parametro>();
            let lista = ApiControl.BuscarListaDeElementos(this.ModalParaEliminarFiltro, ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla);
            if (lista.selectedIndex === 0)
                MensajesSe.EmitirExcepcion('EliminarPlantillaFiltrado', 'Debe seleccionar una plantilla a borrar');

            parametros.push(new Parametro(ltrPropiedades.Negocio.PlantillaDeFiltrado.IdPlantilla, Numero(lista.value)));

            ApiDePeticiones.ProcesarPeticion(this, ltrControladores.Negocio.PlantillasDeFiltrado, this.IdNegocio, ltrMenus.eventosDeMf.Parametrizacion.Negocio.Comun_EliminarPlantillaFiltrado, parametros, datosDeEntrada)
                .then((peticion) => this.DespuesDeEliminarPlantillaFiltrado(peticion))
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }

        public DespuesDeEliminarPlantillaFiltrado(peticion: ApiDeAjax.DescriptorAjax): any {
            let menu = document.getElementById(ltrMenus.menu.filtro) as HTMLUListElement;
            let id = `${ltrPropiedades.Negocio.PlantillaDeFiltrado.Plantilla}_${ObtenerPropiedad(peticion.resultado.datos, literal.id)}`;
            ApiDeMenuFlotante.QuitarOpcion(menu, id);
            // sin plantillas no queda nada tras la raya: se quita
            if (Definido(menu.lastElementChild) && menu.lastElementChild.tagName === 'HR')
                ApiDeMenuFlotante.QuitarUltimoHr(menu);
        }

        public DefinirPlantillaDeFiltrado(): any {
            var filtros = new Diccionario<Tipos.Filtro | Tipos.Ordenacion | Array<ApiDeGrid.VisibilidadDeColumna> | Array<ApiDeGrid.DisposicionDeColumna> | Array<ApiDeGrid.TamanoDeColumna>>();
            MapearAlDiccionario.Filtros(this.PanelFiltro, filtros, this.PanelFiltro.id);
            let modales: NodeListOf<HTMLDivElement> = this.Cuerpo.querySelectorAll(`div[${atControl.tipoModal}=${enumTipoDeModal.ModalDeFiltrado}`) as NodeListOf<HTMLDivElement>;
            for (let i: number = 0; i < modales.length; i++)
                MapearAlDiccionario.Filtros(modales[i], filtros, modales[i].id);

            filtros.Agregar(ltrPropiedades.Negocio.PlantillaDeFiltrado.OrdenacionGuardada, this.Ordenacion)
            filtros.Agregar(ltrPropiedades.Negocio.PlantillaDeFiltrado.GuardarColumnasDelGrid, ApiDeGrid.VisibilidadDeColumnas(this.ModalDeOcultarColumnas));
            filtros.Agregar(ltrPropiedades.Negocio.PlantillaDeFiltrado.DisposicionDelEncolumnado, ApiDeGrid.DisposicionDelEncolumnado(this.Tabla));
            filtros.Agregar(ltrPropiedades.Negocio.PlantillaDeFiltrado.TamanoDelEncolumnado, ApiDeGrid.TamanoDelEncolumnado(this.Tabla));
            return JSON.stringify(filtros);
        }

        public NavegarAEditarElemento(pagina: string, url: string, idElemento: number) {
            let estado: HistorialSe.EstadoPagina = EntornoSe.Historial.ObtenerEstado(pagina);
            let urlDestino: string = `${window.location.origin}/${url}?${ltrParametrosUrl.id}=${idElemento}`;
            estado.Agregar(ltrClaveDeEstado.paginaOrigen, Crud.crudMnt.Pagina);
            estado.Agregar(ltrClaveDeEstado.paraqueNavegar, enumParaQueNavegar.editar);
            estado.Guardar();
            EntornoSe.NavegarAUrl(urlDestino);
            return;
        }

        public MapearDatosJsonDesdeElVisor(json: object): boolean {
            if (this.EstoyCreando)
                return this.crudDeCreacion.MapearDatosJsonDesdeElVisor(json);
            if (this.EstoyEditando)
                return this.crudDeEdicion.MapearDatosJsonDesdeElVisor(json);
            MensajesSe.Error("MapearDatosJsonDesdeElVisor", "Este método sólo es invocable para crear o editar");
            return false
        }

    }

    let clickCount = 0;
    let timer;
    let espera = 400;

    export function ManejadorDelClickEnElGrid(idCheck: string, idDelInput: string, event) {
        clickCount++;
        if (clickCount === 1) {
            timer = setTimeout(function () {
                clickCount = 0;
                crudMnt.EventoDeFilaPulsada(idCheck, idDelInput, event['shiftKey'], event['ctrlKey'], true);
            }, espera);
        } else if (clickCount === 2) {
            event = null;
            clearTimeout(timer);
            clickCount = 0;
            crudMnt.MenuGrid_DeselecionarTodasLasFilas();
            crudMnt.EventoDeFilaPulsada(idCheck, idDelInput, false, false, false);
            crudMnt.IraEditar();
        }
    }
}
