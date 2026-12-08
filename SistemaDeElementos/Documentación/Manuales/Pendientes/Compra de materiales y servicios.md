# Compra: conciliación con las facturas recibidas

Sacado de `wwwroot/ayuda/manuales/Procesos/Proceso de compra de materiales y servicios.md` (no se muestra en la aplicación).

## 7. Lo que falta: conciliar con las facturas recibidas

### El problema de hoy

Una compra (en almacén o en obra) que luego se factura carga **el gasto dos veces**:

1. la entrega: *Debe gasto / Haber albaranes*;
2. la factura recibida: *Debe gasto + IVA / Haber proveedor*.

La cuenta de albaranes queda con saldo que nunca se cancela. En la obra del expediente pasa lo
mismo con los gastos del expediente si la factura también se imputa a él: cuenta la recepción y
cuenta la base imponible de la factura.

### Propuesta de conciliación

1. **Vincular la factura con lo recibido.** Al registrar la factura recibida, el usuario elige el
   proveedor y Se10 le muestra sus **entregas pendientes de facturar** (netas de devoluciones), de
   uno o varios pedidos. Marca las que cubre la factura.
2. **Comparar importes.** Por cada entrega conciliada se compara lo recibido (cantidad × precio −
   descuento) con lo facturado. Las diferencias de precio o cantidad se muestran antes de aceptar.
3. **Preasiento de la factura conciliada.** Para lo conciliado, la factura carga la cuenta de
   **albaranes** en lugar de la de gasto, porque el gasto ya se contabilizó en la entrega:

   | Debe | Haber |
   |---|---|
   | Albaranes pendientes de factura del proveedor (por lo recibido) | Proveedor (total factura) |
   | IVA soportado | |
   | Gasto de la naturaleza (diferencia de precio, si la factura es mayor) | |

   Si la factura es menor que lo recibido, la diferencia va al haber del gasto.
4. **Estado de la entrega.** Cada entrega pasa a *facturada*: ya no se puede cancelar ni devolver
   sin abonar la factura. El pedido podría cerrarse solo cuando todo lo entregado esté facturado.
5. **Devoluciones después de facturar.** Si se devuelve algo ya facturado, se espera el **abono**
   del proveedor y se concilia con la devolución, igual que la factura con la entrega.

### Piezas a construir

| Pieza | Estado |
|---|---|
| Vínculo entrega ↔ línea de factura recibida (tabla de conciliación) | **Por hacer** |
| Selector de entregas pendientes de facturar al registrar la factura | **Por hacer** |
| Importe pendiente de facturar por entrega, línea y pedido (columnas y filtros) | **Por hacer** |
| Preasiento de la factura recibida contra albaranes en lo conciliado | **Por hacer**: `ExtensorDePreasientos.Preasentar(FacturaRecDtm)` carga siempre el gasto |
| Impedir cancelar o devolver una entrega facturada | **Por hacer** |
| Abonos del proveedor conciliados con devoluciones | **Por hacer** |
| Informe del saldo de albaranes por proveedor (recibido y no facturado) | **Por hacer** |

### Puntos a decidir antes de programar

1. **Granularidad.** ¿Se concilia por entrega, por línea de pedido o por pedido completo? Por
   entrega es lo más exacto, porque cada entrega tiene su precio, descuento y preasiento.
2. **Gastos del expediente.** Las entregas en obra ya se preasientan igual que las de almacén, así
   que la conciliación contable es la misma en los dos casos. Falta decidir cómo evitar que en los
   gastos del expediente cuenten a la vez la recepción y la factura imputada.
3. **Tolerancia.** ¿A partir de qué diferencia entre lo recibido y lo facturado se bloquea la
   conciliación o se pide confirmación?
4. **Diferencias de precio y PMP.** Si la factura cambia el precio, ¿se ajusta el valor de la
   entrada en el almacén (y el PMP y los movimientos posteriores) o la diferencia va directamente a
   gasto?
5. **Facturas sin pedido.** ¿Se siguen permitiendo facturas recibidas sin pedido (como ahora) o se
   exige pedido para ciertos proveedores o naturalezas?
6. **Cierre automático.** ¿El pedido se cierra solo cuando todo lo entregado está facturado?
7. **Estado *PED: Devuelto*.** Hoy ninguna transición llega a él. ¿Se usa para el pedido devuelto
   por completo, se elimina, o se reutiliza como *facturado*?
8. **Asiento de la entrada en almacén: gasto o existencias.** Hoy la entrada de compra en un
   almacén va directamente a **gasto** (*Debe 6xx de la naturaleza / Haber 4009 albaranes*). Así,
   el material que sigue en el almacén se tendría que llevar a balance con la **variación de
   existencias** al cierre del ejercicio. La alternativa es llevar el almacén en **inventario
   permanente**, contra la cuenta de existencias (**311**):

   | Hecho | Debe | Haber | Importe |
   |---|---|---|---|
   | Entrada de compra en almacén | 311 Existencias | 4009 Albaranes pendientes de factura del proveedor | Neto de la entrega |
   | Devolución de una entrada en almacén | 4009 Albaranes pendientes de factura del proveedor | 311 Existencias | Neto de lo devuelto |
   | Salida del almacén por venta | 6xx Gasto de la naturaleza | 311 Existencias | Cantidad × PMP |
   | Factura al cliente de esa venta | 430 Clientes | 7xx Ventas (+ IVA repercutido) | Total de la factura |
   | Salida del almacén a la obra de un expediente (consumo) | 6xx Gasto de la naturaleza | 311 Existencias | Cantidad × PMP (además suma en los gastos del expediente) |
   | Entrega directa en obra (sin pasar por almacén) | 6xx Gasto de la naturaleza | 4009 Albaranes | Sin cambios: no hay existencias |

   Así el gasto se reconoce cuando el material **se vende o se consume**, no cuando entra, y el
   saldo de la 311 es en todo momento el valor del almacén a PMP. La conciliación con la factura
   recibida no cambia, porque sigue saldando la 4009.

   Si se elige esta opción, falta decidir y programar:
   - **De dónde sale la cuenta de existencias.** Puede ser una por naturaleza (como la de gasto),
     una por almacén o un parámetro por sociedad (311 + extensión).
   - **Preasentar las salidas.** Hoy solo se preasienta la devolución al proveedor; la salida por
     venta y el consumo a una obra no generan preasiento.
   - **Preasentar el resto de movimientos.** El stock inicial, el ajuste de precio y la
     regularización tienen el método vacío (`PreasentarStockInicial`, `PreasentarNuevoPrecioDeUnitario`,
     `PreasentarRegularizacion`). Con inventario permanente tienen que mover la 311: por ejemplo,
     una regularización de inventario carga o abona la 311 contra una cuenta de diferencias.
   - **Relación con el punto 4.** Si la factura cambia el precio de lo que sigue en el almacén, la
     diferencia iría a la 311 (y al PMP), y la de lo ya consumido o vendido, a gasto.
   - **Entradas ya contabilizadas a gasto.** Hay que decidir si se reclasifican de 6xx a 311 con
     un asiento de regularización por el stock valorado a la fecha del cambio, o si se empieza
     solo con las nuevas entradas.
