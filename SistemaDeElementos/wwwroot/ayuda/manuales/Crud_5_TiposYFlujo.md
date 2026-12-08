## Tipos, estados y flujo (negocios con proceso)

Vale para **cualquier negocio con flujo**: expedientes, tareas, registros de entrada, presupuestos, contratos, pleitos, facturas,
pagos, remesas, pedidos, almacenes, partes de trabajo, circuitos documentales, etc. Si los elementos de esta pantalla tienen **Tipo** y
**Estado**, se configuran así.

> **Para definir tipos, estados, transiciones, etapas, clases o plantillas hay que ser parametrizador** (un administrador marcado como
> parametrizador).

Todo está en el menú del módulo, en **Configuración → (el negocio)**: **Estados**, **Transiciones** y **Tipos de ...**.

### ...para definir un tipo y su flujo?

1. **Estados**: cree los que falten, con su **Orden**, nombre y, si corresponde, **Es inicial**, **Es final** o **Es Cancelado**.
2. **Transiciones**: cree cada paso posible con **Origen**, **Transición** (nombre de la acción) y **Destino**.
3. **Tipos de ...**: rellene al menos **Nombre**, **Sigla**, **Libro de registro** y **Estado inicial**, y pulse **Crear**.
4. **Etapas**: en los parámetros del negocio, añada el identificador de cada estado nuevo en el valor de su etapa (varios separados
   con `;`). El sistema decide qué se puede hacer según la etapa.
5. **Permisos**: asigne a los roles los permisos del tipo, de los estados y de las transiciones.
6. **Comprobar**: en **Estados**, seleccione el estado inicial y elija en el menú **Flujo**.

Los estados y las transiciones son del negocio: el flujo de un tipo es el camino que sale de su **Estado inicial**.

### ...para definir clases y relacionarlas con un tipo?

1. **Configuración → Negocios**, edite el negocio y, en **Clases**, pulse **Añadir clase** (**Referencia** y **Clase**).
2. Abra el tipo en **Tipos de ...** y, en su apartado **Clases**, pulse **Añadir clase**.

Los elementos de ese tipo mostrarán el campo **Clase**. Hoy lo usan las tareas.

### ...para añadir una plantilla de impresión a un tipo?

Abra el tipo en **Tipos de ...** y, en **Plantillas**, pulse **Añadir plantilla**: **Nombre** y el Word en **Archivo**. Hoy lo admiten
facturas emitidas, expedientes y pleitos. Las plantillas para todo el negocio se definen en **Configuración → Negocios**.

Detalle de todos los campos y restricciones: [Cómo definir un tipo y su flujo de estados](/Negocio/TiposDeElemento/TiposDeElemento.md).
