namespace Logistica {

    // mismo orden y nombres que enumEtapasDeSalidaDeObra de C# (ver VariablesDeSalidasDeObra.cs)
    enum enumEtapasDeSalidaDeObra {
        DSO_Etapa_Cumplimentacion,
        DSO_Etapa_Solicitado,
        DSO_Etapa_Sirviendo,
        DSO_Etapa_Cerrado,
        DSO_Etapa_Cancelacion
    }

    export function CrearCrudDeSalidasDeObra(idPanelMnt: string, idPanelCreacion: string, idPanelEdicion: string, idModalBorrar: string) {
        Crud.crudMnt = new Logistica.CrudDeSalidasDeObra(idPanelMnt, idPanelCreacion, idPanelEdicion, idModalBorrar);
        window.addEventListener("load", function () { Crud.crudMnt.Inicializar(idPanelMnt); }, false);

        window.onbeforeunload = function () {
            Crud.crudMnt.AntesDeSalir();
        };
    }

    // Datos de una fila del grid de líneas de la salida de obra
    export interface LineaDelGridDeSalidaDeObra {
        id: number;
        orden: number;
        cantidad: number;
        precio: number;
        servida: boolean;
        servidaEl: string;
        devuelto: number;
        idUnitario: number;
        unitario: string;
    }

    function dso_IdDeLaFila_interno(parametros: string): string {
        const partes = parametros.split(';');
        return `${partes[0].replace('-contenedor', '-tabla_d_tr')}_${Numero(partes[1])}`;
    }

    function dso_LeerLineaDelGrid_interno(parametros: string): LineaDelGridDeSalidaDeObra {
        const idDeLaFila = dso_IdDeLaFila_interno(parametros);
        const leer = (propiedad: string) => ApiDeExpansor.ObtenerElValorDeLaPropiedadDeLaFila(idDeLaFila, propiedad);
        const aNumero = (texto: string) => IsNullOrEmpty(texto) ? 0 : Numero(texto);
        const propiedades = ltrPropiedades.Logistica.SalidaDeObra.linea;
        return {
            id: Numero(leer(literal.id)),
            orden: aNumero(leer(propiedades.orden)),
            cantidad: aNumero(leer(propiedades.cantidad)),
            precio: aNumero(leer(propiedades.precio)),
            servida: EsTrue(leer(propiedades.servida)),
            servidaEl: leer(propiedades.servidaEl),
            devuelto: aNumero(leer(propiedades.devuelto)),
            idUnitario: aNumero(leer(propiedades.idUnitario)),
            unitario: leer(propiedades.unitario)
        };
    }

    function dso_Editor_interno(): CrudEdicionSalidaDeObra {
        return Crud.crudMnt.crudDeEdicion as CrudEdicionSalidaDeObra;
    }

    function dso_Crud_interno(): CrudDeSalidasDeObra {
        return Crud.crudMnt as CrudDeSalidasDeObra;
    }

    // Petición a SalidasDeObraController desde la edición (el crud de edición añade la versión de la salida leída); tras ella se recarga la
    // cabecera (cifras, estado y versión) y los grids de líneas y sobrantes; si la acción ha cambiado el estado (servir en cumplimentación
    // o solicitada transita a sirviendo) también los hitos (ver CrudEdicionSalidaDeObra.DespuesDeMapearElementoDevuelto)
    function dso_Ejecutar_interno(endPoint: string, parametros: Array<Parametro>, alTerminar?: () => void) {
        const editor = dso_Editor_interno();
        editor.GuardarElEstadoAntesDeLaAccion();
        ApiDePeticiones.EjecutarPeticion(editor, ltrControladores.Logistica.SalidasDeObra, endPoint, parametros, new Array<Parametro>())
            .then((peticion) => {
                MensajesSe.Info(peticion.resultado.consola);
                if (Definido(alTerminar)) alTerminar();
                editor.RecargarTrasUnaAccion();
            })
            .catch((peticion) => {
                editor.OlvidarElEstadoAntesDeLaAccion();
                ApiDePeticiones.EmitirError(peticion);
            });
    }

    //------------------------------------------------------------------------------------------------------- acciones de los grids

    // Check "Servir" de una línea pendiente: sale toda la línea a la fecha de servicio (la de "Servir el" si no es posterior a hoy)
    export function Dso_ServirLinea(parametros: string): void {
        const editor = dso_Editor_interno();
        const linea = dso_LeerLineaDelGrid_interno(parametros);
        const motivo = editor.MotivoParaNoServir();
        if (Definido(motivo)) {
            MensajesSe.Error('Servir', motivo);
            return;
        }
        if (linea.servida) {
            MensajesSe.Info(`La línea ${linea.orden} ya se sirvió el ${linea.servidaEl}`);
            return;
        }
        let datos: Array<Parametro> = new Array<Parametro>();
        datos.push(new Parametro(ltrPropiedades.Logistica.SalidaDeObra.ServicioParcial.IdLinea, linea.id));
        dso_Ejecutar_interno(Ajax.EndPoint.Logistica.SalidasDeObra.ServirLinea, datos);
    }

    // "Parcial" de una línea pendiente: abre la modal de entrega parcial con el stock a la fecha (ver CrudDeSalidasDeObra.AbrirModalDeServicioParcial)
    export function Dso_ServicioParcial(parametros: string): void {
        const editor = dso_Editor_interno();
        const linea = dso_LeerLineaDelGrid_interno(parametros);
        const motivo = editor.MotivoParaNoServir();
        if (Definido(motivo)) {
            MensajesSe.Error('Entrega parcial', motivo);
            return;
        }
        if (linea.servida) {
            MensajesSe.Info(`La línea ${linea.orden} ya se sirvió el ${linea.servidaEl}`);
            return;
        }
        dso_Crud_interno().AbrirModalDeServicioParcial(linea);
    }

    // Al salir de "Servida el" de la modal de entrega parcial: no puede ser posterior a hoy; si es válida se vuelve a leer el stock disponible
    // a esa fecha
    export function Dso_RecalcularStock(): void {
        const crud = dso_Crud_interno();
        const fecha = ApiControl.BuscarControl(crud.ModalServicioParcial, ltrPropiedades.Logistica.SalidaDeObra.ServicioParcial.Fecha, true) as HTMLInputElement;
        if (dso_EsPosteriorAHoy_interno(fecha)) {
            MensajesSe.Error('Entrega parcial', 'La fecha de servida no puede ser posterior a hoy');
            return;
        }
        crud.LeerDatosDelServicioParcial(false);
    }

    // Si el selector de fecha (valor aaaa-mm-dd) tiene una fecha posterior a hoy
    function dso_EsPosteriorAHoy_interno(fecha: HTMLInputElement): boolean {
        if (!Definido(fecha) || IsNullOrEmpty(fecha.value))
            return false;
        const [ano, mes, dia] = fecha.value.split("-").map(Number);
        const hoy = new Date();
        hoy.setHours(0, 0, 0, 0);
        return new Date(ano, mes - 1, dia) > hoy;
    }

    // "Dar por servido" exige "Dar por solicitado": al marcarlo se marca solicitado
    // (al desmarcarlo no se puede cerrar: se desmarca "Cerrar documento")
    export function Dso_AlCambiarServido(check: HTMLInputElement) {
        if (check.checked)
            dso_MarcarCheck_interno(check, ltrPropiedades.Logistica.SalidaDeObra.linea.darPorSolicitado, true);
        else
            dso_MarcarCheck_interno(check, ltrPropiedades.Logistica.SalidaDeObra.linea.cerrarDocumento, false);
    }

    // al desmarcar "Dar por solicitado" no se puede servir ni cerrar: se desmarcan "Dar por servido" y "Cerrar documento"
    export function Dso_AlCambiarSolicitado(check: HTMLInputElement) {
        if (check.checked) return;
        dso_MarcarCheck_interno(check, ltrPropiedades.Logistica.SalidaDeObra.linea.darPorServido, false);
        dso_MarcarCheck_interno(check, ltrPropiedades.Logistica.SalidaDeObra.linea.cerrarDocumento, false);
    }

    // "Cerrar documento" exige solicitarla y servirla: al marcarlo se marcan "Dar por solicitado" y "Dar por servido"
    export function Dso_AlCambiarCerrado(check: HTMLInputElement) {
        if (!check.checked) return;
        dso_MarcarCheck_interno(check, ltrPropiedades.Logistica.SalidaDeObra.linea.darPorSolicitado, true);
        dso_MarcarCheck_interno(check, ltrPropiedades.Logistica.SalidaDeObra.linea.darPorServido, true);
    }

    function dso_MarcarCheck_interno(control: HTMLInputElement, propiedad: string, marcado: boolean) {
        const modal = dso_ModalDeLaLinea_interno(control);
        const check = Definido(modal) ? ApiControl.BuscarCheck(modal, propiedad) : null;
        if (Definido(check)) check.checked = marcado;
    }

    // Tras crear una línea con "Dar por solicitado" o "Dar por servido" la salida puede haber cambiado de estado y tener líneas servidas: se
    // recargan la cabecera (estado, cifras y versión), las líneas y, si ha cambiado el estado, los hitos
    export function Dso_TrasCrearLinea(): void {
        const editor = dso_Editor_interno();
        if (!Definido(editor)) return;
        editor.GuardarElEstadoAntesDeLaAccion();
        editor.RecargarTrasUnaAccion();
    }

    // La modal de la línea en la que está el control (la de crear o la de editar): el primer contenedor suyo con el material y la cantidad
    function dso_ModalDeLaLinea_interno(control: HTMLElement): HTMLDivElement {
        const propiedades = ltrPropiedades.Logistica.SalidaDeObra.linea;
        let contenedor: HTMLElement = Definido(control) ? control.parentElement : null;
        while (Definido(contenedor) && !(Definido(contenedor.querySelector(`[propiedad=${propiedades.cantidad}]`)) && Definido(contenedor.querySelector(`[propiedad=${propiedades.unitario}]`))))
            contenedor = contenedor.parentElement;
        return contenedor as HTMLDivElement;
    }

    // Al salir de la cantidad (cantidad: su editor) en la modal de la línea, si hay material: se piden al servidor el stock y el precio de
    // salida del almacén a la fecha en que sale la línea, su "Servida el" o, si no la tiene, hoy (SalidasDeObraController.epStockYPrecio),
    // y se calcula el importe. Sólo en una línea pendiente (la servida se consulta: su precio es el de su salida)
    export function Dso_LeerStockYPrecio(cantidad: HTMLInputElement): void {
        const editor = dso_Editor_interno();
        const modal = dso_ModalDeLaLinea_interno(cantidad);
        if (!Definido(editor) || !Definido(modal) || cantidad.readOnly || cantidad.disabled)
            return;
        const propiedades = ltrPropiedades.Logistica.SalidaDeObra;
        const lista = ApiControl.BuscarListaDinamicaPorPropiedad(modal, propiedades.linea.unitario) as HTMLInputElement;
        const idUnitario = Definido(lista) ? Numero(lista.getAttribute(atListasDinamicas.idSeleccionado)) : 0;
        const idSalida = Numero(ObtenerPropiedad(editor.Registro, literal.id, 0, false));
        if (!(idUnitario > 0) || !(idSalida > 0))
            return;

        let parametros: Array<Parametro> = new Array<Parametro>();
        parametros.push(new Parametro(propiedades.StockYPrecio.IdElemento, idSalida));
        parametros.push(new Parametro(propiedades.StockYPrecio.IdUnitario, idUnitario));
        const servidaEl = ApiControl.BuscarControl(modal, propiedades.linea.servidaEl, true) as HTMLInputElement;
        if (Definido(servidaEl) && !IsNullOrEmpty(servidaEl.value))
            parametros.push(new Parametro(propiedades.StockYPrecio.ServidaEl, servidaEl.value));

        ApiDePeticiones.EjecutarPeticion(editor, ltrControladores.Logistica.SalidasDeObra, Ajax.EndPoint.Logistica.SalidasDeObra.StockYPrecio, parametros, new Array<Parametro>())
            .then((peticion) => {
                const datos = peticion.resultado.datos;
                const precio = Numero(ObtenerPropiedadJson(datos, 'precio'));
                const stock = ApiControl.BuscarEditor(modal, propiedades.linea.stock);
                if (Definido(stock)) AsignarValor(stock, Numero(ObtenerPropiedadJson(datos, 'stock')));
                const editorDelPrecio = ApiControl.BuscarEditor(modal, propiedades.linea.precio);
                if (Definido(editorDelPrecio)) AsignarValor(editorDelPrecio, precio);
                const importe = ApiControl.BuscarEditor(modal, propiedades.linea.importe);
                const pedido = IsNullOrEmpty(cantidad.value) ? 0 : Numero(cantidad.value);
                if (Definido(importe)) AsignarValor(importe, Math.round(pedido * precio * 100) / 100);
            })
            .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
    }

    // Al salir de "Servida el" en la modal de la línea: no puede ser posterior a hoy; si es válida y ya hay cantidad, se vuelven a leer el stock
    // y el precio de salida a esa fecha (ver Dso_LeerStockYPrecio)
    export function Dso_AlSalirDeServidaEl(fecha: HTMLInputElement): void {
        if (dso_EsPosteriorAHoy_interno(fecha)) {
            MensajesSe.Error('Servida el', 'La fecha de servida no puede ser posterior a hoy');
            return;
        }
        const modal = dso_ModalDeLaLinea_interno(fecha);
        const cantidad = Definido(modal) ? ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.SalidaDeObra.linea.cantidad) as HTMLInputElement : null;
        if (Definido(cantidad) && !IsNullOrEmpty(cantidad.value))
            Dso_LeerStockYPrecio(cantidad);
    }

    // "Anular" de una línea servida: borra su salida del almacén y la línea vuelve a estar pendiente
    export function Dso_AnularSalida(parametros: string): void {
        const editor = dso_Editor_interno();
        const linea = dso_LeerLineaDelGrid_interno(parametros);
        const motivo = editor.MotivoParaNoGestionarLoServido();
        if (Definido(motivo)) {
            MensajesSe.Error('Anular salida', motivo);
            return;
        }
        if (!linea.servida) {
            MensajesSe.Info(`La línea ${linea.orden} no se ha servido`);
            return;
        }
        if (!confirm(`Se va a anular la salida del almacén de la línea ${linea.orden} y volverá a estar pendiente de servir. ¿Desea continuar?`))
            return;
        let datos: Array<Parametro> = new Array<Parametro>();
        datos.push(new Parametro(ltrPropiedades.Logistica.SalidaDeObra.ServicioParcial.IdLinea, linea.id));
        dso_Ejecutar_interno(Ajax.EndPoint.Logistica.SalidasDeObra.AnularSalida, datos);
    }

    // "Devolver" de una línea servida: abre la modal de devolución de sobrante (ver CrudDeSalidasDeObra.AbrirModalDeDevolverSobrante)
    export function Dso_DevolverLinea(parametros: string): void {
        const editor = dso_Editor_interno();
        const linea = dso_LeerLineaDelGrid_interno(parametros);
        const motivo = editor.MotivoParaNoGestionarLoServido();
        if (Definido(motivo)) {
            MensajesSe.Error('Devolver sobrante', motivo);
            return;
        }
        if (!linea.servida) {
            MensajesSe.Error('Devolver sobrante', `La línea ${linea.orden} no se ha servido`);
            return;
        }
        if (linea.cantidad - linea.devuelto <= 0) {
            MensajesSe.Error('Devolver sobrante', `Ya se ha devuelto todo lo servido en la línea ${linea.orden}`);
            return;
        }
        dso_Crud_interno().AbrirModalDeDevolverSobrante(linea);
    }

    // "Anular" de un sobrante: borra su entrada en el almacén y el sobrante
    export function Dso_AnularSobrante(parametros: string): void {
        const editor = dso_Editor_interno();
        const motivo = editor.MotivoParaNoGestionarLoServido();
        if (Definido(motivo)) {
            MensajesSe.Error('Anular sobrante', motivo);
            return;
        }
        const idDeLaFila = dso_IdDeLaFila_interno(parametros);
        const id = Numero(ApiDeExpansor.ObtenerElValorDeLaPropiedadDeLaFila(idDeLaFila, literal.id));
        if (!confirm('Se va a anular el sobrante y su entrada en el almacén. ¿Desea continuar?'))
            return;
        let datos: Array<Parametro> = new Array<Parametro>();
        datos.push(new Parametro(ltrPropiedades.Logistica.SalidaDeObra.Sobrante.Id, id));
        dso_Ejecutar_interno(Ajax.EndPoint.Logistica.SalidasDeObra.AnularSobrante, datos);
    }

    //------------------------------------------------------------------------------------------------------- alta de líneas

    // Selector del expediente: sólo se buscan los expedientes de la sociedad del almacén elegido (ver
    // FiltrosDeExpedientes.FiltrarParaSalidaDeAlmacen). Sin almacén no se busca: se avisa y se corta la búsqueda con una excepción
    export function Dso_FiltrosDeExpediente(): Array<ClausulaDeFiltrado> {
        const panel = Crud.ModoTrabajo() === enumModoTrabajo.creando ? Crud.crudMnt.crudDeCreacion.PanelDeCrear : Crud.crudMnt.crudDeEdicion.PanelDeEditar;
        const lista = ApiControl.BuscarListaDinamicaPorPropiedad(panel, ltrPropiedades.Logistica.SalidaDeObra.Almacen) as HTMLInputElement;
        const idAlmacen = Definido(lista) ? Numero(lista.getAttribute(atListasDinamicas.idSeleccionado)) : 0;
        if (!(idAlmacen > 0))
            MensajesSe.EmitirExcepcion('Expediente', 'Seleccione antes el almacén: sólo se ofrecen los expedientes de su sociedad');
        return [new ClausulaDeFiltrado(ltrPropiedades.Logistica.SalidaDeObra.IdAlmacenDeLaSalida, atCriterio.igual, idAlmacen.toString())];
    }

    // En las líneas sólo se piden materiales (unitarios cuya naturaleza es de la clase Material), no servicios; lo valida además el servidor
    // (ver ExtensorDeSalidasDeObra.ValidarQueEsUnMaterial)
    export function Dso_FiltrosPorClaseDeUnitario(): Array<ClausulaDeFiltrado> {
        let clausulas: Array<ClausulaDeFiltrado> = new Array<ClausulaDeFiltrado>();
        clausulas.push(new ClausulaDeFiltrado(ltrPropiedades.Maestros.unitario.FiltrosPorClaseDeUnitario, atCriterio.igual, ltrValores.Maestros.Unitario.Clase.Material));
        return clausulas;
    }

    export function Dso_InicializarModalParaCrearLineas(incremento: number) {
        const editor = dso_Editor_interno();
        const modal: HTMLDivElement = editor.ModalDeCreacionDeLineas;
        const tabla: HTMLDivElement = editor.GridDeLineas;
        let valor: number = 0;
        if (Definido(tabla)) {
            const filas = tabla.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila);
            if (filas.length > 1) {
                const ultimoOrden = filas[filas.length - 1].querySelector(`input[propiedad=${ltrPropiedades.Logistica.SalidaDeObra.linea.orden}]`) as HTMLInputElement;
                if (Definido(ultimoOrden)) valor = Numero(ultimoOrden.value);
            }
        }
        valor = Math.max(valor, editor.UltimoOrdenPropuesto);

        const orden = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.SalidaDeObra.linea.orden, true) as HTMLInputElement;
        orden.value = (valor + incremento).toString();
        editor.UltimoOrdenPropuesto = valor + incremento;

        // la línea nueva aún no se ha servido: su fecha es la prevista
        Log_CambiarEtiqueta(modal, ltrPropiedades.Logistica.SalidaDeObra.linea.servidaEl, 'Servir el');

        const unitario = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.SalidaDeObra.linea.unitario, true) as HTMLInputElement;
        unitario.focus();
    }

    export function Dso_Tras_Seleccionar_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando) return;

        const panel = Crud.crudMnt.crudDeCreacion.PanelDeCrear;
        const almacenLista = ApiControl.BuscarListaDinamicaPorPropiedad(panel, ltrPropiedades.Logistica.SalidaDeObra.Almacen) as HTMLInputElement;
        const almacen = OpcionesDeLasListas.ObtenerObjeto(almacenLista);
        if (Definido(almacen)) {
            ApiDelCrud.MapearDatosSocietariosYDepartamentales(panel, almacen);
        }
    }

    export function Dso_Tras_Blanquear_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando)
            return;
        ApiDelCrud.BlanquearCgOculto(Crud.crudMnt.crudDeCreacion.PanelDeCrear);
    }

    //------------------------------------------------------------------------------------------------------- crud

    export class CrudDeSalidasDeObra extends Crud.CrudMnt {

        constructor(idPanelMnt: string, idPanelCreacion: string, idPanelEdicion: string, idModalBorrar: string) {
            super(idPanelMnt, idModalBorrar);
            this.crudDeCreacion = new CrudCreacionSalidaDeObra(this, idPanelCreacion);
            this.crudDeEdicion = new CrudEdicionSalidaDeObra(this, idPanelEdicion);
        }

        public get ModalServicioParcial(): HTMLDivElement { return document.getElementById(this.IdCrud + '-' + ltrMenus.eventosDeMf.Logistica.SalidasDeObra.ServicioParcial) as HTMLDivElement; }
        public get ModalDevolverSobrante(): HTMLDivElement { return document.getElementById(this.IdCrud + '-' + ltrMenus.eventosDeMf.Logistica.SalidasDeObra.DevolverSobrante) as HTMLDivElement; }

        private _lineaAServir: LineaDelGridDeSalidaDeObra = undefined;
        private _lineaADevolver: LineaDelGridDeSalidaDeObra = undefined;

        // Entrega parcial: se abre la modal con el material de la línea (el del grid) y se piden al servidor el almacén, el expediente, la
        // fecha propuesta, el stock a esa fecha y lo que se puede servir (lo pedido o, si no hay bastante, el stock)
        public AbrirModalDeServicioParcial(linea: LineaDelGridDeSalidaDeObra) {
            const editor = this.crudDeEdicion;
            const modal = this.ModalServicioParcial;
            this._lineaAServir = linea;
            editor.Expansor_AbrirModalParaPedirDatos(modal.id, editor.ElementoEditado.Id, undefined, new Array<string>(), false);
            this.MapearRestrictor(modal, ltrPropiedades.Logistica.SalidaDeObra.ServicioParcial.IdUnitario, linea.idUnitario, linea.unitario);
            this.LeerDatosDelServicioParcial(true);
        }

        private MapearRestrictor(modal: HTMLDivElement, propiedad: string, id: number, texto: string) {
            MapearAlControl.Restrictor(ApiControl.BuscarRestrictor(modal, propiedad, ltrTipoControl.restrictorDeEdicion), id, texto ?? '', true);
        }

        // Con proponer se rellena todo (al abrir); si no, sólo el stock a la fecha indicada (al cambiarla)
        public LeerDatosDelServicioParcial(proponer: boolean) {
            const modal = this.ModalServicioParcial;
            const propiedades = ltrPropiedades.Logistica.SalidaDeObra.ServicioParcial;
            if (!Definido(this._lineaAServir))
                return;

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(propiedades.IdLinea, this._lineaAServir.id));
            const fecha = ApiControl.BuscarControl(modal, propiedades.Fecha, true) as HTMLInputElement;
            if (!proponer && Definido(fecha) && !IsNullOrEmpty(fecha.value))
                parametros.push(new Parametro(propiedades.Fecha, fecha.value));

            ApiDePeticiones.EjecutarPeticion(this, this.Controlador, Ajax.EndPoint.Logistica.SalidasDeObra.DatosServicioParcial, parametros, new Array<Parametro>())
                .then((peticion) => {
                    const datos = peticion.resultado.datos;
                    AsignarValor(ApiControl.BuscarEditor(modal, propiedades.Stock), Numero(ObtenerPropiedadJson(datos, 'stock')));
                    if (!proponer)
                        return;
                    this.MapearRestrictor(modal, propiedades.IdAlmacen, Numero(ObtenerPropiedadJson(datos, 'idAlmacen')), ObtenerPropiedadJson(datos, 'almacen'));
                    this.MapearRestrictor(modal, propiedades.IdExpediente, Numero(ObtenerPropiedadJson(datos, 'idExpediente')), ObtenerPropiedadJson(datos, 'expediente'));
                    MapearAlControl.FechaDate(fecha, new Date(ObtenerPropiedadJson(datos, 'fecha')));
                    AsignarValor(ApiControl.BuscarEditor(modal, propiedades.Cantidad), Numero(ObtenerPropiedadJson(datos, 'cantidad')));
                    ApiControl.BuscarEditor(modal, propiedades.Cantidad).focus();
                })
                .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
        }

        // Como mucho lo pedido en la línea; el servidor valida además el stock a la fecha
        private ServirParcialmente(modal: HTMLDivElement) {
            const linea = this._lineaAServir;
            const propiedades = ltrPropiedades.Logistica.SalidaDeObra.ServicioParcial;
            if (!Definido(linea))
                return;
            const cantidad = Numero(ApiControl.BuscarEditor(modal, propiedades.Cantidad).value);
            const controlDeFecha = ApiControl.BuscarControl(modal, propiedades.Fecha, true) as HTMLInputElement;
            const fecha = controlDeFecha.value;
            if (IsNullOrEmpty(fecha)) {
                MensajesSe.Error('Entrega parcial', 'Indique la fecha de servida');
                return;
            }
            if (dso_EsPosteriorAHoy_interno(controlDeFecha)) {
                MensajesSe.Error('Entrega parcial', 'La fecha de servida no puede ser posterior a hoy');
                return;
            }
            if (!(cantidad > 0)) {
                MensajesSe.Error('Entrega parcial', 'Indique la cantidad servida');
                return;
            }
            if (cantidad > linea.cantidad) {
                MensajesSe.Error('Entrega parcial', `Como mucho se pueden servir ${linea.cantidad}, lo pedido en la línea`);
                return;
            }

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(propiedades.IdLinea, linea.id));
            parametros.push(new Parametro(propiedades.Fecha, fecha));
            parametros.push(new Parametro(propiedades.Cantidad, cantidad));
            dso_Ejecutar_interno(Ajax.EndPoint.Logistica.SalidasDeObra.ServicioParcial, parametros, () => {
                super.ModalDePedirDatos_Cerrar(modal);
                this._lineaAServir = undefined;
            });
        }

        // Devolver sobrante: se proponen la fecha de salida de la línea y lo que queda en la obra, al precio de salida (no se cambia)
        public AbrirModalDeDevolverSobrante(linea: LineaDelGridDeSalidaDeObra) {
            const editor = this.crudDeEdicion;
            const modal = this.ModalDevolverSobrante;
            const propiedades = ltrPropiedades.Logistica.SalidaDeObra.DevolverSobrante;
            this._lineaADevolver = linea;

            editor.Expansor_AbrirModalParaPedirDatos(modal.id, editor.ElementoEditado.Id, undefined, new Array<string>(), false);
            const fecha = ApiControl.BuscarControl(modal, propiedades.Fecha, true) as HTMLInputElement;
            if (!IsNullOrEmpty(linea.servidaEl))
                MapearAlControl.FechaDate(fecha, dso_ParsearFecha_interno(linea.servidaEl));
            AsignarValor(ApiControl.BuscarEditor(modal, propiedades.Cantidad), linea.cantidad - linea.devuelto);
            AsignarValor(ApiControl.BuscarEditor(modal, propiedades.Precio), linea.precio);
            ApiControl.BuscarEditor(modal, propiedades.Cantidad).focus();
        }

        private DevolverSobrante(modal: HTMLDivElement) {
            const linea = this._lineaADevolver;
            const propiedades = ltrPropiedades.Logistica.SalidaDeObra.DevolverSobrante;
            if (!Definido(linea))
                return;
            const cantidad = Numero(ApiControl.BuscarEditor(modal, propiedades.Cantidad).value);
            const fecha = (ApiControl.BuscarControl(modal, propiedades.Fecha, true) as HTMLInputElement).value;
            const enObra = linea.cantidad - linea.devuelto;
            if (!(cantidad > 0)) {
                MensajesSe.Error('Devolver sobrante', 'Indique la cantidad devuelta');
                return;
            }
            if (cantidad > enObra) {
                MensajesSe.Error('Devolver sobrante', `Como mucho se pueden devolver ${enObra}: se sirvieron ${linea.cantidad} y ya se han devuelto ${linea.devuelto}`);
                return;
            }

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(propiedades.IdLinea, linea.id));
            if (!IsNullOrEmpty(fecha)) parametros.push(new Parametro(propiedades.Fecha, fecha));
            parametros.push(new Parametro(propiedades.Cantidad, cantidad));
            dso_Ejecutar_interno(Ajax.EndPoint.Logistica.SalidasDeObra.DevolverSobrante, parametros, () => {
                super.ModalDePedirDatos_Cerrar(modal);
                this._lineaADevolver = undefined;
            });
        }

        public ModalDePedirDatos_Aceptar(modal: HTMLDivElement) {
            if (modal.id === this.ModalServicioParcial.id) {
                this.ServirParcialmente(modal);
                return;
            }
            if (modal.id === this.ModalDevolverSobrante.id) {
                this.DevolverSobrante(modal);
                return;
            }
            super.ModalDePedirDatos_Aceptar(modal);
        }
    }

    // La fecha de la fila llega como dd/mm/aaaa (formato del grid) o en ISO
    function dso_ParsearFecha_interno(texto: string): Date {
        const partes = texto.split(/[\/\- :T]/);
        if (partes.length >= 3 && partes[0].length <= 2)
            return new Date(Numero(partes[2]), Numero(partes[1]) - 1, Numero(partes[0]));
        return new Date(texto);
    }

    export class CrudCreacionSalidaDeObra extends Crud.CrudCreacion {

        constructor(crud: Crud.CrudMnt, idPanelCreacion: string) {
            super(crud, idPanelCreacion);
        }

    }

    export class CrudEdicionSalidaDeObra extends Crud.CrudEdicion {

        constructor(crud: Crud.CrudMnt, idPanelEdicion: string) {
            super(crud, idPanelEdicion);
        }

        public get ModalDeCreacionDeLineas(): HTMLDivElement {
            return this.ModalParaCrearRelacion(ltrModalDeCrearRelacion.Logistica.SalidasDeObra.Lineas);
        }

        public get GridDeLineas(): HTMLDivElement {
            return document.getElementById('grid-de-detalle-lineasdeunasalidadeobra-tabla') as HTMLDivElement;
        }

        public get ModalDeEdicionDeLineas(): HTMLDivElement {
            return this.ModalParaEditarRelacion(ltrEspanes.Logistica.SalidasDeObra.Lineas);
        }

        // Al editar una línea: servida (tiene su salida del almacén), "Servida el"; pendiente, "Servir el"
        public Expansor_DespuesDeMapearLosDatosEditados(peticion: ApiDeAjax.DescriptorAjax, modalDeEdicion: HTMLDivElement, modoDeAcceso: ModoAcceso.enumModoDeAccesoDeDatos) {
            super.Expansor_DespuesDeMapearLosDatosEditados(peticion, modalDeEdicion, modoDeAcceso);
            const modalDeLineas = this.ModalDeEdicionDeLineas;
            if (Definido(modalDeLineas) && modalDeEdicion.id === modalDeLineas.id) {
                const servida = EsTrue(ObtenerPropiedad(peticion.resultado.datos, ltrPropiedades.Logistica.SalidaDeObra.linea.servida, false));
                Log_CambiarEtiqueta(modalDeEdicion, ltrPropiedades.Logistica.SalidaDeObra.linea.servidaEl, servida ? 'Servida el' : 'Servir el');
            }
        }

        public get IdReferenciaCrearLinea(): string {
            return this._idPanelEdicion + `-lineasdeunasalidadeobra-mcr-${enumPostfijoControl.Referencia}`;
        }

        // ver CrudEdicionVenta.UltimoOrdenPropuesto
        private _ultimoOrdenPropuesto: number = 0;
        // documento al que corresponde: el editor se reutiliza al editar otro, que empieza sin orden propuesto (su primera línea, el incremento)
        private _idDelUltimoOrdenPropuesto: number = 0;
        private get IdDelEditado(): number { return Definido(this.ElementoEditado) ? Numero(this.ElementoEditado.Id) : 0; }
        public get UltimoOrdenPropuesto(): number { return this._idDelUltimoOrdenPropuesto === this.IdDelEditado ? this._ultimoOrdenPropuesto : 0; }
        public set UltimoOrdenPropuesto(valor: number) { this._ultimoOrdenPropuesto = valor; this._idDelUltimoOrdenPropuesto = this.IdDelEditado; }

        public get EstaEnCumplimentacion(): boolean {
            return EstaElEnumerado(this.Etapas, enumEtapasDeSalidaDeObra, enumEtapasDeSalidaDeObra.DSO_Etapa_Cumplimentacion);
        }

        public get EstaSolicitada(): boolean {
            return EstaElEnumerado(this.Etapas, enumEtapasDeSalidaDeObra, enumEtapasDeSalidaDeObra.DSO_Etapa_Solicitado);
        }

        public get EstaSirviendo(): boolean {
            return EstaElEnumerado(this.Etapas, enumEtapasDeSalidaDeObra, enumEtapasDeSalidaDeObra.DSO_Etapa_Sirviendo);
        }

        public get EstaCerrada(): boolean {
            return EstaElEnumerado(this.Etapas, enumEtapasDeSalidaDeObra, enumEtapasDeSalidaDeObra.DSO_Etapa_Cerrado);
        }

        // si el usuario conectado tiene la característica de almacenero (lo calcula el servidor al leer la salida)
        public get EsAlmacenero(): boolean {
            return EsTrue(ObtenerPropiedad(this.Registro, ltrPropiedades.Logistica.SalidaDeObra.esAlmacenero, false, false));
        }

        private get EtapaEnLaQueSeSirve(): boolean {
            return this.EstaEnCumplimentacion || this.EstaSolicitada || this.EstaSirviendo;
        }

        public get SePuedeServir(): boolean {
            return this.EtapaEnLaQueSeSirve && this.EsAlmacenero;
        }

        // Por qué no se puede servir (null si se puede); el servidor lo vuelve a validar
        public MotivoParaNoServir(): string {
            if (!this.EtapaEnLaQueSeSirve)
                return 'Sólo se sirve con la salida de obra en cumplimentación, solicitada o sirviéndose';
            if (!this.EsAlmacenero)
                return this.EstaEnCumplimentacion
                    ? 'Sólo sirve quien tiene la característica de almacenero: cuando termine de cumplimentarla, envíela al almacén con la transición DSO: Solicitar'
                    : 'Sólo sirve quien tiene la característica de almacenero';
            return null;
        }

        // Por qué no se puede anular una salida ni devolver o anular un sobrante (null si se puede)
        public MotivoParaNoGestionarLoServido(): string {
            if (!this.EstaSirviendo)
                return 'Sólo con la salida de obra sirviéndose; si está cerrada haga un documento de devolución de obra';
            if (!this.EsAlmacenero)
                return 'Sólo lo puede hacer quien tiene la característica de almacenero';
            return null;
        }

        // Las líneas pendientes se añaden y editan en cumplimentación (quien la cumplimenta) y, solicitada o sirviéndose, sólo el almacenero
        private get SePuedenCambiarLasLineas(): boolean {
            if (this.EstaEnCumplimentacion)
                return ModoAcceso.HayPermisos(ModoAcceso.enumModoDeAccesoDeDatos.Gestor, this.ModoDeAcceso);
            return (this.EstaSolicitada || this.EstaSirviendo) && this.EsAlmacenero;
        }

        public CargaCompletada() {
            super.CargaCompletada();
            this.AjustarLineasSegunEtapa();
        }

        protected DespuesDeMapearElementoDevuelto(panel: HTMLDivElement, peticion: ApiDeAjax.DescriptorAjax): void {
            super.DespuesDeMapearElementoDevuelto(panel, peticion);
            ApiDeMenuFlotante.DesbloquearOpcionDeMenuSi(this.ContenedorMenu, ltrMenus.eventosDeMf.Logistica.SalidasDeObra.Servir, ltrMenus.enumOrigen.edicion, this.SePuedeServir);
            this.AjustarLineasSegunEtapa();
            // sirviéndose o cerrada ya se ha entregado: "Entregada el"; antes, "Entregarla el"
            Log_CambiarEtiqueta(panel, ltrPropiedades.Logistica.SalidaDeObra.EntregarlaEl, this.EstaSirviendo || this.EstaCerrada ? 'Entregada el' : 'Entregarla el');

            // tras una acción (p.e. servir en cumplimentación pasa a sirviendo con una transición del sistema) si el estado ha cambiado se
            // recargan los hitos
            if (Definido(this._idEstadoAntesDeLaAccion)) {
                const cambiado = this._idEstadoAntesDeLaAccion !== Numero(this.IdEstado);
                this._idEstadoAntesDeLaAccion = undefined;
                if (cambiado)
                    this.RecargarGridDeHitos();
            }
        }

        // estado de la salida antes de ejecutar una acción contra el servidor (ver dso_Ejecutar_interno)
        private _idEstadoAntesDeLaAccion: number = undefined;
        public GuardarElEstadoAntesDeLaAccion() { this._idEstadoAntesDeLaAccion = Numero(this.IdEstado); }
        public OlvidarElEstadoAntesDeLaAccion() { this._idEstadoAntesDeLaAccion = undefined; }

        // "Servir" del menú de edición: sirve todo lo pendiente y cierra la salida (ver SalidasDeObraController.epServir)
        public DespuesDeProcesarOpcionMf(peticion: ApiDeAjax.DescriptorAjax): boolean {
            if (super.DespuesDeProcesarOpcionMf(peticion)) return true;
            const opcion: string = ObtenerPropiedad(peticion.DatosDeEntrada, ltrMenus.opcion);
            if (opcion !== ltrMenus.eventosDeMf.Logistica.SalidasDeObra.Servir)
                return false;

            const motivo = this.MotivoParaNoServir();
            if (Definido(motivo)) {
                MensajesSe.Error('Servir', motivo);
                return true;
            }
            if (!confirm('Se va a servir todo lo pendiente (validando el stock) y la salida de obra quedará cerrada. ¿Desea continuar?'))
                return true;

            let parametros: Array<Parametro> = new Array<Parametro>();
            parametros.push(new Parametro(literal.idElemento, this.ElementoEditado.Id));
            dso_Ejecutar_interno(Ajax.EndPoint.Logistica.SalidasDeObra.Servir, parametros);
            return true;
        }

        // Tras servir, anular, devolver o anular un sobrante cambian la cabecera (cifras, estado y versión), las líneas y los sobrantes
        public RecargarTrasUnaAccion() {
            this.RecargarValoresDeCabecera(this.ElementoEditado.Id);
            this.RecargarGrid(ltrEspanes.Logistica.SalidasDeObra.Lineas);
            this.RecargarGrid(ltrEspanes.Logistica.SalidasDeObra.Sobrantes);
        }

        private RecargarGrid(nombre: string) {
            const grid = document.getElementById(this.IdGridDelExpansor(nombre)) as HTMLDivElement;
            if (Definido(grid))
                this.RecargarGridDeRelacion(grid, this.CrudDeMnt.IdNegocio, this.ElementoEditado.Id);
        }

        public Expansor_TrasCargarDetalle(idGrid: string) {
            super.Expansor_TrasCargarDetalle(idGrid);
            if (this.IdGridDelExpansor(ltrEspanes.Logistica.SalidasDeObra.Lineas) === idGrid)
                this.AjustarLineasSegunEtapa();
            if (this.IdGridDelExpansor(ltrEspanes.Logistica.SalidasDeObra.Sobrantes) === idGrid)
                this.AjustarSobrantesSegunEtapa();
        }

        // "Anular" de un sobrante sólo con la salida sirviéndose (cerrada o cancelada queda deshabilitado) y por el almacenero. Se ajusta al
        // cargar el grid y también al cargar la cabecera: el grid puede llegar antes que la salida o la etapa cambiar (p.e. al cerrarla)
        // sin recargarlo, y entonces se habría ajustado con la etapa anterior
        private AjustarSobrantesSegunEtapa() {
            this.AjustarAcciones(this.IdGridDelExpansor(ltrEspanes.Logistica.SalidasDeObra.Sobrantes), () => (accion) => accion !== 'Anular' ? null
                : this.EstaCerrada ? 'La salida de obra está cerrada: el sobrante ya no se puede anular'
                    : !this.EstaSirviendo ? 'Sólo se anulan sobrantes con la salida de obra sirviéndose'
                        : this.MotivoSiNoEsAlmacenero);
        }

        // En cada fila se ven siempre los iconos de sus acciones; los que no se pueden usar quedan desactivados (atenuados, como en las
        // entregas de los pedidos) con el motivo como ayuda: en las pendientes se usan Servir y Parcial (en cumplimentación, solicitada o
        // sirviéndose); en las servidas, mientras se sirve, Anular y Devolver; y todas sólo con la característica de almacenero
        private AjustarLineasSegunEtapa() {
            const idGrid = this.IdGridDelExpansor(ltrEspanes.Logistica.SalidasDeObra.Lineas);
            const puedeModificarLineas = this.SePuedenCambiarLasLineas;

            if (puedeModificarLineas)
                ApiDeGrid.Expansor_PonerEnEdicion(idGrid);
            else
                ApiDeGrid.Expansor_PonerEnConsulta(idGrid);

            ModoAcceso.HabilitarRefSi(this.PanelDeEditar, this.IdReferenciaCrearLinea, puedeModificarLineas);

            this.AjustarAcciones(idGrid, (fila) => {
                const servida = EsTrue(this.ValorDeLaCelda(fila, ltrPropiedades.Logistica.SalidaDeObra.linea.servida));
                return (accion) => {
                    if (accion === 'Servir' || accion === 'Parcial') {
                        if (servida) return 'La línea ya se ha servido';
                        if (!this.EtapaEnLaQueSeSirve) return 'La salida de obra no está en una etapa en la que se sirva';
                    }
                    else {
                        if (!servida) return 'La línea aún no se ha servido';
                        if (!this.EstaSirviendo) return 'Sólo con la salida de obra sirviéndose; si está cerrada haga un documento de devolución de obra';
                    }
                    return this.MotivoSiNoEsAlmacenero;
                };
            });

            this.AjustarSobrantesSegunEtapa();
        }

        private get MotivoSiNoEsAlmacenero(): string {
            return this.EsAlmacenero ? null : 'Sólo un almacenero puede servir, anular salidas y devolver sobrantes';
        }

        private ValorDeLaCelda(fila: HTMLDivElement, propiedad: string): string {
            const input = fila.querySelector<HTMLInputElement>(`.${ltrCss.crud.celda}[${atControl.propiedad}='${propiedad}'] input`);
            return Definido(input) ? input.value : '';
        }

        // Habilita o desactiva en cada fila las acciones (por su título): el motivo que devuelve la función para cada una la desactiva y se
        // muestra como ayuda en su celda; sin motivo queda habilitada. Nunca se ocultan, para que no queden huecos en las filas
        private AjustarAcciones(idGrid: string, motivoDeLaFila: (fila: HTMLDivElement) => (accion: string) => string) {
            const grid = document.getElementById(idGrid);
            const tbody = Definido(grid) ? grid.querySelector('.' + ltrCss.crud.tbody) : null;
            if (!Definido(tbody))
                return;
            const todas = ['Servir', 'Parcial', 'Anular', 'Devolver'];
            tbody.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila).forEach(fila => {
                const motivo = motivoDeLaFila(fila);
                todas.forEach(accion => {
                    const celda = fila.querySelector<HTMLDivElement>(`.${ltrCss.crud.celda}[${atControl.propiedad}='${accion}']`);
                    const a = Definido(celda) ? celda.querySelector<HTMLAnchorElement>('a') : null;
                    if (!Definido(a))
                        return;
                    a.style.display = '';
                    const porque = motivo(accion);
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
    }
}
