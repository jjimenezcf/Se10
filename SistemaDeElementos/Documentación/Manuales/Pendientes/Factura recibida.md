# Factura recibida: pendientes

Sacado de `wwwroot/ayuda/manuales/Procesos/Proceso de una factura recibida.md` (no se muestra en la aplicación).

## 9. Lo que falta o conviene revisar

| Pieza | Estado |
|---|---|
| Altas a mano, por XML, con IA (visor y lotes) y por correo | Hecho |
| Aprobación, contabilidad y preasiento de gasto | Hecho |
| Pagos directos con justificante y su preasiento | Hecho |
| Remesa de pagos SEPA pain.001: generar, presentar, pagar, anular, cerrar | Hecho |
| **Conciliación con pedidos y entregas** | **Por hacer**: ver *Proceso de compra de materiales y servicios*, sección 7 |
| Preasiento de los pagos por remesa | Hecho: cada pago se preasienta al darse por pagado en la remesa, o al anular su anulación. El preasiento se anula al retroceder el pago de la remesa o al anular el pago. Los pagos remesados anteriores a este cambio no tienen preasiento: se generan con *Generar preasiento* |
| Pago de remesa con pagos ya pagados | Hecho: se saltan los ya pagados o anulados y se pagan los demás |
| Trabajo diario de remesas de pago | Hecho: ya no deja la transacción abierta. Una remesa que se paga en una ejecución se cierra en una ejecución posterior |
| Días de transferencia del pago directo | **Revisar.** `AntesDePagar` toma los días con `enumParametrosDeRemesasFae.REM_DiasDeEsperaDeCargo` sobre el negocio de pagos (2 por defecto). Parece un parámetro prestado de las remesas de cobro |
| Lectura de devoluciones del banco | Manual: no se leen ficheros de rechazo de transferencias |
| **Anulación de un pago ya contabilizado** | **Por hacer, ver 9.1.** Hoy da error si su preasiento está contabilizado, y solo se puede seguir anulando el lote contable o eliminando su cierre |

### 9.1. Por hacer: anulación de pagos ya contabilizados

**Objetivo.** Poder dar marcha atrás a un pago cuyo preasiento ya está contabilizado, de forma que la
factura vuelva a estar pendiente de pago y la cuenta del banco cuadre con el banco.

**Situación actual.** Si el preasiento del pago está contabilizado, no se puede anular ni retroceder
el pago: da error. El preasiento contabilizado no se puede cancelar.

**Qué se hará.** En ese caso, se creará un **registro de pago anulado** asociado a la factura.

| Momento | Qué pasa |
|---|---|
| Al crear el registro | Se genera en ese momento su preasiento, un **contraasiento** del pago (*Debe banco / Haber proveedor*). La factura vuelve a tener ese importe pendiente y pasa a **FAR: Pdt. de pago** |
| Con su preasiento sin contabilizar | Se puede eliminar el registro. Su preasiento se cancela y la factura vuelve a darse por **pagada** |
| Con su preasiento contabilizado | El registro ya no se puede eliminar |

El pago original no cambia: sigue pagado y con su preasiento contabilizado.

Si el pago no está contabilizado, nada cambia: se anula o retrocede y se cancela su preasiento.

**Por confirmar antes de empezar**

- **Cómo se crea el registro:** automáticamente al anular el pago, o con una opción propia.
- **Qué pagos cubre:** los de remesa y también los directos, que al reabrirse dan el mismo error.
- **Retroceder el pago de una remesa:** hoy, si un solo preasiento está contabilizado, no se retrocede
  ninguno. Hay que decidir si se crea un registro por cada pago contabilizado o si se siguen anulando
  uno a uno.
- **Cómo se vuelve a pagar la factura:** con un pago nuevo, o de otra forma.
- **Fecha del contraasiento:** se propone la de la anulación. Si es anterior al último cierre, tomaría
  la fecha de ese cierre, como los demás preasientos nuevos.
