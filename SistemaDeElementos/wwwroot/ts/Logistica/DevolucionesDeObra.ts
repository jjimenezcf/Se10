namespace Logistica {

    // mismo orden y nombres que enumEtapasDeDevolucionDeObra de C# (ver VariablesDeDevolucionesDeObra.cs)
    enum enumEtapasDeDevolucionDeObra {
        DDO_Etapa_Cumplimentacion,
        DDO_Etapa_Enviado,
        DDO_Etapa_Recibiendo,
        DDO_Etapa_Cerrado,
        DDO_Etapa_Cancelacion
    }

    export function CrearCrudDeDevolucionesDeObra(idPanelMnt: string, idPanelCreacion: string, idPanelEdicion: string, idModalBorrar: string) {
        Crud.crudMnt = new Logistica.CrudDeDevolucionesDeObra(idPanelMnt, idPanelCreacion, idPanelEdicion, idModalBorrar);
        window.addEventListener("load", function () { Crud.crudMnt.Inicializar(idPanelMnt); }, false);

        window.onbeforeunload = function () {
            Crud.crudMnt.AntesDeSalir();
        };
    }

    // Datos de una fila del grid de líneas de la devolución de obra
    interface LineaDelGridDeDevolucionDeObra {
        id: number;
        orden: number;
        recibida: boolean;
        recibidaEl: string;
    }

    function ddo_LeerLineaDelGrid_interno(parametros: string): LineaDelGridDeDevolucionDeObra {
        const partes = parametros.split(';');
        const idDeLaFila = `${partes[0].replace('-contenedor', '-tabla_d_tr')}_${Numero(partes[1])}`;
        const leer = (propiedad: string) => ApiDeExpansor.ObtenerElValorDeLaPropiedadDeLaFila(idDeLaFila, propiedad);
        const propiedades = ltrPropiedades.Logistica.DevolucionDeObra.linea;
        return {
            id: Numero(leer(literal.id)),
            orden: Numero(leer(propiedades.orden)),
            recibida: EsTrue(leer(propiedades.recibida)),
            recibidaEl: leer(propiedades.recibidaEl)
        };
    }

    function ddo_Editor_interno(): CrudEdicionDevolucionDeObra {
        return Crud.crudMnt.crudDeEdicion as CrudEdicionDevolucionDeObra;
    }

    // Petición a DevolucionesDeObraController desde la edición (el crud de edición añade la versión de la devolución leída); tras ella se
    // recarga la cabecera (cifras, estado y versión) y el grid de líneas; si la acción ha cambiado el estado (recibir en cumplimentación o
    // enviada transita a recibiendo) también los hitos (ver CrudEdicionDevolucionDeObra.DespuesDeMapearElementoDevuelto)
    function ddo_Ejecutar_interno(endPoint: string, parametros: Array<Parametro>) {
        const editor = ddo_Editor_interno();
        editor.GuardarElEstadoAntesDeLaAccion();
        ApiDePeticiones.EjecutarPeticion(editor, ltrControladores.Logistica.DevolucionesDeObra, endPoint, parametros, new Array<Parametro>())
            .then((peticion) => {
                MensajesSe.Info(peticion.resultado.consola);
                editor.RecargarTrasUnaAccion();
            })
            .catch((peticion) => {
                editor.OlvidarElEstadoAntesDeLaAccion();
                ApiDePeticiones.EmitirError(peticion);
            });
    }

    //------------------------------------------------------------------------------------------------------- acciones del grid

    // Check "Recibir" de una línea pendiente: entra toda la línea en el almacén a la fecha de recepción (la "Devuelto el" de la cabecera si
    // no es posterior a hoy), al precio medio del material en la obra
    export function Ddo_RecibirLinea(parametros: string): void {
        const editor = ddo_Editor_interno();
        const linea = ddo_LeerLineaDelGrid_interno(parametros);
        const motivo = editor.MotivoParaNoRecibir();
        if (Definido(motivo)) {
            MensajesSe.Error('Recibir', motivo);
            return;
        }
        if (linea.recibida) {
            MensajesSe.Info(`La línea ${linea.orden} ya se recibió el ${linea.recibidaEl}`);
            return;
        }
        let datos: Array<Parametro> = new Array<Parametro>();
        datos.push(new Parametro(ltrPropiedades.Logistica.DevolucionDeObra.IdLinea, linea.id));
        ddo_Ejecutar_interno(Ajax.EndPoint.Logistica.DevolucionesDeObra.RecibirLinea, datos);
    }

    // "Anular" de una línea recibida: borra su entrada en el almacén y la línea vuelve a estar pendiente
    export function Ddo_AnularRecepcion(parametros: string): void {
        const editor = ddo_Editor_interno();
        const linea = ddo_LeerLineaDelGrid_interno(parametros);
        const motivo = editor.MotivoParaNoAnular();
        if (Definido(motivo)) {
            MensajesSe.Error('Anular recepción', motivo);
            return;
        }
        if (!linea.recibida) {
            MensajesSe.Info(`La línea ${linea.orden} no se ha recibido`);
            return;
        }
        if (!confirm(`Se va a anular la entrada en el almacén de la línea ${linea.orden} y volverá a estar pendiente de recibir. ¿Desea continuar?`))
            return;
        let datos: Array<Parametro> = new Array<Parametro>();
        datos.push(new Parametro(ltrPropiedades.Logistica.DevolucionDeObra.IdLinea, linea.id));
        ddo_Ejecutar_interno(Ajax.EndPoint.Logistica.DevolucionesDeObra.AnularRecepcion, datos);
    }

    //------------------------------------------------------------------------------------------------------- alta

    // Selector del expediente: sólo se buscan los expedientes de la sociedad del almacén elegido, como en la salida de obra (ver
    // FiltrosDeExpedientes.FiltrarParaSalidaDeAlmacen). Sin almacén no se busca: se avisa y se corta la búsqueda con una excepción
    export function Ddo_FiltrosDeExpediente(): Array<ClausulaDeFiltrado> {
        const panel = Crud.ModoTrabajo() === enumModoTrabajo.creando ? Crud.crudMnt.crudDeCreacion.PanelDeCrear : Crud.crudMnt.crudDeEdicion.PanelDeEditar;
        const lista = ApiControl.BuscarListaDinamicaPorPropiedad(panel, ltrPropiedades.Logistica.DevolucionDeObra.Almacen) as HTMLInputElement;
        const idAlmacen = Definido(lista) ? Numero(lista.getAttribute(atListasDinamicas.idSeleccionado)) : 0;
        if (!(idAlmacen > 0))
            MensajesSe.EmitirExcepcion('Expediente', 'Seleccione antes el almacén: sólo se ofrecen los expedientes de su sociedad');
        return [new ClausulaDeFiltrado(ltrPropiedades.Logistica.SalidaDeObra.IdAlmacenDeLaSalida, atCriterio.igual, idAlmacen.toString())];
    }

    // En las líneas sólo se devuelven materiales (unitarios cuya naturaleza es de la clase Material), no servicios; lo valida además el
    // servidor (ver ExtensorDeDevolucionesDeObra.ValidarQueEsUnMaterial)
    export function Ddo_FiltrosPorClaseDeUnitario(): Array<ClausulaDeFiltrado> {
        let clausulas: Array<ClausulaDeFiltrado> = new Array<ClausulaDeFiltrado>();
        clausulas.push(new ClausulaDeFiltrado(ltrPropiedades.Maestros.unitario.FiltrosPorClaseDeUnitario, atCriterio.igual, ltrValores.Maestros.Unitario.Clase.Material));
        return clausulas;
    }

    export function Ddo_InicializarModalParaCrearLineas(incremento: number) {
        const editor = ddo_Editor_interno();
        const modal: HTMLDivElement = editor.ModalDeCreacionDeLineas;
        const tabla: HTMLDivElement = editor.GridDeLineas;
        let valor: number = 0;
        if (Definido(tabla)) {
            const filas = tabla.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila);
            if (filas.length > 1) {
                const ultimoOrden = filas[filas.length - 1].querySelector(`input[propiedad=${ltrPropiedades.Logistica.DevolucionDeObra.linea.orden}]`) as HTMLInputElement;
                if (Definido(ultimoOrden)) valor = Numero(ultimoOrden.value);
            }
        }
        valor = Math.max(valor, editor.UltimoOrdenPropuesto);

        const orden = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.DevolucionDeObra.linea.orden, true) as HTMLInputElement;
        orden.value = (valor + incremento).toString();
        editor.UltimoOrdenPropuesto = valor + incremento;

        // la fecha de devolución es sólo informativa: la "Devuelto el" de la cabecera, una para todo el documento; si no hay, en blanco
        const devueltaEl = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.DevolucionDeObra.linea.devueltaEl, true) as HTMLInputElement;
        if (Definido(devueltaEl)) {
            const deLaCabecera = ddo_FechaDeLaCabecera_interno(editor);
            if (Definido(deLaCabecera)) MapearAlControl.FechaDate(devueltaEl, deLaCabecera);
            else devueltaEl.value = '';
        }
        const cantidad = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.DevolucionDeObra.linea.cantidad);
        cantidad.value = '';
        cantidad.removeAttribute(ddo_MaterialConsultado);
        ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.DevolucionDeObra.linea.precio).value = '';
        for (const propiedad of [ltrPropiedades.Logistica.DevolucionDeObra.linea.enviado, ltrPropiedades.Logistica.DevolucionDeObra.linea.recibido,
            ltrPropiedades.Logistica.DevolucionDeObra.linea.cerrarDocumento]) {
            const check = ApiControl.BuscarCheck(modal, propiedad);
            if (Definido(check)) check.checked = false;
        }

        const unitario = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.DevolucionDeObra.linea.unitario, true) as HTMLInputElement;
        unitario.focus();
    }

    // Recibido exige enviado: al marcar recibido se marca enviado (el servidor valida que sea almacenero y gestione la devolución recibiéndose)
    // (al desmarcarlo no se puede cerrar: se desmarca "Cerrar documento")
    export function Ddo_AlCambiarRecibido(check: HTMLInputElement) {
        if (check.checked)
            ddo_MarcarCheck_interno(check, ltrPropiedades.Logistica.DevolucionDeObra.linea.enviado, true);
        else
            ddo_MarcarCheck_interno(check, ltrPropiedades.Logistica.DevolucionDeObra.linea.cerrarDocumento, false);
    }

    // al desmarcar enviado no se puede recibir ni cerrar: se desmarcan "Dar por devuelto" y "Cerrar documento"
    export function Ddo_AlCambiarEnviado(check: HTMLInputElement) {
        if (check.checked) return;
        ddo_MarcarCheck_interno(check, ltrPropiedades.Logistica.DevolucionDeObra.linea.recibido, false);
        ddo_MarcarCheck_interno(check, ltrPropiedades.Logistica.DevolucionDeObra.linea.cerrarDocumento, false);
    }

    // "Cerrar documento" exige enviarla y recibirla: al marcarlo se marcan "Dar por enviado" y "Dar por devuelto"
    export function Ddo_AlCambiarCerrado(check: HTMLInputElement) {
        if (!check.checked) return;
        ddo_MarcarCheck_interno(check, ltrPropiedades.Logistica.DevolucionDeObra.linea.enviado, true);
        ddo_MarcarCheck_interno(check, ltrPropiedades.Logistica.DevolucionDeObra.linea.recibido, true);
    }

    function ddo_MarcarCheck_interno(control: HTMLInputElement, propiedad: string, marcado: boolean) {
        const modal = ddo_ModalDeLaLinea_interno(control);
        const check = Definido(modal) ? ApiControl.BuscarCheck(modal as HTMLDivElement, propiedad) : null;
        if (Definido(check)) check.checked = marcado;
    }

    // Tras crear una línea con "Dar por enviado" o "Dar por devuelto" la devolución puede haber cambiado de estado y tener una línea recibida: se recargan la
    // cabecera (estado, cifras y versión), las líneas y, si ha cambiado el estado, los hitos (ver CrudEdicionDevolucionDeObra.DespuesDeMapearElementoDevuelto)
    export function Ddo_TrasCrearLinea(): void {
        const editor = ddo_Editor_interno();
        if (!Definido(editor)) return;
        editor.GuardarElEstadoAntesDeLaAccion();
        editor.RecargarTrasUnaAccion();
    }

    function ddo_FechaDeLaCabecera_interno(editor: CrudEdicionDevolucionDeObra): Date {
        const devueltoEl = ObtenerPropiedad(editor.Registro, ltrPropiedades.Logistica.DevolucionDeObra.devueltoEl, null, false);
        return IsNullOrEmpty(devueltoEl) ? null : new Date(devueltoEl);
    }

    // atributo del editor de la cantidad con el material del que ya se ha propuesto lo que hay en la obra (ver Ddo_LeerStockYPmp)
    const ddo_MaterialConsultado = 'ddo-material-consultado';

    // La modal de la línea en la que está el control que ha lanzado el evento (la de crear o la de editar): el primer contenedor suyo que
    // tiene el material y la cantidad
    function ddo_ModalDeLaLinea_interno(control: HTMLElement): HTMLElement {
        const propiedades = ltrPropiedades.Logistica.DevolucionDeObra.linea;
        let contenedor: HTMLElement = Definido(control) ? control.parentElement : null;
        while (Definido(contenedor) && !(Definido(contenedor.querySelector(`[propiedad=${propiedades.cantidad}]`)) && Definido(contenedor.querySelector(`[propiedad=${propiedades.unitario}]`))))
            contenedor = contenedor.parentElement;
        return contenedor;
    }

    // Al elegir el material (lista: la lista dinámica del material): se pide al servidor lo que hay de él en la obra a la fecha de devolución
    // de la cabecera (sin fecha, hoy) y el precio medio al que entraría en el almacén (DevolucionesDeObraController.epObtenerStockyPmp). Se
    // propone esa cantidad y se muestra el precio de entrada; si no hay nada que devolver se avisa.
    // Se lanza al entrar en la cantidad (cantidad: su editor), sólo en la modal de crear (al editar el material no cambia) y sólo si el
    // material es otro que el ya consultado (ddo_MaterialConsultado): así no se pisa la cantidad que haya escrito el usuario
    export function Ddo_LeerStockYPmp(cantidad: HTMLInputElement): void {
        const editor = ddo_Editor_interno();
        const modal = ddo_ModalDeLaLinea_interno(cantidad);
        const modalDeCrear = Definido(editor) ? editor.ModalDeCreacionDeLineas : null;
        if (!Definido(modal) || !Definido(modalDeCrear) || !modalDeCrear.contains(cantidad))
            return;
        const propiedades = ltrPropiedades.Logistica.DevolucionDeObra;
        const lista = ApiControl.BuscarListaDinamicaPorPropiedad(modal as HTMLDivElement, propiedades.linea.unitario) as HTMLInputElement;
        const idUnitario = Definido(lista) ? Numero(lista.getAttribute(atListasDinamicas.idSeleccionado)) : 0;
        const idExpediente = Numero(ObtenerPropiedad(editor.Registro, propiedades.idExpediente, 0, false));
        if (!(idUnitario > 0) || !(idExpediente > 0)) {
            cantidad.removeAttribute(ddo_MaterialConsultado);
            return;
        }
        if (cantidad.getAttribute(ddo_MaterialConsultado) === idUnitario.toString())
            return;
        cantidad.setAttribute(ddo_MaterialConsultado, idUnitario.toString());

        const fecha = ddo_FechaDeLaCabecera_interno(editor);
        let parametros: Array<Parametro> = new Array<Parametro>();
        parametros.push(new Parametro(propiedades.StockYPmp.IdExpediente, idExpediente));
        parametros.push(new Parametro(propiedades.StockYPmp.IdUnitario, idUnitario));
        if (Definido(fecha))
            parametros.push(new Parametro(propiedades.StockYPmp.DevueltaEl, `${fecha.getFullYear()}-${String(fecha.getMonth() + 1).padStart(2, '0')}-${String(fecha.getDate()).padStart(2, '0')}`));

        ApiDePeticiones.EjecutarPeticion(editor, ltrControladores.Logistica.DevolucionesDeObra, Ajax.EndPoint.Logistica.DevolucionesDeObra.ObtenerStockyPmp, parametros, new Array<Parametro>())
            .then((peticion) => {
                const datos = peticion.resultado.datos;
                const stock = Numero(ObtenerPropiedadJson(datos, 'stock'));
                const pmp = ObtenerPropiedadJson(datos, 'pmp');
                const precio = ApiControl.BuscarEditor(modal as HTMLDivElement, propiedades.linea.precio);
                if (Definido(precio)) {
                    if (pmp === null || pmp === undefined) precio.value = '';
                    else AsignarValor(precio, Numero(pmp));
                }
                if (stock <= 0) {
                    cantidad.value = '';
                    const dia = new Date(ObtenerPropiedadJson(datos, 'fecha'));
                    MensajesSe.Error('Devolución de obra', `A ${dia.toLocaleDateString()} no hay material a devolver en la obra`);
                    return;
                }
                // ya tiene el foco: se selecciona para que se pueda sobrescribir
                AsignarValor(cantidad, stock);
                cantidad.select();
            })
            .catch((peticion) => {
                // si falla, al volver a entrar se reintenta
                cantidad.removeAttribute(ddo_MaterialConsultado);
                ApiDePeticiones.EmitirError(peticion);
            });
    }

    export function Ddo_Tras_Seleccionar_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando) return;

        const panel = Crud.crudMnt.crudDeCreacion.PanelDeCrear;
        const almacenLista = ApiControl.BuscarListaDinamicaPorPropiedad(panel, ltrPropiedades.Logistica.DevolucionDeObra.Almacen) as HTMLInputElement;
        const almacen = OpcionesDeLasListas.ObtenerObjeto(almacenLista);
        if (Definido(almacen)) {
            ApiDelCrud.MapearDatosSocietariosYDepartamentales(panel, almacen);
        }
    }

    export function Ddo_Tras_Blanquear_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando)
            return;
        ApiDelCrud.BlanquearCgOculto(Crud.crudMnt.crudDeCreacion.PanelDeCrear);
    }

    //------------------------------------------------------------------------------------------------------- crud

    export class CrudDeDevolucionesDeObra extends Crud.CrudMnt {

        constructor(idPanelMnt: string, idPanelCreacion: string, idPanelEdicion: string, idModalBorrar: string) {
            super(idPanelMnt, idModalBorrar);
            this.crudDeCreacion = new CrudCreacionDevolucionDeObra(this, idPanelCreacion);
            this.crudDeEdicion = new CrudEdicionDevolucionDeObra(this, idPanelEdicion);
        }
    }

    export class CrudCreacionDevolucionDeObra extends Crud.CrudCreacion {

        constructor(crud: Crud.CrudMnt, idPanelCreacion: string) {
            super(crud, idPanelCreacion);
        }

    }

    export class CrudEdicionDevolucionDeObra extends Crud.CrudEdicion {

        constructor(crud: Crud.CrudMnt, idPanelEdicion: string) {
            super(crud, idPanelEdicion);
        }

        public get ModalDeCreacionDeLineas(): HTMLDivElement {
            return this.ModalParaCrearRelacion(ltrModalDeCrearRelacion.Logistica.DevolucionesDeObra.Lineas);
        }

        public get GridDeLineas(): HTMLDivElement {
            return document.getElementById('grid-de-detalle-lineasdeunadevoluciondeobra-tabla') as HTMLDivElement;
        }

        public get IdReferenciaCrearLinea(): string {
            return this._idPanelEdicion + `-lineasdeunadevoluciondeobra-mcr-${enumPostfijoControl.Referencia}`;
        }

        // ver CrudEdicionVenta.UltimoOrdenPropuesto
        private _ultimoOrdenPropuesto: number = 0;
        // documento al que corresponde: el editor se reutiliza al editar otro, que empieza sin orden propuesto (su primera línea, el incremento)
        private _idDelUltimoOrdenPropuesto: number = 0;
        private get IdDelEditado(): number { return Definido(this.ElementoEditado) ? Numero(this.ElementoEditado.Id) : 0; }
        public get UltimoOrdenPropuesto(): number { return this._idDelUltimoOrdenPropuesto === this.IdDelEditado ? this._ultimoOrdenPropuesto : 0; }
        public set UltimoOrdenPropuesto(valor: number) { this._ultimoOrdenPropuesto = valor; this._idDelUltimoOrdenPropuesto = this.IdDelEditado; }

        public get EstaEnCumplimentacion(): boolean {
            return EstaElEnumerado(this.Etapas, enumEtapasDeDevolucionDeObra, enumEtapasDeDevolucionDeObra.DDO_Etapa_Cumplimentacion);
        }

        public get EstaEnviada(): boolean {
            return EstaElEnumerado(this.Etapas, enumEtapasDeDevolucionDeObra, enumEtapasDeDevolucionDeObra.DDO_Etapa_Enviado);
        }

        public get EstaRecibiendo(): boolean {
            return EstaElEnumerado(this.Etapas, enumEtapasDeDevolucionDeObra, enumEtapasDeDevolucionDeObra.DDO_Etapa_Recibiendo);
        }

        // si el usuario conectado tiene la característica de almacenero (lo calcula el servidor al leer la devolución)
        public get EsAlmacenero(): boolean {
            return EsTrue(ObtenerPropiedad(this.Registro, ltrPropiedades.Logistica.DevolucionDeObra.esAlmacenero, false, false));
        }

        private get EtapaEnLaQueSeRecibe(): boolean {
            return this.EstaEnCumplimentacion || this.EstaEnviada || this.EstaRecibiendo;
        }

        public get SePuedeRecibir(): boolean {
            return this.EtapaEnLaQueSeRecibe && this.EsAlmacenero;
        }

        // Por qué no se puede recibir (null si se puede); el servidor lo vuelve a validar
        public MotivoParaNoRecibir(): string {
            if (!this.EtapaEnLaQueSeRecibe)
                return 'Sólo se recibe con la devolución de obra en cumplimentación, enviada o recibiéndose';
            if (!this.EsAlmacenero)
                return this.EstaEnCumplimentacion
                    ? 'Sólo recibe quien tiene la característica de almacenero: cuando termine de cumplimentarla, envíela al almacén con la transición DDO: Enviar'
                    : 'Sólo recibe quien tiene la característica de almacenero';
            return null;
        }

        // Por qué no se puede anular una recepción (null si se puede)
        public MotivoParaNoAnular(): string {
            if (!this.EstaRecibiendo)
                return 'Sólo con la devolución de obra recibiéndose';
            if (!this.EsAlmacenero)
                return 'Sólo lo puede hacer quien tiene la característica de almacenero';
            return null;
        }

        // Las líneas pendientes se añaden y editan en cumplimentación (quien la cumplimenta) y, enviada o recibiéndose, sólo el almacenero
        private get SePuedenCambiarLasLineas(): boolean {
            if (this.EstaEnCumplimentacion)
                return ModoAcceso.HayPermisos(ModoAcceso.enumModoDeAccesoDeDatos.Gestor, this.ModoDeAcceso);
            return (this.EstaEnviada || this.EstaRecibiendo) && this.EsAlmacenero;
        }

        public CargaCompletada() {
            super.CargaCompletada();
            this.AjustarLineasSegunEtapa();
        }

        protected DespuesDeMapearElementoDevuelto(panel: HTMLDivElement, peticion: ApiDeAjax.DescriptorAjax): void {
            super.DespuesDeMapearElementoDevuelto(panel, peticion);
            ApiDeMenuFlotante.DesbloquearOpcionDeMenuSi(this.ContenedorMenu, ltrMenus.eventosDeMf.Logistica.DevolucionesDeObra.Recibir, ltrMenus.enumOrigen.edicion, this.SePuedeRecibir);
            this.AjustarLineasSegunEtapa();

            // tras una acción (p.e. recibir en cumplimentación pasa a recibiendo con una transición del sistema) si el estado ha cambiado se
            // recargan los hitos
            if (Definido(this._idEstadoAntesDeLaAccion)) {
                const cambiado = this._idEstadoAntesDeLaAccion !== Numero(this.IdEstado);
                this._idEstadoAntesDeLaAccion = undefined;
                if (cambiado)
                    this.RecargarGridDeHitos();
            }
        }

        // estado de la devolución antes de ejecutar una acción contra el servidor (ver ddo_Ejecutar_interno)
        private _idEstadoAntesDeLaAccion: number = undefined;
        public GuardarElEstadoAntesDeLaAccion() { this._idEstadoAntesDeLaAccion = Numero(this.IdEstado); }
        public OlvidarElEstadoAntesDeLaAccion() { this._idEstadoAntesDeLaAccion = undefined; }

        // "Recibir" del menú de edición: recibe todo lo pendiente y cierra la devolución (ver DevolucionesDeObraController.epRecibir)
        public DespuesDeProcesarOpcionMf(peticion: ApiDeAjax.DescriptorAjax): boolean {
            if (super.DespuesDeProcesarOpcionMf(peticion)) return true;
            const opcion: string = ObtenerPropiedad(peticion.DatosDeEntrada, ltrMenus.opcion);
            if (opcion !== ltrMenus.eventosDeMf.Logistica.DevolucionesDeObra.Recibir)
                return false;

            const motivo = this.MotivoParaNoRecibir();
            if (Definido(motivo)) {
                MensajesSe.Error('Recibir', motivo);
                return true;
            }
            if (!confirm('Se va a recibir en el almacén todo lo pendiente (validando lo que hay en la obra) y la devolución de obra quedará cerrada. ¿Desea continuar?'))
                return true;

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(literal.idElemento, this.ElementoEditado.Id));
            ddo_Ejecutar_interno(Ajax.EndPoint.Logistica.DevolucionesDeObra.Recibir, parametros);
            return true;
        }

        // Tras recibir o anular una recepción cambian la cabecera (cifras, estado y versión) y las líneas
        public RecargarTrasUnaAccion() {
            this.RecargarValoresDeCabecera(this.ElementoEditado.Id);
            const grid = document.getElementById(this.IdGridDelExpansor(ltrEspanes.Logistica.DevolucionesDeObra.Lineas)) as HTMLDivElement;
            if (Definido(grid))
                this.RecargarGridDeRelacion(grid, this.CrudDeMnt.IdNegocio, this.ElementoEditado.Id);
        }

        public Expansor_TrasCargarDetalle(idGrid: string) {
            super.Expansor_TrasCargarDetalle(idGrid);
            if (this.IdGridDelExpansor(ltrEspanes.Logistica.DevolucionesDeObra.Lineas) === idGrid)
                this.AjustarLineasSegunEtapa();
        }

        // En cada fila se ven siempre los iconos de sus acciones; los que no se pueden usar quedan desactivados (atenuados) con el motivo como
        // ayuda: en las pendientes se usa Recibir (en cumplimentación, enviada o recibiéndose); en las recibidas, mientras se recibe, Anular; y
        // todas sólo con la característica de almacenero
        private AjustarLineasSegunEtapa() {
            const idGrid = this.IdGridDelExpansor(ltrEspanes.Logistica.DevolucionesDeObra.Lineas);
            const puedeModificarLineas = this.SePuedenCambiarLasLineas;

            if (puedeModificarLineas)
                ApiDeGrid.Expansor_PonerEnEdicion(idGrid);
            else
                ApiDeGrid.Expansor_PonerEnConsulta(idGrid);

            ModoAcceso.HabilitarRefSi(this.PanelDeEditar, this.IdReferenciaCrearLinea, puedeModificarLineas);

            const grid = document.getElementById(idGrid);
            const tbody = Definido(grid) ? grid.querySelector('.' + ltrCss.crud.tbody) : null;
            if (!Definido(tbody))
                return;
            tbody.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila).forEach(fila => {
                const recibida = EsTrue(this.ValorDeLaCelda(fila, ltrPropiedades.Logistica.DevolucionDeObra.linea.recibida));
                ['Recibir', 'Anular'].forEach(accion => {
                    const celda = fila.querySelector<HTMLDivElement>(`.${ltrCss.crud.celda}[${atControl.propiedad}='${accion}']`);
                    const a = Definido(celda) ? celda.querySelector<HTMLAnchorElement>('a') : null;
                    if (!Definido(a))
                        return;
                    a.style.display = '';
                    const porque = accion === 'Recibir'
                        ? (recibida ? 'La línea ya se ha recibido' : this.MotivoParaNoRecibir())
                        : (!recibida ? 'La línea aún no se ha recibido' : this.MotivoParaNoAnular());
                    if (IsNullOrEmpty(porque)) {
                        ApiControl.ExcluirCss(a, ltrCss.Detalle.AccionDeshabilitada);
                        celda.title = '';
                    }
                    else {
                        // la celda lleva el title: el enlace deshabilitado no recibe el ratón (pointer-events: none)
                        ApiControl.IncluirCss(a, ltrCss.Detalle.AccionDeshabilitada);
                        celda.title = porque;
                    }
                });
            });
        }

        private ValorDeLaCelda(fila: HTMLDivElement, propiedad: string): string {
            const input = fila.querySelector<HTMLInputElement>(`.${ltrCss.crud.celda}[${atControl.propiedad}='${propiedad}'] input`);
            return Definido(input) ? input.value : '';
        }
    }
}
