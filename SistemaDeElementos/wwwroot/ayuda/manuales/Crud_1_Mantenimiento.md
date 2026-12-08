## El mantenimiento: buscar, ver y seleccionar elementos

Toda vista de gestión (por ejemplo "Gestión de facturas emitidas") tiene la misma estructura:

- **Cabecera**: el menú de la vista a la izquierda, el título en el centro y, a la derecha, *Ocultar filtro* y los iconos de los menús
  flotantes (filtro, contextual, individual y de relaciones).
- **Zona de filtro**: los criterios para buscar.
- **Grid**: los elementos encontrados, en filas (en el móvil, en fichas). En los negocios con flujo de estados también se pueden ver
  como tablero de fichas o como árbol.
- **Pie del grid**: el navegador de páginas y los elementos seleccionados (y, según la vista, los botones para cambiar de forma de
  verlos, enviar y compartir).
- **Pie de página**: los mensajes (con el historial a la izquierda y la papelera para quitarlos), el `?` que muestra este manual y los
  datos de la conexión.

### ¿Cómo busco un elemento?

1. Escriba en el filtro de texto de la zona de filtro (según la vista busca por nombre, referencia u otros datos: el texto de ayuda del
   campo lo indica) y pulse Intro. Puede afinar la búsqueda con el botón de criterio que hay a la derecha del campo
   (contiene, igual, distinto, no contiene, comienza, termina) o con los símbolos `=`, `|`, `%`, `_`, `;` y `!`: vea más abajo *Cómo escribir en los
   filtros de texto*.
2. Si necesita más criterios, abra los bloques de filtro (fechas, importes, listas de valores, relaciones con otros elementos...) y
   rellénelos.
3. Para volver a empezar use, en el menú de filtro, **Blanquear filtros**.

### ¿Qué hay en el menú de filtro (el embudo)?

El embudo de la cabecera de la vista, a la derecha, abre el menú de filtro. Sólo está en las vistas de un negocio:

- **Guardar filtros**: da un nombre a los filtros que tiene escritos (y al orden y las columnas del grid) y los guarda como plantilla
  de filtrado de su usuario.
- **Eliminar filtros**: borra una de sus plantillas.
- **Blanquear filtros**: vacía todos los criterios de la zona de filtro.
- Debajo de una raya, sus **plantillas guardadas**, ordenadas por nombre: al pulsar una se aplican sus filtros. Si no tiene ninguna,
  no hay raya.

Antes la opción *Columnas visibles* estaba en este menú; ahora se abre desde la cabecera del grid (vea la pregunta siguiente).

### ¿Cómo oculto o muestro columnas del grid?

- **Una columna**: pulse el ojo que hay encima de su título (*Ocultar columna*). Se oculta en el momento.
- **Varias a la vez, o volver a mostrar las ocultas**: pulse el icono de columnas de la cabecera de la primera columna del grid, la de
  selección (tres columnas, la última discontinua, con un ojo; al pasar por él dice *Mostrar o ocultar columnas*). Se abre el panel con
  todas las columnas de la vista: marque las que quiere ver, desmarque las que no y pulse **Aceptar**.
- Las columnas que deje visibles se recuerdan para su usuario en esa vista. Para volver a las de origen use **Resetar columnas** del
  menú *Opciones* del pie del grid.

El panel de columnas sólo está en las vistas de gestión de un negocio; en los grids de las ventanas de selección el icono no hace
nada.

### ¿Cómo ordeno el grid?

Pulse en la cabecera de la columna. Cada pulsación cambia el sentido (ascendente / descendente). El orden que deje se recuerda para
la próxima vez. Si no hay orden guardado, se ordena por fecha de creación descendente, por referencia o por nombre.

### ¿Cómo selecciono elementos?

- Clic en una fila: la selecciona (y deselecciona las demás).
- **Ctrl** + clic: añade o quita la fila de la selección.
- **Mayúsculas** + clic: selecciona el rango de filas.
- En el pie del grid se puede ver sólo lo seleccionado, seleccionar todo o anular la selección.
- En el móvil, las fichas: un toque selecciona y un doble toque abre la edición.

### ¿Qué otras formas de ver los elementos hay?

En las vistas de un negocio **con flujo de estados** (tareas, facturas, expedientes...), además de la tabla hay un **tablero de
fichas** y un **árbol**. Se cambia con el botón del pie del grid que tiene el icono de estados, a la izquierda de los de enviar y
compartir. Cada pulsación pasa a la vista siguiente, y al dejar el ratón encima dice cuál será:

**Tabla** → tablero **por estado** → tablero **por tipo** → tablero **por prioridad** (si el negocio usa prioridades) → tablero **por
cliente** (facturas emitidas) o **por proveedor** (facturas recibidas) → **árbol** → **Tabla**.

La vista en la que lo deje se recuerda para su usuario en ese negocio. Las tres muestran lo que cumple los filtros escritos.

### ¿Cómo uso el tablero de fichas?

Cada columna es un estado, un tipo, una prioridad, un cliente o un proveedor, y cada ficha un elemento, con su centro gestor, tipo,
estado, nombre y prioridad. Las columnas por estado siguen el orden del flujo. Enseña los elementos de la página actual: se pasa de
página y se cambia la cantidad a leer como en la tabla.

- **Clic** en una ficha: la selecciona (y deselecciona las demás). Con **Ctrl** + clic se añaden o quitan fichas de la selección.
- **Doble clic**: abre su edición.
- Las fichas seleccionadas tienen botones para **devolver** (a la izquierda), **añadir una observación** y **avanzar** (a la derecha).
  Si la transición pide datos o hay varias posibles se abre la ventana de transitar. Con varias fichas seleccionadas, los botones sólo
  salen si todas están en el mismo estado.

### ¿Cómo uso el árbol?

El árbol agrupa los elementos por **centro gestor**, **tipo** y **estado**, e indica entre paréntesis cuántos hay en cada nodo.

- **Orden de los niveles**: se elige en la lista del pie del grid, que ocupa el sitio del navegador de páginas (por ejemplo *Estado ›
  Tipo › Centro gestor*). El orden elegido se recuerda.
- **Abrir y cerrar**: pulse en un nodo. Al abrir el último nivel se leen sus elementos, de 50 en 50; si hay más, pulse **Recuperar más
  (50 de 120)**, al final de la lista.
- **Elementos**: se ven como *(referencia) nombre*, con el color de su estado (cancelados en rojo, terminados en azul). Si el negocio
  usa prioridades llevan delante un círculo del color de la prioridad.
- **Clic** en un elemento: lo selecciona y muestra sus datos a la derecha. Con **Ctrl** + clic se seleccionan varios. **Doble clic**:
  abre su edición.
- Al buscar, editar o transitar se actualizan las cantidades y se mantiene abierto lo que estaba abierto.

El árbol no tiene botones para transitar en cada elemento: selecciónelos y use el menú individual.

### ¿Cómo funciona el panel de la derecha?

En el ordenador, al seleccionar un elemento (en cualquiera de las tres vistas) se pueden ver sus datos, o los totales si hay varios,
en un panel a la derecha, sin entrar en la edición. La barra que lo separa se arrastra para cambiar el ancho, y mientras el panel esté
abierto conserva ese ancho al pasar a otro elemento. En el móvil no se muestra.

### ¿Qué hace cada opción del menú *Opciones* del pie del grid?

Debajo del grid, junto al navegador de páginas, está el menú **Opciones** (en el móvil sólo se ve su icono de tres rayas, a la
derecha). Al pulsarlo se despliega esta lista; cada opción tiene su icono:

| Icono | Opción | Para qué sirve |
|---|---|---|
| Lupa | **Buscar** | Vuelve a leer el grid con los filtros que hay escritos. |
| Casilla con marca | **Seleccionar todo** | Selecciona todas las filas que se ven en el grid (las de la página actual). |
| Casilla con aspa | **Anular selección** | Quita la selección de todas las filas. |
| Embudo | **Solo las seleccionadas** | Muestra únicamente las filas seleccionadas; púlsela otra vez para volver a ver todas. |
| Flechas de orden tachadas | **Anular orden** | Quita el orden de las columnas, para ver las filas tal como las devuelve la base de datos. |
| Círculo con aspa | **Blanquear filtros** | Vacía todos los criterios de la zona de filtro. |
| Flechas circulares | **Orden inicial** | Vuelve al orden con el que se abre la vista (el guardado para su usuario o, si no hay, el de la vista). |
| Libro abierto | **Resetar columnas** | Deja las columnas visibles y su anchura como vienen de origen. Sólo sale en los grids que permiten personalizar las columnas. |

En el tablero de fichas y en el árbol las opciones que no tienen efecto salen atenuadas y no se pueden pulsar: **Seleccionar todo** y
**Resetar columnas** en los dos, y **Solo las seleccionadas** en el árbol (si la tenía activa, se desactiva al pasar al árbol). El resto
funcionan igual; el orden elegido es también el de las fichas dentro de cada columna y el de los elementos de cada rama del árbol.

### ¿Cómo paso de página?

Con el navegador del pie del grid (primera, anterior, siguiente, última) o escribiendo el número de página. También se puede indicar
cuántas filas se leen por página. En el árbol no hay páginas: use **Recuperar más** en cada rama.

### ¿Cómo abro un elemento?

Haga doble clic en él (en la fila, en la ficha o en el árbol), o selecciónelo y pulse **Editar** en el menú de la vista. Si selecciona
varios, la edición le permite pasar de uno a otro con las flechas del navegador de la edición.

### ¿Cómo creo un elemento?

Pulse **Crear** en el menú de la vista. Si la vista tiene plantillas de creación, aparece un desplegable *Opciones de creación* para
crear a partir de una plantilla guardada. Ver *La creación*.

### ¿Cómo borro un elemento?

Selecciónelo y pulse **Borrar**: pide confirmación. Sólo aparece si la vista lo permite y su usuario tiene permiso para ello.

### ¿Cómo exporto los datos?

Menú contextual → **Exportar datos**. Se indica el motivo de la exportación y qué filas exportar; el fichero se genera como un trabajo
sometido y se le avisa cuando está listo.

### Otras opciones habituales

Dependen de la vista y de sus permisos:

- **Menú contextual** (de la vista): exportar, mostrar totales de la selección y las propias de cada vista.
- **Menú individual** (del elemento seleccionado): permisos del elemento, dar de alta / de baja, gestionar observaciones,
  direcciones, eventos, archivadores, imprimir, enviar por correo, compartir, transitar a otro estado...
- **Vistas de consulta** (sólo grid, sin crear ni editar, p. ej. movimientos de almacén o modelo 233): no tienen la barra de menús;
  si la vista tiene opciones propias, a la derecha del título aparecen el icono del menú de la vista y el del menú individual, que se
  activa al seleccionar elementos.
- **Menú de relaciones**: ir a los elementos relacionados (por ejemplo, de una factura a sus partes de trabajo).
- **Historial**: en los elementos con proceso (flujo de estados), las transiciones que ha tenido.
- **Visor de detalle** y **mapa**: en algunas vistas, iconos de la cabecera para ver el detalle del elemento seleccionado o su dirección
  en el mapa.
- **Preguntar a la IA**: en algunas vistas, para resumir o preguntar sobre los elementos o sus archivos.

### ¿Por qué no veo una opción?

Las opciones se muestran según los permisos de su usuario sobre la vista y sobre el elemento (consultor, gestor, interventor,
administrador) y según el estado del elemento. Si una opción está gris, el elemento seleccionado no la admite o hay que seleccionar
exactamente uno.

---

#### Detalle técnico del mantenimiento

- Servidor: `DescriptorDeCrud<T>` crea `DescriptorDeMantenimiento<T>` (`Mnt`) con `ZonaDeMenu`, `ZonaDeFiltro` y `ZonaDeDatos`
  (grid). Añade *Crear* y *Editar* al menú, *Exportar datos* al contextual y, si la vista es de un negocio, *Guardar filtros*,
  *Eliminar filtros* y *Blanquear filtros* al de filtro (tras una raya, las plantillas de filtrado guardadas por el usuario, ordenadas). El panel de columnas visibles se abre desde el icono de la cabecera de la columna de selección (`Grid.cs`, `CrudMnt.AbrirPanelDeColumnas`). El orden inicial sale del parámetro de usuario
  `USU_Ordenacion_Del_Resultado` o, si no hay, de `CreadoEl` / `Referencia` / `Nombre`. Los permisos de crear, editar y borrar
  salen de los atributos del dto (`OpcionDeCrear`, `OpcionDeEditar`, `OpcionDeBorrar`) y de que el negocio esté activo.
- Cliente: `Crud.CrudMnt` (ts/_Crud/CrudMantenimiento.ts) sobre `GridDeDatos`, con los eventos de `Crud.EventosDelMantenimiento`
  (crear, editar, eliminar, ocultar/mostrar filtro, ordenar, fila pulsada...).
- Tablero de fichas y árbol: sólo en negocios con flujo (indicador `PermitirFichas`). El botón alterna con `CrudMnt.AlternarVistaDeFichas`
  (cada negocio añade agrupaciones sobrescribiendo `SiguientePropiedadDeAgrupacionDeFichas`) y la vista se guarda en el parámetro de
  usuario `USU_Modo_De_Presentacion` (en el árbol, con el orden de los niveles: `arbol~estado|tipo|cg`). El árbol está en
  `ts/_Crud/VistaDeArbol.ts`: lee los totales con `epLeerArbol` y los elementos de cada rama con la lectura del grid añadiendo las
  cláusulas de `FiltrosDelNodo`, con los filtros de la última búsqueda.
- Cada vista específica hereda de ambos: `DescriptorDe{Xxx}` en el servidor y una clase de su ts que extiende `Crud.CrudMnt`.
