namespace Guarderias {

    export function CrearCrudDeModelo233(idPanelMnt: string) {
        Crud.crudMnt = new Guarderias.CrudDeModelo233(idPanelMnt);
        window.addEventListener("load", function () { Crud.crudMnt.Inicializar(idPanelMnt); }, false);
        window.onbeforeunload = function () {
            Crud.crudMnt.AntesDeSalir();
        };
    }

    // Descarga el fichero CSV de la declaración desde la columna del grid
    export function Modelo233_DescargarDeclaracion(numeroDeFila: number) {
        DescargarArchivoDelModelo233(numeroDeFila, false);
    }

    // Descarga el justificante de la presentación desde la columna del CSV
    export function Modelo233_DescargarJustificante(numeroDeFila: number) {
        DescargarArchivoDelModelo233(numeroDeFila, true);
    }

    function DescargarArchivoDelModelo233(numeroDeFila: number, justificante: boolean) {
        let fila = ApiDeGrid.ObtenerValorDeLaFilaParaLaPropiedad;
        let id = Numero(fila(Crud.crudMnt.Tabla, numeroDeFila, ltrPropiedades.Elemento.Id));
        let idArchivo = Numero(fila(Crud.crudMnt.Tabla, numeroDeFila, justificante ? ltrPropiedades.Guarderias.Modelo233.IdJustificante : ltrPropiedades.Guarderias.Modelo233.IdArchivo));
        if (!(idArchivo > 0)) {
            MensajesSe.Info(justificante ? 'La declaración no se ha presentado: no tiene justificante' : 'La declaración no tiene fichero');
            return;
        }
        EntornoSe.AbrirPestana(`${window.location.origin}/${Crud.crudMnt.Controlador}/${Ajax.EndPoint.Guarderias.Modelo233.DescargarArchivo}?${literal.id}=${id}&justificante=${justificante}`, false);
    }

    export class CrudDeModelo233 extends Crud.CrudMnt {
        constructor(idPanelMnt: string) {
            super(idPanelMnt, undefined);
            this.crudDeCreacion = undefined;
            this.crudDeEdicion = undefined;
        }

        private get Opciones() { return ltrMenus.eventosDeMf.Guarderias.Modelo233; }

        public get ModalCrearModelo233(): HTMLDivElement { return document.getElementById(this.IdCrud + '-' + this.Opciones.CrearModelo233) as HTMLDivElement; }

        public get ModalCsvModelo233(): HTMLDivElement { return document.getElementById(this.IdCrud + '-' + this.Opciones.CsvModelo233) as HTMLDivElement; }

        private get ListaDeSociedades(): HTMLSelectElement {
            const lista = ApiControl.BuscarControl(this.PanelFiltro, ltrPropiedades.Guarderias.Modelo233.FiltroPorSociedad, false);
            return lista instanceof HTMLSelectElement ? lista : null;
        }

        // Sociedad seleccionada en el filtro, si la hay, y si el usuario la interviene (atributo de la opción, ver DescriptorModelo233)
        private get SociedadFiltrada(): { id: number, texto: string, esInterventor: boolean } {
            const lista = this.ListaDeSociedades;
            if (!Definido(lista) || !(Numero(lista.value) > 0))
                return null;
            const opcion = lista.selectedOptions[0];
            return { id: Numero(lista.value), texto: opcion.text, esInterventor: opcion.getAttribute('es-interventor') === 'S' };
        }

        private get Seleccionado(): any {
            return this.InfoSelector.Cantidad === 1 ? this.InfoSelector.Seleccionados[0].Registro : null;
        }

        //--------------------------------------------------------------------------------------------- filtro y menús

        // Con una sola sociedad la lista ya la trae seleccionada; Crear se activa según la sociedad del filtro
        protected DespuesDeInicializarCrud(modoAccesoAlNegocio: ModoAcceso.enumModoDeAccesoDeDatos) {
            super.DespuesDeInicializarCrud(modoAccesoAlNegocio);
            this.AjustarCrear();
            this.AjustarOpcionesPorElemento();
            if (Definido(this.ListaDeSociedades))
                this.ListaDeSociedades.addEventListener('change', () => this.AjustarCrear());
        }

        public CargarGrid(): Promise<boolean> {
            const carga = super.CargarGrid();
            carga.then(() => this.AjustarOpcionesPorElemento()).catch(() => this.AjustarOpcionesPorElemento());
            return carga;
        }

        private AjustarCrear() {
            const sociedad = this.SociedadFiltrada;
            ApiDeMenuFlotante.DesbloquearOpcionDeMenuSi(this.ContenedorMenuContextual, this.Opciones.CrearModelo233, ltrMenus.enumOrigen.crud,
                Definido(sociedad) && sociedad.esInterventor);
        }

        // Las opciones por elemento se activan con una declaración seleccionada; asociar el CSV sólo si el usuario interviene su sociedad
        private AjustarOpcionesPorElemento() {
            if (!Definido(this.ContenedorMenuIndividual))
                return;
            const registro = this.Seleccionado;
            ApiDeMenuFlotante.DesbloquearOpcionDeMenuSi(this.ContenedorMenuIndividual, this.Opciones.FacturasDelModelo233, ltrMenus.enumOrigen.crud, Definido(registro));
            ApiDeMenuFlotante.DesbloquearOpcionDeMenuSi(this.ContenedorMenuIndividual, this.Opciones.CsvModelo233, ltrMenus.enumOrigen.crud,
                Definido(registro) && EsTrue(ObtenerPropiedad(registro, ltrPropiedades.Guarderias.Modelo233.EsInterventor, false)));
        }

        public AplicarModoAccesoAlElemento(elemento: Elemento): void {
            super.AplicarModoAccesoAlElemento(elemento);
            this.AjustarOpcionesPorElemento();
        }

        protected QuitarDelSelector(grid: Crud.GridDeDatos, id: number): void {
            super.QuitarDelSelector(grid, id);
            this.AjustarOpcionesPorElemento();
        }

        public ProcesarOpcionMf(idNegocio: number, opcion: string, esContextual: boolean): void {
            if (opcion === this.Opciones.CrearModelo233) {
                this.AbrirModalCrear();
                return;
            }
            if (opcion === this.Opciones.CsvModelo233) {
                this.AbrirModalCsv();
                return;
            }
            if (opcion === this.Opciones.FacturasDelModelo233) {
                this.IrALasFacturas();
                return;
            }
            super.ProcesarOpcionMf(idNegocio, opcion, esContextual);
        }

        //--------------------------------------------------------------------------------------------- opciones

        // La sociedad es la del filtro y el ejercicio por defecto el anterior al actual
        private AbrirModalCrear() {
            const sociedad = this.SociedadFiltrada;
            if (!Definido(sociedad)) {
                MensajesSe.Error('Crear modelo 233', 'Seleccione en el filtro la sociedad declarante');
                return;
            }
            if (!sociedad.esInterventor) {
                MensajesSe.Error('Crear modelo 233', `No es interventor de la sociedad '${sociedad.texto}'`);
                return;
            }

            const modal = this.ModalCrearModelo233;
            ApiPanel.BlanquearControlesDeIU(modal);
            const restrictores = modal.querySelectorAll(`input[${atControl.tipo}="${ltrTipoControl.restrictorDeEdicion}"]`) as NodeListOf<HTMLInputElement>;
            if (restrictores.length > 0)
                MapearAlControl.Restrictor(restrictores[0], sociedad.id, sociedad.texto, true);
            const ejercicio = ApiControl.BuscarEditor(modal, ltrPropiedades.Guarderias.Modelo233.Ejercicio);
            if (Definido(ejercicio))
                ejercicio.value = (new Date().getFullYear() - 1).toString();
            ApiPanel.AbrirModal(modal);
        }

        private AbrirModalCsv() {
            const registro = this.Seleccionado;
            if (!Definido(registro)) {
                MensajesSe.Error('Asociar CSV', 'Seleccione la declaración presentada');
                return;
            }
            const modal = this.ModalCsvModelo233;
            ApiPanel.BlanquearControlesDeIU(modal);
            modal.setAttribute(atModal.idElemento1, this.InfoSelector.Seleccionados[0].Id.toString());
            ApiPanel.AbrirModal(modal);
        }

        private IrALasFacturas() {
            const registro = this.Seleccionado;
            if (!Definido(registro)) {
                MensajesSe.Error('Facturas presentadas', 'Seleccione la declaración');
                return;
            }
            const id = this.InfoSelector.Seleccionados[0].Id;
            const texto = ObtenerPropiedad(registro, ltrPropiedades.Guarderias.Modelo233.Nombre, `Modelo 233 ${id}`);
            EntornoSe.AbrirPestana(`${window.location.origin}/${ltrUrls.Ventas.FacturasEmt}?${ltrParametrosUrl.filtros}=[${ltrPropiedades.Guarderias.Modelo233.FiltroPorModelo233}=${id}=${texto}]`);
        }

        public ModalDePedirDatos_Aceptar(modal: HTMLDivElement) {
            if (modal.id === this.ModalCrearModelo233.id) {
                this.Someter(modal, Ajax.EndPoint.Guarderias.Modelo233.CrearModelo233, new Array<Parametro>(), false);
                return;
            }
            if (modal.id === this.ModalCsvModelo233.id) {
                const parametros = new Array<Parametro>();
                parametros.push(new Parametro(literal.id, Numero(modal.getAttribute(atModal.idElemento1))));
                this.Someter(modal, Ajax.EndPoint.Guarderias.Modelo233.AsociarCsv, parametros, true);
                return;
            }
            super.ModalDePedirDatos_Aceptar(modal);
        }

        private Someter(modal: HTMLDivElement, endPoint: string, parametros: Array<Parametro>, recargar: boolean) {
            ApiPanel.MapearControlesDesdeElPanelALaListaDeParametros(modal, parametros);
            ApiDePeticiones.EjecutarPeticion(this, this.Controlador, endPoint, parametros, new Array<Parametro>())
                .then((peticion) => {
                    super.ModalDePedirDatos_Cerrar(modal);
                    MensajesSe.Info(peticion.resultado.mensaje);
                    if (recargar)
                        this.CargarGrid();
                })
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }
    }
}
