# Proceso de salida de material a obra

Cómo sale material de un almacén a la obra de un expediente y cómo vuelve lo que sobra. El negocio es **Salidas de obra**
(`enumNegocio.SalidaObra`, prefijo DSO). El flujo detallado por estados está en `wwwroot/ayuda/procesos/SalidaObra/SalidaObra_DSO_General.md`
y la ayuda de la pantalla en `wwwroot/ayuda/manuales/Logistica/SalidasDeObra/CrudSalidasDeObra.md`.

## 1. Visión general

```
USUARIO DE OBRA ──► SALIDA DE OBRA ──► (Solicitar) ──► ALMACENERO ──► SIRVE (total o en varias entregas) ──► MOVIMIENTO "Consumo"
                    material, cantidad,                              precio de salida = precio medio            │  preasiento: consumo de
                    para cuándo, stock                                                                          │  la obra / existencias
                                                                                                                ▼
                                              SOBRANTE ◄── DEVOLVER (almacenero) ◄── lo que sobra en la obra   GASTOS DEL EXPEDIENTE
                                              movimiento "Devolución de consumo", mismo precio de salida       (servido - devuelto)
```

Dos maneras de trabajar, con el mismo negocio:

- **Empresa con almacén propio**: el jefe de obra (o cualquier usuario, también desde el móvil) cumplimenta la salida y la envía al
  almacén con *DSO: Solicitar*; el almacenero la sirve.
- **Empresa pequeña**: quien pide es el propio almacenero y la sirve directamente desde cumplimentación, sin solicitarla.

Lo que distingue a uno de otro es la **característica de almacenero** (`CARACTERISTICA: Almacenero`, ver
`wwwroot/ayuda/seguridad/ModeloDeSeguridad.md`, apartado 2.6): sólo quien la tiene sirve, añade líneas una vez solicitada, anula salidas y
devuelve o anula sobrantes.

## 2. Documentos que intervienen

| Documento | Clase / tabla | Qué guarda | Quién lo crea |
|---|---|---|---|
| Salida de obra | `SalidaDeObraDtm` / `LOGISTICA.SALIDAOBRA` | Almacén de origen, expediente de destino, *Solicitado el*, *Entregarla el* | El usuario de obra o el almacenero |
| Línea | `LineaDeUnaSalidaDeObraDtm` / `SALIDAOBRA_LINEA` | Material (sólo naturaleza de clase *Material*), cantidad, *Entregar el*, y al servirla *Salida el* y el precio de salida | Quien cumplimenta; el sistema al servir parcialmente (la línea con lo pendiente) |
| Sobrante | `SobranteDeObraDtm` / `SALIDAOBRA_SOBRANTE` | Línea servida, fecha de devolución, cantidad y precio (el de salida) | El almacenero con *Devolver* |
| Movimiento de almacén | `MovimientoDeAlmacenDtm` (`IdLineaDeSalidaDeObra` / `IdSobranteDeObra`) | Salida (tipo *Consumo*) de cada línea servida; entrada (*Devolución de consumo*) de cada sobrante | El sistema |
| Preasiento | `PreasientoDtm` del negocio de almacén | Consumo de la obra contra existencias (y al revés el sobrante) | El sistema, si la sociedad usa preasientos y el almacén no usa la variación de existencias |

## 3. El proceso paso a paso

### Paso 1. Cumplimentar

Almacén, expediente (en una etapa en la que se le puedan asociar presupuestos o en ejecución, y de la misma sociedad que el almacén) y
nombre. *Solicitado el* y *Entregarla el* pueden quedar vacías; *Solicitado el* es obligatoria a partir de solicitado: al solicitarla o al empezar a servirla, si no tiene, se pone la de hoy, y no puede ser anterior o igual al último cierre contable ni posterior a *Entregarla el*. Cada línea propone
como *Entregar el* la de la cabecera y muestra el **stock** del material a esa fecha, para saber si se podrá servir sin una compra previa.

### Paso 2. Solicitar (si quien pide no es almacenero)

*DSO: Solicitar* pasa la salida a **Solicitado**: la cabecera ya no se cambia y las líneas sólo las cambia el almacenero. El almacén la
puede rechazar con *DSO: Rechazar* (pide el motivo).

### Paso 3. Servir (almacenero)

- **Servir** (menú de la edición): sale todo lo pendiente, cada línea a su fecha (su *Entregar el* si no es posterior a hoy; si no, hoy),
  validando el stock acumulado por material y fecha, y la salida queda **cerrada**.
- **Servir** una línea o **Parcial**: la modal de entrega parcial propone lo que se puede servir según el stock a la fecha elegida; lo que no
  se sirve pasa a una línea nueva pendiente. La primera vez la salida pasa a **Sirviendo**.

Cada línea servida crea su salida del almacén valorada al **precio medio** vigente, que se guarda en la línea como precio de salida; se
preasienta y se barren los movimientos posteriores.

### Paso 4. Devolver sobrante (almacenero, con la salida sirviéndose)

*Devolver* en una línea servida: fecha (por defecto la de salida) y cantidad (por defecto lo que queda en la obra). Crea el sobrante y su
entrada en el almacén al precio de salida de la línea.

### Paso 5. Cerrar

*DSO: Cerrar* (o automáticamente al servirlo todo con la opción *Servir*). Una salida cerrada no se toca: lo que sobre después se devolverá
con un documento de devolución de obra (**por hacer**).

## 4. Marcha atrás

| Qué | Cómo | Cuándo no se puede |
|---|---|---|
| Una salida de una línea | *Anular* en la línea servida: se borra el movimiento (y su preasiento) y la línea vuelve a estar pendiente | Si tiene sobrantes, si hay un cierre contable en la fecha de salida o después, o si su preasiento está contabilizado |
| Un sobrante | *Anular* en el grid de sobrantes | Si hay un cierre contable en la fecha de devolución o después, o su preasiento está contabilizado |
| Toda la salida antes de servir | *DSO: Cancelar* (en cumplimentación) o *DSO: Rechazar* (solicitada) | Si tiene algo servido |

Cuando el periodo está cerrado o el preasiento contabilizado hay que hacer una nueva salida de obra o un documento de devolución de obra.

## 5. Resumen contable

| Movimiento | Debe | Haber |
|---|---|---|
| Salida a obra | Cuenta de consumo del tipo del expediente (o gasto de la naturaleza) | Existencias del almacén (3xx) |
| Sobrante | Existencias del almacén (3xx) | Cuenta de consumo del tipo del expediente (o gasto de la naturaleza) |

Con variación de existencias no se preasienta (se cuadra en el cierre contable). En el expediente, lo servido menos lo devuelto al precio de
salida suma en los **gastos** y se ve en el apartado *Entregas de almacén*.

## 6. Lo que falta

- **Documento de devolución de obra**: para devolver material de una salida ya cerrada o en un periodo cerrado.
- El precio de salida guardado en la línea no se actualiza si un movimiento anterior insertado después cambia el precio medio (el barrido
  recalcula el movimiento, no la línea).
