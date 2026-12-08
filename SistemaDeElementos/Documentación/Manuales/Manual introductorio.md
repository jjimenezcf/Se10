# Manual introductorio de SE10

> Primera versión. Este documento se irá ampliando con capturas, ejemplos de uso y detalle por módulo a medida que avancemos.

## 1. Qué es SE10

SE10 no es una aplicación de gestión "cerrada" para un sector concreto: es un **motor de gestión de negocio parametrizable**. Todos los módulos verticales del sistema (tareas, expedientes, facturas, contratos, pleitos, pedidos, presupuestos, partes de trabajo, remesas, registros de entrada/salida...) están construidos sobre un mismo esqueleto genérico:

- **Tipos** de elemento configurables por negocio (p. ej. tipos de tarea, tipos de factura, tipos de contrato).
- **Estados y transiciones** configurables por negocio, con historial de hitos (cuándo entró cada elemento en cada estado, quién hizo la transición, cuánto tiempo permaneció).
- **Centros gestores** y **sociedades**, para repartir la actividad entre distintas unidades de negocio o empresas del grupo.
- **Etapas**, un concepto de conveniencia por encima del estado bruto, pensado para que un usuario de negocio pregunte "¿qué está pagado?" sin tener que conocer el identificador interno del estado.

Esto es lo que hace que el mismo sistema sirva, sin tocar código, para una asesoría, una constructora, una guardería o un despacho jurídico: lo que cambia entre implantaciones es la **parametrización** (tipos, estados, transiciones, plantillas, permisos), no el motor.

La definición de todo esto se gestiona desde **Configuración → Negocios**, donde se declaran los negocios del sistema (`enumNegocio`) y las acciones que se disparan al relacionar dos elementos entre sí.

## 2. Interfaz homogénea

Cada negocio parametrizable expone siempre el mismo patrón de menús y de pantallas, lo que reduce drásticamente la curva de aprendizaje al pasar de un módulo a otro:

- **Configuración del negocio**: Estados, Transiciones, Tipos, e inicialización de maestros.
- **Gestión del negocio**: un grid de datos con filtros, exportación, y un formulario de alta/edición con el mismo lenguaje visual en todos los módulos (Ventas, Gastos, Logística, Jurídico, Administración, Contabilidad...).
- Los mismos conceptos transversales aparecen siempre en el mismo sitio: archivador documental asociado, circuito documental, direcciones, historial de estados, permisos.

Esta homogeneidad es la que permite que un usuario que ya sabe manejar "Facturas emitidas" entienda de inmediato cómo se gestionan "Pedidos" o "Pleitos": el esqueleto es idéntico, solo cambian los campos propios de cada negocio.

Más detalle: [El mantenimiento](../../wwwroot/ayuda/manuales/Crud_1_Mantenimiento.md) · [La creación](../../wwwroot/ayuda/manuales/Crud_2_Creacion.md) · [La edición](../../wwwroot/ayuda/manuales/Crud_3_Edicion.md) · [Cómo escribir en los filtros](../../wwwroot/ayuda/manuales/Crud_4_Filtro.md) · [Panel de control](../../wwwroot/ayuda/manuales/Entorno/Home/PanelDeControl.md)

## 3. Mapa de módulos

### Configuración
Administración del propio sistema: negocios (tipos, estados, transiciones, parámetros y acciones), usuarios, puestos de trabajo, roles y
permisos, menús, vistas, variables, agendas, certificados, correos, trabajos sometidos e inicializadores de base de datos y maestros. Se
explica en [Configuración: negocios, seguridad y entorno](#13-configuración-negocios-seguridad-y-entorno).

### Maestros
Datos base compartidos por el resto de módulos: **terceros** (personas, sociedades, interlocutores, clientes, proveedores,
trabajadores, bancos), **centros gestores** de cada sociedad, maestros **jurídicos** (juzgados, abogados, procuradores) y el
**callejero** normalizado en que se apoya toda dirección del sistema. Se explica en
[Maestros: terceros, callejero y maestros técnicos](#14-maestros-terceros-callejero-y-maestros-técnicos).

### Módulo Mt (Maestros técnicos)
Unidades de medida, naturalezas contables y unitarios (el catálogo de materiales y servicios que usan presupuestos, partes, pedidos,
almacenes y facturas). Se explica en [Maestros técnicos](#143-maestros-técnicos).

### Sistema Documental
El gestor documental transversal: **archivadores** con sus carpetas, donde cuelgan los documentos de cualquier elemento, y **circuitos
documentales** que reutilizan otros negocios (fichadas, actividades formativas, estimación directa, lotes contables). Se explica en
[Sistema documental: archivadores y circuitos](#12-sistema-documental-archivadores-y-circuitos).

### Módulo Contable
Plan de cuentas, IVA soportado y repercutido, IRPF, **preasientos** que generan los documentos, **cierres contables** con sus lotes para
el programa de contabilidad y estimación directa. Se explica en
[Contabilidad: preasientos, cierres y lotes contables](#7-contabilidad-preasientos-cierres-y-lotes-contables).

### Gestión Administrativa
El núcleo de gestión "de propósito general": **expedientes**, **tareas** y **registro de entrada/salida**. Se explica en
[Gestión administrativa: expedientes, tareas y registro](#8-gestión-administrativa-expedientes-tareas-y-registro).

### Módulo RRHH
Trabajadores y **fichadas** (la jornada de cada trabajador). Se explica en [RRHH: trabajadores y fichadas](#10-rrhh-trabajadores-y-fichadas).

### Módulo de Guarderías
Un ejemplo de cómo el motor genérico se adapta a un sector distinto: aulas, cursos, infantes, matrículas (contratos de una clase
propia) y la declaración del modelo 233 a la AEAT. Se explica en
[Guarderías: aulas, cursos, infantes, matrículas y modelo 233](#11-guarderías-aulas-cursos-infantes-matrículas-y-modelo-233).

### Módulo Jurídico
Contratos de compra y venta (con su motor de fechas y prórrogas), pleitos y procedimientos judiciales. Se explica en
[Jurídico: contratos, pleitos y procedimientos](#9-jurídico-contratos-pleitos-y-procedimientos).

### Módulo de Ventas
Presupuestos, partes de trabajo, planificaciones de venta, facturas emitidas (comunicadas a la AEAT con **Veri*Factu**), cobros y
remesas de cobro. Se explica en
[Ventas: presupuestos, partes de trabajo, facturas y cobros](#6-ventas-presupuestos-partes-de-trabajo-facturas-y-cobros).

### Módulo de Gastos
Facturas recibidas, pagos y remesas de pago: desde que llega la factura del proveedor hasta que se paga y se contabiliza. Se explica en
detalle en la sección [Gastos: facturas recibidas, pagos y remesas](#5-gastos-facturas-recibidas-pagos-y-remesas).

### Módulo de Logística
Compras, almacenes, ventas de material y obra: todo lo que entra y sale de un almacén queda registrado y valorado, y se preasienta. Se
explica en detalle en la sección [Logística: almacenes, compras, ventas y obra](#4-logística-almacenes-compras-ventas-y-obra).

## 4. Logística: almacenes, compras, ventas y obra

La logística de SE10 gira en torno a una idea: **ninguna existencia se toca a mano**. Cada entrada o salida de material la genera una
operación de negocio (una compra, una venta, una salida a obra, un recuento...) y queda como un **movimiento de almacén** con su cantidad,
su precio, el stock resultante y su valor. Los negocios de logística usan el mismo esqueleto que el resto (tipos, estados, transiciones,
etapas, centros gestores, archivador, hitos), así que se manejan igual que cualquier otro módulo.

### 4.1 Almacenes y valoración

- Cada **almacén** pertenece a un centro gestor (y por tanto a una sociedad) y tiene su **cuenta de existencias**. Pasa por *Abierto*,
  *En inventario* (mientras se recuenta, rechaza los movimientos normales), *Cerrado* (se puede reabrir) y *Cancelado*.
- Se guardan **materiales**: unitarios de los maestros técnicos cuya naturaleza es de la clase *Material*. Los servicios no entran en el
  almacén, y las pantallas y el servidor lo impiden.
- Todo se valora a **precio medio ponderado**. Cada movimiento recalcula el stock y el valor, y un movimiento con fecha pasada
  **re-barre** los posteriores para que el histórico siga cuadrado.
- **Inventario a fecha**: existencias, precio medio y valor de cada material en un almacén en cualquier día. Desde ahí se vende material
  directamente, se saca material a una obra o se **prepara un recuento** (un Excel que se rellena y se importa).
- **Regularizaciones**: inventario inicial, recuentos (cuadran el stock con lo contado) y ajustes de precio.

Más detalle: [Almacenes](../../wwwroot/ayuda/manuales/Logistica/Almacenes/CrudAlmacenes.md) · [Inventario](../../wwwroot/ayuda/manuales/Logistica/Inventario/CrudInventario.md) · [Regularizaciones](../../wwwroot/ayuda/manuales/Logistica/Regularizaciones/CrudRegularizaciones.md)

### 4.2 Contabilidad del almacén

- Cada movimiento genera su **preasiento** contra las cuentas del almacén, que después se contabiliza en lotes.
- Cada almacén elige su modelo contable:
  - **Sin variación de existencias**: cada movimiento va directo a la cuenta de existencias (grupo 3).
  - **Con variación de existencias**: las compras van a la cuenta de compras (60x), las devoluciones a la 608, y en cada **cierre
    contable** se cuadran las existencias contra la cuenta de variación (61x).
- El **cierre contable** de una sociedad bloquea los movimientos y documentos anteriores o iguales a su fecha. Lo que haya que
  corregir después se hace con un documento nuevo (una devolución, una regularización), nunca tocando el pasado.

Más detalle: [Preasientos](../../wwwroot/ayuda/manuales/Contabilidad/Preasientos/CrudPreasientos.md) · [Cierres contables](../../wwwroot/ayuda/manuales/Contabilidad/CierresContables/CrudCierresContables.md)

### 4.3 Compras: pedidos a proveedor

El **pedido** se cumplimenta y se solicita al proveedor (se genera y envía su pdf). Después se registran:

- las **entregas**, que entran en un almacén o van directamente a la obra de un expediente;
- las **devoluciones** al proveedor.

Al terminar, el pedido se cierra. Las entregas valoran el almacén al precio de compra y alimentan el precio medio.

Más detalle: [Pedidos](../../wwwroot/ayuda/manuales/Logistica/Pedidos/CrudPedidos.md) · [Proceso de compra de materiales y servicios](An%C3%A1lisis/Proceso%20de%20compra%20de%20materiales%20y%20servicios.md)

### 4.4 Ventas de material

- El **documento de venta** recoge lo que se vende a un cliente desde un almacén. Se prepara en *Solicitado*, al **servirlo** sale del
  almacén (una salida por línea, al precio medio) y al **facturarlo** se crea la **prefactura** al cliente, que sigue el circuito de
  facturas emitidas (Veri*Factu incluido).
- Al crear una línea se puede marcar *Dar por servido* y *Dar por prefacturado* para hacerlo todo en un paso. Lo servido se puede
  corregir antes de facturar, y si la prefactura se anula el documento vuelve a servido.
- **Devoluciones de venta**: lo que el cliente devuelve vuelve al almacén al aceptarla, y la factura se regulariza (rectificativa o
  prefactura de sustitución). Una factura no se emite mientras tenga devoluciones pendientes.

Más detalle: [Ventas de material](../../wwwroot/ayuda/manuales/Logistica/Ventas/CrudVentas.md) · [Devoluciones de venta](../../wwwroot/ayuda/manuales/Logistica/DevolucionesDeVenta/CrudDevolucionesDeVenta.md) · [Proceso de venta de materiales y servicios](An%C3%A1lisis/Proceso%20de%20venta%20de%20materiales%20y%20servicios.md)

### 4.5 Obra: salidas y devoluciones

Pensado para empresas que consumen material propio en las obras de sus expedientes (construcción, reformas, instalaciones):

- **Salida de obra**: quien necesita el material la cumplimenta, también desde el móvil, y la **solicita al almacén**. El
  **almacenero** la sirve de una vez, línea a línea o en **entregas parciales**, cada una a su fecha. Lo que sobra en la obra vuelve como
  **sobrante**. Al crear una línea, los checks *Dar por solicitado*, *Dar por servido* y *Cerrar documento* permiten hacerlo todo de una
  vez. Cerrar una salida y reabrirla cerrada es también cosa del almacenero.
- **Devolución de obra**: el material vuelve de la obra al almacén, sea cual sea su origen (salidas de almacén o compras directas a la
  obra), al **precio medio del material en la obra**. Igual que en la salida, el check *Cerrar documento* de la línea la recibe y la
  cierra de una vez, y el almacenero puede reabrirla.
- El **expediente** muestra lo que ha recibido su obra, lo devuelto y lo que queda en obra con su importe, que suma en sus **gastos**.
  Así el coste real de la obra está siempre al día.
- Las cabeceras muestran lo solicitado, servido, devuelto y pendiente **en euros**.

Más detalle: [Salidas de obra](../../wwwroot/ayuda/manuales/Logistica/SalidasDeObra/CrudSalidasDeObra.md) · [Devoluciones de obra](../../wwwroot/ayuda/manuales/Logistica/DevolucionesDeObra/CrudDevolucionesDeObra.md) · [Proceso de salida de material a obra](An%C3%A1lisis/Proceso%20de%20salida%20de%20material%20a%20obra.md)

### 4.6 El almacenero

Mover stock es una responsabilidad. Sólo quien tiene la característica **`CARACTERISTICA: Almacenero`** (y gestiona el almacén) sirve
las salidas de obra y recibe las devoluciones, las cierra y las reabre, anula movimientos y hace regularizaciones. El resto de usuarios
prepara y solicita, y el sistema les explica por qué no pueden hacer lo demás.

### 4.7 Consultas

- **Movimientos de almacén**: todas las entradas y salidas, con la operación que las generó y su preasiento.
- Desde la ficha de cada almacén se abren su inventario, sus movimientos, sus compras, sus ventas y sus recuentos con el almacén ya
  filtrado.
- Cada pantalla tiene su manual (el **?** del pie) y la IA puede contestar preguntas sobre los datos de logística como en cualquier
  otro negocio.

Más detalle: [Movimientos de almacén](../../wwwroot/ayuda/manuales/Logistica/MovimientosDeAlmacen/CrudMovimientosDeAlmacen.md) · [Inventario](../../wwwroot/ayuda/manuales/Logistica/Inventario/CrudInventario.md)

## 5. Gastos: facturas recibidas, pagos y remesas

El módulo de Gastos cubre el camino completo de una factura de proveedor: **entra**, se **revisa y aprueba**, se **contabiliza** y se
**paga**, directamente o en bloque con una remesa bancaria. Como el resto de negocios, cada paso es una transición con sus
comprobaciones, queda en el historial de la factura y lo aplica sólo quien tiene permiso para ello.

### 5.1 Facturas recibidas: cómo entran

Una factura puede entrar de varias maneras, y siempre llega a **cumplimentación** para revisarla:

- **A mano**: proveedor, datos de la factura y líneas, con su naturaleza de gasto, IVA e IRPF. Si se marca el pago al contado, se
  indica la cuenta o la tarjeta con que se pagó.
- **Importando la eFactura** del proveedor (**Facturae** 3.2/3.2.1/3.2.2 o **UBL**). Del mismo XML se puede dar de alta el proveedor.
- **Leída con IA**: se sube un zip de facturas en pdf o imagen y la IA extrae proveedor, NIF, importes, líneas, IVA, IRPF y forma de
  pago, cuadrando los totales. También pueden llegar **desde el correo**: el sistema lee el buzón e incorpora los adjuntos.
- **Copiando** otra factura o una plantilla (para gastos que se repiten), o como **rectificativa** de una ya recibida.

Cada factura lleva su **archivo** (el pdf del proveedor) en el sistema documental, y se puede **imputar** a un **expediente** (el gasto
suma en el coste de la obra o del asunto) o a un **contrato de compra** (avance de lo facturado y lo pagado).

Más detalle: [Facturas recibidas](../../wwwroot/ayuda/manuales/Gastos/FacturasRec/CrudFacturasRec.md) · [Proceso de una factura recibida](An%C3%A1lisis/Proceso%20de%20una%20factura%20recibida.md)

### 5.2 El ciclo de la factura

| Estado | Qué significa |
|---|---|
| **En cumplimentación** | Recién entrada: es el único estado en que se modifica todo. |
| **En aprobación** | La revisa el responsable. |
| **En contabilidad** | Se indica la fecha contable. |
| **Pendiente de pago** | Contabilizada, con su preasiento de gasto. Se crean y realizan los pagos. |
| **Pagada** | No queda nada por pagar; la factura se archiva. |
| **Devuelta** / **Anulada** | Definitivas: si procede, se crea otra. |

- Para avanzar, la factura ha de estar **bien formada**: CIF del proveedor válido, líneas y totales que cuadran con la cabecera, el
  archivo anexo y, en una rectificativa, la factura que rectifica. Para ir a contabilidad, además, cada línea necesita su **naturaleza**.
- Al **contabilizar** se genera el **preasiento de gasto**: el gasto de cada naturaleza y el IVA soportado al debe, y el proveedor y
  el IRPF retenido al haber (también la inversión del sujeto pasivo). El sistema decide la clase de una rectificativa (por diferencias
  o por sustitución).
- Para corregir una factura ya contabilizada se devuelve paso a paso (al devolverla a contabilidad se cancela su preasiento), o se
  usan *Cambiar datos* o *Cambiar proveedor* si el cambio es menor.

### 5.3 Pagos

Un **pago** es la salida de dinero que salda una factura, total o parcialmente. Se crea desde la propia factura y puede ser:

- **de contado**, con cuenta o tarjeta, pagado en el momento;
- **por transferencia**, con la cuenta deudora y la del acreedor (se propone la suya);
- **por remesa**: se pagará en bloque con una remesa bancaria.

Al **pagar** se exige el **justificante de pago** anexo, se genera el preasiento del pago y, cuando los pagos cubren el total, la factura
pasa sola a **pagada**. Para pagarla de una vez sin crear pagos uno a uno está *Saldada*. Un pago realizado se puede **reabrir**: se
anula su preasiento y la factura vuelve a pendiente de pago.

Con el mismo negocio se gestionan los **abonos** a clientes (devoluciones por facturas emitidas rectificativas), con un flujo más corto.

Más detalle: [Pagos](../../wwwroot/ayuda/manuales/Gastos/Pagos/CrudPagos.md)

### 5.4 Remesas de pago (SEPA)

Para pagar muchas facturas con una sola transferencia:

1. Se crean los pagos de clase **remesa**.
2. Se crea la **remesa** con la cuenta de pago y se le **incluyen los pagos** pendientes de la sociedad.
3. Se **genera** el fichero **SEPA pain.001**, que queda anexo a la remesa, y se presenta al banco.
4. Llegada la fecha de pago, se **cierra**: los pagos quedan pagados y las facturas saldadas pasan a pagadas.

La fecha de pago crea un **evento en la agenda** de la sociedad. Si el banco no ejecuta algún pago, se **anula** ese pago y su factura
vuelve a pendiente de pago. Un interventor puede adelantar o retroceder el pago de la remesa.

Más detalle: [Remesas de pago](../../wwwroot/ayuda/manuales/Gastos/RemesasPag/CrudRemesasPag.md) · [Pagos de una remesa](../../wwwroot/ayuda/manuales/Gastos/PagosDeUnaRemesa/CrudPagosDeUnaRemesa.md)

### 5.5 Contabilidad, control y consultas

- Facturas y pagos generan sus **preasientos**, que se agrupan en **lotes contables** y se exportan al sistema contable de la
  sociedad. Las facturas también alimentan la **estimación directa**.
- La circulación de las facturas se puede apoyar en un **circuito documental** de aprobación.
- Desde los grids se ven los **totales** de las facturas o pagos seleccionados, y se filtra por proveedor, importes, fechas de
  vencimiento o de pago, expediente, contrato, remesa o lote contable.
- Como en cualquier negocio, la IA contesta en lenguaje natural ("facturas pendientes de pago de este proveedor", "lo que hay que
  pagar la semana que viene").

## 6. Ventas: presupuestos, partes de trabajo, facturas y cobros

Ventas recorre el camino de un servicio o una venta a un cliente: se **ofrece** (presupuesto), se **hace** (parte de trabajo), se
**factura** (factura emitida, comunicada a la AEAT) y se **cobra**, directamente o con una remesa de domiciliación. Cada pieza puede
nacer de la anterior, de un contrato o de un expediente, y cada una deja rastro en las demás.

### 6.1 Presupuestos

El **presupuesto** es la oferta al cliente: sus líneas pueden ser **unitarios** del catálogo, partidas **libres** o **partidas
alzadas**, con cantidad, precio, descuento e IVA (el precio puede incluir el IVA). Se elabora, se envía, se acepta o se rechaza y, una
vez aceptado, se ejecuta con **partes de trabajo** y se **factura**. Puede pertenecer a un expediente como presupuesto o como
**valoración**, y se puede copiar de otro presupuesto o de una plantilla.

Más detalle: [Presupuestos](../../wwwroot/ayuda/manuales/Presupuesto/Presupuestos/CrudPresupuestos.md)

### 6.2 Partes de trabajo y asignaciones

- El **parte de trabajo** recoge un servicio que hay que prestar: qué se hace (sus **líneas**) y quién lo hace y cuándo (sus
  **asignaciones** a trabajadores, con lo planificado y lo realizado).
- Pasa de *Pendiente* a *Realizado* (con líneas y con sus tareas terminadas) y se factura con su **propia prefactura** o como
  **línea de otra factura**. Si la prefactura se anula, el parte vuelve a realizado.
- Puede venir de un presupuesto, de un contrato o de una planificación de venta. Al realizarlo se actualiza el **avance del contrato**.
- Las **asignaciones** organizan el trabajo del día de cada trabajador y se dan por realizadas una a una o en bloque. Se anotan en una
  **agenda**.

Más detalle: [Partes de trabajo](../../wwwroot/ayuda/manuales/Venta/PartesTr/CrudPartesDeTrabajo.md) · [Asignaciones](../../wwwroot/ayuda/manuales/Venta/AsignacionesDePtr/CrudAsignacionesPtr.md)

### 6.3 Ventas periódicas: planificador y planificaciones

A un **contrato de venta** se le define un **planificador de ventas**: qué se hace o se factura (sus líneas), cada cuánto y entre qué
fechas. El planificador genera las **planificaciones de venta**, una por ejecución prevista, y cada una, al llegar su fecha (o a
demanda), genera su **parte de trabajo** o su **prefactura**. Un trabajo diario ejecuta las planificaciones vencidas, así que las
cuotas mensuales o los servicios periódicos de un contrato salen solos.

Más detalle: [Planificador de ventas](../../wwwroot/ayuda/manuales/Juridico/PlanificadorDeVentas/CrudPlanificadorDeVentas.md) · [Planificaciones de venta](../../wwwroot/ayuda/manuales/Venta/PlanificacionesDeVenta/CrudPlanificacionesDeVenta.md)

### 6.4 Facturas emitidas

| Estado | Qué significa |
|---|---|
| **Prefactura** | Borrador sin número: el único estado en que se modifica. |
| **Emitida** | Con número correlativo de su serie, firmada, con su preasiento y comunicada a la AEAT. |
| **Prcl. cobrada** / **Cobrada** | Con cobros parciales / saldada. |
| **Vencida** / **Reclamada** | Pasó el vencimiento sin cobrarse; se puede reclamar al cliente o darla por **no cobrable**. |
| **Remesada** / **Devuelta** | Incluida en una remesa de cobro / el cliente devolvió el recibo. |
| **Rectificada** / **Abonada** / **Cancelada** | La sustituyó una rectificativa / rectificativa abonada / prefactura anulada. |

- Una factura se crea **a mano**, **copiando** otra, o **generándola** desde partes de trabajo, contratos, presupuestos, documentos de
  venta de material (Logística) o tareas facturables (*Facturar tareas*).
- Al **emitir** se valida todo (IVA, IRPF, dirección fiscal, requisitos del SII...), se asigna el número, se calcula el vencimiento y
  la **huella**, se genera el **preasiento** de ingreso y se **firma** (XAdES). El vencimiento queda en la **agenda**.
- La comunicación con Hacienda (**Veri*Factu** y SII) se explica en la sección
  [Facturación electrónica y relación con Hacienda](#16-facturación-electrónica-y-relación-con-hacienda). Desde Ventas se puede
  además consultar directamente en la AEAT lo que tiene registrado de cada sociedad para compararlo con la aplicación.
- Un trabajo diario pasa a **vencidas** las facturas impagadas y les crea un **archivador de reclamación**.
- Para corregir una factura emitida se usa una **rectificativa**. Sólo la última de su serie, sin cobros y sin comunicar, puede volver
  a prefactura.

Más detalle: [Facturas emitidas](../../wwwroot/ayuda/manuales/Venta/FacturasEmt/CrudFacturasEmt.md) · [Consultar en la AEAT](../../wwwroot/ayuda/manuales/Venta/FacturasEmt/CrudFacturasAeat.md) · [Proceso de una factura emitida](An%C3%A1lisis/Proceso%20de%20una%20factura%20emitida.md)

### 6.5 Cobros y remesas de cobro

Los **cobros** saldan la factura total o parcialmente y generan su preasiento. Para cobrar por domiciliación:

1. Se crea la **remesa de cobro** y se le **incluyen las facturas** emitidas.
2. Se **genera** el fichero **SEPA pain.008**, que queda anexo a la remesa con su **fecha de cargo**.
3. Se **presenta** al banco. Los recibos que el cliente devuelve se registran como **devoluciones** y su factura pasa a *Devuelta*.
4. Pasado el plazo en que el cliente aún puede devolver cargos, la remesa se **cierra**.

Más detalle: [Remesas de cobro](../../wwwroot/ayuda/manuales/Venta/RemesasFae/CrudRemesasFae.md) · [Facturas de una remesa](../../wwwroot/ayuda/manuales/Venta/FacturasEmtDeUnaRemesa/CrudFacturasEmtDeUnaRemesa.md)

### 6.6 Consultas

Cada documento enlaza con los demás: del presupuesto a sus partes y facturas, del parte a su factura, de la factura a su contrato,
expediente, cobros y remesa. El **avance del contrato** suma lo realizado, lo facturado y lo cobrado, y el **expediente** muestra los
ingresos del asunto. Como en todo el sistema, la IA contesta preguntas como "facturas vencidas de este cliente" o "lo facturado este
trimestre por centro gestor".

## 7. Contabilidad: preasientos, cierres y lotes contables

SE10 no sustituye al programa de contabilidad: **prepara** los asientos de todo lo que pasa en la gestión y los **traspasa** al
programa contable de cada sociedad (NCS o ContaSol), sin que nadie tenga que volver a teclearlos.

### 7.1 Maestros contables

- **Plan de cuentas**: código y descripción de cada cuenta. Las usan las naturalezas (gasto e ingreso), los almacenes, los IVA, los
  IRPF, los bancos y los terceros.
- **IVA repercutido** (el que se cobra: clase, porcentaje, exención y su motivo fiscal) e **IVA soportado** (el que se paga), cada uno
  con su cuenta.
- **IRPF**: tipos de retención con su porcentaje y su cuenta.

Más detalle: [Cuentas](../../wwwroot/ayuda/manuales/Contabilidad/Cuentas/CrudCuentas.md) · [IVA repercutido](../../wwwroot/ayuda/manuales/Contabilidad/IvasRepercutido/CrudIvasRepercutido.md) · [IVA soportado](../../wwwroot/ayuda/manuales/Contabilidad/IvasSoportado/CrudIvasSoportado.md) · [IRPF](../../wwwroot/ayuda/manuales/Contabilidad/Irpfs/CrudIrpfs.md)

### 7.2 Preasientos

Un **preasiento** es el asiento contable que genera un documento antes de pasar a la contabilidad. Hay cinco tipos:

| Tipo | Lo genera |
|---|---|
| **GAS: Recibidas** | La factura recibida, al contabilizarla. |
| **GAS: Pagos** | El pago de una factura recibida. |
| **ING: Emitidas** | La factura emitida, al emitirla. |
| **ING: Cobros** | El cobro de una factura emitida. |
| **ALM: Almacén** | Cada movimiento de almacén (y el cuadre de existencias del cierre). |

Los preasientos se generan y se cancelan solos con sus documentos (si una factura vuelve atrás, su preasiento se anula). Quedan
**pendientes** hasta que un cierre los **contabiliza**.

Más detalle: [Preasientos](../../wwwroot/ayuda/manuales/Contabilidad/Preasientos/CrudPreasientos.md)

### 7.3 Cierres contables y lotes

- El **cierre contable** de una sociedad traspasa los preasientos pendientes hasta una fecha: genera el **lote contable** (el
  fichero para el programa de contabilidad) y deja la sociedad **cerrada hasta esa fecha**. Se ejecuta como trabajo en segundo plano.
- Lo anterior a la fecha de cierre ya **no se puede modificar**: ni los preasientos ni los documentos que los generaron. Lo que haya
  que corregir se hace con un documento nuevo.
- En los almacenes con variación de existencias, el cierre añade el **preasiento de cuadre** (ver
  [Contabilidad del almacén](#42-contabilidad-del-almacén)).
- Sólo se puede deshacer el **último cierre**: su lote se anula y sus preasientos vuelven a pendientes.

Más detalle: [Cierres contables](../../wwwroot/ayuda/manuales/Contabilidad/CierresContables/CrudCierresContables.md) · [Lotes contables](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudLotesContables.md) · [Proceso de cierre contable](An%C3%A1lisis/Proceso%20de%20cierre%20contable.md) · [Exportación de preasientos a NCS y ContaSol](../Preasientos/Manual%20de%20exportaci%C3%B3n%20de%20preasientos.md)

### 7.4 Estimación directa

Para las sociedades de un **autónomo**, el **lote de estimación directa** agrupa las facturas emitidas, las recibidas y los pagos de un
ejercicio para su declaración.

Más detalle: [Estimaciones directas](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudEstimacionesDirectas.md)

## 8. Gestión administrativa: expedientes, tareas y registro

Es el núcleo "de propósito general" de SE10: con expedientes, tareas y registros de entrada/salida se organiza el trabajo de
cualquier oficina, y el resto de módulos se cuelga de ellos.

### 8.1 Expedientes

Un **expediente** agrupa todo lo relacionado con un **asunto** de un solicitante: presupuestos y valoraciones, contratos, tareas,
registros de entrada/salida, facturas recibidas y emitidas, apuntes de gastos e ingresos, entregas de pedidos y el **material servido
desde los almacenes** a su obra. Su **resumen económico** muestra lo presupuestado, los gastos, los ingresos, lo pagado y lo cobrado,
así que el coste y el margen del asunto están siempre al día.

Cada **tipo** de expediente tiene su propio flujo, y con el mismo negocio se cubren sectores muy distintos:

| Tipo | Para qué sirve |
|---|---|
| **Venta** / **Compra** | Una solicitud de un cliente que acaba en contratos de venta, o una necesidad que acaba en contratos de compra. |
| **Obra** | Presupuestos, tareas, gastos y material de una obra. |
| **Reparación de vehículos** | Un vehículo desde que llega al taller hasta que se recoge y se paga. |
| **Actividades formativas** | Una formación de la organización, con sus participantes. |
| **Procedimiento civil** / **Jurídico** | Asuntos jurídicos, con sus datos judiciales. |
| **Contabilización**, **Facturación**, **Renta**, **Impuestos** | Servicios de asesoría a un cliente; al crearlos se crean sus archivadores del año. |
| **Sprint** | Tareas evolutivas y correctivas planificadas y valoradas de una vez. |

Más detalle: [Expedientes](../../wwwroot/ayuda/manuales/Administracion/Expedientes/CrudExpedientes.md) · [Actividades](../../wwwroot/ayuda/manuales/Administracion/Expedientes/CrudActividades.md)

### 8.2 Tareas

Una **tarea** es un trabajo a realizar: se **asigna** a un responsable, se **planifica** (cuándo iniciarla y terminarla), se
**inicia**, se puede **parar**, se **resuelve** y otro la **valida**. Puede pertenecer a un expediente o a un presupuesto, venir de un
registro de entrada, **encadenarse** con otras (una antes o después de otra) e incluirse en una factura si es facturable. Los tipos de
tarea definen flujos distintos: tareas planificadas, soporte, correctivos, evolutivos, resolución de registros...

Más detalle: [Tareas](../../wwwroot/ayuda/manuales/Administracion/Tareas/CrudTareas.md)

### 8.3 Registro de entrada/salida

El **registro de entrada** recoge las peticiones que llegan a la organización. Un administrativo **asigna** cada entrada al servicio
que ha de resolverla; al hacerlo se crea una **tarea de resolución** y el puesto de ese servicio recibe permiso para consultarla. El
registro **avanza solo** a medida que se mueve su tarea, hasta que se responde y se cierra. Las entradas pueden llegar desde el
**correo**: un mensaje se archiva como registro con sus adjuntos.

Más detalle: [Registro de entrada/salida](../../wwwroot/ayuda/manuales/Administracion/RegistrosEs/CrudRegistrosEs.md)

## 9. Jurídico: contratos, pleitos y procedimientos

### 9.1 Contratos

Un **contrato** recoge un acuerdo con un **cliente** (venta de servicios) o con un **proveedor** (compra), con sus fechas, su importe,
adendas, bloqueos, prórrogas, avales y la información jurídica.

- El trabajo **Motor de contrato** lo mueve solo según sus fechas: lo **inicia** al llegar su fecha de inicio y, al llegar la de fin,
  lo **finaliza**, lo deja **pendiente de prorrogar** o lo **renueva tácitamente**. Avisa por correo a los responsables y de los
  **avales** vencidos.
- A los de **venta** se les definen **planificadores de ventas** (ver [Ventas periódicas](#63-ventas-periódicas-planificador-y-planificaciones)),
  y se pueden dividir en **lotes**, cada uno con su vigencia y los precios de coste y venta acordados de sus unitarios.
- A los de **compra** se les **imputan facturas recibidas**.
- El **avance** del contrato acumula lo realizado, lo facturado y lo cobrado, y un trabajo avisa a los responsables según evoluciona.

Más detalle: [Contratos](../../wwwroot/ayuda/manuales/Juridico/Contratos/CrudContratos.md) · [Lotes de un contrato](../../wwwroot/ayuda/manuales/Juridico/LotesDeUnContrato/CrudLotes.md) · [Unitarios de un lote](../../wwwroot/ayuda/manuales/Juridico/UnitariosDeUnLote/CrudUnitariosDeUnLote.md) · [Planificador de ventas](../../wwwroot/ayuda/manuales/Juridico/PlanificadorDeVentas/CrudPlanificadorDeVentas.md)

### 9.2 Pleitos y procedimientos judiciales

- El **pleito** recoge un procedimiento judicial: quién lo solicita, el responsable interno, la parte contraria (abogado y procurador
  contrarios) y el **juzgado**. Lleva además la **deuda** que se reclama (lo abonado y lo pendiente), la **minuta** y sus registros de
  entrada/salida.
- Los **expedientes jurídicos** (procedimiento civil, jurídico) llevan sus datos judiciales y agrupan todo lo demás del asunto.
- Juzgados, clases de juzgado, abogados y procuradores son maestros compartidos (ver [Maestros](#14-maestros-terceros-callejero-y-maestros-técnicos)),
  y los juzgados se pueden **importar** del catálogo judicial.

Más detalle: [Pleitos](../../wwwroot/ayuda/manuales/Juridico/Pleitos/CrudPleitos.md) · [Juzgados](../../wwwroot/ayuda/manuales/Terceros/Juzgados/CrudJuzgados.md) · [Clases de juzgado](../../wwwroot/ayuda/manuales/Terceros/ClasesDeJuzgado/CrudClasesDeJuzgado.md) · [Abogados](../../wwwroot/ayuda/manuales/Terceros/Abogados/CrudAbogados.md) · [Procuradores](../../wwwroot/ayuda/manuales/Terceros/Procuradores/CrudProcuradores.md)

## 10. RRHH: trabajadores y fichadas

- El **trabajador** es una persona de la organización que **realiza trabajos**: se le asignan partes de trabajo, ficha su jornada y se
  le pueden hacer pagos. Tiene su centro gestor, su **usuario** de la aplicación y su cuenta contable.
- La **fichada** registra la jornada: se abre al fichar la **entrada** y se cierra al fichar la **salida**. Un trabajo diario cierra
  las que se quedaron abiertas (ocho horas después de la entrada, sin pasar de la hora de cierre configurada), y una fichada cerrada se
  puede reabrir para corregirla.

Más detalle: [Trabajadores](../../wwwroot/ayuda/manuales/Terceros/Trabajadores/CrudTrabajadores.md) · [Fichadas](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudFichadas.md)

## 11. Guarderías: aulas, cursos, infantes, matrículas y modelo 233

Es el ejemplo más claro de cómo el motor genérico se adapta a otro sector sin código nuevo para lo común:

- Las **aulas** pertenecen a un centro gestor, y en ellas se imparten los **cursos**.
- Un **curso** agrupa a los niños de una **edad**, con su **profesor titular** y los puestos que lo consultan y lo gestionan.
- Cada **infante** guarda sus datos, su fotografía, su madre y su padre, las direcciones de los familiares y su **curso asignado**
  (se cambia de curso desde el propio niño).
- La **matrícula** de cada niño se gestiona como un **contrato** de una clase propia, con sus fechas, su importe y su avance.
- El **modelo 233** (declaración informativa de gastos en guarderías) se **genera** cada enero para el ejercicio anterior a partir de
  las facturas emitidas a los padres: un trabajo en segundo plano calcula los gastos y los meses de cada niño y deja el fichero listo
  para importar en la sede de la AEAT. Una vez presentado se le asocian el **CSV** y el **justificante**, y ya no se puede regenerar.
  La **autorización** de cada guardería como centro de educación infantil, que va en el fichero, se define en **Autorizaciones
  Modelo 233** (la mantiene un administrador parametrizador; el resto la consulta).

Más detalle: [Autorizaciones Modelo 233](../../wwwroot/ayuda/manuales/Guarderias/AutorizacionesModelo233/CrudAutorizacionesModelo233.md) ·
[Aulas](../../wwwroot/ayuda/manuales/Guarderias/AulasDeGuarderia/CrudAulasDeGuarderia.md) ·
[Cursos](../../wwwroot/ayuda/manuales/Guarderias/CursosDeGuarderia/CrudCursosDeGuarderia.md) ·
[Infantes](../../wwwroot/ayuda/manuales/Guarderias/Infantes/CrudInfantes.md) ·
[Infantes de un curso](../../wwwroot/ayuda/manuales/Guarderias/InfantesDeUnCurso/CrudInfantesDeUnCurso.md) ·
[Matrículas (contratos)](../../wwwroot/ayuda/manuales/Juridico/Contratos/CrudContratos.md) ·
[Modelo 233](../../wwwroot/ayuda/manuales/Guarderias/Modelo233/CrudModelo233.md)

## 12. Sistema documental: archivadores y circuitos

### 12.1 Archivadores

Un **archivador** es un contenedor de documentos organizado en **carpetas**. Lo tienen muchos elementos (expedientes, facturas,
almacenes...), y algunos se crean solos: el archivador de reclamación de una factura vencida, o los archivadores anuales de un
expediente de asesoría. Desde el archivador:

- se suben y se descargan sus archivos, y se **importan** o **exportan** en bloque (un zip con sus carpetas);
- se **crean facturas recibidas con IA** a partir de sus documentos;
- se abre el **visor de archivos**, que hace **OCR**, **resume** el documento o **contesta preguntas** sobre él con la IA.

Más detalle: [Archivadores](../../wwwroot/ayuda/manuales/SistemaDocumental/Archivadores/CrudArchivadores.md) · [Carpetas](../../wwwroot/ayuda/manuales/SistemaDocumental/Carpetas/CrudCarpetas.md)

### 12.2 Circuitos documentales

Un **circuito documental** agrupa documentos que siguen un mismo recorrido, y es la pieza que reutilizan otros negocios:

| Tipo | Para qué |
|---|---|
| **General** | Circuitos genéricos, con sus preasientos asociados. |
| **Actividad formativa** | Una formación con sus inscritos y voluntarios. |
| **Fichada** | La jornada de un trabajador (ver [RRHH](#10-rrhh-trabajadores-y-fichadas)). |
| **Estimación directa** | Las facturas y pagos de un ejercicio de un autónomo. |
| **Lote contable** | Los preasientos que se envían a la contabilidad. |

Más detalle: [Circuitos documentales](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudCircuitosDoc.md) · [Actividades formativas](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudActividadesFormativas.md) · [Fichadas](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudFichadas.md) · [Estimaciones directas](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudEstimacionesDirectas.md) · [Lotes contables](../../wwwroot/ayuda/manuales/SistemaDocumental/CircuitosDoc/CrudLotesContables.md)

## 13. Configuración: negocios, seguridad y entorno

Lo que en otras aplicaciones exige un desarrollo, en SE10 se configura desde pantallas.

### 13.1 Negocios

- **Negocios**: cada tipo de elemento que gestiona la aplicación, con su icono, sus permisos de administración, gestión y consulta, y si
  usa seguridad o centro gestor.
- **Tipos**, **estados** (con su orden y si son iniciales, finales o de cancelación) y **transiciones** (con su permiso, si piden un
  motivo, si las aplica el sistema o el usuario).
- **Parámetros del negocio**: las **etapas**, plazos, validaciones, tipos usados por el sistema, prompts de la IA...
- **Acciones de transición**: acciones del sistema (un método, un procedimiento almacenado, un bloque SQL o un programa) que se
  ejecutan antes o después de transitar, sin tocar el código del negocio.
- **Plantillas de exportación** y **auditoría** de los cambios de cada elemento (qué cambió, quién y cuándo).
- Desde el **panel de control** (la página de inicio) se ve una tarjeta por negocio con cuántos elementos hay en cada tipo y estado,
  y desde ella se crea, se consulta la ayuda del proceso o se pregunta a la IA.

Más detalle: [Negocios](../../wwwroot/ayuda/manuales/Negocio/Negocio/CrudDeNegocios.md) · [Estados](../../wwwroot/ayuda/manuales/Negocio/Estados/CrudDeEstados.md) · [Transiciones](../../wwwroot/ayuda/manuales/Negocio/Transiciones/CrudDeTransiciones.md) · [Parámetros del negocio](../../wwwroot/ayuda/manuales/Negocio/ParametrosDeNegocio/CrudDeParametrosDeNegocio.md) · [Acciones](../../wwwroot/ayuda/manuales/Entorno/Acciones/CrudDeAcciones.md) · [Acciones de relación](../../wwwroot/ayuda/manuales/Negocio/AccionesDeRelacion/CrudDeAccionesDeRelacion.md) · [Plantillas de exportación](../../wwwroot/ayuda/manuales/Negocio/PlantillasDeExportacion/CrudDePlantillasDeExportacion.md) · [Auditoría](../../wwwroot/ayuda/manuales/Negocio/Auditoria/CrudDeAuditoria.md) · [Panel de control](../../wwwroot/ayuda/manuales/Entorno/Home/PanelDeControl.md)

### 13.2 Seguridad

Usuarios, **puestos de trabajo**, **roles** y **permisos**. Los permisos los crea el sistema al crear cada objeto (vistas, negocios,
tipos, centros gestores, estados, transiciones, elementos, agendas, certificados, buzones, plantillas...); el administrador sólo los
agrupa en roles y asigna roles a puestos. Desde un usuario, un puesto o un permiso se ve quién tiene qué y por qué. Se amplía en
[Seguridad y adaptabilidad multiempresa](#19-seguridad-y-adaptabilidad-multiempresa).

Más detalle: [Usuarios](../../wwwroot/ayuda/manuales/Entorno/Usuarios/CrudUsuario.md) · [Permisos de un usuario](../../wwwroot/ayuda/manuales/Entorno/PermisosDeUnUsuario/CrudPermisosDeUnUsuario.md) · [Puestos de trabajo](../../wwwroot/ayuda/manuales/Seguridad/PuestoDeTrabajo/CrudPuestoDeTrabajo.md) · [Roles](../../wwwroot/ayuda/manuales/Seguridad/Rol/CrudRol.md) · [Permisos](../../wwwroot/ayuda/manuales/Seguridad/Permisos/CrudPermiso.md) · [Clases de permiso](../../wwwroot/ayuda/manuales/Seguridad/ClaseDePermiso/CrudClaseDePermiso.md)

### 13.3 Entorno

- **Menús** (también en árbol, comprobando quién accede a cada opción), **vistas** y **variables** de configuración de la instalación.
- **Agendas**, **certificados** digitales y **buzones de correo** (*Mi correo*: los correos recibidos se archivan como factura,
  registro, tarea o archivador, o se incorporan a un elemento existente).
- **Trabajos sometidos**: el catálogo de lo que se ejecuta en segundo plano y cada ejecución (*trabajos de usuario*), con sus trazas,
  sus errores y la posibilidad de **resometerlos**; y los **correos** que envía la aplicación.
- **Inicializadores** de la base de datos y de los maestros de cada negocio (tipos, estados, transiciones y roles de partida).

Más detalle: [Menús](../../wwwroot/ayuda/manuales/Entorno/Menus/CrudMenu.md) · [Árbol de menús](../../wwwroot/ayuda/manuales/Entorno/JerarqiaMenus/CrudJerarqiaMenus.md) · [Vistas](../../wwwroot/ayuda/manuales/Entorno/VistaMvc/CrudVistaMvc.md) · [Variables](../../wwwroot/ayuda/manuales/Entorno/Variables/CrudVariable.md) · [Agendas](../../wwwroot/ayuda/manuales/Entorno/Agendas/CrudAgendas.md) · [Certificados](../../wwwroot/ayuda/manuales/Entorno/Certificados/CrudCertificados.md) · [Mi correo](../../wwwroot/ayuda/manuales/Entorno/MiCorreo/CrudDeMiCorreo.md) · [Trabajos sometidos](../../wwwroot/ayuda/manuales/TrabajosSometidos/TrabajosSometido/CrudDeTrabajosSometido.md) · [Trabajos de usuario](../../wwwroot/ayuda/manuales/TrabajosSometidos/TrabajosDeUsuario/CrudDeTrabajosDeUsuario.md) · [Correos](../../wwwroot/ayuda/manuales/TrabajosSometidos/Correos/CrudDeCorreos.md)

## 14. Maestros: terceros, callejero y maestros técnicos

### 14.1 Terceros

- La **persona** (física) y la **sociedad** (jurídica) son el dato básico; de ellas cuelgan sus **roles**: interlocutor, cliente,
  proveedor, trabajador, abogado o procurador.
- Las **sociedades gestionadas** (las de la organización) tienen centros gestores, cuentas y tarjetas bancarias, buzones, certificado
  digital, información contable y facturadores, y emiten facturas.
- Los **clientes** y **proveedores** guardan su cuenta contable (y el proveedor, los valores por defecto de sus facturas).
- Los **centros gestores** forman un árbol por sociedad: determinan la sociedad, el responsable y, con los puestos, **quién accede** a
  cada elemento.
- **Bancos**, con su BIC y su código de entidad, para las cuentas y los ficheros SEPA.
- **Jurídico**: clases de juzgado, juzgados, abogados y procuradores.

Más detalle: [Personas](../../wwwroot/ayuda/manuales/Terceros/Personas/CrudPersonas.md) · [Sociedades](../../wwwroot/ayuda/manuales/Terceros/Sociedades/CrudSociedades.md) · [Interlocutores](../../wwwroot/ayuda/manuales/Terceros/Interlocutores/CrudInterlocutores.md) · [Clientes](../../wwwroot/ayuda/manuales/Terceros/Clientes/CrudClientes.md) · [Proveedores](../../wwwroot/ayuda/manuales/Terceros/Proveedores/CrudProveedores.md) · [Trabajadores](../../wwwroot/ayuda/manuales/Terceros/Trabajadores/CrudTrabajadores.md) · [Centros gestores](../../wwwroot/ayuda/manuales/Terceros/CentrosGestores/CrudCentrosGestores.md) · [Bancos](../../wwwroot/ayuda/manuales/Terceros/Bancos/CrudBancos.md)

### 14.2 Callejero

Países, provincias, municipios, códigos postales, tipos de vía, calles (con sus tramos de números por código postal, barrio y zona),
barrios y zonas. Municipios y juzgados se **importan** de catálogos oficiales y las calles se pueden **validar en el Catastro**. Toda
dirección del sistema se apoya en el callejero, no en texto libre.

Más detalle: [Países](../../wwwroot/ayuda/manuales/Callejero/Paises/CrudPaises.md) · [Provincias](../../wwwroot/ayuda/manuales/Callejero/Provincias/CrudProvincias.md) · [Municipios](../../wwwroot/ayuda/manuales/Callejero/Municipios/CrudMunicipios.md) · [Códigos postales](../../wwwroot/ayuda/manuales/Callejero/CodigosPostales/CrudCodigosPostales.md) · [Tipos de vía](../../wwwroot/ayuda/manuales/Callejero/TiposDeVia/CrudTiposDeVia.md) · [Calles](../../wwwroot/ayuda/manuales/Callejero/Calles/CrudCalles.md) · [Barrios](../../wwwroot/ayuda/manuales/Callejero/Barrios/CrudBarrios.md) · [Zonas](../../wwwroot/ayuda/manuales/Callejero/Zonas/CrudZonas.md)

### 14.3 Maestros técnicos

- **Unidades de medida**.
- **Naturalezas**: clasifican contablemente lo que se compra o se vende, con su **cuenta de gasto** y su **cuenta de ingreso**. Su
  clase distingue, por ejemplo, los **materiales** (que entran en los almacenes) de los servicios.
- **Unitarios**: el catálogo de materiales y servicios, con referencia, naturaleza, unidad, coste, precio de venta y referencia en la
  tarifa del proveedor. Se usan en presupuestos, partes, pedidos, documentos de venta, salidas de obra, facturas y almacenes.

Más detalle: [Unidades](../../wwwroot/ayuda/manuales/MaestrosTecnicos/Unidades/CrudUnidades.md) · [Naturalezas](../../wwwroot/ayuda/manuales/MaestrosTecnicos/Naturalezas/CrudNaturalezas.md) · [Unitarios](../../wwwroot/ayuda/manuales/MaestrosTecnicos/Unitarios/CrudUnitarios.md)

## 15. Inteligencia Artificial integrada

SE10 no usa la IA como un añadido cosmético: la tiene integrada en el propio motor de consulta y en la digitalización documental, y es agnóstica de proveedor (Gemini, Mistral, Perplexity, OpenAI, DeepSeek, Claude, Apyhub — configurable por variable de sistema).

- **Preguntas en lenguaje natural sobre los datos**: desde cualquier pantalla de un negocio se puede preguntar en castellano ("cuántas tareas ha terminado cada responsable este mes", "facturas pendientes de cobro del centro gestor X", "tiempo medio hasta que un expediente se cierra"). La IA traduce la pregunta a filtros, agrupaciones y métricas reales sobre el modelo de datos del negocio en el que se está trabajando, respetando siempre la seguridad de datos del usuario.
- **Filtrado inteligente de listados**: la misma capacidad se usa para generar los filtros de un grid a partir de una frase, entendiendo estados actuales frente a históricos, etapas de negocio, fechas relativas, usuarios, etc.
- **Lectura automática de facturas**: sube una factura en PDF/imagen (OCR), o en formato **Facturae 3.2/3.2.1/3.2.2** o **UBL 2.1/2.5**, y la IA extrae proveedor, NIF, importes, líneas, IVA, IRPF y forma de pago, cuadrando automáticamente los totales.
- **Lectura de justificantes de pago**: extracción automática de ordenante, beneficiario, cuentas e importe a partir de un documento de pago.

## 16. Facturación electrónica y relación con Hacienda

- Soporte nativo de los esquemas **Facturae** (3.2, 3.2.1, 3.2.2) y **UBL**, tanto en emisión como en lectura/importación.
- Integración con **Veri*Factu**: generación de huella/hash de los registros de facturación, firma electrónica y comunicación con el sistema de facturación de la AEAT, con su propia sección de "Facturas registradas en la AEAT" dentro de Ventas.
- Códigos QR de factura (QRCoder) conforme a la normativa.

Más detalle: [Facturas emitidas](../../wwwroot/ayuda/manuales/Venta/FacturasEmt/CrudFacturasEmt.md) · [Consultar en la AEAT](../../wwwroot/ayuda/manuales/Venta/FacturasEmt/CrudFacturasAeat.md) · [Certificados](../../wwwroot/ayuda/manuales/Entorno/Certificados/CrudCertificados.md) · [API del facturador (para programadores)](Facturador.md)

## 17. Remesas bancarias (SEPA)

Tanto en Ventas (remesas de facturas emitidas, cobro) como en Gastos (remesas de pago), el sistema genera ficheros **SEPA** normalizados (transferencias, adeudos, nóminas) listos para presentar en banca electrónica, y es capaz de leer remesas devueltas.

Más detalle: [Remesas de cobro](../../wwwroot/ayuda/manuales/Venta/RemesasFae/CrudRemesasFae.md) · [Remesas de pago](../../wwwroot/ayuda/manuales/Gastos/RemesasPag/CrudRemesasPag.md)

## 18. Exportación e informes

- **Exportación a Excel** con estilos (cabeceras, totales, formato de columnas) mediante un motor propio sobre EPPlus, disponible desde cualquier grid del sistema.
- **Plantillas de exportación parametrizables**: cada negocio puede tener registradas sus propias plantillas de exportación (a Excel u otros formatos), asociadas a un permiso concreto, de forma que un cliente puede tener exportaciones a medida sin tocar el núcleo de la aplicación.
- **Motor de plantillas de impresión** (sobre QuestPDF): presupuestos, facturas emitidas, facturas recibidas, pagos y partes de trabajo se imprimen mediante plantillas con cabecera, logo de la sociedad, pie de página y bloques de detalle reutilizables — así como etiquetas y documentos Word (.docx) generados por plantilla para casos concretos (por ejemplo, plantillas de facturas en Word).

Más detalle: [Plantillas de exportación](../../wwwroot/ayuda/manuales/Negocio/PlantillasDeExportacion/CrudDePlantillasDeExportacion.md) · [Diseño de plantillas de impresión](Dise%C3%B1o%20de%20Plantillas.md)

## 19. Seguridad y adaptabilidad multiempresa

- Modelo de **usuarios, puestos de trabajo, roles y permisos**, con permisos tanto de acceso a pantallas/acciones como de acceso a datos (por ejemplo, quién puede usar una plantilla de exportación concreta).
- Todo el modelo de negocio cuelga de **Sociedad → Centro Gestor**, lo que permite operar con varias empresas o delegaciones dentro de la misma instalación, cada una con su propia numeración, plantillas y catálogos.
- La configuración de tipos/estados/transiciones/circuitos es específica de cada instalación: adaptar SE10 a una nueva empresa o sector es, ante todo, un ejercicio de parametrización, no de desarrollo.

## 20. Otras utilidades transversales

- **Trabajos sometidos**: tareas de fondo que el sistema ejecuta de forma asíncrona (envíos masivos, generación de remesas, exportaciones, análisis de correo/facturas...) con su propio catálogo y registro de ejecuciones por usuario, consultable desde Configuración.
- **Gestor de correos**: no es solo un registro pasivo — el sistema **envía** correo (SMTP) y también **lee buzones** (IMAP, y lectura de Gmail) para incorporar automáticamente correos entrantes y sus adjuntos al sistema documental, asociándolos al negocio que corresponda.
- **Almacén de certificados**: gestión centralizada de certificados digitales (X.509) usados para firma electrónica de documentos y para la comunicación con la AEAT (Veri*Factu).
- **Gestor de agendas**: cada agenda del sistema se publica como un fichero `.ics` en vivo al que se puede **suscribir** un cliente externo (Google Calendar, Outlook...), de forma que los eventos gestionados en SE10 aparecen automáticamente en el calendario habitual del usuario sin duplicar la introducción de datos. Además, cada evento puede enviarse como invitación `.ics` individual (`METHOD:REQUEST`) para convocar reuniones directamente por correo.
- **Doble factor de autenticación (2FA)**: envío de código de verificación por correo como segundo factor en el acceso al sistema.

Más detalle: [Trabajos sometidos](../../wwwroot/ayuda/manuales/TrabajosSometidos/TrabajosSometido/CrudDeTrabajosSometido.md) · [Mi correo](../../wwwroot/ayuda/manuales/Entorno/MiCorreo/CrudDeMiCorreo.md) · [Certificados](../../wwwroot/ayuda/manuales/Entorno/Certificados/CrudCertificados.md) · [Agendas](../../wwwroot/ayuda/manuales/Entorno/Agendas/CrudAgendas.md)

## 21. Y esto es solo el principio...

Quedan por documentar en detalle, entre otros:
- El motor de circuitos documentales y su editor visual.
- El ciclo de vida completo de cada negocio (diagramas de estados/transiciones típicos).
- El catálogo de variables del sistema y su efecto.
- Ejemplos paso a paso de una implantación nueva (parametrizar un negocio desde cero).

*(Iremos ampliando este manual por secciones a medida que lo necesitemos.)*
