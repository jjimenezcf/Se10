# Proceso de cierre contable

Guía del circuito completo por el que los preasientos que genera Se10 (facturas, cobros, pagos y
movimientos de almacén) se traspasan a la contabilidad de una sociedad mediante un **cierre
contable**, y de cómo se deshace. Describe el proceso tal y como está construido hoy en Se10; al final
se indican los puntos abiertos.

## 1. Visión general

```
DOCUMENTOS ──► PREASIENTOS ──► CIERRE CONTABLE ──► LOTE CONTABLE ──► CONTABILIDAD
(facturas,     (SPR: Pendiente)  (sociedad, desde    (ficheros NCS,    (NCS / ContaSol /
 cobros,                          último cierre       ContaSol, Odoo,    Odoo / Holded)
 pagos,                           hasta fecha)        Holded)
 almacén)                                             preasientos:
                                                      SPR: Contabilizado
```

```mermaid
flowchart LR
    D[Documentos de la sociedad<br/>facturas, cobros, pagos, almacén] -- según parámetros SPR_Generar_Preasiento_De_xxx --> P[Preasientos<br/>SPR: Pendiente]
    P --> C[Cierre contable<br/>desde el último cierre<br/>hasta la fecha elegida]
    C --> L[Lote contable<br/>LPR: Pendiente]
    L -- ficheros generados según SPR_Contabilizar_En --> X[(Contabilidad<br/>NCS / ContaSol / Odoo / Holded)]
    C -- preasientos traspasados --> PC[Preasientos<br/>SPR: Contabilizado]
    L -- Eliminar cierre --> A[Lote LPR: No contabilizado<br/>preasientos desvinculados<br/>vuelven a SPR: Pendiente]
```

Un cierre contable **barre, para una sociedad, todos sus preasientos pendientes desde la fecha del
último cierre hasta la fecha que se indica**, genera con ellos un **lote contable** con la información
a traspasar a la contabilidad y da esos preasientos por **contabilizados**. La única manera de
deshacerlo es **eliminar (anular) el cierre**, lo que cancela el lote, desvincula los preasientos y los
devuelve a pendientes de contabilizar.

## 2. Elementos que intervienen

| Elemento | Negocio en Se10 | Qué recoge | Lo crea |
|---|---|---|---|
| Preasiento | `Preasiento` (`PreasientoDtm`) | Asiento propuesto de un documento: sociedad (por su CG), fecha contable, ejercicio, negocio y documento de origen, apuntes | El propio documento al registrarse, si la sociedad tiene activados sus preasientos |
| Cierre contable | `CierreContable` (`CierreContableDtm`) | Sociedad, lote contable generado y fecha **hasta** la que se ha cerrado (`CerradaEl`) | El trabajo sometido *Crear cierre contable* |
| Lote contable | Circuito documental del tipo `LPR: Preasientos` (`CircuitoDocDtm`, parámetro `CAD_Tipo_Para_Lote_de_Preasientos`) | Los preasientos traspasados (vinculados al lote) y los ficheros para importar en la contabilidad | El método de exportación configurado en `SPR_Contabilizar_En` |
| Parámetros de preasientos | Parámetros de negocio `SPR_*` del negocio `Preasiento` | Qué documentos generan preasientos, cómo y en qué sistema se contabilizan | Mantenimiento de parámetros y, los de la sociedad, su *Información contable* |

## 3. Qué sociedades se pueden cerrar

En la modal *Crear cierre* solo se ofrecen las sociedades (filtro `FiltroParaSociedadesACerrar`):

- **gestionadas** (tienen al menos un centro gestor),
- y de las que el usuario conectado es **interventor**.

Las de **autónomos** (NIF de persona física) también se cierran, pero **por estimación directa**: no
usan preasientos, y el cierre genera su estimación directa (apartado 6 ter). Para ellos la *Información
contable* de la sociedad no está disponible.

## 4. La parametrización: cómo se generan los preasientos y dónde se contabilizan

El comportamiento lo deciden los **parámetros de preasientos** (`enumParametrosDePreasiento`). Todos se
pueden gestionar desde el **mantenimiento de parámetros** del negocio *Preasiento*; los que afectan
directamente a una sociedad también desde la propia **sociedad**, en su ampliación *Información
contable* (editable si el usuario puede parametrizar, es gestor de la sociedad y esta es gestionada).

**Desde la sociedad (Información contable)**

| Campo | Parámetro | Para qué sirve |
|---|---|---|
| CG documental | `SPR_Sociedad_CG_Documental` | Centro gestor de la sociedad donde se crean sus lotes contables |
| Último cierre | — (se lee del último `CierreContable`) | Solo informativo: fecha hasta la que está cerrada |
| Contabilizar en | `SPR_Contabilizar_En` | Sistema contable: **NCS** (`ContabilizarEnNcs`) , **ContaSol** (`ContabilizarEnContasol`), **Odoo** (`ContabilizarEnOdoo`) o **Holded** (`ContabilizarEnHolded`) |
| Dígitos | `SPR_Contabilizar_En.Digitos` | Dígitos de las cuentas auxiliares: NCS siempre 11; ContaSol, Odoo y Holded entre 4 y 10 (8, 6 y 8 por defecto) |
| Plan contable | `SPR_Plan_Contable` | Identificador del plan contable de la sociedad en la contabilidad |
| Preasientos de emitidas / recibidas / cobros / pagos / almacén | `SPR_Generar_Preasiento_De_FacturaEmitida`, `_FacturaRecibida`, `_Cobro`, `_Pago`, `_Almacen` | Qué documentos de la sociedad generan preasientos (almacén, por defecto no) |
| Relanzar la activación de preasientos | — | Vuelve a someter *Activar preasientos de la sociedad* si la última activación terminó con errores |

**Solo desde el mantenimiento de parámetros** (comunes a todas las sociedades o por elemento)

| Parámetro | Para qué sirve |
|---|---|
| `SPR_Codigos_De_Diario` | Código de diario por tipo de preasiento |
| `SPR_Codigos_De_Actividad` | Código de actividad por sociedad, negocio y tipo |
| `SPR_CtaBancaria_CtaContable`, `SPR_Cuenta_De_Caja`, `SPR_Tarjeta_CtaContable` | Cuentas contables de tesorería |
| `SPR_CodigosPorNaturaleza` | Concepto e IVA contable por naturaleza |
| `SPR_Naturalezas_De_Materiales`, `_De_Suministros`, `_De_Arrendamiento` | Naturalezas con tratamiento contable propio |
| `SPR_Usa_Roi` | Si la sociedad está en el ROI |
| `SPR_Negocio_Origen` | Negocio que origina cada tipo de preasiento |
| `SPR_Tipo_De_Archivador` | Archivador donde se guardan los ficheros generados |
| `SPR_RegenerarLote_Para`, `SPR_CuentasDeTerceros_En` | Acciones para regenerar un lote y para generar las cuentas de terceros |
| `SPR_Usuarios_Con_Permiso_Para_Generar` | Usuarios que pueden generar preasientos manualmente |
| `SPR_NCS_Conceptos_De_Gasto` | Conceptos de gasto de la estimación directa de NCS (autónomos) |
| `SPR_Etapa_Pendiente`, `_Contabilizado`, `_Cancelado`, `_Anulado` | Estados de preasiento que forman cada etapa |

**Activar los preasientos de un negocio en una sociedad.** Al marcar en la sociedad que un negocio
genera preasientos se somete el trabajo *Activar preasientos de la sociedad*, que preasienta los
documentos que aún no tienen preasiento. Los que tienen fecha contable **anterior al último cierre** se
crean directamente como **contabilizados** (ese periodo ya está traspasado); el resto queda pendiente.

## 5. El proceso paso a paso

### Paso 1. Los documentos generan sus preasientos

- Cada factura emitida o recibida, cobro, pago o movimiento de almacén de una sociedad que tiene
  activado su negocio genera un preasiento en **SPR: Pendiente**, con la fecha contable del documento.
- Si la fecha contable es **anterior al último cierre** de la sociedad, el preasiento se crea con la
  **fecha del último cierre** (y su ejercicio), ya que lo anterior está cerrado
  (`AjustarFechaContableAlUltimoCierre`).
- **Excepción: las facturas emitidas no se mueven.** Se contabilizan con su fecha de devengo, que es la
  declarada en Verifactu como fecha de operación; moverla llevaría el IVA repercutido a otro periodo.
  Si es anterior al último cierre se da un error: hay que eliminar los cierres posteriores a esa fecha.

### Paso 2. Pedir el cierre

Desde *Cierres contables* → *Crear cierre*, el usuario indica:

| Dato | Regla |
|---|---|
| Sociedad | Una de las que se pueden cerrar (apartado 3) |
| Último cierre | Informativo; si nunca se ha cerrado, el **1 de enero del año en curso** |
| Cerrar hasta | Posterior al último cierre y **no posterior a hoy**; su año es el **ejercicio** que se cierra |
| Contabilizar en | NCS, ContaSol, Odoo o Holded; si cambia respecto a lo configurado, se actualiza `SPR_Contabilizar_En` |
| Dígitos | NCS 11 (bloqueado); ContaSol, Odoo y Holded los de la sociedad o 8, 6 y 8 |

Antes de someter el trabajo se valida (`SometerCrearCierreContable`):

1. El ejercicio no es futuro ni anterior en más de un año al actual.
2. El usuario es **interventor** de la sociedad.
3. La fecha *Cerrar hasta* es válida (posterior al último cierre, no posterior a hoy).
4. **Hay algo que traspasar**: preasientos pendientes del ejercicio con fecha contable desde el último
   cierre (incluido) hasta *Cerrar hasta* (no incluido).
5. **No quedan pendientes de ejercicios anteriores**: si los hay, hay que darlos por contabilizados o
   cerrar antes ese ejercicio.
6. Para ContaSol, Odoo y Holded, la sociedad tiene definidas las cuentas de tesorería.

Si todo es correcto se somete el trabajo **Crear cierre contable** a la cola de trabajos.

### Paso 3. El trabajo de cierre

Al ejecutarse (`TrabajosContables.CrearCierreContable`):

1. **Revalida** la fecha y que haya preasientos: entre el sometimiento y la ejecución se ha podido hacer
   otro cierre. Si no se cumple, lo anota en la traza y termina.
2. Fija el **desde** del barrido: la fecha del último cierre.
3. Abre **una sola transacción** y pone un **semáforo de cierre** (`CCT`) sobre la sociedad con la fecha
   *hasta*. Mientras dura, ningún otro proceso puede **crear, eliminar ni cancelar** preasientos de la
   sociedad con fecha contable anterior a la de cierre.
4. **Ajusta los pendientes anteriores al último cierre**, si quedara alguno, llevándolos a la fecha de
   ese cierre (salvo facturas emitidas, que dan error). Cada ajuste queda en la traza.
5. **Genera el lote contable** con el método configurado en `SPR_Contabilizar_En` de la sociedad:
   - selecciona los preasientos **pendientes** de la sociedad con fecha contable
     `desde ≤ fecha < hasta` y del ejercicio del cierre;
   - descarta, anotando el motivo en el trabajo y en el preasiento, los que no estén bien formados
     (`DimeSiEstaBien`) o ya estén vinculados a otro lote;
   - cancela los que deban cancelarse por estarlo su documento de origen;
   - pasa el resto a **SPR: Contabilizado**;
   - crea el **lote contable** (circuito documental `LPR`, en el CG documental de la sociedad), le
     **vincula los preasientos** y le anexa, bloqueados, los ficheros para la contabilidad:
     - **NCS**: el diario XML y las cuentas de terceros;
     - **ContaSol**: un zip con los ficheros de importación (APU, IVS, IVR, PRO y CLI);
     - **Odoo**: un zip con los ficheros para su importador estándar (clientes, proveedores, facturas y
       asientos; ver apartado 6 bis);
     - **Holded**: un zip con el libro diario para su plantilla de importación (ver apartado 6 quater);
   - marca los proveedores y clientes como **migrados** al plan contable de la sociedad;
   - deja en el lote una observación con el enlace al trabajo que lo generó.
6. **Registra el cierre** (`RegistrarCierre`): sociedad, lote y `CerradaEl` = fecha *hasta*.
7. Confirma la transacción y quita el semáforo. Si algo falla **se deshace todo** y el error queda en
   el trabajo.

### Paso 4. Traspaso a la contabilidad

- El usuario descarga los ficheros del lote y los importa en NCS, ContaSol, Odoo o Holded.
- Cuando lo ha traspasado, ejecuta en el lote la transición **LPR: Contabilizar** (de *Pendiente* a
  *Contabilizado*).
- Mientras el lote está abierto se puede **regenerar** (ContaSol, Odoo y Holded) si hubiera que volver a importar.

### Paso 5. Qué queda bloqueado tras el cierre

- Un preasiento con fecha contable **anterior al último cierre** está, para el sistema, contabilizado:
  **no se puede cancelar** (`ValidarQueNoEstaCerrado`).
- Los nuevos documentos con fecha anterior al cierre se preasientan con la **fecha del cierre**
  (paso 1), salvo las facturas emitidas.
- Las devoluciones de pedido no pueden tener fecha anterior al último cierre.
- No se puede volver a cerrar hasta una fecha igual o anterior al último cierre.

## 6. Marcha atrás: eliminar el cierre

La **única forma de deshacer un cierre es eliminarlo** (menú *Eliminar cierre* en *Cierres contables*),
que somete el trabajo **Eliminar cierre contable**:

1. Solo se puede eliminar **el último cierre** de la sociedad; si tiene cierres posteriores hay que
   eliminarlos antes, de más reciente a más antiguo (`MotivoParaNoAnularElCierre`, que se comprueba al
   someter y otra vez al ejecutar).
2. En una transacción, con semáforo `ALCT` sobre el lote y como administrador:
   - el lote transita, por una transición del sistema, a **LPR: No contabilizado** (cancelado), tanto si
     estaba *Pendiente* como *Contabilizado*;
   - al cancelarse (`TrasCancelarCad`), **cada preasiento del lote vuelve a SPR: Pendiente** y se
     **desvincula del lote**, con su traza;
   - se **elimina el registro del cierre**, con lo que el último cierre de la sociedad pasa a ser el
     anterior (o el 1 de enero si no hay ninguno).
3. Los preasientos quedan otra vez **pendientes de contabilizar** y entrarán en el próximo cierre.

> Si el lote ya se había importado en la contabilidad, eliminar el cierre **no borra nada en NCS,
> ContaSol, Odoo ni Holded**: hay que deshacer allí el asiento a mano.

## 6 bis. El lote de Odoo

Como cada cliente puede tener una versión distinta de Odoo, el lote no usa su API: genera ficheros
`.xlsx` para su importador estándar (*Importar registros*), que es igual en todas las versiones. El
zip (`LoteContableConOdoo`) trae un `LEEME.txt` con el orden de importación:

| Fichero | Se importa en | Qué lleva |
|---|---|---|
| `Clientes.xlsx` | Contactos | Clientes del lote: nombre, NIF (con prefijo de país) y cuenta a cobrar |
| `Proveedores.xlsx` | Contactos | Proveedores del lote: nombre, NIF y cuenta a pagar |
| `Facturas.xlsx` | Contabilidad › Facturas | Facturas emitidas y recibidas, con una línea por base y sus impuestos |
| `Asientos.xlsx` | Contabilidad › Asientos contables | Cobros, pagos, almacén, expedientes... con sus apuntes al debe o al haber |

**En qué se diferencia de ContaSol**

- **Terceros.** Odoo no usa subcuentas: las de clientes, proveedores y acreedores se agrupan en la
  cuenta del grupo (sus tres primeros dígitos con los dígitos del plan: `4300000012` → `430000`) y el
  tercero va en el apunte. Un cliente y un proveedor con el mismo NIF son el mismo contacto de Odoo; van
  en ficheros separados para que cada uno fije solo su cuenta.
- **IVA.** Las facturas se importan como facturas de Odoo (no como asientos) para que salgan en sus
  libros de IVA y modelos. Cada base lleva el impuesto de Odoo de su IVA y, si hay retención, el de la
  retención (que en Odoo se aplica a todas las líneas, por eso su base ha de ser la de la factura).
  **Odoo calcula las cuotas**: puede haber diferencias de céntimos si redondea de otra forma.
- **Rectificativas.** Van como abonos (`out_refund` / `in_refund`) con los importes en positivo.
- **Numeración.** Las emitidas conservan su número (el declarado en Verifactu); las recibidas llevan el
  número del proveedor en la referencia y Odoo les pone el suyo.
- **Reimportar.** Todos los registros llevan identificador externo (`se10_preasiento_<id>`,
  `se10_apunte_<id>`, `se10_tercero_<NIF>`): volver a importar un lote regenerado actualiza los borradores
  en lugar de duplicarlos. Lo ya validado en Odoo no se puede modificar.

**Parámetros**

| Parámetro | Para qué sirve |
|---|---|
| `SPR_Contabilizar_En` | `{"IdSociedad": n, "Metodo": "ContabilizarEnOdoo", "Nombre": "Contabilidad Odoo", "Digitos": 6}`; se pone desde la *Información contable* de la sociedad o al crear el cierre |
| `SPR_RegenerarLote_Para` | `{"IdSociedad": n, "Metodo": "RegenerarLoteOdoo", ...}` para poder regenerar sus lotes |
| `SPR_Impuestos_De_Odoo` | Nombre del impuesto de Odoo de cada IVA (`IvaSoportado` / `IvaRepercutido` con su `IdIva`) y de cada retención (`RetencionSoportada` / `RetencionRepercutida` con su `Porcentaje`). Obligatorio para las facturas; los nombres han de ser únicos en Odoo |
| `SPR_Diarios_De_Odoo` | Opcional: diario de Odoo (nombre o código) de cada tipo de preasiento; si no se indica, Odoo usa el de por defecto |

**El impuesto de IVA según el ámbito de la operación.** Un mismo IVA de Se10 puede corresponder a impuestos distintos de Odoo según la operación (un 21 % nacional no es el mismo impuesto que una adquisición intracomunitaria del 21 %). Por eso cada fila de IVA de `SPR_Impuestos_De_Odoo` lleva además un `Ambito`, que se deduce de la factura con el mismo criterio que el tipo de operación de NCS:

| Ámbito | Cuándo | En NCS |
|---|---|---|
| `Nacional` (si no se indica) | El resto de casos | IV01 |
| `IntracomunitariaBienes` | Dirección fiscal intracomunitaria y la factura es de materiales | IV02 recibidas / IV04 emitidas |
| `IntracomunitariaServicios` | Dirección fiscal intracomunitaria y la factura es de servicios | IV20 / IV19 |
| `Extracomunitaria` | Dirección fiscal extracomunitaria | IV03 / IV05 |

```json
[
 {"Clase":"IvaSoportado","IdIva":1,"Impuesto":"IVA 21% (Bienes)"},
 {"Clase":"IvaSoportado","IdIva":1,"Ambito":"IntracomunitariaBienes","Impuesto":"IVA 21% Adquisición Intracomunitaria. Bienes"},
 {"Clase":"IvaSoportado","IdIva":1,"Ambito":"IntracomunitariaServicios","Impuesto":"IVA 21% Adquisición Intracomunitaria. Servicios"},
 {"Clase":"IvaSoportado","IdIva":5,"Impuesto":"IVA 21% ISP"},
 {"Clase":"RetencionSoportada","Porcentaje":15,"Impuesto":"Retenciones IRPF 15%"}
]
```

- Los nombres son de ejemplo: dependen de la versión de Odoo y de su plan contable.
- La inversión del sujeto pasivo no necesita ámbito: es una clase de IVA de Se10 con su propio `IdIva`, que se relaciona con el impuesto ISP de Odoo (que genera el soportado y el repercutido).
- Si una factura no nacional no tiene fila para su ámbito el lote da error; no se usa la nacional, porque declararía mal la operación en Odoo.
- Las retenciones no tienen ámbito: se eligen sólo por su porcentaje.
- Como en NCS, si es de materiales se decide por factura, no por línea: una intracomunitaria que mezcle bienes y servicios se trata entera como de bienes.
- La emisión y la recepción de facturas no cambian: el ámbito sale de datos que ya tienen (dirección fiscal y naturalezas).

## 6 ter. El cierre de un autónomo: estimación directa

Un autónomo tributa en **estimación directa** y no genera preasientos. Al elegirlo en la modal *Crear
cierre*, la contabilidad queda fija en **Contabilidad Ncs** (de momento la estimación directa solo se
genera para NCS) y el trabajo *Crear cierre contable*, en lugar de traspasar preasientos:

1. **Toma, por cada actividad de estimación directa del autónomo**, sus facturas emitidas, recibidas y
   pagos **del ejercicio de la fecha de cierre, con fecha anterior a ella** (no incluida, como los
   preasientos) y que **no están en ninguna estimación**, o solo en estimaciones canceladas. Lo ya
   estimado no se vuelve a coger, así que el cierre recoge todo lo pendiente hasta esa fecha.
2. Genera **un único circuito de estimación directa** (`CAD_Tipo_Para_Estimacion_Directa`) con:
   - **un diario de NCS por actividad** (`DiarioEOS_<empresa>_<ejercicio>_<actividad>.xml`; las
     actividades sin nada que estimar no lo generan),
   - **un fichero con los terceros** de todas las actividades, sin repetir.
3. Vincula al circuito las facturas y pagos estimados y **registra el cierre** con ese circuito como lote.

Todo va en una transacción: si falla una actividad no se genera nada. Si no hay nada que estimar no se
puede someter el cierre.

**Eliminar el cierre** de un autónomo cancela su estimación directa: sus facturas y pagos se
desvinculan y vuelven a estar pendientes de estimar. Como en las sociedades, solo se puede eliminar el
último cierre. Si se anula la estimación desde su mantenimiento, también se elimina su cierre (con la
misma condición de ser el último).

En la consulta de cierres, los de autónomos cuentan **facturas emitidas, recibidas y pagos estimados**
(no preasientos), y el enlace al lote abre el mantenimiento de *Estimaciones directas*.

> La acción *Generar estimación directa* del mantenimiento de estimaciones sigue existiendo: genera un
> circuito por actividad con todo lo pendiente del ejercicio, **sin registrar cierre**. Para tener lo
> cerrado en un solo sitio conviene usar siempre el cierre contable. Los lotes generados antes desde el
> mantenimiento se pueden registrar como cierres con el script
> `Documentación/ScriptSql/Registrar cierres de estimaciones directas.sql`.

## 6 quater. El lote de Holded

Holded importa los asientos con la plantilla de su libro diario (*Contabilidad › Libro diario › Importar*,
o *Menú › Importar › Libro diario*). El zip (`LoteContableConHolded`) trae:

| Fichero | Qué lleva |
|---|---|
| `LibroDiario.xlsx` | Una fila por apunte con las columnas de la plantilla de Holded, en su orden: *Número de asiento*, *Fecha*, *Nombre de la cuenta contable*, *Número de la cuenta contable*, *Debe*, *Haber*, *Descripción*, *Etiquetas*, *Notas*, *Tipo de asiento* y *Punteado* |
| `Terceros.xlsx` | Los clientes y proveedores del lote aún no migrados a Holded (cuenta, nombre, NIF y tipo), por si hay que darlos de alta como contactos |
| `LEEME.txt` | Cómo importarlo y qué tener en cuenta |

**Cómo se rellena**

- **Asientos.** Un número por preasiento; todas sus líneas llevan ese número y la misma fecha. Holded les
  pone su propio número correlativo al importarlos. Los importes negativos (rectificativas) pasan en
  positivo al otro lado, como en Odoo.
- **Cuentas.** Con los dígitos de la sociedad (8 por defecto, los de Holded). Holded usa subcuentas de
  terceros, como ContaSol: la cuenta del cliente o proveedor es la suya y su nombre, la razón social. El
  nombre del resto es el de la cuenta en el plan contable de Se10 o, si no está, el del subgrupo del PGC.
- **Tipo de asiento.** *Factura emitida*, *Factura recibida*, *Cobro* o *Pago* según el documento; el resto
  va vacío (*Apunte*).
- **Notas.** La referencia y el nombre del preasiento.

**Límites de Holded**

- **No detecta duplicados**: si se regenera el lote y se vuelve a importar, hay que borrar antes en Holded
  los asientos del lote anterior.
- Los asientos de facturas importados así **no alimentan los modelos de IVA** ni la analítica de Holded.
- Un asiento de más de 800 líneas probablemente falla: el generador no lo deja pasar.
- La ayuda de Holded describe las columnas pero no publica la plantilla; si al importar pide otras
  cabeceras, se copian las filas en la plantilla que descarga Holded, respetando el orden de las columnas.

**Parámetros**

| Parámetro | Para qué sirve |
|---|---|
| `SPR_Contabilizar_En` | `{"IdSociedad": n, "Metodo": "ContabilizarEnHolded", "Nombre": "Contabilidad Holded", "Digitos": 8}`; se pone desde la *Información contable* de la sociedad o al crear el cierre |
| `SPR_RegenerarLote_Para` | `{"IdSociedad": n, "Metodo": "RegenerarLoteHolded", ...}` para poder regenerar sus lotes |

**Prueba.** En el proyecto `Pruebas/TestSe`, ámbito *Contabilidad*, `TestDeExportacionesContables` genera
los ficheros de Ncs, ContaSol, Odoo y Holded con una muestra de los preasientos de cada clase de la BD de
test y los deja en `Pruebas/TestSe/Resultados/CierresContables/<fecha y hora>/<sistema>`, sin cambiar la BD.

## 7. Estados

**Preasiento**

```mermaid
stateDiagram-v2
    [*] --> Pendiente: lo genera el documento
    Pendiente --> Contabilizado: cierre contable (sistema)
    Contabilizado --> Pendiente: eliminar el cierre (sistema)
    Pendiente --> Cancelado: se cancela el documento / el preasiento
    Contabilizado --> Anulado: anulación en contabilidad
```

**Lote contable**

```mermaid
stateDiagram-v2
    [*] --> Pendiente: lo crea el cierre
    Pendiente --> Contabilizado: LPR Contabilizar (usuario, ya traspasado)
    Pendiente --> NoContabilizado: LPR Anular lote (sistema, eliminar cierre)
    Contabilizado --> NoContabilizado: LPR Descontabilizar (sistema, eliminar cierre)
```

| Etapa del lote | Estado | Qué se puede hacer |
|---|---|---|
| `CAD_Etapa_Abierto` | LPR: Pendiente | Descargar e importar los ficheros, regenerar, marcar como contabilizado, eliminar el cierre |
| `CAD_Etapa_Cerrado` | LPR: Contabilizado | Consulta; eliminar el cierre si es el último |
| `CAD_Etapa_Cancelado` | LPR: No contabilizado | Solo consulta |

## 8. Consulta de cierres

La vista *Cierres contables* muestra, por cada cierre: sociedad, lote, **desde** (el *hasta* del
cierre anterior o el 1 de enero de su año), **hasta** (`CerradaEl`), cuándo se cerró, si **es el último
cierre** y cuántos preasientos de cada origen lleva: **recibidas, emitidas, cobros, pagos y almacén**.
Se puede filtrar por sociedad, fecha de cierre y lote.

## 9. Qué existe hoy en Se10

| Pieza | Dónde |
|---|---|
| Modal *Crear cierre* y menú *Eliminar cierre* | `CrearCierreContableDto`, `DescriptorDeCierresContables`, `CierresContablesController` |
| Sociedades que se pueden cerrar | `FiltrosDeSociedades.FiltrarPorSociedadesACerrar` |
| Validaciones, semáforo, ajuste de fechas, alta y baja del cierre | `GestorDeCierresContables` |
| Trabajos *Crear cierre contable* y *Eliminar cierre contable* | `TrabajosContables` |
| Selección de preasientos y generación del lote NCS / ContaSol / Odoo / Holded | `ExportacionesDePreasientos`, `LoteContableConNcs`, `LoteContableConContasol`, `LoteContableConOdoo`, `LoteContableConHolded` |
| Devolver los preasientos a pendiente al cancelar el lote | `ExtensoresDeCircuitosDoc.TrasCancelarCad`, `ExtensorDePreasientos.AnularContabilizacion` |
| Información contable de la sociedad | `InformacionContableDeSociedadDto`, `ExtensorDeSociedades.InformacionContable` / `PersistirInformacionContable` |
| Activación de preasientos de una sociedad | `TrabajosContables.ActivarPreasientosDeLaSociedad`, `ActivacionDePreasientos` |
| Estimación directa de autónomos (NCS) | `ExportacionesDePreasientos.EstimacionDirectaEnNcs` (mantenimiento) y `EstimacionDirectaDelCierre` (cierre contable), `EstimacionDirectaNcs` |

## 10. Puntos a revisar

1. **Lote contable sin cierre.** Sigue existiendo el trabajo *Crear lote contable* (con filtros,
   *descontabilizar* y *respetar fecha contable*), que también registra un cierre, pero con
   `CerradaEl` = momento de creación en lugar de una fecha de corte. Conviene decidir si se retira en
   favor del cierre o si debe dejar de registrar cierre.
2. **Anular lote frente a eliminar cierre.** Desde los circuitos documentales también se puede someter
   *Anular lote contable*, que hoy hace lo mismo que *Eliminar cierre*. Si la única vía debe ser el
   cierre, habría que retirar esa opción para los lotes que tienen cierre.
3. **Lote ya importado.** Eliminar un cierre cuyo lote está en *LPR: Contabilizado* no avisa de que hay
   que deshacer los asientos en la contabilidad externa; se podría pedir confirmación expresa.
4. **Cambio de sistema contable en el cierre.** Elegir otro sistema en la modal cambia
   `SPR_Contabilizar_En` de la sociedad para siempre, no solo para ese cierre.
5. **Autónomos en otros sistemas.** Hoy la estimación directa solo está en NCS; para ContaSol habría
   que escribir su generador y ofrecerlo en la modal del cierre.
6. **Estimación directa entre ejercicios.** El cierre de un autónomo solo estima el ejercicio de la
   fecha de cierre: lo que quedase sin estimar de ejercicios anteriores no entra. Habría que avisar, o
   impedir el cierre, si quedan facturas o pagos de ejercicios anteriores sin estimar.
