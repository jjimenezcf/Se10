# Flujo del negocio 'Devoluciones de obra' para el tipo 'DDO: General'

Una devolución de obra recoge el material que vuelve de la obra de un expediente a un almacén, al revés que la salida de obra. La
cumplimenta un usuario o el almacenero; quien la cumplimenta la envía al almacén (**DDO: Enviar**) y el **almacenero** la recibe, de una
vez o línea a línea. Cada línea entra en el almacén al **precio medio ponderado del material en la obra**. El estado inicial del tipo es
**DDO: En cumplimentación**.

El expediente ha de estar en una etapa en la que se le puedan asociar presupuestos (`EXP_Etapa_Asociar_Presupuestos`) o en ejecución
(`EXP_Etapa_Ejecucion`), y ser de la misma sociedad que el almacén.

**Quién hace qué.** Recibir (todo o una línea), añadir o cambiar líneas una vez enviada y anular recepciones sólo lo puede hacer quien
tiene la **característica de almacenero** (`CARACTERISTICA: Almacenero`) y gestiona el almacén. Quien no la tiene cumplimenta la
devolución y la envía con *DDO: Enviar*. Un almacenero puede recibir directamente una devolución que aún está en cumplimentación.

Las transiciones marcadas **(manual)** las aplica el usuario desde la devolución. Las marcadas **(sistema)**, con el sufijo **(Auto)**,
las aplica el propio sistema al recibir.

## Flujo

```mermaid
stateDiagram-v2
    [*] --> EnCumplimentacion
    EnCumplimentacion --> Cancelado: Cancelar
    EnCumplimentacion --> Enviado: Enviar
    Enviado --> Cancelado: Rechazar
    EnCumplimentacion --> Enviado: Enviar (Auto)
    Enviado --> Recibiendo: Recibir (Auto)
    Recibiendo --> Cerrado: Cerrar / Cerrar (Auto)
    Cerrado --> Recibiendo: Reabrir
```

| Estado | Etapa | Observaciones |
|---|---|---|
| DDO: En cumplimentación | `DDO_Etapa_Cumplimentacion` | Estado inicial. Quien la cumplimenta edita la cabecera y las líneas. Todavía no ha entrado nada en el almacén. |
| DDO: Enviado | `DDO_Etapa_Enviado` | Enviada al almacén. La cabecera ya no se cambia; las líneas sólo las cambia el almacenero, que es quien la recibe o la rechaza. |
| DDO: Recibiendo | `DDO_Etapa_Recibiendo` | Ha entrado algo en el almacén. El almacenero sigue recibiendo lo pendiente y anula recepciones. |
| DDO: Cerrado | `DDO_Etapa_Cerrado` | Estado terminado. No se pueden borrar ni modificar sus líneas ni sus recepciones; el almacenero la puede reabrir con *DDO: Reabrir*. |
| DDO: Cancelado | `DDO_Etapa_Cancelacion` | Estado final: se cancela o se rechaza antes de recibir nada. |

## Precio de entrada: precio medio ponderado en la obra

A la fecha de recepción, por material y expediente: (importe de lo servido con salidas de obra − importe de sus sobrantes + importe de
lo recepcionado de pedidos en el expediente, con su descuento, − lo devuelto al proveedor) / (cantidad de lo mismo). Lo que vuelve con
devoluciones de obra sale a ese precio y no lo cambia. Si no ha entrado nada del material en la obra no se puede devolver.

**En obra**: lo entrado menos lo recibido con devoluciones de obra hasta esa fecha. Una línea no puede devolver más (se valida al
guardarla y al recibirla, acumulando las líneas del mismo material).

## Transiciones

### DDO: En cumplimentación ---> DDO: Enviar --> DDO: Enviado  (manual)
Quien la cumplimenta la envía al almacén. Ha de tener alguna línea pendiente. Si la cabecera no tiene *Devuelto el*, se le pone la
fecha del día y queda grabada.

### DDO: En cumplimentación ---> DDO: Cancelar --> DDO: Cancelado  (manual)
Se desiste de la devolución. Pide el motivo. No se puede si tiene alguna línea recibida.

### DDO: Enviado ---> DDO: Rechazar --> DDO: Cancelado  (manual)
El almacén no la acepta. Pide el motivo.

### Del sistema: una por cada cambio de etapa
El sistema cambia de etapa con estas transiciones, una tras otra cuando hace falta (al recibir una devolución en cumplimentación pasa
primero a enviada y después a recibiendo, y en los hitos quedan los dos cambios):
- **DDO: En cumplimentación ---> DDO: Enviar (Auto) --> DDO: Enviado**: el almacenero empieza a recibir una devolución que nadie ha
  enviado al almacén. Como al enviarla a mano, sin *Devuelto el* se le pone la fecha del día.
- **DDO: Enviado ---> DDO: Recibir (Auto) --> DDO: Recibiendo**: se recibe la primera línea, o todo.
- **DDO: Recibiendo ---> DDO: Cerrar (Auto) --> DDO: Cerrado**: se ha recibido todo con la opción *Recibir*.

### Recibir todo: hasta DDO: Cerrado  (sistema)
Opción **Recibir** del menú de la edición (sólo el almacenero): la devolución pasa a recibiendo (si no lo estaba), se recibe todo lo
pendiente y queda cerrada.
- Las líneas entran a la fecha de recepción: *Devuelto el* de la cabecera (la única fecha del documento) si no es posterior a hoy; si no, o si está en blanco, hoy.
- Se valida lo que hay de cada material en la obra; si de alguno se devuelve más, no se recibe nada.
- Se valida que no haya un cierre contable en esa fecha o después.
- Por cada línea se crea su **entrada en el almacén** (tipo de movimiento *Devolución de consumo*) al precio medio en la obra, que se
  guarda en la línea; se **preasienta** y se **barren** los movimientos posteriores.

### Recibir una línea: hasta DDO: Recibiendo  (sistema)
Al recibir una línea (icono **Recibir**), sólo el almacenero. La devolución pasa a recibiendo si no lo estaba (desde cumplimentación,
pasando por enviado). Si ya se está recibiendo no transita.

### Al crear una línea: checks Dar por enviado, Dar por devuelto y Cerrar documento  (sistema)
En la modal de crear una línea, tras grabarla y en la misma operación:
- **Dar por enviado**: si la devolución está en cumplimentación pasa a *DDO: Enviado* (`DDO_Etapa_Cumplimentacion` → `DDO_Etapa_Enviado`).
- **Dar por devuelto** (marca también *Dar por enviado*; en cumplimentación no se admite sin él): además pasa a *DDO: Recibiendo* (`DDO_Etapa_Enviado` → `DDO_Etapa_Recibiendo`) y la línea entra
  en el almacén a la fecha de la devolución. Antes de grabar nada el servidor exige que el usuario sea almacenero y tenga permiso al estado
  de recibiendo (puede tener el del estado inicial para crear y no el de recibiendo); si no, da el error y la línea no se crea.
- **Cerrar documento** (marca también los otros dos; al desmarcar cualquiera de ellos se desmarca): se recibe todo lo pendiente, esta
  línea incluida, y la devolución pasa a *DDO: Cerrado* (`DDO_Etapa_Recibiendo` → `DDO_Etapa_Cerrado`), como con la opción *Recibir*. Sin
  *Dar por devuelto* el servidor da el error "No se puede cerrar la devolución de obra ... sin recibirla" y no crea la línea. *Dar por
  devuelto* sin cerrar sólo recibe esa línea y deja la devolución recibiéndose.

### DDO: Recibiendo ---> DDO: Cerrar --> DDO: Cerrado  (manual)
Se da por terminada la devolución. Ha de tener algo recibido; las líneas pendientes se quedan sin recibir. Sólo el almacenero: cerrarla, igual que
recibirla, exige la característica de almacenero (también al cerrarla el sistema tras recibirlo todo, que siempre lo hace el almacenero).

### DDO: Cerrado ---> DDO: Reabrir --> DDO: Recibiendo  (manual)
El almacenero reabre una devolución cerrada para recibir lo que quedó pendiente o anular recepciones. Pide el motivo: **Por qué se reabre
el documento**. Si quien la aplica no tiene la característica de almacenero, da el error y no transita. Sale de un estado terminado, así
que no se deduce del flujo: el inicializador (*Maestros de devoluciones de obra*) la da expresamente al rol de gestor del tipo.

## Mientras se recibe (sólo el almacenero)

- **Añadir líneas**: el almacenero puede añadir o cambiar líneas pendientes con la devolución enviada o recibiéndose.
- **Anular** una línea recibida: se borra su entrada en el almacén (y su preasiento) y la línea vuelve a estar pendiente. No se puede si
  hay un cierre contable en la fecha de recepción o después, o si su preasiento está contabilizado.

## Seguridad

Además de la característica de almacenero y de ser gestor del almacén, como en cualquier negocio con flujo (ver *Modelo de seguridad*):
- Quien cumplimenta: el tipo y el CG en modo gestor, el estado *DDO: En cumplimentación* y las transiciones *DDO: Enviar* y *DDO: Cancelar*.
- El almacenero: además, los estados *DDO: Enviado* y *DDO: Recibiendo*, y las transiciones *DDO: Rechazar*, *DDO: Cerrar* y *DDO: Reabrir* (las
  dos últimas, además del permiso, exigen la característica de almacenero).

## Contabilidad

Si la sociedad usa preasientos de almacén y el almacén **no** usa la variación de existencias, como un sobrante de obra:

| Movimiento | Debe | Haber |
|---|---|---|
| Devolución de obra | Existencias del almacén (3xx) | Cuenta de consumo del tipo del expediente (si no la tiene, la de gasto de la naturaleza del material) |

Si el almacén usa la variación de existencias no se preasienta (se cuadra en el cierre contable).

## En el expediente

Lo recibido, al precio de cada línea, **se descuenta de los gastos del expediente**.
