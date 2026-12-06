# Flujo del negocio 'Preasientos' para el tipo 'ALM: Almacén'

Un preasiento es el asiento contable que genera un documento (aquí, un **movimiento de almacén**) antes de pasar a la contabilidad. Queda pendiente hasta que el cierre contable de la sociedad lo contabiliza. El estado inicial del tipo es **SPR: Pendiente**.

Los cinco tipos de preasiento (*GAS: Pagos*, *GAS: Recibidas*, *ING: Emitidas*, *ING: Cobros* y *ALM: Almacén*) comparten el mismo flujo de estados.

## Qué movimientos generan un preasiento de almacén

Sólo si la sociedad usa preasientos de almacén (y no es autónomo). En todos, el unitario del movimiento ha de ser un **material**
(naturaleza de la clase *Material*): los apuntes de existencias, al debe o al haber, son siempre de un material, y si no lo es el
preasiento no se genera y se explica por qué.

| Movimiento | Debe | Haber |
|---|---|---|
| Entrada de compra (recepción de un pedido) | Existencias (3xx) o, si el almacén usa la variación de existencias, compras (60x) / gasto de la naturaleza | Albaranes pendientes de factura del proveedor (4009) |
| Devolución de compra | Albaranes pendientes (4009) | Existencias (3xx) o, con variación de existencias, devoluciones de compras (608) / gasto de la naturaleza |
| Venta de material | Variación de existencias (61x) | Existencias (3xx) |
| Devolución de venta | Existencias (3xx) | Variación de existencias (61x) |
| **Salida a obra** (servir una línea de una salida de obra) | Cuenta de **consumo** del tipo del expediente (si no la tiene, la de gasto de la naturaleza del material) | Existencias (3xx) |
| **Sobrante** que vuelve de la obra | Existencias (3xx) | Cuenta de consumo del tipo del expediente (o gasto de la naturaleza) |
| Stock inicial, regularización, ajuste de precio | Existencias / variación según el signo | Variación / existencias |

Salvo las compras y sus devoluciones, **ninguno se preasienta** si el almacén usa la variación de existencias: sus
existencias se cuadran en el cierre contable. El referenciado del preasiento es el movimiento de almacén.

Casi todas las transiciones son **del sistema**: las aplican el cierre contable y los propios documentos, no se ejecutan a mano. Las marcadas **(inactiva)** están definidas pero dadas de baja.

## Flujo

```mermaid
stateDiagram-v2
    [*] --> Pendiente: lo genera el documento
    Pendiente --> Contabilizado: Contabilizar
    Pendiente --> Cancelado: Cancelar / No contabilizar (inactiva)
    Contabilizado --> Pendiente: Descontabilizar
    Contabilizado --> Anulado: Anular (inactiva)
```

| Estado | Etapa | Observaciones |
|---|---|---|
| SPR: Pendiente | `SPR_Etapa_Pendiente` | Estado inicial. Lo genera el documento; aún no está en la contabilidad. |
| SPR: Contabilizado | `SPR_Etapa_Contabilizado` | Estado terminado: incluido en un cierre o lote contable ya traspasado. |
| SPR: Cancelado | `SPR_Etapa_Cancelado` | Estado final: el documento se canceló o el preasiento se regeneró. |
| SPR: Anulado | `SPR_Etapa_Anulado` | Estado final: anulación en contabilidad (hoy sin transición activa que llegue a él). |

## Transiciones

### SPR: Pendiente ---> SPR: Contabilizar --> SPR: Contabilizado  (sistema)
Se aplica al **ejecutar el cierre contable** (o crear el lote contable) de la sociedad, o al **activar los preasientos** de una sociedad cuyo documento tiene fecha contable anterior al último cierre.
- Solo contabiliza los preasientos pendientes del ejercicio y del periodo del cierre.
- Si el documento al que pertenece el preasiento está cancelado, el preasiento se cancela en lugar de contabilizarse.
- Al activar los preasientos de una sociedad con fecha contable anterior al último cierre, deja la traza «Contabilizado al activar los preasientos».

### SPR: Pendiente ---> SPR: Cancelar --> SPR: Cancelado  (sistema)
Se aplica cuando el documento origen **deja de necesitar el preasiento**: se cancela la entrega que originó el movimiento, se devuelve a pendiente, o se regenera el preasiento (el anterior queda cancelado y se crea otro).
- No deja si hay un **cierre contable en curso** para la sociedad ni si el preasiento ya pertenece a un periodo **cerrado**.
- Deja asunto y detalle indicando por qué se canceló (por ejemplo, «Se ha regenerado el preasiento desde la interface»).
- Un preasiento que no está pendiente no se puede cancelar ni regenerar; si está contabilizado, el mensaje indica cómo devolverlo a pendiente.

### SPR: Pendiente ---> SPR: No contabilizar --> SPR: Cancelado  (inactiva)
Estaba pensada para que un usuario descartara a mano un preasiento, indicando el **motivo de no contabilización**. Está dada de baja: no se puede aplicar.

### SPR: Contabilizado ---> SPR: Descontabilizar --> SPR: Pendiente  (sistema)
Se aplica al **anular el lote contable** donde estaba el preasiento o al **eliminar el cierre contable** correspondiente (solo se puede eliminar el último cierre de la sociedad, así que antes hay que eliminar los posteriores). También al crear un lote indicando que se descontabilice.

### SPR: Contabilizado ---> SPR: Anular --> SPR: Anulado  (inactiva)
Estaba pensada para anular un preasiento ya contabilizado. Está dada de baja: no se puede aplicar.

## Comportamiento común a todas las transiciones
- Cada transición queda anotada en el historial (hitos) del preasiento.
- Solo pueden aplicarla los usuarios con permiso sobre la transición.
- Un preasiento cuya fecha contable es anterior al último cierre de la sociedad se crea con la fecha del último cierre (salvo las facturas emitidas, que conservan su fecha de devengo).
- Además, pueden existir **acciones de transición** definidas por el parametrizador (se ven al pinchar la flecha en el visor de flujo del estado), que se ejecutan antes o después de las anteriores.
- Más detalle del proceso en el manual *Proceso de cierre contable*.
