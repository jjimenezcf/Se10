# Proceso de compra de materiales y servicios

Guía del circuito completo desde que alguien de la empresa necesita material o un servicio hasta
que se concilia lo recibido con la factura del proveedor. Describe lo que **hace hoy Se10**. La
conciliación con las facturas recibidas todavía no está disponible.

## 1. Visión general

```
EMPLEADO ──► PEDIDO ──► PROVEEDOR ──► ENTREGAS ──┬──► ALMACÉN (materiales) ─────────────────┐
             (PED: En cumplimentación)           │                                           ├──► PREASIENTO DE GASTO ──────────┐
                                                 └──► OBRA DEL EXPEDIENTE (mat. y servicios) ┘    Debe: gasto de la naturaleza  │
                                                                                                  Haber: albaranes proveedor    ├──► CONCILIACIÓN CON
                                                                                                                                │    LA FACTURA RECIBIDA
                                     DEVOLUCIONES ──► (del almacén o de la obra) ───────────────► PREASIENTO AL REVÉS ──────────┘    (no disponible)
                                     (deshacen parte de una entrega)                              Debe: albaranes proveedor
                                                                                                  Haber: gasto de la naturaleza
```

Cada entrega genera su preasiento de gasto, tanto en un almacén como en la obra de un expediente.
Lo que entra en un almacén sale después a la obra de un expediente con una **salida de obra**: ver *Proceso de salida de material a obra*.
Para deshacerla hay dos caminos:

- **Cancelar la entrega**, si fue un error y su preasiento aún **no está contabilizado**: se borra
  la entrega y se cancela su preasiento, como si no hubiera existido.
- **Devolver** lo recibido al proveedor (o cuando la entrega ya no se puede cancelar porque su
  preasiento está contabilizado): la devolución genera **su propio preasiento**, igual que el de
  la entrega pero con debe y haber intercambiados, por el importe devuelto. El de la entrega no se
  toca.

```mermaid
flowchart LR
    E[Empleado] --> P[Pedido<br/>PED: En cumplimentación]
    P -- Solicitar: pdf al proveedor --> S[PED: Solicitado]
    S -- entrega --> R[PED: En recepción]
    R -- entrega en almacén --> A[Entrada de compra]
    R -- entrega en obra --> O[Gasto del expediente]
    A -- preasiento --> G[(Debe: gasto de la naturaleza<br/>Haber: albaranes del proveedor)]
    O -- preasiento --> G
    R -- devolución en almacén --> D[Salida por devolución]
    R -- devolución en obra --> DO[Devolución de la obra]
    D -- preasiento --> GI[(Debe: albaranes del proveedor<br/>Haber: gasto de la naturaleza)]
    DO -- preasiento --> GI
    R -- Cerrar --> C[PED: Cerrado]
    G -. no disponible .-> F[Factura recibida<br/>conciliación]
    GI -. no disponible .-> F
```

## 2. Documentos que intervienen

| Documento | Negocio en Se10 | Qué recoge | Lo crea |
|---|---|---|---|
| Pedido | `Pedido` (`PedidoDtm`) | Proveedor, contacto, destino (almacén o expediente), contrato, fechas (pedir, entregar, recibido, cerrado) | El empleado que necesita la compra |
| Línea de pedido | `LineaDeUnPedidoDtm` | Unitario o partida alzada, concepto, cantidad, precio y descuento. También admite líneas de comentario | El empleado, en la edición del pedido |
| Entrega | `RecepcionDeLineaDtm` | Lo que el proveedor entrega de una línea: fecha, cantidad, precio, descuento y destino (almacén **o** obra del expediente) | Quien gestiona el pedido, al recibir la mercancía o el servicio |
| Devolución | `DevolucionDeEntregaDtm` | Lo que se devuelve de una entrega: fecha, cantidad y motivo | Quien gestiona el pedido |
| Movimiento de almacén | Entrada de compra / salida por devolución de compra | Stock y valor que entra o sale del almacén | El sistema, al entregar o devolver en un almacén |
| Preasiento | `PreasientoDtm` del negocio de almacén o de pedidos | Asiento de gasto contra la cuenta de albaranes del proveedor | El sistema, al crear el movimiento de almacén o al registrar la entrega o devolución en obra |
| Factura recibida | `FacturaRecibida` (`FacturaRecDtm`) | La factura del proveedor | Administración. **Hoy no está vinculada al pedido** |

**¿A dónde puede ir una entrega?** Lo decide el destino de la cabecera, que se puede cambiar en
cada entrega:

| Destino | Qué admite | Qué genera |
|---|---|---|
| **Almacén** | Solo materiales del catálogo (unitarios de naturaleza `Material`, no partidas alzadas). El almacén ha de estar activo | Entrada de compra, stock y valor al precio neto, y el **preasiento de gasto** |
| **Obra del expediente** | Cualquier clase: materiales, mano de obra, servicios, partidas alzadas. El expediente no puede estar terminado ni cancelado | Suma en los **gastos del expediente** (apartado *Recepciones de pedido*) y genera el **preasiento de gasto** |

Si el pedido va a un almacén, al solicitarlo se valida que todas sus líneas (salvo los comentarios)
sean materiales del catálogo. El almacén y el expediente han de ser de la misma sociedad que el
pedido.

## 3. El proceso paso a paso

### Paso 1. El empleado cumplimenta el pedido

- Se da de alta el pedido: **proveedor**, contacto, **destino de las entregas** (almacén o
  expediente) y, si procede, el contrato o expediente al que se imputa.
- Se añaden las líneas: unitario (o partida alzada), concepto, cantidad, precio y descuento.
- Estado: **PED: En cumplimentación**. Las líneas solo se pueden modificar en esta etapa.
- *Fecha de pedir* (`PedidoEl`) es, mientras se cumplimenta, la **fecha planificada** para
  solicitarlo. Un trabajo diario del sistema (a la 1 de la mañana) solicita automáticamente los
  pedidos con importe cuya fecha ha llegado (transición del sistema *Enviar a proveedor*).
- Desde aquí se puede **Cancelar** (PED: Cancelado), indicando el motivo.
- Para repetir un pedido se puede usar **Copiar pedido**. Copia la cabecera y las líneas en un
  pedido nuevo en cumplimentación, sin fechas, archivo, entregas ni devoluciones.

> La etapa de **aprobación** (PED: En aprobación, con *Aprobar*, *Enviar al proveedor* y *Devolver
> a cumplimentación*) está definida pero desactivada: hoy el pedido pasa directamente de
> cumplimentación a solicitado.

### Paso 2. Solicitar: el pedido se envía al proveedor

- Con la transición **Solicitar** el pedido pasa a **PED: Solicitado**.
- Al solicitar se valida que tenga destino de las entregas y que, si va a un almacén, solo lleve
  materiales del catálogo. Si el proveedor está de baja, se avisa.
- *Fecha de pedir* pasa a ser hoy, y el sistema genera el **pdf del pedido**, lo anexa y lo envía al
  proveedor.
- Si hay que corregir algo, **Devolver a cumplimentación** lo devuelve a la etapa inicial. El pdf
  emitido se renombra como antiguo y queda anexado como constancia.

### Paso 3. Recibir: las entregas

El proveedor puede entregar todo de una vez o en varias entregas. Cada entrega de una línea es un
registro en el grid de **Entregas** del pedido.

Si la entrega va a un **almacén** sólo la registra (o la cancela) el **almacenero**, quien tiene la característica
`CARACTERISTICA: Almacenero`: meter material en el almacén es su función. Las entregas a la obra de un expediente no la necesitan.

| Acción | Qué hace |
|---|---|
| **Recepcionar línea** | Registra una entrega de la línea con la cantidad, precio, descuento, fecha y destino que se indiquen |
| **Recibida** (tick verde en la línea) | Entrega lo **pendiente** de la línea, con fecha de hoy |
| **Dar por entregado** | Entrega lo pendiente de **todas** las líneas, en la fecha indicada |
| **Dar por recibido** | Desde solicitado, cierra el pedido y entrega lo pendiente de todas las líneas |

Reglas:

- La **primera entrega** pasa el pedido de solicitado a **PED: En recepción** (transición del
  sistema *Recibir una línea*) y anota esa fecha como *Recibido el* de la cabecera.
- Las modales proponen la **fecha de hoy**. Una fecha anterior movería los movimientos de almacén
  posteriores, que pueden estar ya contabilizados.
- La fecha no puede ser posterior a hoy ni anterior a la creación del pedido ni a su fecha de pedir.
- **Nunca se entrega más de lo pedido.** *Pendiente = pedido − (recibido − devuelto)*: lo
  devuelto puede volver a entregarse.
- Solo registra o cancela entregas **quien gestiona el pedido**.
- En el grid de líneas se ve, por cada línea, lo entregado, lo devuelto y lo **pendiente**.

Si la entrega es en un **almacén**, se crea la **entrada de compra**. Esta entrada:

- suma el stock al precio neto de descuento;
- recalcula el PMP;
- genera el preasiento (paso 5);
- recalcula los movimientos posteriores del mismo material y almacén.

Si la entrega es en la **obra de un expediente**, no hay movimiento de almacén. El importe neto
se suma a los **gastos del expediente**, la entrega se ve en el apartado **Recepciones de pedido**
de su edición y genera su propio preasiento de gasto (paso 5).

### Paso 4. Devolver al proveedor

Desde el grid de entregas se puede **devolver** parte o toda una entrega. Las devoluciones se ven en
el grid de **Devoluciones** del pedido.

Devolver al proveedor lo que entró en un almacén (o cancelar esa devolución) también es cosa del **almacenero**.

- Se puede devolver con el pedido **en recepción o cerrado**, y solo lo hace quien gestiona el pedido.
- Una entrega admite varias devoluciones, pero entre todas no pueden superar lo entregado.
- El **motivo** es obligatorio.
- La **fecha** de la devolución ha de estar entre *máx.(fecha de la entrega, último cierre
  contable de la sociedad)* y hoy.
- Lo devuelto se valora al precio y descuento **de la entrega**.
- Si la entrega fue a un **almacén**, se crea una **salida por devolución de compra** que saca el
  stock y genera el preasiento al revés (paso 5). El almacén ha de estar activo.
- Si fue a la **obra del expediente**, lo devuelto se descuenta de sus gastos y genera el
  preasiento al revés (paso 5).
- Lo devuelto vuelve a quedar pendiente de entregar en la línea.
- **Imprimir** (pie del grid de devoluciones) genera el pdf con todas las devoluciones del pedido.
  Se anexa a sus archivos como *Devolucion-[referencia]-[nº].pdf*, para enviarlo al proveedor.

### Paso 5. Contabilidad: el preasiento de gasto

Cada entrega y cada devolución genera un **preasiento**. Equivale a registrar la factura **sin
impuestos**:

- **En un almacén**, lo genera su movimiento de almacén. Es del negocio de **almacén** y se fecha
  en la fecha del movimiento.
- **En la obra de un expediente**, lo genera la propia entrega o devolución, que guarda el
  preasiento (`IdPreasiento`). Es del negocio de **pedidos**: su referenciado es el pedido, y en el
  grid de preasientos el origen aparece como *PE: [pedido]: línea n, entrega (o devolución) del
  [fecha]*. Se fecha en la fecha de la entrega o de la devolución.

El asiento es el mismo en los dos casos:

| Hecho | Debe | Haber | Importe |
|---|---|---|---|
| Entrega | Cuenta de **gasto** de la naturaleza de la línea | **Albaranes pendientes de factura** del proveedor (`CTA_Cuenta_De_Albaran`, por defecto `400900`, + código contable del proveedor con 4 dígitos) | Cantidad × precio − % descuento |
| Devolución de esa entrega | Albaranes pendientes de factura del proveedor | Cuenta de gasto de la naturaleza | Cantidad devuelta × precio − % descuento de la entrega |

Requisitos:

- El proveedor ha de tener **código contable**.
- La naturaleza de la línea ha de tener **cuenta de gasto**.
- Ha de estar parametrizado en `SPR_Negocio_Origen` el tipo de preasiento de cada negocio: el de
  almacén (*ALM: Almacén*) y el de pedidos (*PED: Pedidos*), con su código de diario.
- La sociedad ha de generar los preasientos de ese negocio. Se marca en la información contable
  de la sociedad (*Preasientos de almacén* y *Preasientos de pedidos*, parámetros
  `SPR_Generar_Preasiento_De_Almacen` y `SPR_Generar_Preasiento_De_Pedido`). Por defecto no se
  generan. En sociedades de autónomos no se preasienta.
- Al marcar *Preasientos de pedidos* en una sociedad, la **activación de preasientos** genera los
  de las entregas y devoluciones en obra que ya estaban registradas, con su fecha.

El preasiento sigue el circuito habitual: pendiente → **lote contable** → contabilizado. **Una vez
contabilizado ya no se puede cancelar** la entrega o la devolución que lo generó.

Así, la cuenta de albaranes del proveedor acumula en el haber **lo recibido y aún no facturado**.
Esa cuenta es la que se saldará al conciliar con la factura (paso 7).

### Paso 6. Cerrar el pedido

- **Cerrar** pasa el pedido de en recepción a **PED: Cerrado**, con fecha de cierre de hoy. Las
  fechas se corrigen con *Modificar cabecera*.
- **Reabrir** lo devuelve a en recepción.
- **Devolver al proveedor** pasa el pedido de en recepción a solicitado. Antes hay que cancelar
  todas sus entregas, porque en solicitado no puede haber nada entregado.

### Paso 7. Conciliación con la factura recibida (no disponible)

Es el paso que cierra el circuito. Hoy la factura recibida se registra y preasienta por su cuenta,
sin saber de qué pedido ni de qué entregas viene. La conciliación todavía no está disponible.

## 4. Marcha atrás

| Situación | Cómo | Condiciones |
|---|---|---|
| Entrega equivocada | **Cancelar entrega** (grid de entregas) | Pedido en recepción, sin devoluciones de esa entrega, almacén activo y preasiento **sin contabilizar**. Se borra la entrada, se anula el preasiento y se recalculan los movimientos posteriores. En obra se cancela el preasiento de la entrega. Queda una traza en el pedido |
| Devolución equivocada | **Cancelar devolución** (grid de devoluciones) | Almacén activo y preasiento de la salida sin contabilizar; en obra, preasiento de la devolución sin contabilizar. Se borra la salida o se cancela el preasiento, y queda una traza |
| Pedido solicitado con errores | *Devolver a cumplimentación* | Sin entregas |
| Pedido en recepción que vuelve a solicitado | *Devolver al proveedor* | Cancelar antes todas las entregas |
| Pedido cerrado por error | *Reabrir* | — |
| El pedido ya no hace falta | *Cancelar* | Solo en cumplimentación |

Para **cambiar** una entrega o devolución no se modifica: se cancela y se vuelve a registrar.

## 5. Estados del pedido

```mermaid
stateDiagram-v2
    [*] --> EnCumplimentacion
    EnCumplimentacion --> Solicitado: Solicitar / Enviar a proveedor (sistema, fecha planificada)
    EnCumplimentacion --> Cancelado: Cancelar
    Solicitado --> EnCumplimentacion: Devolver a cumplimentación
    Solicitado --> EnRecepcion: Poner en recepción / Recibir una línea (sistema)
    Solicitado --> Cerrado: Dar por recibido (sistema)
    EnRecepcion --> Cerrado: Cerrar
    EnRecepcion --> Solicitado: Devolver al proveedor
    Cerrado --> EnRecepcion: Reabrir
```

| Etapa | Estado | Qué se puede hacer |
|---|---|---|
| `PED_Etapa_De_Cumplimentacion` | PED: En cumplimentación | Editar cabecera y líneas, solicitar, cancelar, copiar |
| `PED_Etapa_De_Aprobacion` | PED: En aprobación | (desactivada) |
| `PED_Etapa_De_Solicitud` | PED: Solicitado | Recepcionar (pasa a recepción), dar por recibido, devolver a cumplimentación |
| `PED_Etapa_De_Recepcion` | PED: En recepción | Entregar, cancelar entregas, devolver, cerrar |
| `PED_Etapa_Cerrado` | PED: Cerrado | Devolver entregas, reabrir |
| `PED_Etapa_Devuelto` | PED: Devuelto | Definido como terminado, pero hoy ninguna transición llega a él |
| `PED_Etapa_Cancelado` | PED: Cancelado | Solo consulta |

## 6. Resumen contable

| Hecho | Debe | Haber | Importe |
|---|---|---|---|
| Entrega en almacén | Gasto de la naturaleza | Albaranes pendientes de factura del proveedor | Neto de la entrega |
| Devolución de una entrega en almacén | Albaranes pendientes de factura del proveedor | Gasto de la naturaleza | Neto de lo devuelto |
| Entrega en obra de expediente | Gasto de la naturaleza | Albaranes pendientes de factura del proveedor | Neto de la entrega (además suma en los gastos del expediente) |
| Devolución de una entrega en obra | Albaranes pendientes de factura del proveedor | Gasto de la naturaleza | Neto de lo devuelto (además resta de los gastos del expediente) |
| Factura recibida (hoy) | Gasto de la naturaleza de cada línea + IVA soportado | Proveedor | Total de la factura |
| Factura recibida (todavía no disponible) | Albaranes pendientes de factura + IVA soportado (+ diferencias) | Proveedor | Total de la factura |
