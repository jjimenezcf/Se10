# Factura emitida: pendientes

Sacado de `wwwroot/ayuda/manuales/Procesos/Proceso de una factura emitida.md` (no se muestra en la aplicación).

## 9. Lo que falta o conviene revisar

| Pieza | Estado |
|---|---|
| Crear y emitir desde la interfaz y desde la API | Hecho |
| Comunicación VERI\*FACTU individual y en lote, cancelación si falla | Hecho |
| XML Facturae, PDF con QR, UBL y firma de documentos | Hecho |
| Preasiento de la factura y del cobro directo | Hecho |
| Remesa SEPA: generar, presentar, cargar, devolver, cerrar | Hecho |
| Preasiento de los cobros por remesa | Hecho: cada cobro se preasienta al cargar la remesa (*Debe banco / Haber cliente*). Los cobros de remesas cargadas antes de este cambio no tienen preasiento: se genera con la acción *Generar preasiento* del cobro |
| **Devolución con el cobro ya contabilizado** | **Por hacer, ver 9.1.** Hoy la devolución elimina el cobro y cancela su preasiento; si ya está contabilizado (cierre contable posterior al cargo) no se puede devolver |
| **Gastos de devolución** | **Por decidir.** No se registran ni lo que cobra el banco ni su repercusión al cliente. No forman parte de 9.1 |
| Cargo automático de la remesa | Hecho: el trabajo diario da por cargadas, en la fecha *Cargar el*, las remesas presentadas que no se han cargado a mano. Las que ya tenían las facturas cargadas por el trabajo y no tenían *Cargada el* la reciben en su siguiente ejecución |
| **Cargo anulado y trabajo diario** | **Por decidir.** Tras anular un cargo, el trabajo lo repite en su siguiente ejecución. En las remesas de pago se evita blanqueando la fecha, pero aquí *Cargar el* hace falta para calcular la fecha máxima de devolución |
| Evento de cargo en la agenda | **Revisar.** No se elimina al cargar ni al cerrar, a diferencia del evento de pago de las remesas de pago |
| Cargo con facturas devueltas o ya cargadas | Hecho: se saltan esas facturas y se cargan las demás |
| Secuencia SEPA | Todos los adeudos van como recurrentes (`RCUR`). No se distingue el primer adeudo (`FRST`) de un mandato |
| Envío del fichero al banco y lectura de devoluciones | Manual. No se leen los ficheros de devoluciones del banco (pain.002 / camt) |
| Factura desde el documento de venta | Por hacer. Ver *Proceso de venta de materiales y servicios* |

### 9.1. Por hacer: devoluciones de cobro con cierre contable

**Objetivo.** Poder devolver un recibo remesado cuyo cobro ya está contabilizado, y anular esa
devolución, de forma que la contabilidad refleje lo ocurrido.

**Qué se hará al devolver el recibo**

| Situación del cobro | Qué se hace |
|---|---|
| Sin preasiento, o con el preasiento pendiente y fecha contable igual o posterior al último cierre | Como ahora: se elimina el cobro y se cancela su preasiento. No se crea devolución |
| Con el preasiento contabilizado, o con fecha contable anterior al último cierre | El cobro se conserva y se crea una **devolución de cobro** con su preasiento (*Debe cliente / Haber banco*), con la fecha de la devolución |

**Qué se hará al anular la devolución** (indicar en la remesa que el recibo sí se ha cobrado)

| Situación | Qué se hace |
|---|---|
| No hay devolución de cobro, porque el cobro se eliminó | Como ahora: se crea un cobro nuevo |
| Hay devolución con el preasiento pendiente | Se borra la devolución y se cancela su preasiento. El cobro original vuelve a contar |
| Hay devolución con el preasiento contabilizado | La devolución se conserva. Se crea un **cobro nuevo** automático de clase *Remesa*, con la fecha del último cierre y su preasiento, y se anota en la devolución qué cobro la repuso |

La fecha del último cierre es válida porque el sistema da por cerrado lo anterior a esa fecha, no
la propia fecha.

**Estados de la factura.** Se usan las transiciones que ya hay:

- al devolver, de *Cobrada* a *Devuelta*, con el motivo `DevolverPagoRemesado`;
- al anular, de *Devuelta* a *Cobrada*, por el mismo camino que `TrasRealizarUnCobro`.

Esa lógica se separa de `TrasEliminarUnCobro` y `TrasRealizarUnCobro` para poder usarla sin borrar
ni insertar un cobro, y para que se siga recalculando el avance del contrato.

**Trabajo por fases**

1. **Modelo.**
   - Nueva tabla `DevolucionDeCobroDtm` en el esquema de ventas, que implementa `IUsaPreasiento`.
     Campos: cobro (FK única), recibo de la remesa o remesa (ver *Por confirmar*), fecha de
     devolución, importe, preasiento (único), cobro de reposición (opcional) y auditoría.
   - `CobroDeFaeDtm.IdFacturaRemesada` deja de ser único, porque un recibo puede tener un segundo
     cobro.
   - Migración de ambos cambios.
2. **Negocio *DevolucionDeCobro*.** Hace falta uno propio porque no puede haber dos preasientos
   vivos del mismo negocio y elemento, y el cobro ya tiene el suyo.
   - Alta en `enumNegocio` y sus textos, `NegociosDeSe`, `MetadatosDelNegocio` e `InzNegocio`.
   - En `ExtensorDePreasientos`: `Preasentar(DevolucionDeCobroDtm)`, con el concepto
     *Devolución: Remesa xxxx: Cobro yyyy*, y alta en `Referenciado`, `HayQueCancelarlo`, `Cliente`
     y los textos de cancelación.
3. **Lotes contables.**
   - `LoteContableConNcs`: añadir el negocio en `WriteAsiento`, `WriteCabecera`, `FechaDeEmision` y
     `enumCodigoConcepto`.
   - `LoteContableConContasol`: revisar que admite el negocio nuevo.
   - Los lotes no necesitan recorrer la tabla de devoluciones: recogen los preasientos pendientes, y
     el preasiento se crea al registrar la devolución. Si su fecha es anterior al último cierre, se
     ajusta sola a la fecha del cierre.
4. **Devolver y anular**, en `GestorDeFacturasEmtDeUnaRemesa.AlDevolverORetrocederUnaDevolucion`.
   - Aplicar las dos tablas anteriores.
   - Nueva función para obtener el cobro vivo del recibo: el que no tiene devolución.
   - **Anular cargo** da error si algún recibo de la remesa tiene devoluciones.
5. **Lo cobrado.**
   - `Cobrado()` resta las devoluciones.
   - Al registrar o borrar una devolución se vacían las cachés `Fae_Cobrado` y `Exp_Cobros`.
   - El filtro por importe cobrado de `FiltrosDeFacturasEmt` también resta las devoluciones.
6. **Interfaz.** En la edición de la factura emitida, un panel desplegable *Devoluciones de cobros*
   de solo consulta, como el de cobros, con DTO, gestor y controlador. Columnas: devuelto el, cobro,
   remesa, importe, preasiento y su estado, y repuesto por.
7. **Documentación.** Pasar a este manual el comportamiento final (pasos 7, 8d y 8e, marcha atrás y
   resumen contable).

**Por confirmar antes de empezar**

- **Qué guarda la devolución:** la remesa o el recibo de la remesa (`IdFacturaRemesada`). Se propone
  el recibo, porque de él se obtienen la remesa, la factura y el motivo.
- **Cuándo se crea la devolución:** solo cuando no se puede eliminar el cobro, como se describe
  aquí, o siempre. Crearla siempre deja un único camino y refleja el cargo y la devolución del
  extracto del banco.

**Fuera de este trabajo**

- Las **remesas de pago** (pagos rechazados ya contabilizados) tienen el mismo problema y se
  resolverían igual.
- Los **gastos de devolución**.
