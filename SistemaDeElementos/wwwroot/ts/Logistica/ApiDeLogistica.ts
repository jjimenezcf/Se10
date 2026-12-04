namespace Logistica {

    export function Ral_Tras_Seleccionar_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando) return;

        const panel = Crud.crudMnt.crudDeCreacion.PanelDeCrear;
        const almacenLista = ApiControl.BuscarListaDinamicaPorPropiedad(panel, ltrPropiedades.Logistica.Regularizacion.Almacen) as HTMLInputElement;
        const almacen = OpcionesDeLasListas.ObtenerObjeto(almacenLista);
        if (Definido(almacen)) {
            ApiDelCrud.MapearDatosSocietariosYDepartamentales(panel, almacen);
        }
    }

    export function Ral_Tras_Blanquear_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando)
            return;
        ApiDelCrud.BlanquearCgOculto(Crud.crudMnt.crudDeCreacion.PanelDeCrear);
    }

    export function Ral_InicializarModalParaCrearLineas(incremento: number) {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionRegularizacion);
        let modal: HTMLDivElement = editor.ModalDeCreacionDeLineas;
        let tabla: HTMLDivElement = editor.GridDeLineas;
        let valor: number = 0;
        if (Definido(tabla)) {
            let tablarows = tabla.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila);
            if (tablarows.length > 1) {
                let ultimoOrden = tablarows[tablarows.length - 1].querySelector(`input[propiedad=${ltrPropiedades.Logistica.Regularizacion.linea.orden}]`) as HTMLInputElement;
                valor = Numero(ultimoOrden.value);
            }
        }
        // El grid de detalle se vacía de forma síncrona al recargarse tras crear una línea (y seguir creando),
        // así que puede no reflejar todavía la última línea creada; nos quedamos con el mayor de los dos.
        valor = Math.max(valor, editor.UltimoOrdenPropuesto);

        let orden = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.Regularizacion.linea.orden, true) as HTMLInputElement;
        orden.value = (valor + incremento).toString();
        editor.UltimoOrdenPropuesto = valor + incremento;

        ral_proponerLaFechaDeLaLinea(editor, modal, tabla);

        let unitario = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.Regularizacion.linea.unitario, true) as HTMLInputElement;
        unitario.focus();

        ApiControl.BuscarEtiqueta(modal, 'idelemento').innerText = 'Almacén';
        ApiControl.BuscarEtiqueta(modal, ltrPropiedades.Logistica.Regularizacion.linea.unitario).innerText = 'Material';

        const clase = ObtenerPropiedad(editor.Tipo, ltrPropiedades.Logistica.Regularizacion.tipo.Clase);
        if (clase === ltrValores.Logistica.Regularizacion.Clase.Inicial) {
            const cantidad = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Regularizacion.linea.cantidad);
            cantidad.placeholder = 'Cantidad inicial';
        }
        ral_ajustarLaCantidadSegunLaClase(editor, modal);
    }

    export function Ral_InicializarModalParaEditarLineas() {
        const editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionRegularizacion);
        ral_ajustarLaCantidadSegunLaClase(editor, editor.ModalDeEdicionDeLineas);
    }

    // En un ajuste de precios no se cuenta nada: la cantidad queda a 0 y bloqueada, sólo se indica el precio
    function ral_ajustarLaCantidadSegunLaClase(editor: CrudEdicionRegularizacion, modal: HTMLDivElement) {
        const cantidad = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Regularizacion.linea.cantidad) as HTMLInputElement;
        if (NoDefinido(cantidad)) return;

        const esAjusteDePrecio = ObtenerPropiedad(editor.Tipo, ltrPropiedades.Logistica.Regularizacion.tipo.Clase) === ltrValores.Logistica.Regularizacion.Clase.AjusteDePrecio;
        cantidad.readOnly = esAjusteDePrecio;
        if (esAjusteDePrecio) {
            AsignarValor(cantidad, 0);
            Ral_CalcularImportesDeLinea();
        }
    }

    // La fecha de una línea nueva es la de la última línea introducida: la que el usuario escribió en esta sesión o, si aún no ha escrito
    // ninguna, la de la última línea del grid y, si no hay líneas, hoy
    function ral_proponerLaFechaDeLaLinea(editor: CrudEdicionRegularizacion, modal: HTMLDivElement, tabla: HTMLDivElement) {
        let fecha = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Regularizacion.linea.fecha) as HTMLInputElement;
        if (NoDefinido(fecha)) return;

        let propuesta: string = editor.UltimaFechaDeLinea;
        if (IsNullOrEmpty(propuesta) && Definido(tabla)) {
            let filas = tabla.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila);
            if (filas.length > 1) {
                let ultima = filas[filas.length - 1].querySelector(`[propiedad=${ltrPropiedades.Logistica.Regularizacion.linea.fecha}]`) as HTMLInputElement;
                if (Definido(ultima))
                    propuesta = TextoAFechaIso(ultima.value ?? ultima.textContent);
            }
        }
        if (IsNullOrEmpty(propuesta))
            propuesta = FechaDeHoyIso();

        fecha.value = propuesta;
        editor.UltimaFechaDeLinea = propuesta;

        // lo que el usuario escriba pasa a ser la propuesta de las siguientes líneas
        if (fecha.dataset.recuerdaLaFecha !== 'si') {
            fecha.dataset.recuerdaLaFecha = 'si';
            fecha.addEventListener('change', () => { editor.UltimaFechaDeLinea = TextoAFechaIso(fecha.value); });
        }
    }

    export function Ral_CalcularImportesDeLinea() {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionRegularizacion);
        let modal: HTMLDivElement = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
        let cantidad = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Regularizacion.linea.cantidad);
        let precio = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Regularizacion.linea.precio);
        let total = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Regularizacion.linea.total);
        AsignarValor(total, Numero(cantidad.value) * Numero(precio.value));
    }

    export function Ral_Tras_Seleccionar_Unitario(idLista: string) {
        let lista: HTMLInputElement = document.getElementById(idLista) as HTMLInputElement;
        var objeto = OpcionesDeLasListas.ObtenerObjeto(lista);
        ral_mapearUnitarioSeleccionado_interno(objeto);
    }

    export function Ral_Tras_Blanquear_Unitario() {
        ral_mapearUnitarioSeleccionado_interno(undefined);
    }

    function ral_mapearUnitarioSeleccionado_interno(unitario: any) {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionRegularizacion);
        let modal: HTMLDivElement = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
        let precio = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Regularizacion.linea.precio);
        if (NoDefinido(unitario)) {
            precio.value = "";
        }
        else {
            AsignarValor(precio, ObtenerPropiedad(unitario, ltrPropiedades.Maestros.unitario.coste, 0));
        }
        Ral_CalcularImportesDeLinea();
    }

    export function Ral_FiltrosPorClaseDeUnitario(): Array<ClausulaDeFiltrado> {
        let clausulas: Array<ClausulaDeFiltrado> = new Array<ClausulaDeFiltrado>();
        clausulas.push(new ClausulaDeFiltrado(ltrPropiedades.Maestros.unitario.FiltrosPorClaseDeUnitario, atCriterio.igual, ltrValores.Maestros.Unitario.Clase.Material));
        return clausulas;
    }

    export function Dsa_Tras_Seleccionar_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando) return;

        const panel = Crud.crudMnt.crudDeCreacion.PanelDeCrear;
        const almacenLista = ApiControl.BuscarListaDinamicaPorPropiedad(panel, ltrPropiedades.Logistica.Venta.Almacen) as HTMLInputElement;
        const almacen = OpcionesDeLasListas.ObtenerObjeto(almacenLista);
        if (Definido(almacen)) {
            ApiDelCrud.MapearDatosSocietariosYDepartamentales(panel, almacen);
        }
    }

    export function Dsa_Tras_Blanquear_Almacen(): void {
        if (Crud.ModoTrabajo() !== enumModoTrabajo.creando)
            return;
        ApiDelCrud.BlanquearCgOculto(Crud.crudMnt.crudDeCreacion.PanelDeCrear);
    }

    export function Dsa_InicializarModalParaCrearLineas(incremento: number) {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionVenta);
        let modal: HTMLDivElement = editor.ModalDeCreacionDeLineas;
        let tabla: HTMLDivElement = editor.GridDeLineas;
        let valor: number = 0;
        if (Definido(tabla)) {
            let tablarows = tabla.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila);
            if (tablarows.length > 1) {
                let ultimoOrden = tablarows[tablarows.length - 1].querySelector(`input[propiedad=${ltrPropiedades.Logistica.Venta.linea.orden}]`) as HTMLInputElement;
                valor = Numero(ultimoOrden.value);
            }
        }
        // El grid puede no reflejar todavía la última línea creada (ver CrudEdicionVenta.UltimoOrdenPropuesto)
        valor = Math.max(valor, editor.UltimoOrdenPropuesto);

        let orden = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.Venta.linea.orden, true) as HTMLInputElement;
        orden.value = (valor + incremento).toString();
        editor.UltimoOrdenPropuesto = valor + incremento;

        // el stock se calcula al elegir el material (ver Dsa_LeerStock); hasta entonces, en blanco
        const stock = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Venta.linea.stock) as HTMLInputElement;
        if (Definido(stock)) stock.value = '';

        let unitario = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.Venta.linea.unitario, true) as HTMLInputElement;
        unitario.focus();
    }

    // Stock del material elegido en la modal de añadir línea, en el almacén del documento de venta a la fecha en que saldrá: la "Servido el"
    // de la cabecera o, si no la tiene, hoy (VentasController.epStockAFecha). Sin material, en blanco
    export function Dsa_LeerStock(modal: HTMLDivElement): void {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionVenta;
        const propiedades = ltrPropiedades.Logistica.Venta;
        const stock = Definido(modal) ? ApiControl.BuscarEditor(modal, propiedades.linea.stock) as HTMLInputElement : null;
        if (!Definido(editor) || !Definido(stock))
            return;
        stock.value = '';
        const lista = ApiControl.BuscarListaDinamicaPorPropiedad(modal, propiedades.linea.unitario) as HTMLInputElement;
        const idUnitario = Definido(lista) ? Numero(lista.getAttribute(atListasDinamicas.idSeleccionado)) : 0;
        const idVenta = Numero(ObtenerPropiedad(editor.Registro, literal.id, 0, false));
        if (!(idUnitario > 0) || !(idVenta > 0))
            return;

        let parametros: Array<Parametro> = new Array<Parametro>();
        parametros.push(new Parametro(propiedades.StockAFecha.IdElemento, idVenta));
        parametros.push(new Parametro(propiedades.StockAFecha.IdUnitario, idUnitario));
        const servidoEl = ObtenerPropiedad(editor.Registro, propiedades.StockAFecha.ServidoEl, '', false);
        if (!IsNullOrEmpty(servidoEl))
            parametros.push(new Parametro(propiedades.StockAFecha.ServidoEl, servidoEl));

        ApiDePeticiones.EjecutarPeticion(editor, ltrControladores.Logistica.Ventas, Ajax.EndPoint.Logistica.Ventas.StockAFecha, parametros, new Array<Parametro>())
            .then((peticion) => AsignarValor(stock, Numero(ObtenerPropiedadJson(peticion.resultado.datos, 'stock'))))
            .catch((peticion) => ApiDePeticiones.EmitirError(peticion));
    }

    // Cambia el texto de la etiqueta del control de una propiedad (p. ej. "Servido el" / "Servir el" según la etapa); si no está, no hace nada
    export function Log_CambiarEtiqueta(panel: HTMLDivElement, propiedad: string, texto: string): void {
        if (!Definido(panel))
            return;
        const control = ApiControl.BuscarControl(panel, propiedad, false);
        const contenedor = Definido(control) && Definido(control.parentElement) ? control.parentElement.parentElement : null;
        const etiqueta = Definido(contenedor) ? contenedor.querySelector('label') as HTMLLabelElement : null;
        if (Definido(etiqueta) && etiqueta.textContent !== texto)
            etiqueta.textContent = texto;
    }

    // "Dar por prefacturado" exige "Dar por servido": al marcarlo se marca servido
    export function Dsa_AlCambiarLineaPrefacturada(check: HTMLInputElement) {
        if (!check.checked) return;
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionVenta;
        const servido = ApiControl.BuscarCheck(editor.ModalDeCreacionDeLineas, ltrPropiedades.Logistica.Venta.linea.darPorServido);
        if (Definido(servido)) servido.checked = true;
    }

    // al desmarcar "Dar por servido" no se puede prefacturar: se desmarca "Dar por prefacturado"
    export function Dsa_AlCambiarLineaServida(check: HTMLInputElement) {
        if (check.checked) return;
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionVenta;
        const prefacturado = ApiControl.BuscarCheck(editor.ModalDeCreacionDeLineas, ltrPropiedades.Logistica.Venta.linea.darPorPrefacturado);
        if (Definido(prefacturado)) prefacturado.checked = false;
    }

    // Tras crear una línea: si se ha servido o prefacturado (lo recuerda CrudEdicionVenta.CrearRelacion antes de la petición) el documento
    // de venta ha cambiado de estado, de total y quizá de archivos: se recargan los datos generales, las líneas y los archivos
    export function Dsa_TrasCrearLinea(): void {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionVenta;
        if (!Definido(editor) || !editor.CambiaDeEstadoAlCrearLaLinea) return;
        editor.CambiaDeEstadoAlCrearLaLinea = false;
        editor.RecargarTrasModificarLoServido();
    }

    export function Dsa_CalcularImportesDeLinea() {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionVenta);
        let modal: HTMLDivElement = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
        let cantidad = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Venta.linea.cantidad);
        let precio = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Venta.linea.precio);
        let descuento = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Venta.linea.descuento);
        let importe = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Venta.linea.importe);
        const sinDto = Numero(cantidad.value) * Numero(precio.value);
        AsignarValor(importe, sinDto - sinDto * Numero(descuento.value) / 100);
    }

    export function Dsa_Tras_Seleccionar_Unitario(idLista: string) {
        let lista: HTMLInputElement = document.getElementById(idLista) as HTMLInputElement;
        var objeto = OpcionesDeLasListas.ObtenerObjeto(lista);
        dsa_mapearUnitarioSeleccionado_interno(objeto);
    }

    export function Dsa_Tras_Blanquear_Unitario() {
        dsa_mapearUnitarioSeleccionado_interno(undefined);
    }

    function dsa_mapearUnitarioSeleccionado_interno(unitario: any) {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionVenta);
        let modal: HTMLDivElement = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
        let precio = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Venta.linea.precio);
        if (NoDefinido(unitario)) {
            precio.value = "";
        }
        else {
            AsignarValor(precio, ObtenerPropiedad(unitario, ltrPropiedades.Maestros.unitario.venta, 0));
        }
        Dsa_CalcularImportesDeLinea();
        if (editor.EstaCreandoUnaLinea)
            Dsa_LeerStock(modal);
    }

    export function Ped_InicializarModalParaCrearLineas(incremento: number) {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionPedido);
        let modal: HTMLDivElement = editor.ModalDeCreacionDeLineas;
        let tabla: HTMLDivElement = editor.GridDeLineas;
        let valor: number = 0;
        let tablarows = tabla.querySelectorAll<HTMLDivElement>('.' + ltrCss.crud.fila);
        if (tablarows.length > 1) {
            let ultimoOrden = tablarows[tablarows.length - 1].querySelector(`input[propiedad=${ltrPropiedades.Logistica.Pedido.linea.orden}]`) as HTMLInputElement;
            valor = Numero(ultimoOrden.value);
        }
        let orden = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.Pedido.linea.orden, true) as HTMLInputElement;
        orden.value = (valor + incremento).toString();

        // Si el proveedor del pedido tiene tarifas definidas (TarifaDtm), se propone elegir un elemento del maestro
        // de unitarios en vez de partida alzada (ver GestorDePedidos.DespuesDeMapearElElemento)
        let usaTarifaDelProveedor = ObtenerPropiedad(editor.Registro, ltrPropiedades.Logistica.Pedido.UsaTarifaDelProveedor, false);
        // si las entregas van al almacén sólo se piden materiales del catálogo
        let tipoDeLineaPropuesto = usaTarifaDelProveedor || editor.ElDestinoEsUnAlmacen ? enumTipoDeLinea.Unitario : (Crud.crudMnt as CrudDePedidos).TipoDeLinea;
        ped_AplicarDestinoAlUnitario_interno(modal);

        if (Definido(tipoDeLineaPropuesto)) {
            var SelectorDeTipo = ApiControl.BuscarListaDeValores(modal, ltrPropiedades.Logistica.Pedido.linea.tipoDeLinea);
            MapearAlControl.ListaDeValores(SelectorDeTipo, tipoDeLineaPropuesto);
        }
        else {
            let unitario = ApiControl.BuscarControl(modal, ltrPropiedades.Logistica.Pedido.linea.unitario, true) as HTMLInputElement;
            unitario.focus();
            ped_InicializarModalDeLineas_interno();
            editor.AplicarTipoDeLinea();
        }
    }

    export function Ped_InicializarModalParaEditarLineas() {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionPedido);
        ped_AplicarDestinoAlUnitario_interno(editor.ModalDeEdicionDeLineas);
        editor.AplicarTipoDeLinea();
    }

    // Con destino almacén sólo se seleccionan materiales: el unitario se etiqueta como material y se filtra por esa clase
    function ped_AplicarDestinoAlUnitario_interno(modal: HTMLDivElement) {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionPedido;
        let etiqueta = ApiControl.BuscarEtiqueta(modal, ltrPropiedades.Logistica.Pedido.linea.unitario);
        if (Definido(etiqueta))
            etiqueta.innerText = editor.ElDestinoEsUnAlmacen ? ltrEtiquetas.Logistica.Pedido.Material : ltrEtiquetas.Logistica.Pedido.Unitario;
    }

    export function Ped_FiltrosPorClaseDeUnitario(): Array<ClausulaDeFiltrado> {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionPedido;
        return editor.ElDestinoEsUnAlmacen ? Ral_FiltrosPorClaseDeUnitario() : new Array<ClausulaDeFiltrado>();
    }

    export function Ped_Tras_Blanquear_Unitario() {
        ped_mapearUnitarioSeleccionado_interno(undefined);
    }

    export function Ped_Tras_Cambiar_TipoDeLinea() {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionPedido);
        // con destino almacén no se piden partidas alzadas: se avisa y se vuelve a unitario (lo que vuelve a llamar a este evento)
        if (editor.ElDestinoEsUnAlmacen) {
            let modal = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
            let tipoDeLinea = ApiControl.BuscarListaDeValores(modal, ltrPropiedades.Logistica.Pedido.linea.tipoDeLinea);
            if (tipoDeLinea.value === enumTipoDeLinea.Alzada) {
                MensajesSe.Error('Líneas del pedido', 'Cuando el destino es un almacén no se pueden seleccionar partidas alzadas, seleccione un material');
                MapearAlControl.ListaDeValores(tipoDeLinea, enumTipoDeLinea.Unitario);
                return;
            }
        }
        ped_InicializarModalDeLineas_interno();
        editor.AplicarTipoDeLinea();
    }

    export function Ped_Tras_Cambiar_Naturaleza_Del_Detalle() {
        let panel = Crud.crudMnt.crudDeCreacion.PanelDeCrear;
        ped_FijarClaseSegunNaturaleza_interno(panel, ltrPropiedades.Logistica.Pedido.SelectorNaturaleza, ltrPropiedades.Logistica.Pedido.ClaseDeLinea);
    }

    function ped_FijarClaseSegunNaturaleza_interno(panel: HTMLDivElement, propiedadNaturaleza: string, propiedadClase: string) {
        let naturaleza = ApiControl.BuscarListaDeElementos(panel, propiedadNaturaleza) as HTMLSelectElement;
        let clase = ApiControl.BuscarListaDeValores(panel, propiedadClase) as HTMLSelectElement;

        if (naturaleza.selectedIndex <= 0) {
            clase.selectedIndex = 0;
            return;
        }

        var objeto = OpcionesDeLasListas.ObtenerObjeto(naturaleza);
        if (Definido(objeto)) {
            MapearAlControl.ListaDeValores(clase, ObtenerPropiedad(objeto, ltrPropiedades.Maestros.Naturaleza.Clase, 0));
        }
    }

    export function Ped_Tras_Seleccionar_Unitario(idLista: string) {
        let lista: HTMLInputElement = document.getElementById(idLista) as HTMLInputElement;
        var objeto = OpcionesDeLasListas.ObtenerObjeto(lista);
        ped_mapearUnitarioSeleccionado_interno(objeto);
    }

    export function Ped_CalcularImportesDeLinea() {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionPedido);
        let modal: HTMLDivElement = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
        editor.pedido_CalcularImportesDeLinea_interno(modal);
    }

    export function Ped_Parametros_Para_Seleccionar_Unitarios(): Array<Parametro> {
        let parametros: Array<Parametro> = new Array<Parametro>();
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionPedido);
        let idProveedor = Numero(ObtenerPropiedad(editor.Registro, ltrPropiedades.Logistica.Pedido.IdProveedor, 0));
        if (idProveedor > 0) {
            parametros.push(new Parametro(ltrPropiedades.Maestros.Tarifa.IdProveedor, idProveedor));
            parametros.push(new Parametro(ltrPropiedades.Maestros.unitario.ObtenerTarifaProveedor, true));
        }
        return parametros;
    }

    //---------------------------------------------------------------------------------------------------------------------------
    // Grid de líneas: recepcionar (modal) y entrega completa (visto verde). Lo entregado se consulta, cancela y devuelve desde el
    // grid de entregas, y lo devuelto se consulta y cancela desde el de devoluciones
    //---------------------------------------------------------------------------------------------------------------------------

    // Abre la modal para entregar parte o todo lo que queda pendiente de la línea; sus entregas se consultan desde el grid de entregas
    export function Pedido_Recepcionar(parametros: string): void {
        let linea = ped_LeerLineaDelGrid_interno(parametros);
        if (!ped_SePuedeEntregar_interno(linea)) return;
        // modal para pedir datos de RecepcionarLineaDto (ver DescriptorDePedidos), su Aceptar está en CrudDePedidos.ModalDePedirDatos_Aceptar
        (Crud.crudMnt as CrudDePedidos).AbrirModalDeRecepcionarLinea(linea);
    }

    export function Pedido_CalcularImporteEntregado() {
        (Crud.crudMnt as CrudDePedidos).CalcularImporteEntregado();
    }

    export function Pedido_Recepcion_TrasCambiarAlmacen() {
        (Crud.crudMnt as CrudDePedidos).Recepcion_TrasCambiarAlmacen();
    }

    export function Pedido_Recepcion_TrasSeleccionarExpediente() {
        (Crud.crudMnt as CrudDePedidos).Recepcion_TrasSeleccionarExpediente();
    }

    // Entrega completa de la línea (visto verde): sin modal, entrega lo que queda pendiente de la línea al destino de la cabecera
    // (ver CrudDePedidos.EntregarLineaCompleta). El pedido completo se da por entregado desde el menú de edición
    export function Pedido_RecibirLinea(parametros: string): void {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionPedido;
        let linea = ped_LeerLineaDelGrid_interno(parametros);
        if (!editor.SePuedeEntregarLaLineaCompleta(linea.pendiente)) {
            MensajesSe.Error('Recepción', linea.pendiente <= 0
                ? 'La línea ya se ha entregado por completo'
                : !editor.EsGestorDelPedido
                    ? 'Ha de ser gestor del pedido para entregar sus líneas'
                    : 'Solo se pueden recepcionar líneas de pedidos solicitados o en recepción');
            return;
        }
        (Crud.crudMnt as CrudDePedidos).EntregarLineaCompleta(linea);
    }

    //---------------------------------------------------------------------------------------------------------------------------
    // Grid de entregas: consultar (modal de recepción en consulta), cancelar y devolver
    //---------------------------------------------------------------------------------------------------------------------------

    export function Pedido_ConsultarEntrega(parametros: string): void {
        (Crud.crudMnt as CrudDePedidos).ConsultarEntrega(ped_LeerEntregaDelGrid_interno(parametros));
    }

    // Cancela la entrega; con devoluciones, contabilizada o con el pedido fuera de recepción no se llama al servidor
    export function Pedido_CancelarEntrega(parametros: string): void {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionPedido;
        let entrega = ped_LeerEntregaDelGrid_interno(parametros);
        if (!editor.SePuedeCancelarLaEntrega(entrega.contabilizada, entrega.cantidadDevuelta)) {
            MensajesSe.Error('Recepción', !editor.EsGestorDelPedido
                ? 'Ha de ser gestor del pedido para cancelar sus entregas'
                : entrega.cantidadDevuelta > 0
                    ? 'La entrega tiene devoluciones, cancélelas antes de cancelar la entrega'
                    : entrega.contabilizada
                        ? 'La entrega está contabilizada (su preasiento está en un lote contable), no se puede cancelar'
                        : 'Solo se puede cancelar una entrega con el pedido en recepción');
            return;
        }
        (Crud.crudMnt as CrudDePedidos).CancelarEntrega(entrega);
    }

    // Abre la modal para devolver parte o todo lo que queda por devolver de la entrega (ver CrudDePedidos.AbrirModalDeDevolverEntrega);
    // el servidor vuelve a validar que no se devuelva más de lo entregado
    export function Pedido_DevolverEntrega(parametros: string): void {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionPedido;
        let entrega = ped_LeerEntregaDelGrid_interno(parametros);
        const pendiente = entrega.cantidad - entrega.cantidadDevuelta;
        if (!editor.SePuedeDevolverLaEntrega(pendiente)) {
            MensajesSe.Error('Devolución', !editor.EsGestorDelPedido
                ? 'Ha de ser gestor del pedido para devolver sus entregas'
                : pendiente <= 0
                    ? 'La entrega ya se ha devuelto por completo'
                    : 'Solo se pueden devolver entregas de pedidos en recepción o cerrados');
            return;
        }
        (Crud.crudMnt as CrudDePedidos).AbrirModalDeDevolverEntrega(entrega);
    }

    export function Pedido_CalcularImporteDevuelto() {
        (Crud.crudMnt as CrudDePedidos).CalcularImporteDevuelto();
    }

    //---------------------------------------------------------------------------------------------------------------------------
    // Grid de devoluciones: consultar (modal de devolución en consulta) y cancelar
    //---------------------------------------------------------------------------------------------------------------------------

    export function Pedido_ConsultarDevolucion(parametros: string): void {
        (Crud.crudMnt as CrudDePedidos).ConsultarDevolucion(ped_LeerDevolucionDelGrid_interno(parametros));
    }

    export function Pedido_CancelarDevolucion(parametros: string): void {
        const editor = Crud.crudMnt.crudDeEdicion as CrudEdicionPedido;
        let devolucion = ped_LeerDevolucionDelGrid_interno(parametros);
        if (!editor.SePuedeCancelarLaDevolucion(devolucion.contabilizada)) {
            MensajesSe.Error('Devolución', !editor.EsGestorDelPedido
                ? 'Ha de ser gestor del pedido para cancelar sus devoluciones'
                : devolucion.contabilizada
                    ? 'La devolución está contabilizada (su preasiento está en un lote contable), no se puede cancelar'
                    : 'Solo se pueden cancelar devoluciones de pedidos en recepción o cerrados');
            return;
        }
        (Crud.crudMnt as CrudDePedidos).CancelarDevolucion(devolucion);
    }

    // Opción "Imprimir" del pie del grid de devoluciones (ver CrudDePedidos.ImprimirDevoluciones)
    export function Pedido_ImprimirDevoluciones(): void {
        (Crud.crudMnt as CrudDePedidos).ImprimirDevoluciones();
    }

    //---------------------------------------------------------------------------------------------------------------------------
    // Lectura de las filas de los grids de líneas, entregas y devoluciones
    //---------------------------------------------------------------------------------------------------------------------------

    // Lo pedido en la línea y lo que queda por entregar
    export interface LineaDelGridDePedido {
        id: number;
        rowVersion: string;
        cantidad: number;
        precio: number;
        descuento: number;
        pendiente: number;
    }

    // Una entrega (recepción) de una línea, con lo ya devuelto
    export interface EntregaDelGridDePedido {
        id: number;
        rowVersion: string;
        idLinea: number;
        recepcionadaEl: string;
        cantidad: number;
        precio: number;
        descuento: number;
        idAlmacen: number;
        almacen: string;
        idExpediente: number;
        expediente: string;
        cantidadDevuelta: number;
        contabilizada: boolean;
    }

    // Una devolución de una entrega
    export interface DevolucionDelGridDePedido {
        id: number;
        rowVersion: string;
        devueltaEl: string;
        cantidad: number;
        precio: number;
        descuento: number;
        idAlmacen: number;
        almacen: string;
        idExpediente: number;
        expediente: string;
        motivo: string;
        contabilizada: boolean;
    }

    // No se usa ApiDeGrid.Expansor_ObtenerPropiedadDeLaFila porque da error si la celda está vacía (p.e. una línea sin descuento)
    function ped_LectorDeLaFila_interno(parametros: string): (propiedad: string) => string {
        let partes = parametros.split(';');
        let idGrid: string = partes[0];
        let fila: number = Numero(partes[1]);
        let idDeLaFila = `${idGrid.replace('-contenedor', '-tabla_d_tr')}_${fila}`;
        return (propiedad: string) => ApiDeExpansor.ObtenerElValorDeLaPropiedadDeLaFila(idDeLaFila, propiedad);
    }

    function ped_ANumero_interno(texto: string): number {
        return IsNullOrEmpty(texto) ? 0 : Numero(texto);
    }

    function ped_LeerLineaDelGrid_interno(parametros: string): LineaDelGridDePedido {
        const leer = ped_LectorDeLaFila_interno(parametros);
        return {
            id: Numero(leer(literal.id)),
            rowVersion: leer(ltrPropiedades.Elemento.RowVersion),
            cantidad: ped_ANumero_interno(leer(ltrPropiedades.Logistica.Pedido.linea.cantidad)),
            precio: ped_ANumero_interno(leer(ltrPropiedades.Logistica.Pedido.linea.precio)),
            descuento: ped_ANumero_interno(leer(ltrPropiedades.Logistica.Pedido.linea.descuentoPorLinea)),
            pendiente: ped_ANumero_interno(leer(ltrPropiedades.Logistica.Pedido.linea.CantidadPendiente))
        };
    }

    function ped_LeerEntregaDelGrid_interno(parametros: string): EntregaDelGridDePedido {
        const leer = ped_LectorDeLaFila_interno(parametros);
        const propiedades = ltrPropiedades.Logistica.Pedido.Entrega;
        return {
            id: Numero(leer(literal.id)),
            rowVersion: leer(ltrPropiedades.Elemento.RowVersion),
            idLinea: ped_ANumero_interno(leer(propiedades.IdLinea)),
            // en el grid con formato dd/MM/yyyy
            recepcionadaEl: leer(propiedades.RecepcionadaEl),
            cantidad: ped_ANumero_interno(leer(propiedades.Cantidad)),
            precio: ped_ANumero_interno(leer(propiedades.Precio)),
            descuento: ped_ANumero_interno(leer(propiedades.Descuento)),
            idAlmacen: ped_ANumero_interno(leer(propiedades.IdAlmacen)),
            almacen: leer(propiedades.Almacen),
            idExpediente: ped_ANumero_interno(leer(propiedades.IdExpediente)),
            expediente: leer(propiedades.Expediente),
            cantidadDevuelta: ped_ANumero_interno(leer(propiedades.CantidadDevuelta)),
            contabilizada: (leer(propiedades.Contabilizada) ?? '').toLowerCase() === 'true'
        };
    }

    function ped_LeerDevolucionDelGrid_interno(parametros: string): DevolucionDelGridDePedido {
        const leer = ped_LectorDeLaFila_interno(parametros);
        const propiedades = ltrPropiedades.Logistica.Pedido.Devolucion;
        return {
            id: Numero(leer(literal.id)),
            rowVersion: leer(ltrPropiedades.Elemento.RowVersion),
            // en el grid con formato dd/MM/yyyy
            devueltaEl: leer(propiedades.DevueltaEl),
            cantidad: ped_ANumero_interno(leer(propiedades.Cantidad)),
            precio: ped_ANumero_interno(leer(propiedades.Precio)),
            descuento: ped_ANumero_interno(leer(propiedades.Descuento)),
            idAlmacen: ped_ANumero_interno(leer(propiedades.IdAlmacen)),
            almacen: leer(propiedades.Almacen),
            idExpediente: ped_ANumero_interno(leer(propiedades.IdExpediente)),
            expediente: leer(propiedades.Expediente),
            motivo: leer(propiedades.Motivo),
            contabilizada: (leer(propiedades.Contabilizada) ?? '').toLowerCase() === 'true'
        };
    }

    function ped_SePuedeEntregar_interno(linea: LineaDelGridDePedido): boolean {
        if ((Crud.crudMnt.crudDeEdicion as CrudEdicionPedido).SePuedeEntregarLaLinea(linea.pendiente))
            return true;
        MensajesSe.Error('Recepción', linea.pendiente <= 0
            ? 'La línea ya se ha entregado por completo: sus entregas se consultan en el grid de entregas'
            : 'Solo se pueden recepcionar líneas de pedidos solicitados o en recepción');
        return false;
    }

    function ped_mapearUnitarioSeleccionado_interno(unitario: any) {
        var editor = (Crud.crudMnt.crudDeEdicion as CrudEdicionPedido);
        let modal: HTMLDivElement = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
        let precio = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Pedido.linea.precio) as HTMLInputElement;
        let concepto = ApiControl.BuscarEditor(modal, ltrPropiedades.Logistica.Pedido.linea.concepto) as HTMLInputElement;
        let naturaleza = ApiControl.BuscarListaDeElementos(modal, ltrPropiedades.Logistica.Pedido.linea.naturaleza) as HTMLSelectElement;
        let unidad = ApiControl.BuscarListaDeElementos(modal, ltrPropiedades.Logistica.Pedido.linea.unidad) as HTMLSelectElement;

        if (NoDefinido(unitario)) {
            precio.value = "";
            concepto.value = "";
            naturaleza.selectedIndex = 0;
            unidad.selectedIndex = 0;
            return;
        }

        AsignarValor(precio, ObtenerPropiedad(unitario, ltrPropiedades.Maestros.unitario.venta, 0));

        let nombre = ObtenerPropiedad(unitario, ltrPropiedades.Maestros.unitario.nombre, '');
        let referenciaDeTarifa = ObtenerPropiedad(unitario, ltrPropiedades.Maestros.unitario.referenciaDeTarifa, '');
        AsignarValor(concepto, IsNullOrEmpty(referenciaDeTarifa) ? nombre : `(${referenciaDeTarifa}) ${nombre}`);

        // La clase ya no se muestra en la modal: se deriva de la naturaleza en el servidor
        MapearAlControl.FijarEnListaDeElementos(naturaleza, ObtenerPropiedad(unitario, ltrPropiedades.Maestros.unitario.idnaturaleza, 0));
        MapearAlControl.FijarEnListaDeElementos(unidad, ObtenerPropiedad(unitario, ltrPropiedades.Maestros.unitario.idunidad, 0));
    }

    function ped_InicializarModalDeLineas_interno() {
        var editor = Crud.crudMnt.crudDeEdicion as CrudEdicionPedido;
        var panel = editor.EstaCreandoUnaLinea ? editor.ModalDeCreacionDeLineas : editor.ModalDeEdicionDeLineas;
        let precio = ApiControl.BuscarEditor(panel, ltrPropiedades.Logistica.Pedido.linea.precio) as HTMLInputElement;
        let naturaleza = ApiControl.BuscarListaDeElementos(panel, ltrPropiedades.Logistica.Pedido.linea.naturaleza) as HTMLSelectElement;
        let unidad = ApiControl.BuscarListaDeElementos(panel, ltrPropiedades.Logistica.Pedido.linea.unidad) as HTMLSelectElement;
        let cantidad = ApiControl.BuscarEditor(panel, ltrPropiedades.Logistica.Pedido.linea.cantidad);
        let unitario = ApiControl.BuscarControl(panel, ltrPropiedades.Logistica.Pedido.linea.unitario, true) as HTMLInputElement;
        ApiListaDinamica.Blanquear(unitario);

        cantidad.value = "";
        precio.value = "";
        naturaleza.selectedIndex = 0;
        unidad.selectedIndex = 0;
    }
}
