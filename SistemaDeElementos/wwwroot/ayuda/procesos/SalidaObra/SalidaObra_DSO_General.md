# Flujo del negocio 'Salidas de obra' para el tipo 'DSO: General'

Una salida de obra recoge el material que se necesita de un almacén para llevarlo a la obra de un expediente. La cumplimenta un usuario (por ejemplo desde el móvil, en la propia obra) o el almacenero, indicando para cuándo se necesita (**Entregarla el**); quien la cumplimenta la envía al almacén (**DSO: Solicitar**) y el **almacenero** la sirve, de una vez o en varias entregas. Lo que sobra en la obra vuelve al almacén como **sobrante**. El estado inicial del tipo es **DSO: En cumplimentación**.

El expediente ha de estar en una etapa en la que se le puedan asociar presupuestos (`EXP_Etapa_Asociar_Presupuestos`) o en ejecución (`EXP_Etapa_Ejecucion`), y ser de la misma sociedad que el almacén.

**Quién hace qué.** Servir (todo, una línea o parte), añadir o cambiar líneas una vez solicitada, anular salidas y devolver o anular sobrantes sólo lo puede hacer quien tiene la **característica de almacenero**: el permiso `CARACTERISTICA: Almacenero` (ver *Modelo de seguridad*). Quien no la tiene cumplimenta la salida y la envía con *DSO: Solicitar*; si intenta servir, el sistema le dice que no puede y que la envíe. Un almacenero puede servir directamente una salida que aún está en cumplimentación.

Las transiciones marcadas **(manual)** las aplica el usuario desde la salida. Las marcadas **(sistema)**, con el sufijo **(Auto)**, las aplica el propio sistema al servir.

## Flujo

```mermaid
stateDiagram-v2
    [*] --> EnCumplimentacion
    EnCumplimentacion --> Cancelado: Cancelar
    EnCumplimentacion --> Solicitado: Solicitar
    Solicitado --> Cancelado: Rechazar
    EnCumplimentacion --> Solicitado: Solicitar (Auto)
    Solicitado --> Sirviendo: Servir (Auto)
    Sirviendo --> Cerrado: Cerrar / Cerrar (Auto)
    Cerrado --> Sirviendo: Reabrir
```

| Estado | Etapa | Observaciones |
|---|---|---|
| DSO: En cumplimentación | `DSO_Etapa_Cumplimentacion` | Estado inicial. Quien la cumplimenta edita la cabecera y las líneas. Todavía no ha salido nada del almacén. |
| DSO: Solicitado | `DSO_Etapa_Solicitado` | Enviada al almacén. La cabecera ya no se cambia; las líneas sólo las cambia el almacenero, que es quien la sirve o la rechaza. |
| DSO: Sirviendo | `DSO_Etapa_Sirviendo` | Ha salido algo del almacén. El almacenero sigue sirviendo lo pendiente, anula salidas y devuelve o anula sobrantes. |
| DSO: Cerrado | `DSO_Etapa_Cerrado` | Estado terminado. No se pueden borrar ni modificar sus líneas, salidas ni sobrantes (el icono de anular sobrante se ve desactivado): lo que sobre se devolverá con un documento de devolución de obra, o se reabre con *DSO: Reabrir*. |
| DSO: Cancelado | `DSO_Etapa_Cancelacion` | Estado final: se cancela o se rechaza antes de servir nada. |

## Qué se puede pedir

Sólo **materiales**: unitarios cuya naturaleza es de la clase *Material*. Los servicios no salen del almacén: la lista de unitarios de la línea sólo muestra materiales y el servidor rechaza cualquier otro.

## Fechas

- **Solicitado el**: cuándo se pide; si no se indica al crearla, hoy.
- **Entregarla el**: para cuándo se necesita; si no se indica al crearla, hoy. No puede ser anterior a hoy.
- **Stock** de cada línea: el del material en el almacén a la fecha en que sale: su *Servida el* (la del movimiento si se ha servido, la indicada si no) o, si no la tiene, hoy, ya que no se sabe lo que habrá en el futuro. Se recalcula al salir de la cantidad y al cambiar *Servida el* si ya hay cantidad. Es la fecha a la que se valida el stock al servir. En una pendiente, si es menor que lo pedido no se podrá servir sin una compra previa.
- **Servida el** de cada línea: el día en que se sirve, que es el del movimiento de salida del almacén (la *Entregarla el* de la cabecera es cuándo se necesita en la obra). Se puede indicar al crear o modificar la línea mientras no se sirve: ha de ser posterior al último cierre contable y no posterior a hoy. Al servir (todo, la línea o una entrega parcial) se usa ésta y, si está en blanco, la del día. Una línea está servida si tiene su movimiento de salida; servida ya no se cambia: si hay un error, anule la salida (si su preasiento está pendiente de contabilizar), devuelva el sobrante, haga una devolución de obra o cancele la salida. Al anular la salida se queda como la indicada.
- **Devuelto el** de cada línea: la fecha de su último sobrante.

## Transiciones

### DSO: En cumplimentación ---> DSO: Solicitar --> DSO: Solicitado  (manual)
Quien la cumplimenta la envía al almacén. Ha de tener alguna línea pendiente.

### DSO: En cumplimentación ---> DSO: Cancelar --> DSO: Cancelado  (manual)
Se desiste de la salida. Pide el motivo. No se puede si tiene alguna línea servida.

### DSO: Solicitado ---> DSO: Rechazar --> DSO: Cancelado  (manual)
El almacén no la atiende. Pide el motivo.

### Del sistema: una por cada cambio de etapa
El sistema cambia de etapa con estas transiciones, una tras otra cuando hace falta (al servir una salida en cumplimentación pasa primero a
solicitada y después a sirviendo, y en los hitos quedan los dos cambios):
- **DSO: En cumplimentación ---> DSO: Solicitar (Auto) --> DSO: Solicitado**: el almacenero empieza a servir una salida que nadie ha
  enviado al almacén.
- **DSO: Solicitado ---> DSO: Servir (Auto) --> DSO: Sirviendo**: se sirve la primera línea (o parte), o todo.
- **DSO: Sirviendo ---> DSO: Cerrar (Auto) --> DSO: Cerrado**: se ha servido todo con la opción *Servir*.

### Servir todo: hasta DSO: Cerrado  (sistema)
Opción **Servir** del menú de la edición (sólo el almacenero): la salida pasa a sirviendo (si no lo estaba), se sirve todo lo pendiente
y queda cerrada.
- Cada línea sale a su fecha de servicio (ver *Fechas*).
- Se valida el stock de cada material, acumulando por fecha lo que se pide de él en varias líneas; si no hay bastante de alguno no se sirve nada y hay que usar la entrega parcial de la línea.
- Se valida que no haya un cierre contable en esas fechas o después.
- Por cada línea se crea su **salida del almacén** (tipo de movimiento *Consumo*), valorada al precio medio vigente, que se guarda en la línea como **precio de salida**; se **preasienta** y se **barren** los movimientos posteriores (ver *Contabilidad*).
- Si la salida ya se estaba sirviendo, sirve lo pendiente y la cierra.

### Servir una línea o parte: hasta DSO: Sirviendo  (sistema)
Al servir una línea (icono **Servir**, toda la cantidad pedida) o parte de ella (icono **Parcial**, modal de entrega parcial), sólo el almacenero. La salida pasa a sirviendo si no lo estaba (desde cumplimentación, pasando por solicitado). Si ya se está sirviendo no transita.
- La entrega parcial muestra el almacén y el expediente, el material, la fecha de servida (no posterior a hoy; al cambiarla se recalcula el stock), el stock disponible a esa fecha y propone como cantidad lo que se puede servir: lo pedido o, si no hay bastante, el stock.
- Si se sirve menos de lo pedido, la línea se queda con lo servido y **lo que falta pasa a una línea nueva** pendiente de servir, con la misma fecha de entrega: así cada entrega tiene su fecha de salida.

### Al crear una línea: checks Dar por solicitado, Dar por servido y Cerrar documento  (sistema)
En la modal de crear una línea, tras grabarla y en la misma operación:
- **Dar por solicitado**: si la salida está en cumplimentación pasa a *DSO: Solicitado* (`DSO_Etapa_Cumplimentacion` → `DSO_Etapa_Solicitado`, con *DSO: Solicitar (Auto)*).
- **Dar por servido** (marca también *Dar por solicitado*; en cumplimentación no se admite sin él): si está solicitada pasa a *DSO: Sirviendo* (`DSO_Etapa_Solicitado` → `DSO_Etapa_Sirviendo`, con *DSO: Servir (Auto)*) y se sirve todo lo pendiente como en *Servir todo*, pero sin cerrarla: sigue sirviéndose. Antes de grabar nada el servidor exige que el usuario sea almacenero; si no, o si falta stock, da el error y la línea no se crea.
- **Cerrar documento** (marca también los dos anteriores; al desmarcar cualquiera de ellos se desmarca; sin *Dar por servido* el servidor lo rechaza): tras servir todo lo pendiente, la salida se cierra (*DSO: Cerrar (Auto)*).

### DSO: Sirviendo ---> DSO: Cerrar --> DSO: Cerrado  (manual)
Se da por terminada la salida. Ha de tener algo servido; las líneas pendientes se quedan sin servir. Sólo el almacenero: cerrarla, igual
que servirla, exige la característica de almacenero (también al cerrarla el sistema tras servirlo todo, que siempre lo hace el almacenero).

### DSO: Cerrado ---> DSO: Reabrir --> DSO: Sirviendo  (manual)
El almacenero reabre una salida cerrada para seguir sirviendo, anular salidas o devolver y anular sobrantes. Pide el motivo: **Por qué se reabre el documento**. Si quien la aplica no tiene la característica de almacenero, da el error y no transita. Sale de un estado terminado, así que no se deduce del flujo: el inicializador (*Maestros de salidas de obra*) la da expresamente al rol de gestor de cada tipo (`InzRolesDelTipo.AnadirTransicionesAlGestor`).

## Mientras se sirve (sólo el almacenero)

- **Añadir líneas**: el almacenero puede añadir o cambiar líneas pendientes con la salida solicitada o sirviéndose; a quien no es almacenero el sistema se lo impide y le dice por qué.
- **Anular** una línea servida: se borra su salida del almacén (y su preasiento) y la línea vuelve a estar pendiente. No se puede si tiene sobrantes, si hay un cierre contable en la fecha de salida o después, o si su preasiento está contabilizado.
- **Devolver** una línea servida: modal de devolución de sobrante con la fecha (por defecto la de salida) y la cantidad (por defecto lo que queda en la obra). Crea el **sobrante** y su **entrada en el almacén** (tipo *Devolución de consumo*) al precio de salida de la línea, con su preasiento y el barrido.
- **Anular** un sobrante: se borran su entrada en el almacén y el sobrante. Sólo si no hay un cierre contable en la fecha en la que se devolvió o después, y su preasiento no está contabilizado.
- Cuando no se deja modificar una salida o un sobrante por un cierre o un preasiento contabilizado, hay que hacer una nueva salida de obra o un documento de devolución de obra.

## Seguridad

Además de la característica de almacenero, como en cualquier negocio con flujo (ver *Modelo de seguridad*):
- Quien cumplimenta: el tipo y el CG en modo gestor, el estado *DSO: En cumplimentación* y las transiciones *DSO: Solicitar*, *DSO: Cancelar* y *DSO: Reabrir* (rol de gestor del tipo).
- El almacenero: además, los estados *DSO: Solicitado* y *DSO: Sirviendo* (para añadir líneas y servir), las transiciones *DSO: Rechazar* y *DSO: Cerrar*, y el permiso `CARACTERISTICA: Almacenero`. *DSO: Cerrar* y *DSO: Reabrir* exigen, además del permiso a la transición, la característica de almacenero.

## Contabilidad

Si la sociedad usa preasientos de almacén y el almacén **no** usa la variación de existencias:

| Movimiento | Debe | Haber |
|---|---|---|
| Salida a obra | Cuenta de consumo del tipo del expediente (si no la tiene, la de gasto de la naturaleza del material) | Existencias del almacén (3xx) |
| Sobrante | Existencias del almacén (3xx) | Cuenta de consumo del tipo del expediente (o de gasto de la naturaleza) |

Si el almacén usa la variación de existencias no se preasienta (se cuadra en el cierre contable), como las ventas.

## En el expediente

El apartado **Entregas de almacén** del expediente muestra las líneas servidas a su obra, con lo devuelto; lo servido menos lo devuelto, al precio de salida, suma en los gastos del expediente.
