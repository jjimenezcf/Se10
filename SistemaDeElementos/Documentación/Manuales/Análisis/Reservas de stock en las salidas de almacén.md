# Reservas de stock en las salidas de almacén

Estado: **propuesta pendiente de decidir** (2026-12-11). No hay nada implementado.

## Problemática

En los documentos de salida de almacén (ventas DSA, salidas de obra DSO) la línea no mueve el almacén mientras está pendiente: el movimiento de salida se crea al servirla (venta en Servicio, salida de obra en Sirviendo). Desde que se pide hasta que se sirve, otro documento puede consumir el stock y el almacenero se queda sin material para servir lo que ya estaba pedido.

Se propuso crear un **movimiento de reserva** al añadir cada línea en la primera etapa, en la fecha prevista de envío, que no cambie ni la cantidad ni el precio del almacén, y anularlo al pasar a sirviendo o enviando.

## Por qué no un movimiento de reserva en ALMACEN_MOVIMIENTO

El stock de un almacén a una fecha es el `Stock`/`Valor` del último movimiento hasta esa fecha (`ExtensorDeAlmacenes.UltimoMovimientoHasta`), y cada movimiento arrastra el stock del anterior (`Barrer`, `CalcularInventarioDelMovimiento`). Una reserva guardada como movimiento:

- tendría que copiar el stock y el precio del anterior y recalcularse en cada barrido de una entrada o salida previa;
- habría que excluirla del inventario, del valor del inventario, del cierre contable y de los preasientos (existe la clase `Nulo`, pero es un punto más donde equivocarse);
- habría que mantenerla sincronizada al editar la cantidad o el material, borrar la línea, cambiar la fecha "Entregarla el" o el almacén de la cabecera, cancelar el documento o devolverlo a cumplimentación;
- necesitaría un segundo enganche en la línea, porque `IdMovimientoDeAlmacen` (ver `IMovimientoDeAlmacen`) ya apunta a la salida real.

## Propuesta: reserva calculada a partir de las líneas pendientes

Una línea pendiente es una línea con `IdMovimientoDeAlmacen == null` en un documento no cancelado. Esa línea ya es la reserva: tiene almacén, material, cantidad y fecha prevista. No hay nada que crear ni anular: al servirla deja de estar pendiente y la reserva desaparece sola.

No se ata a la etapa sino a que la línea esté pendiente: una salida de obra en Sirviendo con líneas sin servir sigue reservando lo que falta.

- `Reservado(contexto, idAlmacen, idUnitario, excluirDocumento)`: suma de las cantidades de las líneas pendientes de ventas y salidas de obra no canceladas de ese almacén y material, sin contar el documento que se edita.
- `Disponible = stock actual − Reservado`. Se usa el stock actual, no el de la fecha prevista, para que una reserva con fecha posterior también proteja el material frente a una salida anterior.

No cambia ni la cantidad ni el precio del almacén, no requiere migraciones ni tablas nuevas.

## Plan de implementación

1. **Cálculo** en `ExtensorDeAlmacenes`: `Reservado` y `Disponible` como arriba.
2. **Líneas de venta y de salida de obra** (DTO y TS): junto al Stock, mostrar Reservado y Disponible.
3. **Validación al añadir o editar una línea pendiente**: si la cantidad supera lo disponible, avisar o bloquear (por decidir).
4. **Al solicitar** (paso a Solicitado / Solicitud): la misma comprobación para todo el documento.
5. **Consulta de inventario**: columnas Reservado y Disponible y acceso a los documentos que reservan el material.
6. **Pruebas**: dos salidas del mismo material donde la segunda no cabe en lo disponible.
7. **Devoluciones a proveedor**: hoy generan la salida al instante, no necesitan reserva. Si se les añade una etapa previa entran implementando lo mismo.

Si más adelante se necesitan reservas con entidad propia (reservar sin documento, con caducidad), se haría una tabla `ALMACEN_RESERVA` aparte, nunca dentro de los movimientos.

## Decisiones pendientes

- Si falta disponible: ¿aviso o bloqueo?
- Al servir: ¿se respetan las reservas de otros documentos con fecha anterior (prioridad por fecha) o basta con que haya stock?
- Reserva calculada (propuesta) o tabla de reservas propia.
