# Gestión de salidas de obra

Una salida de obra recoge el material que sale de un **almacén** a la **obra de un expediente**: sus **líneas** (material, cantidad y
para cuándo se pide). Quien necesita el material la cumplimenta (también desde el móvil, en la obra) y la **envía al almacén**; el
**almacenero** la sirve, de una vez o en varias entregas, y lo que sobra en la obra vuelve al almacén como **sobrante**. Por eso cada
línea lleva su fecha de entrega, de salida y de devolución, que pueden ser distintas de la de la cabecera.

## El ciclo de vida de una salida de obra (resumen del flujo)

```mermaid
stateDiagram-v2
    [*] --> EnCumplimentacion
    EnCumplimentacion --> Cancelado: Cancelar
    EnCumplimentacion --> Solicitado: Solicitar
    Solicitado --> Cancelado: Rechazar
    EnCumplimentacion --> Sirviendo: el almacenero sirve
    Solicitado --> Sirviendo: el almacenero sirve
    Sirviendo --> Cerrado: Cerrar / Servir (todo)
```

| Estado | Qué significa | Qué se puede hacer |
|---|---|---|
| **DSO: En cumplimentación** | Preparándose; no ha salido nada del almacén. | Cambiar la cabecera y las líneas, *Solicitar*, *Cancelar*. El almacenero, además, servir. |
| **DSO: Solicitado** | Enviada al almacén. | El almacenero: cambiar líneas pendientes, servir (todo, una línea o parte), *Rechazar*. |
| **DSO: Sirviendo** | Ya ha salido algo. | El almacenero: añadir y servir líneas pendientes, *Servir* lo pendiente, anular salidas, devolver y anular sobrantes, *Cerrar*. |
| **DSO: Cerrado** | Terminada. | Sólo consulta e impresión. |
| **DSO: Cancelado** | No se sirvió. | Sólo consulta. |

**El almacenero** es quien tiene el permiso `CARACTERISTICA: Almacenero` (se lo da un rol de su puesto o un permiso directo del
puesto). Sin él, los iconos de servir, parcial, anular y devolver se ven desactivados, y si se intenta el sistema explica por qué.

## La cabecera

- **Almacén**: de dónde sale el material (fija el centro gestor).
- **Expediente**: a qué obra va. Ha de estar en una etapa en la que se le puedan asociar presupuestos o en ejecución, y ser de la
  misma sociedad que el almacén.
- **Solicitado el**: cuándo se pide. Puede quedar vacía mientras se cumplimenta; al solicitarla (*DSO: Solicitar*) o al empezar a servirla, si no tiene, se pone la de hoy. No puede ser anterior o igual al último cierre contable de la sociedad del almacén ni posterior a *Entregarla el*.
- **Entregarla el**: para cuándo se necesita (puede quedar vacía: las líneas se piden entonces para hoy).
- **Solicitado**, **Servido**, **Devuelto**, **Pendiente** y **Valor en obra**: cifras calculadas de las líneas y los sobrantes.

## ¿Cómo hago...?

### ...para pedir material para una obra (por ejemplo, 3 sacos de cemento y 3 cajas de ladrillos)?

1. **Crear**: almacén, expediente y nombre. *Solicitado el* y *Entregarla el* pueden quedar vacías.
2. En el **Detalle** añada una línea por material: unitario (sólo **materiales**, es decir, unitarios cuya naturaleza es de la clase *Material*; los servicios no se pueden pedir), cantidad y **Entregar el** (se propone la de la cabecera; no puede ser
   anterior a hoy). Al guardarla se muestra el **Stock** del material en el almacén a esa fecha: si es menor que lo pedido, el almacén
   no podrá servirlo sin una compra previa.
3. Cuando termine, transite con **DSO: Solicitar**: la salida pasa a *Solicitado* y queda en manos del almacenero.

### ...para servirla entera? (almacenero)

Opción **Servir** del menú de la edición: sale todo lo pendiente (cada línea a su fecha de entrega, u hoy si es posterior) y la salida
queda **cerrada**. Si no hay stock suficiente de algún material no se sirve nada: use la entrega parcial de esa línea.

### ...para servir una línea o parte de ella? (almacenero)

- Icono **Servir** de la línea: sale toda la cantidad pedida.
- Icono **Parcial**: abre la *Entrega parcial* con el almacén, el expediente, la fecha, el **stock disponible** a esa fecha y la
  cantidad que se puede servir. Si sirve menos de lo pedido, lo que falta queda en una línea nueva pendiente.

La primera vez que se sirve algo la salida pasa a **Sirviendo** (desde *En cumplimentación* o desde *Solicitado*).

### ...para deshacer una salida? (almacenero)

Icono **Anular** de la línea servida: borra su salida del almacén y la línea vuelve a estar pendiente. No se puede si tiene sobrantes,
si hay un cierre contable en la fecha de salida o después, o si su preasiento está contabilizado.

### ...para devolver lo que sobra en la obra? (almacenero)

Icono **Devolver** de la línea servida: indique la fecha (por defecto la de salida) y la cantidad (por defecto lo que queda en la obra).
Se registra en **Sobrantes** y el material vuelve a entrar en el almacén al precio de salida de la línea.

Para deshacerlo, icono **Anular** del sobrante (sólo si no hay un cierre contable en la fecha de devolución o después).

### ...para imprimirla?

**Imprimir seleccionado**: documento con el almacén de origen y el expediente de destino, las líneas con su fecha de salida y su
precio de salida y, si los hay, los sobrantes con su fecha de devolución. Se anexa a los archivos de la salida.

## Ten en cuenta

- El precio de salida no se indica: lo pone el sistema al servir (precio medio del almacén) y se muestra siempre bloqueado.
- Si hay un cierre contable posterior a la fecha de un movimiento o su preasiento está contabilizado, no se deja modificarlo: haga
  una nueva salida de obra o un documento de devolución de obra.
- Una salida **cerrada** no se puede borrar ni modificar (ni sus líneas, salidas o sobrantes).
- En el expediente, el apartado **Entregas de almacén** muestra lo servido a su obra, y suma en sus gastos.
