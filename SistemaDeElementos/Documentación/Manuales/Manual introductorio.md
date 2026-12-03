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

## 3. Mapa de módulos

### Configuración
Administración del propio sistema: vistas, variables, menús, agendas, certificados, usuarios, puestos de trabajo, roles y permisos, catálogo de negocios del sistema, correos, trabajos sometidos e inicializadores de base de datos y maestros.

### Maestros
Datos base compartidos por el resto de módulos:
- **Callejero**: tipos de vía, países, provincias, municipios, calles y códigos postales, con **importación masiva** de callejero oficial. Toda dirección del sistema (fiscal, de obra, de entrega, de contacto...) se apoya en esta base normalizada, en vez de en texto libre.
- **Terceros**: personas, sociedades, interlocutores, bancos, proveedores, clientes.
- **Jurídico**: clases de juzgado, juzgados, procuradores, abogados.
- **Centros gestores** de cada sociedad.

### Módulo Mt (Maestros técnicos)
Unidades de medida, naturalezas contables y unitarios (partidas técnicas reutilizables en presupuestos, mediciones, etc.).

### Sistema Documental
El gestor documental transversal de toda la aplicación:
- **Archivadores** y **series documentales** tipificadas, donde cuelgan los documentos de cualquier expediente, factura, contrato, tarea, etc.
- **Circuitos documentales** (`CircuitoDoc`): flujos de aprobación/tramitación de documentos, reutilizables por distintos negocios (facturas recibidas, pagos, gastos, trabajadores, facturas emitidas ya lo usan como vínculo).

### Módulo Contable
Cuentas contables, IVA soportado/repercutido, IRPF, preasientos parametrizables por tipo/estado/transición, estimaciones directas y lotes contables.

### Gestión Administrativa
El núcleo de gestión "de propósito general": Registro de entrada/salida, **Tareas** (con tipos, estados y transiciones propias), **Expedientes**, y actividades formativas.

### Módulo RRHH
Trabajadores y **fichadas** (registro de entradas/salidas del personal).

### Módulo de Guarderías
Un ejemplo de cómo el motor genérico se adapta a un sector distinto: aulas, infantes, cursos y matrículas (implementadas como contratos de una clase específica).

### Módulo Jurídico
Procedimientos judiciales (expedientes de clase jurídica), pleitos, y contratos de compra/venta, cada uno con su propia configuración de tipos/estados/transiciones.

### Módulo de Ventas
Presupuestos, planificaciones de venta, partes de trabajo, facturas emitidas, remesas de facturas y **facturas registradas en la AEAT con Veri*Factu**.

### Módulo de Gastos
Facturas recibidas, pagos y remesas de pago.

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

### 4.2 Contabilidad del almacén

- Cada movimiento genera su **preasiento** contra las cuentas del almacén, que después se contabiliza en lotes.
- Cada almacén elige su modelo contable:
  - **Sin variación de existencias**: cada movimiento va directo a la cuenta de existencias (grupo 3).
  - **Con variación de existencias**: las compras van a la cuenta de compras (60x), las devoluciones a la 608, y en cada **cierre
    contable** se cuadran las existencias contra la cuenta de variación (61x).
- El **cierre contable** de una sociedad bloquea los movimientos y documentos anteriores o iguales a su fecha. Lo que haya que
  corregir después se hace con un documento nuevo (una devolución, una regularización), nunca tocando el pasado.

### 4.3 Compras: pedidos a proveedor

El **pedido** se cumplimenta y se solicita al proveedor (se genera y envía su pdf). Después se registran:

- las **entregas**, que entran en un almacén o van directamente a la obra de un expediente;
- las **devoluciones** al proveedor.

Al terminar, el pedido se cierra. Las entregas valoran el almacén al precio de compra y alimentan el precio medio.

### 4.4 Ventas de material

- El **documento de venta** recoge lo que se vende a un cliente desde un almacén. Se prepara en *Solicitado*, al **servirlo** sale del
  almacén (una salida por línea, al precio medio) y al **facturarlo** se crea la **prefactura** al cliente, que sigue el circuito de
  facturas emitidas (Veri*Factu incluido).
- Al crear una línea se puede marcar *Dar por servido* y *Dar por prefacturado* para hacerlo todo en un paso. Lo servido se puede
  corregir antes de facturar, y si la prefactura se anula el documento vuelve a servido.
- **Devoluciones de venta**: lo que el cliente devuelve vuelve al almacén al aceptarla, y la factura se regulariza (rectificativa o
  prefactura de sustitución). Una factura no se emite mientras tenga devoluciones pendientes.

### 4.5 Obra: salidas y devoluciones

Pensado para empresas que consumen material propio en las obras de sus expedientes (construcción, reformas, instalaciones):

- **Salida de obra**: quien necesita el material la cumplimenta, también desde el móvil, y la **solicita al almacén**. El
  **almacenero** la sirve de una vez, línea a línea o en **entregas parciales**, cada una a su fecha. Lo que sobra en la obra vuelve como
  **sobrante**. Al crear una línea, los checks *Dar por solicitado*, *Dar por servido* y *Cerrar documento* permiten hacerlo todo de una
  vez. Una salida cerrada la puede reabrir el gestor.
- **Devolución de obra**: el material vuelve de la obra al almacén, sea cual sea su origen (salidas de almacén o compras directas a la
  obra), al **precio medio del material en la obra**.
- El **expediente** muestra lo que ha recibido su obra, lo devuelto y lo que queda en obra con su importe, que suma en sus **gastos**.
  Así el coste real de la obra está siempre al día.
- Las cabeceras muestran lo solicitado, servido, devuelto y pendiente **en euros**.

### 4.6 El almacenero

Mover stock es una responsabilidad. Sólo quien tiene la característica **`CARACTERISTICA: Almacenero`** (y gestiona el almacén) sirve
salidas de obra, recibe devoluciones, anula movimientos y hace regularizaciones. El resto de usuarios prepara y solicita, y el sistema
les explica por qué no pueden hacer lo demás.

### 4.7 Consultas

- **Movimientos de almacén**: todas las entradas y salidas, con la operación que las generó y su preasiento.
- Desde la ficha de cada almacén se abren su inventario, sus movimientos, sus compras, sus ventas y sus recuentos con el almacén ya
  filtrado.
- Cada pantalla tiene su manual (el **?** del pie) y la IA puede contestar preguntas sobre los datos de logística como en cualquier
  otro negocio.

## 5. Inteligencia Artificial integrada

SE10 no usa la IA como un añadido cosmético: la tiene integrada en el propio motor de consulta y en la digitalización documental, y es agnóstica de proveedor (Gemini, Mistral, Perplexity, OpenAI, DeepSeek, Claude, Apyhub — configurable por variable de sistema).

- **Preguntas en lenguaje natural sobre los datos**: desde cualquier pantalla de un negocio se puede preguntar en castellano ("cuántas tareas ha terminado cada responsable este mes", "facturas pendientes de cobro del centro gestor X", "tiempo medio hasta que un expediente se cierra"). La IA traduce la pregunta a filtros, agrupaciones y métricas reales sobre el modelo de datos del negocio en el que se está trabajando, respetando siempre la seguridad de datos del usuario.
- **Filtrado inteligente de listados**: la misma capacidad se usa para generar los filtros de un grid a partir de una frase, entendiendo estados actuales frente a históricos, etapas de negocio, fechas relativas, usuarios, etc.
- **Lectura automática de facturas**: sube una factura en PDF/imagen (OCR), o en formato **Facturae 3.2/3.2.1/3.2.2** o **UBL 2.1/2.5**, y la IA extrae proveedor, NIF, importes, líneas, IVA, IRPF y forma de pago, cuadrando automáticamente los totales.
- **Lectura de justificantes de pago**: extracción automática de ordenante, beneficiario, cuentas e importe a partir de un documento de pago.

## 6. Facturación electrónica y relación con Hacienda

- Soporte nativo de los esquemas **Facturae** (3.2, 3.2.1, 3.2.2) y **UBL**, tanto en emisión como en lectura/importación.
- Integración con **Veri*Factu**: generación de huella/hash de los registros de facturación, firma electrónica y comunicación con el sistema de facturación de la AEAT, con su propia sección de "Facturas registradas en la AEAT" dentro de Ventas.
- Códigos QR de factura (QRCoder) conforme a la normativa.

## 7. Remesas bancarias (SEPA)

Tanto en Ventas (remesas de facturas emitidas, cobro) como en Gastos (remesas de pago), el sistema genera ficheros **SEPA** normalizados (transferencias, adeudos, nóminas) listos para presentar en banca electrónica, y es capaz de leer remesas devueltas.

## 8. Exportación e informes

- **Exportación a Excel** con estilos (cabeceras, totales, formato de columnas) mediante un motor propio sobre EPPlus, disponible desde cualquier grid del sistema.
- **Plantillas de exportación parametrizables**: cada negocio puede tener registradas sus propias plantillas de exportación (a Excel u otros formatos), asociadas a un permiso concreto, de forma que un cliente puede tener exportaciones a medida sin tocar el núcleo de la aplicación.
- **Motor de plantillas de impresión** (sobre QuestPDF): presupuestos, facturas emitidas, facturas recibidas, pagos y partes de trabajo se imprimen mediante plantillas con cabecera, logo de la sociedad, pie de página y bloques de detalle reutilizables — así como etiquetas y documentos Word (.docx) generados por plantilla para casos concretos (por ejemplo, plantillas de facturas en Word).

## 9. Seguridad y adaptabilidad multiempresa

- Modelo de **usuarios, puestos de trabajo, roles y permisos**, con permisos tanto de acceso a pantallas/acciones como de acceso a datos (por ejemplo, quién puede usar una plantilla de exportación concreta).
- Todo el modelo de negocio cuelga de **Sociedad → Centro Gestor**, lo que permite operar con varias empresas o delegaciones dentro de la misma instalación, cada una con su propia numeración, plantillas y catálogos.
- La configuración de tipos/estados/transiciones/circuitos es específica de cada instalación: adaptar SE10 a una nueva empresa o sector es, ante todo, un ejercicio de parametrización, no de desarrollo.

## 10. Otras utilidades transversales

- **Trabajos sometidos**: tareas de fondo que el sistema ejecuta de forma asíncrona (envíos masivos, generación de remesas, exportaciones, análisis de correo/facturas...) con su propio catálogo y registro de ejecuciones por usuario, consultable desde Configuración.
- **Gestor de correos**: no es solo un registro pasivo — el sistema **envía** correo (SMTP) y también **lee buzones** (IMAP, y lectura de Gmail) para incorporar automáticamente correos entrantes y sus adjuntos al sistema documental, asociándolos al negocio que corresponda.
- **Almacén de certificados**: gestión centralizada de certificados digitales (X.509) usados para firma electrónica de documentos y para la comunicación con la AEAT (Veri*Factu).
- **Gestor de agendas**: cada agenda del sistema se publica como un fichero `.ics` en vivo al que se puede **suscribir** un cliente externo (Google Calendar, Outlook...), de forma que los eventos gestionados en SE10 aparecen automáticamente en el calendario habitual del usuario sin duplicar la introducción de datos. Además, cada evento puede enviarse como invitación `.ics` individual (`METHOD:REQUEST`) para convocar reuniones directamente por correo.
- **Doble factor de autenticación (2FA)**: envío de código de verificación por correo como segundo factor en el acceso al sistema.

## 11. Y esto es solo el principio...

Quedan por documentar en detalle, entre otros:
- El motor de circuitos documentales y su editor visual.
- El ciclo de vida completo de cada negocio (diagramas de estados/transiciones típicos).
- El catálogo de variables del sistema y su efecto.
- Ejemplos paso a paso de una implantación nueva (parametrizar un negocio desde cero).

*(Iremos ampliando este manual por secciones a medida que lo necesitemos.)*
