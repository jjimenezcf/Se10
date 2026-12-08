namespace Crud {

    // Vista en árbol de un negocio con flujo, en el hueco de la tabla. epLeerArbol devuelve los totales por centro gestor, tipo y estado
    // (ramas planas), que se anidan aquí en el orden elegido. Los elementos de una rama se leen al abrir su último nivel, por bloques,
    // con los mismos filtros de la última búsqueda del grid
    export class VistaDeArbol {
        private static readonly _bloque: number = 50;

        private _crud: CrudMnt;
        private _contenedor: HTMLDivElement;
        private _selector: HTMLSelectElement;
        private _cuerpo: HTMLDivElement;

        private _orden: string[];
        private _arbol: any = null;
        // claves de los nodos abiertos; la de un nodo de último nivel no depende del orden de los niveles
        private _abiertos: Set<string> = new Set<string>();
        // elementos ya leídos de cada rama
        private _elementos: Map<string, any[]> = new Map<string, any[]>();
        private _leyendo: Set<string> = new Set<string>();
        // para descartar las respuestas de una lectura anterior a la última
        private _lectura: number = 0;

        public get Contenedor(): HTMLDivElement {
            return this._contenedor;
        }

        // el selector del orden de los niveles no va en el árbol: el crud lo pone en el pie, en el sitio de la paginación
        public get Selector(): HTMLSelectElement {
            return this._selector;
        }

        constructor(crud: CrudMnt, orden: string, alCambiarElOrden: (orden: string) => void) {
            this._crud = crud;
            const ordenValido = ltrOrdenesDelArbol.indexOf(orden) >= 0 ? orden : ltrOrdenesDelArbol[0];
            this._orden = ordenValido.split(ltrSimbolos.separadorDeValores);

            this._contenedor = document.createElement('div');
            ApiControl.IncluirCss(this._contenedor, ltrCss.crud.grid.VistaArbol);

            this._selector = document.createElement('select');
            ApiControl.IncluirCss(this._selector, ltrCss.crud.grid.OrdenDelArbol);
            ApiControl.IncluirCss(this._selector, ltrCss.crud.grid.ListaRedondeada);
            this._selector.title = 'Orden de los niveles del árbol';
            ltrOrdenesDelArbol.forEach((valor) => {
                const opcion = document.createElement('option');
                opcion.value = valor;
                opcion.textContent = valor.split(ltrSimbolos.separadorDeValores).map((nivel) => this.NombreDelNivel(nivel)).join(' › ');
                this._selector.append(opcion);
            });
            this._selector.value = ordenValido;
            this._selector.addEventListener('change', () => {
                this._orden = this._selector.value.split(ltrSimbolos.separadorDeValores);
                this.Pintar();
                alCambiarElOrden(this._selector.value);
            });

            this._cuerpo = document.createElement('div');
            ApiControl.IncluirCss(this._cuerpo, ltrCss.crud.grid.CuerpoDelArbol);

            this._contenedor.append(this._cuerpo);
        }

        // vuelve a leer los totales y las ramas abiertas, conservando lo que estaba desplegado
        public Refrescar(): void {
            const lectura = ++this._lectura;
            const parametros = this._crud.ParametrosDeLaUltimaBusqueda();
            ApiDePeticiones.LeerArbol(this._crud, this._crud.Navegador.Controlador, parametros)
                .then((peticion) => {
                    if (lectura !== this._lectura) return;

                    const arbol = peticion.resultado.datos;
                    const leidos = new Map<string, any[]>();
                    const abiertas: any[] = arbol.ramas.filter((rama: any) => this._abiertos.has(this.ClaveDeLaRama(rama)));
                    const lecturas = abiertas.map((rama) => {
                        const clave = this.ClaveDeLaRama(rama);
                        const cuantos = Math.max(VistaDeArbol._bloque, this._elementos.get(clave)?.length ?? 0);
                        return this.LeerElementos(rama, 0, cuantos).then((registros) => { leidos.set(clave, registros); });
                    });

                    return Promise.all(lecturas).then(() => {
                        if (lectura !== this._lectura) return;
                        this._arbol = arbol;
                        this._elementos = leidos;
                        this._leyendo.clear();
                        const desplazamiento = this._cuerpo.scrollTop;
                        this.Pintar();
                        this._cuerpo.scrollTop = desplazamiento;
                    });
                })
                .catch((peticion) => this.MostrarError(peticion));
        }

        public MarcarSeleccionados(): void {
            const seleccionados = this._crud.InfoSelector.IdsSeleccionados;
            this._cuerpo.querySelectorAll<HTMLElement>(`[data-id]`).forEach((nodo) => {
                if (seleccionados.indexOf(Numero(nodo.dataset.id)) >= 0)
                    ApiControl.IncluirCss(nodo, ltrCss.crud.grid.NodoDeArbolSeleccionado);
                else
                    ApiControl.ExcluirCss(nodo, ltrCss.crud.grid.NodoDeArbolSeleccionado);
            });
        }

        private Pintar(): void {
            if (!Definido(this._arbol)) return;

            this._cuerpo.innerHTML = '';
            if (this._arbol.ramas.length === 0) {
                this._cuerpo.textContent = 'No hay elementos';
                return;
            }
            this._cuerpo.append(this.CrearNivel(this._arbol.ramas, 0, {}));
            this.MarcarSeleccionados();
        }

        // un nodo por cada valor distinto que toman las ramas en el nivel indicado; fijados son los valores de los niveles superiores
        private CrearNivel(ramas: any[], indice: number, fijados: { [nivel: string]: number }): HTMLUListElement {
            const nivel = this._orden[indice];
            const grupos = new Map<number, any[]>();
            ramas.forEach((rama) => {
                const id = this.IdDeLaRama(rama, nivel);
                if (!grupos.has(id)) grupos.set(id, []);
                grupos.get(id).push(rama);
            });

            const valores = this.ValoresDelNivel(nivel);
            const ids = [...grupos.keys()].sort((a, b) => {
                const valorA = valores.get(a);
                const valorB = valores.get(b);
                return (valorA?.orden ?? 0) - (valorB?.orden ?? 0) || (valorA?.nombre ?? '').localeCompare(valorB?.nombre ?? '');
            });

            const lista = document.createElement('ul');
            ids.forEach((id) => {
                const delNodo = grupos.get(id);
                const fijadosDelNodo = { ...fijados, [nivel]: id };
                const clave = this.Clave(fijadosDelNodo);
                const total = delNodo.reduce((suma: number, rama: any) => suma + rama.total, 0);

                const nodo = document.createElement('li');
                const cabecera = document.createElement('div');
                ApiControl.IncluirCss(cabecera, ltrCss.crud.grid.RamaDeArbol);
                const texto = document.createElement('span');
                texto.textContent = `${valores.get(id)?.nombre ?? id} (${total})`;
                cabecera.append(this.CrearIcono(nivel), texto);
                cabecera.title = this.NombreDelNivel(nivel);
                const claseDeColor = this.ClaseDeColorDelNodo(nivel, valores.get(id), id);
                if (claseDeColor) ApiControl.IncluirCss(cabecera, claseDeColor);
                nodo.append(cabecera);

                const abrir = () => {
                    ApiControl.IncluirCss(cabecera, ltrCss.crud.grid.RamaDeArbolAbierta);
                    nodo.append(indice < this._orden.length - 1
                        ? this.CrearNivel(delNodo, indice + 1, fijadosDelNodo)
                        : this.CrearElementos(delNodo[0]));
                };

                cabecera.addEventListener('click', () => {
                    if (this._abiertos.has(clave)) {
                        this._abiertos.delete(clave);
                        ApiControl.ExcluirCss(cabecera, ltrCss.crud.grid.RamaDeArbolAbierta);
                        nodo.querySelector(':scope > ul')?.remove();
                        return;
                    }
                    this._abiertos.add(clave);
                    abrir();
                    this.MarcarSeleccionados();
                });

                if (this._abiertos.has(clave)) abrir();
                lista.append(nodo);
            });
            return lista;
        }

        // la lista de elementos de una rama; si todavía no se han leído, los pide y los pone al llegar
        private CrearElementos(rama: any): HTMLUListElement {
            const lista = document.createElement('ul');
            lista.dataset.rama = this.ClaveDeLaRama(rama);
            if (this._elementos.has(lista.dataset.rama))
                this.PintarElementos(lista, rama);
            else
                this.LeerMas(lista, rama);
            return lista;
        }

        private PintarElementos(lista: HTMLUListElement, rama: any): void {
            const registros = this._elementos.get(this.ClaveDeLaRama(rama)) ?? [];
            lista.innerHTML = '';
            registros.forEach((registro) => lista.append(this.CrearElemento(registro)));

            if (registros.length < rama.total) {
                const mas = document.createElement('li');
                ApiControl.IncluirCss(mas, ltrCss.crud.grid.RecuperarMasDelArbol);
                mas.textContent = `Recuperar más (${registros.length} de ${rama.total})`;
                mas.addEventListener('click', () => this.LeerMas(lista, rama));
                lista.append(mas);
            }
        }

        private CrearElemento(registro: any): HTMLLIElement {
            const nodo = document.createElement('li');
            ApiControl.IncluirCss(nodo, ltrCss.crud.grid.NodoDeArbol);
            nodo.dataset.id = String(Numero(ObtenerPropiedad(registro, literal.id, 0)));
            const referencia = ObtenerPropiedad(registro, 'referencia', '');
            const nombre = ObtenerPropiedad(registro, 'nombre', '');
            nodo.textContent = referencia ? `(${referencia}) ${nombre}` : nombre;
            const claseDeColor = this.ClaseDeColorDelEstado(
                ObtenerPropiedad(registro, ltrPropiedades.Elemento.EstaCancelada, false),
                ObtenerPropiedad(registro, ltrPropiedades.Elemento.EstaTerminada, false),
                Numero(ObtenerPropiedad(registro, ltrPropiedades.Elemento.DeProceso.IdEstado, 0)));
            if (claseDeColor) ApiControl.IncluirCss(nodo, claseDeColor);
            const detalle = ObtenerPropiedad(registro, ltrPropiedades.Elemento.Descripcion, '');
            if (detalle) nodo.title = detalle;

            const colores = this._crud.UsaPrioridad ? this._crud.ClasesDeColorDePrioridad(registro) : [];
            if (colores.length > 0) {
                const circulo = document.createElement('span');
                ApiControl.IncluirCss(circulo, ltrCss.crud.grid.CirculoDePrioridad);
                colores.forEach((clase) => ApiControl.IncluirCss(circulo, `texto-${clase}`));
                circulo.title = `Prioridad: ${ObtenerPropiedad(registro, 'Prioridad', '')}`;
                nodo.prepend(circulo);
            }

            // el segundo click de un doble click no alterna la selección (la quitaría): lo resuelve el doble click
            nodo.addEventListener('click', (event: MouseEvent) => {
                if (event.detail > 1) return;
                this._crud.AlternarSeleccionDesdeElArbol(registro, event.ctrlKey);
                this.MarcarSeleccionados();
            });
            nodo.addEventListener('dblclick', () => {
                this._crud.EditarDesdeElArbol(registro);
                this.MarcarSeleccionados();
            });
            return nodo;
        }

        // el del centro gestor se ve con sus colores; los de tipo (el del negocio) y estado toman el color del texto del nodo
        // (no vale usarlos de máscara: muchos de esos svg tienen el fondo blanco y saldría un cuadrado, ver icono-de-rama-coloreado)
        private CrearIcono(nivel: string): HTMLElement {
            const marco = document.createElement('span');
            ApiControl.IncluirCss(marco, ltrCss.crud.grid.IconoDeRama);
            if (nivel !== ltrNivelDeArbol.cg) ApiControl.IncluirCss(marco, ltrCss.crud.grid.IconoDeRamaColoreado);

            const imagen = document.createElement('img');
            const icono = nivel === ltrNivelDeArbol.cg
                ? ltrIconosDelArbol.cg
                : nivel === ltrNivelDeArbol.tipo ? this._arbol.icono : ltrIconosDelArbol.estado;
            imagen.src = `${ltrIconosDelArbol.ruta}${icono}`;
            marco.append(imagen);
            return marco;
        }

        private ClaseDeColorDelNodo(nivel: string, valor: any, id: number): string {
            if (nivel === ltrNivelDeArbol.estado) return this.ClaseDeColorDelEstado(valor?.cancelado, valor?.terminado, id);
            return nivel === ltrNivelDeArbol.tipo ? this.ClaseDeColorPorId(id) : '';
        }

        // los mismos colores que las filas del grid (ver crearFila)
        private ClaseDeColorDelEstado(cancelado: boolean, terminado: boolean, idEstado: number): string {
            if (cancelado) return ltrCss.textoFilaCancelada;
            if (terminado) return ltrCss.textoFilaTerminada;
            return this.ClaseDeColorPorId(idEstado);
        }

        private ClaseDeColorPorId(id: number): string {
            return id > 0 ? `${ltrCss.textoFilaEstado}-${(id % 20) + 1}` : '';
        }

        private LeerMas(lista: HTMLUListElement, rama: any): void {
            const clave = this.ClaveDeLaRama(rama);
            const aviso = lista.querySelector<HTMLLIElement>(`.${ltrCss.crud.grid.RecuperarMasDelArbol}`) ?? document.createElement('li');
            ApiControl.IncluirCss(aviso, ltrCss.crud.grid.RecuperarMasDelArbol);
            aviso.textContent = 'Leyendo ...';
            lista.append(aviso);

            if (this._leyendo.has(clave)) return;
            this._leyendo.add(clave);

            const lectura = this._lectura;
            const leidos = this._elementos.get(clave) ?? [];
            this.LeerElementos(rama, leidos.length, VistaDeArbol._bloque)
                .then((registros) => {
                    if (lectura !== this._lectura) return;
                    const ids = new Set(leidos.map((r) => ObtenerPropiedad(r, literal.id, 0)));
                    const todos = leidos.concat(registros.filter((r) => !ids.has(ObtenerPropiedad(r, literal.id, 0))));
                    this._elementos.set(clave, todos);
                    this._leyendo.delete(clave);
                    // si no ha llegado nada nuevo, el total de la rama ya no es el que había: no se ofrece recuperar más
                    if (todos.length === leidos.length) rama.total = todos.length;

                    // la lista puede haberse repintado mientras se leía (plegar y desplegar, o cambiar el orden)
                    const visible = this._cuerpo.querySelector<HTMLUListElement>(`ul[data-rama="${clave}"]`) ?? lista;
                    this.PintarElementos(visible, rama);
                    this.MarcarSeleccionados();
                })
                .catch((peticion) => {
                    this._leyendo.delete(clave);
                    aviso.textContent = 'No se ha podido leer. Pulse para reintentar';
                    aviso.onclick = () => { aviso.remove(); this.LeerMas(lista, rama); };
                    this.MostrarError(peticion);
                });
        }

        private LeerElementos(rama: any, posicion: number, cantidad: number): Promise<any[]> {
            const parametros = this._crud.ParametrosDeLaUltimaBusqueda();
            const filtro = parametros.find((p) => p.parametro === Ajax.Param.filtro);
            const clausulas: ClausulaDeFiltrado[] = Definido(filtro) && !IsNullOrEmpty(filtro.valor) ? JSON.parse(filtro.valor) : [];
            clausulas.push(new ClausulaDeFiltrado(ltrFiltrosDelNodo.IdCg, atCriterio.igual, rama.idCg));
            clausulas.push(new ClausulaDeFiltrado(ltrFiltrosDelNodo.IdTipo, atCriterio.igual, rama.idTipo));
            clausulas.push(new ClausulaDeFiltrado(ltrFiltrosDelNodo.IdEstado, atCriterio.igual, rama.idEstado));
            RemplazarParametro(parametros, Ajax.Param.filtro, JSON.stringify(clausulas));

            return ApiDePeticiones.LeerRamaDelArbol(this._crud, this._crud.Navegador.Controlador, posicion, cantidad, parametros)
                .then((peticion) => peticion.resultado.datos.registros as any[]);
        }

        private MostrarError(peticion: any): void {
            MensajesSe.Error("VistaDeArbol", peticion?.resultado?.mensaje || peticion?.message, peticion?.resultado?.consola || peticion?.stack);
        }

        private Clave(fijados: { [nivel: string]: number }): string {
            return Object.keys(fijados).sort().map((nivel) => `${nivel}-${fijados[nivel]}`).join('_');
        }

        private ClaveDeLaRama(rama: any): string {
            return this.Clave({ [ltrNivelDeArbol.cg]: rama.idCg, [ltrNivelDeArbol.tipo]: rama.idTipo, [ltrNivelDeArbol.estado]: rama.idEstado });
        }

        private IdDeLaRama(rama: any, nivel: string): number {
            if (nivel === ltrNivelDeArbol.cg) return rama.idCg;
            return nivel === ltrNivelDeArbol.tipo ? rama.idTipo : rama.idEstado;
        }

        private ValoresDelNivel(nivel: string): Map<number, any> {
            const valores: any[] = nivel === ltrNivelDeArbol.cg
                ? this._arbol.centrosGestores
                : nivel === ltrNivelDeArbol.tipo ? this._arbol.tipos : this._arbol.estados;
            return new Map<number, any>(valores.map((valor) => [valor.id, valor]));
        }

        private NombreDelNivel(nivel: string): string {
            if (nivel === ltrNivelDeArbol.cg) return 'Centro gestor';
            return nivel === ltrNivelDeArbol.tipo ? 'Tipo' : 'Estado';
        }
    }
}
