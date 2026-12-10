namespace ApiVisorDeArchivos {

    // ─── Variables de estado del splitter datos/visor ────────────────────────

    var _cambiandoAncho = false;
    var _contenedorDeDatos: HTMLDivElement;
    var _contenedorDelVisor: HTMLDivElement;

    // ─── Variables de estado del splitter tabla/gráficos ─────────────────────

    var _cambiandoAnchoTabla = false;
    var _contenedorDeTabla: HTMLDivElement;

    // ─── Cálculo y ajuste del visor ──────────────────────────────────────────

    export function CalcularTamanoDelVisor(): void {
        var crud = Crud.crudMnt;
        var visor = crud.EstoyCreando ? crud.crudDeCreacion.DivVisor : crud.crudDeEdicion.ContenedorDelVisorDeArchivoConHistorial;
        if (!Definido(visor))
            return;

        var contenedorCabecera = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeCabecera : crud.crudDeEdicion.ContenedorDeCabecera;
        var contenedorDelVisor = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDelVisor : crud.crudDeEdicion.ContenedorDelVisorDeArchivoConHistorial;
        var contenedorDeDatos = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatos : crud.crudDeEdicion.ContenedorDeDatos;
        var contenedorDeDatosMasVisor = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatosMasVisor : crud.crudDeEdicion.ContenedorDeDatosMasVisor;

        const anchoVisor = contenedorDelVisor.clientWidth;
        ApiVisorDeArchivos.AjustarAnchoPanelDelVisor(crud.EstoyCreando, contenedorCabecera, contenedorDeDatosMasVisor, contenedorDeDatos, contenedorDelVisor, anchoVisor);
    }

    export function AjustarAnchoPanelDelVisor(estoyCreando: boolean, ContenedorDeCabecera: HTMLDivElement, ContenedorDeDatosMasVisor: HTMLDivElement, ContenedorDeDatos: HTMLDivElement, ContenedorDelVisor: HTMLDivElement, anchoVisor: number): void {
        if (!Definido(ContenedorDeCabecera))
            return;
        // con el menú fijado el cuerpo no empieza en el borde izquierdo de la ventana
        const inicioDelCuerpo = document.getElementById('cuerpo-de-pagina')?.getBoundingClientRect().left ?? 0;
        const anchoVentana = Math.max(document.documentElement.clientWidth || 0, window.innerWidth || 0) - inicioDelCuerpo;
        const padding = estoyCreando ? 11 : 2;
        ContenedorDeCabecera.style.width = `${anchoVentana - padding}px`;
        const anchoCabecera = anchoVentana - padding;

        const anchoMinimoVisor = 200;
        anchoVisor = Math.max(anchoVisor, anchoMinimoVisor);

        const anchoMaximoVisor = anchoCabecera - 200;
        anchoVisor = Math.min(anchoVisor, anchoMaximoVisor);

        var crud = Crud.crudMnt;
        var splitter = crud.EstoyCreando ? crud.crudDeCreacion.Splitter : crud.crudDeEdicion.Splitter;
        const anchoSplitter = splitter.clientWidth;
        ContenedorDelVisor.style.width = `${anchoVisor - anchoSplitter - 5}px`;

        const anchoDatos = anchoCabecera - anchoVisor;
        ContenedorDeDatos.style.width = `${anchoDatos}px`;
        ContenedorDeDatosMasVisor.style.width = `${anchoCabecera}px`;
    }

    export function AjustarAnchoDeDatosMasVisor(): void {
        var crud = Crud.crudMnt;
        if (crud.EstoyCreando && crud.crudDeCreacion.IdArchivoMostrado > 0) {
            CalcularTamanoDelVisor();
        }
        else {
            // el panel de la derecha puede estar visible sin archivo mostrado (p.e. con el historial abierto):
            // lo que cuenta es que no esté oculto, si no al soltar el splitter se perdería el ancho elegido
            const panelVisible = crud.crudDeEdicion.IdArchivoMostrado > 0
                || (Definido(crud.crudDeEdicion.ContenedorDeDatosMasVisor) && !crud.crudDeEdicion.ContenedorDeDatosMasVisor.classList.contains(ltrCss.crud.panelDeEdicion.VisorOculto));
            if (panelVisible) {
                CalcularTamanoDelVisor();
            }
            else {
                // sin visor los anchos en línea que quedaron de un tamaño de ventana anterior superan al actual (el padre recorta con overflow-x hidden y
                // los datos, al ser el 100% de ese padre, no desbordan ni muestran su scroll); se quitan para que mande el css
                crud.crudDeEdicion.ContenedorDeCabecera?.style.removeProperty('width');
                crud.crudDeEdicion.ContenedorDeDatosMasVisor?.style.removeProperty('width');
                crud.crudDeEdicion.ContenedorDeDatos?.style.removeProperty('width');
                crud.crudDeEdicion.ContenedorDelVisorDeArchivoConHistorial?.style.removeProperty('width');
            }
            crud.crudDeEdicion.ContenedorDelVisorDeArchivoConHistorial.style.maxHeight = crud.crudDeEdicion.ContenedorDeDatos.clientHeight + 'px';
        }
    }

    // Se llama antes de cambiar el ancho del cuerpo (menú fijado); la función devuelta deja con el mismo ancho
    // los paneles de la derecha: el de gráficos del mantenimiento y el del visor de la edición o la creación
    export function RecordarAnchoDePanelesDerechos(): () => void {
        const crud = typeof Crud !== 'undefined' ? Crud.crudMnt : undefined;
        if (!Definido(crud))
            return () => { };

        const graficos = Definido(crud.ContenedorDeTablaConGraficos) ? crud.ContenedorDeGraficos : undefined;
        const anchoDeGraficos = graficos?.offsetWidth ?? 0;

        // el panel de edición también es el de consulta (p.e. una factura ya emitida)
        const editando = crud.EstoyCreando || crud.EstoyEditando || crud.EstoyEditandoConsultando;
        const panel = !editando ? undefined : crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDelVisor : crud.crudDeEdicion.ContenedorDelVisorDeArchivoConHistorial;
        const anchoDelPanel = panel?.offsetWidth ?? 0;

        return () => {
            const tabla = Definido(graficos) ? crud.ContenedorDeTabla : undefined;
            // sin ancho en línea la tabla ya se ajusta por css; con la vista oculta (editando) no hay nada que medir
            if (Definido(tabla) && tabla.style.width && tabla.parentElement.clientWidth > 0) {
                const disponible = tabla.parentElement.getBoundingClientRect().width;
                const ancho = anchoDeGraficos > 0 ? disponible - anchoDeGraficos - crud.Splitter.offsetWidth : disponible;
                tabla.style.width = `${Math.max(ancho, 100)}px`;
            }

            if (!editando)
                return;

            if (anchoDelPanel > 0) {
                const splitter = crud.EstoyCreando ? crud.crudDeCreacion.Splitter : crud.crudDeEdicion.Splitter;
                AjustarAnchoPanelDelVisor(crud.EstoyCreando,
                    crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeCabecera : crud.crudDeEdicion.ContenedorDeCabecera,
                    crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatosMasVisor : crud.crudDeEdicion.ContenedorDeDatosMasVisor,
                    crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatos : crud.crudDeEdicion.ContenedorDeDatos,
                    panel,
                    anchoDelPanel + splitter.clientWidth + 5); // lo que AjustarAnchoPanelDelVisor descuenta
            }
            else if (!crud.EstoyCreando && Definido(crud.crudDeEdicion.ContenedorDelVisorDeArchivoConHistorial))
                AjustarAnchoDeDatosMasVisor();
        };
    }

    // ─── Renderización de archivos en el visor ───────────────────────────────

    const TipoMimeDocx = 'application/vnd.openxmlformats-officedocument.wordprocessingml.document';
    const TipoMimeXlsx = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';

    // Formatos que el servidor sabe convertir a pdf (ver extPdf.ExtensionesConvertiblesAPdf)
    // (un html se guarda como txt: el servidor distingue por el contenido si es un html)
    const ExtensionesConvertiblesAPdf = ['.docx', '.xlsx', '.txt', '.html', '.htm'];

    // Se decide por la extensión del nombre (la que valida el servidor); sólo si no la tuviera se recurre al tipo del archivo
    function EsConvertibleAPdf(nombre: string, tipoMime: string): boolean {
        const extension = (nombre ?? '').toLowerCase().match(/\.[a-z0-9]+$/)?.[0];
        if (Definido(extension))
            return ExtensionesConvertiblesAPdf.includes(extension);

        return tipoMime === TipoMimeDocx || tipoMime === TipoMimeXlsx || tipoMime === 'text/plain' || tipoMime === 'text/html';
    }

    // Página con la que se convierte a pdf una hoja de cálculo; es lo que se envía al servidor como parametrosJson de epConvertirAPdf
    export interface OpcionesDePdf {
        tamano: string;       // 'A4' | 'A3'
        orientacion: string;  // 'Vertical' | 'Horizontal'
    }

    // Sólo en una hoja de cálculo la página es una decisión del usuario; en el resto de formatos no se pregunta nada
    export function EsXlsx(nombre: string): boolean {
        return (nombre ?? '').trim().toLowerCase().endsWith('.xlsx');
    }

    // Abre una modal con el tamaño (A4 por defecto) y la orientación (Horizontal por defecto) y devuelve lo elegido al aceptar,
    // o null si se cancela (botón Cancelar, tecla Escape o clic fuera de la ventana)
    export function PedirOpcionesDePdf(): Promise<OpcionesDePdf | null> {
        return new Promise((resolve) => {
            const modalOverlay = document.createElement('div') as HTMLDivElement;
            ApiControl.IncluirCss(modalOverlay, ltrCss.crud.modal.dinamica);
            modalOverlay.innerHTML = ltrHtml.Modales.OpcionesDePdf;
            document.body.appendChild(modalOverlay);

            const lista = modalOverlay.querySelector('#pdf-tamano') as HTMLSelectElement;
            const orientacion = modalOverlay.querySelector('#pdf-orientacion') as HTMLSelectElement;
            const btnAceptar = modalOverlay.querySelector('#btn-pdf-aceptar') as HTMLButtonElement;
            const btnCancelar = modalOverlay.querySelector('#btn-pdf-cancelar') as HTMLButtonElement;
            ApiControl.IncluirCss(btnAceptar, ltrCss.Modal.BotonPrincipal);
            ApiControl.IncluirCss(btnCancelar, ltrCss.Modal.BotonSecundario);

            setTimeout(() => ApiControl.IncluirCss(modalOverlay, 'fade-in'), 10);

            let resuelta = false;
            const cerrar = (resultado: OpcionesDePdf | null) => {
                if (resuelta)
                    return;
                resuelta = true;
                document.removeEventListener('keydown', alPulsarUnaTecla);
                ApiControl.ExcluirCss(modalOverlay, 'fade-in');
                setTimeout(() => modalOverlay.remove(), 300);
                resolve(resultado);
            };
            const aceptar = () => cerrar({ tamano: lista.value, orientacion: orientacion.value });
            const alPulsarUnaTecla = (e: KeyboardEvent) => {
                if (e.key === 'Escape')
                    cerrar(null);
                else if (e.key === 'Enter')
                    aceptar();
            };

            btnAceptar.addEventListener('click', aceptar);
            btnCancelar.addEventListener('click', () => cerrar(null));
            modalOverlay.onclick = (e) => { if (e.target === modalOverlay) cerrar(null); };
            document.addEventListener('keydown', alPulsarUnaTecla);
            setTimeout(() => lista.focus(), 100);
        });
    }

    // El botón de convertir a pdf está en la barra del visor y sólo es visible mientras lo renderizado es un txt, html, xlsx o docx
    function MostrarBotonConvertirAPdf(crud: Crud.CrudMnt, mostrar: boolean): void {
        const boton = crud.ContenedorDelVisor?.getElementsByClassName(ltrCss.crud.panelDeEdicion.ConvertirAPdf)[0] as HTMLElement;
        if (!Definido(boton))
            return;

        if (mostrar)
            ApiControl.ExcluirCss(boton, ltrCss.divNoVisible);
        else
            ApiControl.IncluirCss(boton, ltrCss.divNoVisible);
    }

    export async function RenderizarUrlsEnVisor(crud: Crud.CrudMnt, idArchivo: number, nombre: string, ajustarVisor: boolean) {
        var visor = crud.EstoyCreando ? crud.crudDeCreacion.DivVisor : crud.crudDeEdicion.DivVisor;
        if (!Definido(visor))
            return;

        var contenedorDelVisor = crud.ContenedorDelVisor;
        var contenedorDeDatos = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatos : crud.crudDeEdicion.ContenedorDeDatos;
        var contenedorCabecera = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeCabecera : crud.crudDeEdicion.ContenedorDeCabecera;
        var contenedorDeDatosMasVisor = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatosMasVisor : crud.crudDeEdicion.ContenedorDeDatosMasVisor;
        if (crud.EstoyEnMantenimiento) ajustarVisor = false;

        let input = contenedorDelVisor.getElementsByClassName(ltrCss.crud.panelDeEdicion.VisorDeNombreAnexados) as HTMLCollectionOf<HTMLInputElement>;

        visor.innerHTML = 'Cargando...';
        MostrarBotonConvertirAPdf(crud, false);
        MostrarBotonEditarTexto(crud, false);
        let url: string = undefined;
        if (crud.EstoyCreando) {
            let parametros = `${literal.idArchivo}=${idArchivo}`;
            url = `/${Ajax.Archivos.controlador}/${Ajax.Archivos.accion.DescargarParaCrear}?${parametros}`;
        }
        else {
            let parametros = `${literal.negocio}=${crud.NombreDeNegocio}`;
            parametros = `${parametros}&${literal.idElemento}=${crud.crudDeEdicion.IdDelElementoDelVisor}`;
            parametros = `${parametros}&${literal.idArchivo}=${idArchivo}`;
            parametros = `${parametros}&${Ajax.Archivos.parametro.auditar}=false`;
            url = `/${Ajax.Archivos.controlador}/${Ajax.Archivos.accion.Descargar}?${parametros}`;
        }

        try {
            const response = await fetch(url);
            const blob = await response.blob();
            if (!crud.EstoyCreando)
                ApiControl.ExcluirCss(crud.crudDeEdicion.BotonVisor, ltrCss.crud.panelDeEdicion.Acciones.SinVisor);
            const renderizado = await RenderizarBlobEnVisor(visor, blob, (accion) => `/${Ajax.Archivos.controlador}/${accion}?${literal.idArchivo}=${idArchivo}`);
            if (!renderizado) {
                if (crud.EstoyCreando) {
                    ApiControl.IncluirCss(crud.crudDeCreacion.ContenedorDeDatosMasVisor, ltrCss.crud.panelCreacion.VisorOculto);
                    return;
                } else {
                    const linkElement = document.createElement('a');
                    linkElement.href = URL.createObjectURL(blob);
                    linkElement.textContent = `Descargar archivo`;
                    linkElement.download = nombre;
                    visor.innerHTML = '';
                    visor.appendChild(linkElement);
                }
            }
            if (crud.EstoyCreando)
                crud.crudDeCreacion.AsignarIdArchivo(idArchivo, ajustarVisor);
            else
                crud.crudDeEdicion.AsignarIdArchivo(idArchivo, ajustarVisor);

            // convertir a pdf sólo se ofrece sobre un txt, xlsx o docx renderizado de un elemento ya creado (el archivo ha de estar anexado a él)
            MostrarBotonConvertirAPdf(crud, renderizado && !crud.EstoyCreando && EsConvertibleAPdf(nombre, blob.type));
            // editar sólo sobre un texto plano de un elemento ya creado (lo editado se anexa a él y se le quita el original)
            MostrarBotonEditarTexto(crud, renderizado && !crud.EstoyCreando && TextoEditable() !== null);

            input[0].value = nombre;
            if (ajustarVisor) {
                const contenedor = crud.EstoyCreando ? contenedorDelVisor : contenedorDelVisor.parentElement as HTMLDivElement;
                ApiVisorDeArchivos.AjustarAnchoPanelDelVisor(crud.EstoyCreando, contenedorCabecera, contenedorDeDatosMasVisor, contenedorDeDatos, contenedor, crud.TamanoDelVisor);
            }
        } catch (error) {
            visor.innerHTML = 'Error al cargar el archivo';
        }
    }

    // Pinta el blob en el visor según su tipo. Los tipos que se convierten a html en el servidor se piden a
    // urlDeConversion(accion), que en edición/creación apunta al endpoint de la conversión y en la consulta
    // por guid a su versión validada. Devuelve false si el tipo no se sabe previsualizar.
    export async function RenderizarBlobEnVisor(visor: HTMLDivElement, blob: Blob, urlDeConversion: (accion: string) => string): Promise<boolean> {
        const objectUrl = URL.createObjectURL(blob);
        _textoEditable = null;
        if (blob.type.startsWith('image/')) {
            ApiPanel.RenderizarContenidoImagen(visor, `<img src="${objectUrl}" alt="Archivo descargado" style="max-width: 100%; height: auto;">`);
        }
        else if (blob.type === 'application/pdf') {
            ApiPanel.RenderizarContenidoPdf(visor, objectUrl);
        }
        else if (blob.type === 'application/xml' || blob.type === 'text/xml') {
            ApiPanel.RenderizarXml(visor, objectUrl);
        }
        else if (blob.type === 'text/markdown') {
            await ApiPanel.RenderizarMarkdown(visor, urlDeConversion(Ajax.Archivos.accion.DescargarMdToHtml));
            // se muestra formateado, pero lo que se edita es el texto del markdown
            AnotarTextoEditable(blob, await LeerComoTexto(blob));
        }
        else if (blob.type === 'text/csv') {
            ApiPanel.RenderizarUrlToHtml(visor, urlDeConversion(Ajax.Archivos.accion.DescargarCsvToHtml));
        }
        else if (blob.type === 'application/rtf') {
            ApiPanel.RenderizarUrlToHtml(visor, urlDeConversion(Ajax.Archivos.accion.DescargarRtfToHtml));
        }
        else if (blob.type === TipoMimeDocx) {
            ApiPanel.RenderizarUrlToHtml(visor, urlDeConversion(Ajax.Archivos.accion.DescargarDocxToHtml));
        }
        else if (blob.type === 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' || blob.type === 'application/vnd.ms-excel') {
            ApiPanel.RenderizarUrlToHtml(visor, urlDeConversion(Ajax.Archivos.accion.DescargarXlsxToHtml));
        }
        else if (blob.type === 'application/x-zip-compressed' || blob.type === 'application/x-7z-compressed') {
            ApiPanel.RenderizarUrlToHtml(visor, urlDeConversion(Ajax.Archivos.accion.DescargarZipToHtml));
        }
        else if (blob.type === 'text/html') {
            ApiPanel.RenderizarUrlToHtml(visor, urlDeConversion(Ajax.Archivos.accion.DescargarHtmlSanitizado));
        }
        else if (blob.type === 'application/json') {
            const json = await blob.text();
            ApiPanel.RenderizarContenido(visor, json, 'json');
            AnotarTextoEditable(blob, json);
        }
        else {
            // Cualquier otro tipo (text/plain, text/css, application/octet-stream, el de un .js o un .ts...) se muestra
            // como texto si el contenido lo es. Un html guardado como txt se sigue mostrando como html.
            const texto = await LeerComoTexto(blob);
            if (texto === null) {
                URL.revokeObjectURL(objectUrl);
                return false;
            }
            if (texto.indexOf('</html>') > 0 && (blob.type === 'text/plain' || blob.type === 'application/text' || blob.type === 'application/octet-stream'))
                ApiPanel.RenderizarContenido(visor, texto, 'html');
            else {
                ApiPanel.RenderizarTexto(visor, texto);
                AnotarTextoEditable(blob, texto);
            }
        }
        return true;
    }

    // ─── Edición del texto mostrado (lápiz de la barra del visor) ────────────

    // Texto del archivo mostrado en el visor si se puede editar (texto plano, json o markdown), o null si no
    let _textoEditable: string | null = null;

    // Tamaño máximo de un texto que se deja editar (el servidor limita el tamaño de un campo del formulario)
    const MaximoTextoEditable = 2 * 1024 * 1024;

    function AnotarTextoEditable(blob: Blob, texto: string | null): void {
        _textoEditable = blob.size <= MaximoTextoEditable ? texto : null;
    }

    export function TextoEditable(): string | null {
        return _textoEditable;
    }

    // Pinta el blob en un visor que no es el de la página (la modal de ver archivo, en móvil) sin tocar el texto editable
    // del archivo que muestra el visor de la página
    export async function RenderizarBlobEnModal(visor: HTMLDivElement, blob: Blob, urlDeConversion: (accion: string) => string): Promise<boolean> {
        const textoDelVisor = _textoEditable;
        try {
            return await RenderizarBlobEnVisor(visor, blob, urlDeConversion);
        }
        finally {
            _textoEditable = textoDelVisor;
        }
    }

    // El lápiz está en la barra del visor y sólo es visible mientras lo renderizado es un texto plano (o un json o un markdown)
    function MostrarBotonEditarTexto(crud: Crud.CrudMnt, mostrar: boolean): void {
        const boton = crud.ContenedorDelVisor?.getElementsByClassName(ltrCss.crud.panelDeEdicion.EditarTexto)[0] as HTMLElement;
        if (!Definido(boton))
            return;

        if (mostrar)
            ApiControl.ExcluirCss(boton, ltrCss.divNoVisible);
        else
            ApiControl.IncluirCss(boton, ltrCss.divNoVisible);
    }

    // Tamaño máximo de un fichero de texto que se muestra en el visor
    const MaximoTextoEnElVisor = 10 * 1024 * 1024;

    // Devuelve el contenido del blob si es texto, o null si es binario (o demasiado grande para el visor).
    // Se decide por los primeros 8 KB: un binario lleva bytes nulos o muchos caracteres de control.
    // Se lee como UTF-8 y, si no lo es, como Windows-1252 (los fuentes antiguos de Windows)
    export async function LeerComoTexto(blob: Blob): Promise<string | null> {
        if (blob.size > MaximoTextoEnElVisor)
            return null;

        const inicio = new Uint8Array(await blob.slice(0, 8192).arrayBuffer());
        let controles = 0;
        for (const byte of inicio) {
            if (byte === 0)
                return null;
            if (byte < 32 && byte !== 9 && byte !== 10 && byte !== 13 && byte !== 12)
                controles++;
        }
        if (inicio.length > 0 && controles / inicio.length > 0.01)
            return null;

        const bytes = await blob.arrayBuffer();
        try {
            return new TextDecoder('utf-8', { fatal: true }).decode(bytes);
        }
        catch {
            return new TextDecoder('windows-1252').decode(bytes);
        }
    }

    export async function ProcesarRenderizar(crud: Crud.CrudMnt, idArchivo: number, accion: string): Promise<boolean> {
        const { visor, contenedorDelVisor } = obtenerElementosVisuales(crud);
        if (!visor) return false;

        const input = contenedorDelVisor.getElementsByClassName(ltrCss.crud.panelDeEdicion.VisorDeNombreAnexados)[0] as HTMLInputElement;

        if (await mapearDatosSiEsUnaFacturaJson(crud, idArchivo, accion))
            return true;

        actualizarMensajeVisor(visor, accion);
        MostrarBotonConvertirAPdf(crud, false);
        MostrarBotonEditarTexto(crud, false);

        try {
            const url = construirUrl(crud, idArchivo, accion);
            const resultado = await obtenerResultado(url);

            if (resultado.estado === 'Ok') {
                const resultadoProcesado = await procesarResultadoExitoso(crud, visor, resultado, accion);
                asignarIdArchivo(crud, resultadoProcesado.idArchivo === 0 ? idArchivo : resultadoProcesado.idArchivo);
                input.value = resultadoProcesado.nombreArchivo;
                if (accion === ltrEventos.Edicion.FacturasRec.Analizar)
                    await mapearDatosSiEsUnaFacturaJson(crud, resultadoProcesado.idArchivo, accion);
                return true;
            }
            else {
                manejarError(crud, contenedorDelVisor, idArchivo, resultado);
                return false;
            }
        } catch (error) {
            visor.innerHTML = `Error al '${accion}' del archivo`;
            MensajesSe.Error('ProcesarRenderizar', 'Error al analizar la factura, acceda a la consola', error);
            return false;
        }
    }

    // Robot del visor: abre el diálogo para preguntarle a la IA sobre el archivo que se muestra (en creación, idElemento = 0)
    export function PreguntarSobreElArchivoMostrado(crud: Crud.CrudMnt, idArchivo: number): void {
        const input = crud.ContenedorDelVisor.getElementsByClassName(ltrCss.crud.panelDeEdicion.VisorDeNombreAnexados)[0] as HTMLInputElement;
        const idElemento = crud.EstoyCreando ? 0 : crud.crudDeEdicion.IdDelElementoDelVisor;
        ApiPreguntasIa.AbrirModalPreguntameSobre(crud.EnumeradoDeNegocio as string, idElemento, idArchivo, input?.value ?? '');
    }

    // ─── Funciones privadas de apoyo ─────────────────────────────────────────

    function obtenerElementosVisuales(crud: Crud.CrudMnt): { visor: HTMLDivElement, contenedorDelVisor } {
        const visor = crud.EstoyCreando ? crud.crudDeCreacion.DivVisor : crud.crudDeEdicion.DivVisor;
        const contenedorDelVisor = crud.ContenedorDelVisor;
        return { visor, contenedorDelVisor };
    }

    function actualizarMensajeVisor(visor: HTMLElement, accion: string) {
        visor.innerHTML = accion === ltrEventos.Edicion.PasarOcr
            ? 'Pasando OCR...'
            : accion === ltrEventos.Edicion.ResumirArchivo
                ? 'Resumiendo...'
                : 'Analizando factura ...';
    }

    async function mapearDatosSiEsUnaFacturaJson(crud: Crud.CrudMnt, idArchivo: number, accion: string): Promise<boolean> {
        if (accion === ltrEventos.Edicion.FacturasRec.Analizar) {
            const resultado = await ApiDeArchivos.EsFicheroJson(crud.NombreDeNegocio, crud.EstoyCreando ? 0 : crud.crudDeEdicion.IdDelElementoDelVisor, idArchivo);
            if (resultado.esJson) {
                crud.MapearDatosJsonDesdeElVisor(resultado.json);
                return true;
            }
        }
        return false;
    }

    function construirUrl(crud: Crud.CrudMnt, idArchivo: number, accion: string): string {
        const parametros = new URLSearchParams({
            idArchivo: idArchivo.toString(),
            accion,
            negocio: crud.EnumeradoDeNegocio as string,
            idElemento: (crud.EstoyCreando ? 0 : crud.crudDeEdicion.IdDelElementoDelVisor).toString()
        });
        return `/${Ajax.Archivos.controlador}/${Ajax.Archivos.accion.ProcesarAccion}?${parametros}`;
    }

    async function obtenerResultado(url: string) {
        const response = await fetch(url);
        return await response.json();
    }

    async function procesarResultadoExitoso(crud: Crud.CrudMnt, visor: HTMLDivElement, resultado: any, accion: string): Promise<{ idArchivo: number, nombreArchivo: string }> {
        if (accion === ltrEventos.Edicion.FacturasRec.Analizar) {
            return facturaAnalizadaCorrectamente(crud, visor, resultado);
        } else {
            const idArchivo = Numero(resultado.datos);
            const nombreArchivo = accion === ltrEventos.Edicion.PasarOcr ? 'Ocr' : 'Resumido';
            await ApiPanel.RenderizarToHtml(visor, idArchivo, Ajax.Archivos.accion.DescargarHtmlSanitizado);
            return { idArchivo, nombreArchivo };
        }
    }

    async function facturaAnalizadaCorrectamente(crud: Crud.CrudMnt, visor: HTMLDivElement, resultado: any): Promise<{ idArchivo: number, nombreArchivo: string }> {
        if (typeof resultado.datos === 'object' && resultado.datos !== null && ltrPropiedades.Ia.IdArchivo in resultado.datos) {
            const idArchivo = ObtenerPropiedad(resultado.datos, ltrPropiedades.Ia.IdArchivo);
            const nombre = ObtenerPropiedad(resultado.datos, ltrPropiedades.Ia.Nombre);
            await RenderizarUrlsEnVisor(crud, idArchivo, nombre, false);
            if (crud.EstoyEditando) ApiDeArchivos.MostrarArchivosAnexados(
                crud.crudDeEdicion.PanelDeArchivos.id,
                crud.NombreDeNegocio,
                crud.crudDeEdicion.IdDelElementoDelVisor, null
            );
            return { idArchivo: idArchivo, nombreArchivo: nombre };
        }

        ApiPanel.RenderizarContenido(visor, resultado.datos, 'json');
        return { idArchivo: 0, nombreArchivo: "Factura analizada" };
    }

    function manejarError(crud: Crud.CrudMnt, contenedorDelVisor: HTMLElement, idArchivo: number, resultado: any) {
        MensajesSe.Error("ProcesarRenderizar", resultado.mensaje, resultado.consola);
        const input = contenedorDelVisor.getElementsByClassName(ltrCss.crud.panelDeEdicion.VisorDeNombreAnexados)[0] as HTMLInputElement;
        RenderizarUrlsEnVisor(crud, idArchivo, input.value, false);
    }

    function asignarIdArchivo(crud: Crud.CrudMnt, idArchivoResumido: number) {
        if (crud.EstoyCreando) {
            crud.crudDeCreacion.AsignarIdArchivo(idArchivoResumido, false);
        } else {
            crud.crudDeEdicion.AsignarIdArchivo(idArchivoResumido, false);
        }
    }

    // ─── Splitter datos/visor ────────────────────────────────────────────────

    export function ConfigurarEventosDeCambioDelAnchoContenedorDeDatos() {
        var crud = Crud.crudMnt;
        var contenedorDeDatosMasVisor = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatosMasVisor : crud.crudDeEdicion.ContenedorDeDatosMasVisor;
        var splitter = crud.EstoyCreando ? crud.crudDeCreacion.Splitter : crud.crudDeEdicion.Splitter;

        ResetearParametrosDeArrastre();

        ApiControl.IncluirCss(contenedorDeDatosMasVisor, crud.EstoyCreando ? ltrCss.crud.panelCreacion.VisorOculto : ltrCss.crud.panelDeEdicion.VisorOculto);
        // se llama cada vez que se entra en creación o edición, pero el splitter sólo se inicializa la primera vez
        ApiPanel.InicializarSplitter(splitter, {
            alEmpezar: () => ComienzoCambioDelAnchoContenedorDeDatos(),
            alMover: (clientX: number) => CambiarDeAnchoDelContenedorDeDatos(clientX),
            alSoltar: () => FinalizarCambioDeAnchoDelContenedorDeDatos()
        });
    }

    function ComienzoCambioDelAnchoContenedorDeDatos() {
        var crud = Crud.crudMnt;
        var contenedorDeDatos = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatos : crud.crudDeEdicion.ContenedorDeDatos;
        var contenedorCabecera = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeCabecera : crud.crudDeEdicion.ContenedorDeCabecera;
        var contenedorDelVisor = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDelVisor : crud.crudDeEdicion.ContenedorDelVisor;
        var contenedorDeDatosMasVisor = crud.EstoyCreando ? crud.crudDeCreacion.ContenedorDeDatosMasVisor : crud.crudDeEdicion.ContenedorDeDatosMasVisor;

        _cambiandoAncho = true;
        _contenedorDeDatos = contenedorDeDatos;
        _contenedorDelVisor = contenedorDelVisor;
        contenedorCabecera.style.width = "auto";
        contenedorDeDatosMasVisor.style.width = "auto";
    }

    function CambiarDeAnchoDelContenedorDeDatos(clientX: number) {
        if (!_cambiandoAncho || !Definido(_contenedorDeDatos)) return;

        const crud = Crud.crudMnt;
        const splitter = crud.EstoyCreando ? crud.crudDeCreacion.Splitter : crud.crudDeEdicion.Splitter;
        const contenedorEditorRect = _contenedorDeDatos.parentElement.getBoundingClientRect();

        // si el ratón se sale de los límites la barra se queda en el tope, en vez de dejar de seguirlo
        const minWidth = 100;
        const nuevoAnchoDatos = Math.min(Math.max(clientX - contenedorEditorRect.left, minWidth), contenedorEditorRect.width - 10 - minWidth);
        const nuevoAnchoVisor = contenedorEditorRect.width - nuevoAnchoDatos - 10;

        _contenedorDeDatos.style.width = `${nuevoAnchoDatos}px`;
        _contenedorDelVisor.style.width = `${nuevoAnchoVisor - splitter.clientWidth}px`;
        if (!crud.EstoyCreando) _contenedorDelVisor.parentElement.style.width = `${nuevoAnchoVisor - splitter.clientWidth}px`;
        splitter.style.left = `${nuevoAnchoDatos}px`;
    }

    function FinalizarCambioDeAnchoDelContenedorDeDatos() {
        if (!_cambiandoAncho) return;

        var crud = Crud.crudMnt;
        try {
            ApiVisorDeArchivos.AjustarAnchoDeDatosMasVisor();
            GuardarTamanoDelVisor(crud);
        }
        finally {
            ResetearParametrosDeArrastre();
        }
    }

    function ResetearParametrosDeArrastre() {
        _cambiandoAncho = false;
        _contenedorDeDatos = undefined;
        _contenedorDelVisor = undefined;
    }

    async function GuardarTamanoDelVisor(crud: Crud.CrudMnt) {
        const params2 = {
            [Ajax.Param.idNegocio]: Encriptar(literal.ClaveDeEncriptacion, crud.IdNegocio),
            [Ajax.Param.idVista]: Encriptar(literal.ClaveDeEncriptacion, crud.IdVista),
            [Ajax.Param.peticion]: Encriptar(literal.ClaveDeEncriptacion, ltrMenus.eventosDeMf.Comun.TamanoDelVisor)
        };
        const url2 = `/${crud.Controlador}/${Ajax.EndPoint.ProcesarPeticion}?${new URLSearchParams(params2)}`;
        await fetch(url2, {
            method: 'POST',
            body: TamanoDelVisor(crud),
            keepalive: true
        });
    }

    function TamanoDelVisor(crud: Crud.CrudMnt) {
        let parametros: Array<Parametro> = new Array<Parametro>();
        let datosParaGuardar = Numero(_contenedorDelVisor.style.width.replace('px', ''));
        parametros.push(new Parametro(Ajax.Param.datosPeticion, datosParaGuardar));
        crud.TamanoDelVisor = datosParaGuardar;
        return JSON.stringify(parametros);
    }

    export async function GuardarMostrarVisorAlIniciar(crud: Crud.CrudMnt, mostrar: boolean) {
        const params2 = {
            [Ajax.Param.idNegocio]: Encriptar(literal.ClaveDeEncriptacion, crud.IdNegocio),
            [Ajax.Param.idVista]: Encriptar(literal.ClaveDeEncriptacion, crud.IdVista),
            [Ajax.Param.peticion]: Encriptar(literal.ClaveDeEncriptacion, ltrMenus.eventosDeMf.Comun.MostrarVisorAlIniciar)
        };

        let parametros: Array<Parametro> = new Array<Parametro>();
        parametros.push(new Parametro(Ajax.Param.datosPeticion, mostrar));

        const url2 = `/${crud.Controlador}/${Ajax.EndPoint.ProcesarPeticion}?${new URLSearchParams(params2)}`;
        await fetch(url2, {
            method: 'POST',
            body: JSON.stringify(parametros),
            keepalive: true
        });
    }

    // ─── Splitter tabla/gráficos ─────────────────────────────────────────────

    export function ConfigurarEventosDeCambioDelAnchoContenedorDeTablaConGraficos() {
        const crud = Crud.crudMnt;
        if (!Definido(crud.ContenedorDeTablaConGraficos))
            return;

        ResetearParametrosDeArrastreDeGraficos();
        // el splitter sólo se inicializa la primera vez que se llama
        ApiPanel.InicializarSplitter(crud.Splitter, {
            alEmpezar: () => ComienzoCambioDelAnchoContenedorDeTablaConGraficos(),
            alMover: (clientX: number) => CambiarDeAnchoDelContenedorDeTablaConGraficos(clientX),
            alSoltar: () => FinalizarCambioDeAnchoDelContenedorDeTablaConGraficos()
        });
    }

    function ComienzoCambioDelAnchoContenedorDeTablaConGraficos() {
        const crud = Crud.crudMnt;
        _cambiandoAnchoTabla = true;
        _contenedorDeTabla = crud.ContenedorDeTabla;
    }

    function CambiarDeAnchoDelContenedorDeTablaConGraficos(clientX: number) {
        if (!_cambiandoAnchoTabla || !Definido(_contenedorDeTabla)) return;

        const crud = Crud.crudMnt;
        const contenedorPrincipalRect = _contenedorDeTabla.parentElement.getBoundingClientRect();
        const anchoTotal = contenedorPrincipalRect.width;
        const anchoSplitter = crud.Splitter.clientWidth;

        // si el ratón se sale de los límites la barra se queda en el tope, en vez de dejar de seguirlo
        const minWidth = 100;
        const nuevoAnchoTabla = Math.min(Math.max(clientX - contenedorPrincipalRect.left, minWidth), anchoTotal - anchoSplitter - minWidth);

        // div-graficos ocupa por CSS (flex: 1) lo que queda a la derecha del splitter
        _contenedorDeTabla.style.width = `${nuevoAnchoTabla}px`;
    }

    function FinalizarCambioDeAnchoDelContenedorDeTablaConGraficos() {
        if (!_cambiandoAnchoTabla) return;

        // GuardarTamanoDeGraficos(crud);
        ResetearParametrosDeArrastreDeGraficos();
    }

    function ResetearParametrosDeArrastreDeGraficos() {
        _cambiandoAnchoTabla = false;
        _contenedorDeTabla = undefined;
    }

    export function OcultarContenedorDeGraficos(): boolean {
        const crud = Crud.crudMnt;
        if (!Definido(crud.ContenedorDeTablaConGraficos)) return false;

        const contenedorTabla = crud.ContenedorDeTabla;
        const splitter = crud.Splitter;
        const contenedorDeGraficos = crud.ContenedorDeGraficos;

        const contenedorPrincipalRect = contenedorTabla.parentElement.getBoundingClientRect();
        const nuevoAnchoTabla = contenedorPrincipalRect.width;

        contenedorTabla.style.width = `${nuevoAnchoTabla}px`;
        splitter.style.removeProperty('width');
        contenedorDeGraficos.style.removeProperty('width');
        return true;
    }

    export function MostrarContenedorDeGraficos(): boolean {
        const crud = Crud.crudMnt;
        if (!Definido(crud.ContenedorDeTablaConGraficos)) return false;

        const contenedorDeTabla = crud.ContenedorDeTabla;
        const contenedorPrincipalRect = contenedorDeTabla.parentElement.getBoundingClientRect();
        const anchoTotal = contenedorPrincipalRect.width;
        const anchoSplitter = 6;

        let nuevoAnchoTabla: number;
        if (crud.VistaDeFichasActiva) {
            // El tablero de fichas no ocupa un 60% fijo: como mucho, la suma del ancho de
            // sus encolumnados (su ancho de contenido real). Solo si eso dejara menos de un
            // 50% para datos/totales/documento, se limita al 50% (y el propio overflow-x:auto
            // de div-vista-fichas muestra el scroll horizontal).
            // El elemento todavía conserva el ancho (100%/60%/50%) que le dejó la última
            // Ocultar/MostrarContenedorDeGraficos, así que su scrollWidth de por sí ya sale
            // "estirado" a ese ancho aunque el contenido (p.ej. una sola columna) sea más
            // estrecho; se fuerza brevemente a que se ajuste a su contenido para medir el
            // ancho real, y se restaura antes de decidir el nuevo ancho.
            const anchoPrevio = contenedorDeTabla.style.width;
            contenedorDeTabla.style.width = 'max-content';
            const anchoNatural = contenedorDeTabla.scrollWidth;
            contenedorDeTabla.style.width = anchoPrevio;

            const anchoGraficosSiNatural = anchoTotal - anchoNatural - anchoSplitter;
            nuevoAnchoTabla = anchoGraficosSiNatural >= anchoTotal * 0.5 ? anchoNatural : anchoTotal * 0.5;
        }
        else {
            nuevoAnchoTabla = anchoTotal * 60 / 100;
        }

        const nuevoAnchoGraficos = anchoTotal - nuevoAnchoTabla - anchoSplitter;

        const minWidth = 100;
        if (nuevoAnchoTabla < minWidth || nuevoAnchoGraficos < minWidth) return;

        // div-graficos ocupa por CSS (flex: 1) lo que queda a la derecha del splitter
        contenedorDeTabla.style.width = `${nuevoAnchoTabla}px`;
        return true;
    }

    async function GuardarTamanoDeGraficos(crud: Crud.CrudMnt) {
        const params2 = {
            [Ajax.Param.idNegocio]: Encriptar(literal.ClaveDeEncriptacion, crud.IdNegocio),
            [Ajax.Param.peticion]: Encriptar(literal.ClaveDeEncriptacion, ltrMenus.eventosDeMf.Comun.TamanoDelVisor)
        };
        const url2 = `/${crud.Controlador}/${Ajax.EndPoint.ProcesarPeticion}?${new URLSearchParams(params2)}`;
        await fetch(url2, {
            method: 'POST',
            body: TamanoDelVisor(crud),
            keepalive: true
        });
    }

}
