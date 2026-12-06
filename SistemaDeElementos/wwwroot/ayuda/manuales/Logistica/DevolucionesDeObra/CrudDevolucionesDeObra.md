# Gestión de devoluciones de obra

Una devolución de obra recoge el material que vuelve de la **obra de un expediente** a un **almacén**: al revés que la salida de obra.
Sus **líneas** dicen qué material y cuánto vuelve. Quien la prepara la **envía al almacén** y el **almacenero** la recibe, de una vez o
línea a línea. Cada línea entra en el almacén al **precio medio del material en la obra**, y lo recibido se descuenta de los gastos del
expediente.

Sirve para devolver material de cualquier origen: lo que salió del almacén con salidas de obra (aunque ya estén cerradas) y lo que se
compró directamente para la obra sin pasar por el almacén (pedidos recepcionados en el expediente). Para devolver lo que sobra de una
salida de obra que todavía se está sirviendo se puede usar también su acción **Devolver** (sobrante, al precio de salida de la línea).

## El ciclo de vida de una devolución de obra (resumen del flujo)

```mermaid
stateDiagram-v2
    [*] --> EnCumplimentacion
    EnCumplimentacion --> Cancelado: Cancelar
    EnCumplimentacion --> Enviado: Enviar
    Enviado --> Cancelado: Rechazar
    EnCumplimentacion --> Recibiendo: el almacenero recibe
    Enviado --> Recibiendo: el almacenero recibe
    Recibiendo --> Cerrado: Cerrar / Recibir (todo)
    Cerrado --> Recibiendo: Reabrir
```

| Estado | Qué significa | Qué se puede hacer |
|---|---|---|
| **DDO: En cumplimentación** | Preparándose; no ha entrado nada en el almacén. | Cambiar la cabecera y las líneas, *Enviar*, *Cancelar*. El almacenero, además, recibir. |
| **DDO: Enviado** | Enviada al almacén. | El almacenero: cambiar líneas pendientes, recibir (todo o una línea), *Rechazar*. |
| **DDO: Recibiendo** | Ya ha entrado algo. | El almacenero: añadir y recibir líneas pendientes, *Recibir* lo pendiente, anular recepciones, *Cerrar* (sólo el almacenero). |
| **DDO: Cerrado** | Terminada. | Consulta e impresión; el almacenero puede *Reabrir*la indicando por qué (vuelve a *Recibiendo*). |
| **DDO: Cancelado** | No se recibió. | Sólo consulta. |

**El almacenero** es quien tiene el permiso `CARACTERISTICA: Almacenero`, y además ha de gestionar el almacén (como en cualquier
movimiento de almacén). Sin la característica, los iconos de recibir y anular se ven desactivados, y si se intenta el sistema explica por
qué.

## La cabecera

- **Almacén**: a dónde vuelve el material (fija el centro gestor).
- **Expediente**: de qué obra vuelve. Ha de estar en una etapa en la que se le puedan asociar presupuestos o en ejecución, y ser de la
  misma sociedad que el almacén.
- **Devuelto el**: cuándo sale el material de la obra. Es la única fecha del documento: todas las líneas se reciben a esa fecha (si es
  posterior a hoy, hoy). Puede quedar en blanco mientras se cumplimenta: al pasar a *Enviado* (con *DDO: Enviar*, con el check
  *Dar por enviado* de una línea o al recibirla el almacenero) se le pone la fecha del día. No puede ser anterior o igual al último cierre
  contable de la sociedad del almacén.
- **A devolver**, **Recibido** y **Pendiente**, en una fila y en **euros**: lo recibido va a su precio de entrada
  en el almacén, lo pendiente al precio medio del material en la obra hoy (al que entraría), y lo que se devuelve es la suma de ambos.
  Lo recibido es lo que se descuenta de los gastos del expediente.

## El precio: precio medio del material en la obra

Cada línea entra en el almacén al **precio medio ponderado** del material en la obra del expediente a la fecha de recepción: el importe
de todo lo que ha entrado de ese material en la obra entre la cantidad entrada. Entra en la obra:

- lo **servido** desde los almacenes con salidas de obra, a su precio de salida, menos sus **sobrantes**;
- lo **comprado directamente** para la obra (entregas de pedidos en el expediente), a su precio y descuento, menos lo **devuelto al
  proveedor**.

Por ejemplo, si salieron del almacén 10 sacos a 5 € y se compraron directamente para la obra otros 10 a 7 €, se devuelven a 6 €. Las
devoluciones de obra salen a ese mismo precio, así que no lo cambian.

En una línea pendiente, **Precio** e **Importe** muestran el que tendría si se recibiera ahora; al recibirla se fija y ya no cambia.
**En obra** es lo que queda del material en la obra (lo entrado menos lo ya devuelto con devoluciones de obra): no se puede devolver
más.

## ¿Cómo hago...?

### ...para devolver material de una obra al almacén?

1. **Crear**: almacén, expediente y nombre. *Devuelto el* puede quedar vacía: al enviarla se le pone la fecha del día.
2. En el **Detalle** añada una línea por material (en el grid de líneas, columna *Material*; al editar una línea, arriba se ve la devolución a la que pertenece):
   - **Material**: sólo materiales (unitarios cuya naturaleza es de la clase *Material*).
   - **Devuelto el**: sólo informativa, la *Devuelto el* de la cabecera (en blanco si no la tiene, y entonces se toma hoy). La fecha de
     devolución es la del documento, no de cada línea.
   - **Cantidad**: al entrar en ella con un material nuevo elegido se propone lo que hay de él en la obra a esa fecha (lo entrado menos
     lo devuelto) y se muestra el precio de entrada; si no hay nada, se avisa de que a esa fecha no hay material a devolver. Mientras
     no se cambie el material, volver a entrar no pisa la cantidad escrita.
   - **Precio de entrada**: sólo se muestra; es el precio medio del material en la obra a esa fecha, al que entrará en el almacén (no el
     de salida, porque en la obra se mezclan compras directas, salidas de los almacenes y devoluciones).
   - **Dar por enviado**, **Dar por devuelto** y **Cerrar documento** (a la derecha, uno debajo del otro, sólo al crear la línea): con *Dar por enviado*, si
     la devolución está en cumplimentación pasa a *Enviado*; con *Dar por devuelto* pasa además a *Recibiendo* y la línea entra en el
     almacén. Al marcar *Dar por devuelto* se marca *Dar por enviado*, y al desmarcar éste se desmarca aquél: en cumplimentación no se
     puede dar por devuelta sin enviarla. *Dar por devuelto* sólo lo puede usar quien tiene la característica de almacenero y puede
     gestionar la devolución recibiéndose (si no, el servidor lo dice y no se crea la línea).
     Con **Cerrar documento** se recibe todo lo pendiente, esta línea incluida, y la devolución queda **cerrada** (como con la opción
     *Recibir*). Al marcarlo se marcan los otros dos, y al desmarcar cualquiera de ellos se desmarca; sin *Dar por devuelto* el servidor
     no deja cerrarla. *Dar por devuelto* sin cerrar sólo recibe esa línea.
   Al guardar se comprueba que haya esa cantidad en la obra.
3. Cuando termine, transite con **DDO: Enviar**: la devolución pasa a *Enviado* y queda en manos del almacenero.

### ...para recibirla entera? (almacenero)

Opción **Recibir** del menú de la edición: entra todo lo pendiente en el almacén a la fecha de recepción y la devolución queda
**cerrada**. Si de algún material se devuelve más de lo que hay en la obra no se recibe nada.

### ...para recibir una línea? (almacenero)

Icono **Recibir** de la línea. La primera vez que se recibe algo la devolución pasa a **Recibiendo**.

### ...para reabrir una devolución cerrada? (almacenero)

Transición **DDO: Reabrir**: pide el motivo (*Por qué se reabre el documento*) y la devolución vuelve a **Recibiendo**, donde se puede
recibir lo que quedó pendiente o anular recepciones. Sólo la aplica quien tiene la característica de almacenero; *DDO: Cerrar* tampoco
la puede aplicar nadie más.

### ...para deshacer una recepción? (almacenero)

Icono **Anular** de la línea recibida: borra su entrada en el almacén y la línea vuelve a estar pendiente. No se puede si hay un cierre
contable en la fecha de recepción o después, si su preasiento está contabilizado o si sin esa entrada el stock del almacén se quedaría
en negativo.

### ...para imprimirla?

**Imprimir seleccionado**: documento con el expediente de origen y el almacén de destino, y las líneas con su fecha de recepción y su
precio. Se anexa a los archivos de la devolución.

## Ten en cuenta

- El precio no se indica: lo calcula el sistema al recibir.
- Una devolución **cerrada** no se puede borrar ni modificar: el almacenero la reabre si hace falta.
- Lo recibido, a su precio, **se descuenta de los gastos del expediente**.

---

#### Detalle técnico

- Cabecera: `DevolucionDeObraDto` (*A devolver*, *Recibido* y *Pendiente* en la misma fila, a la derecha manteniendo el hueco de la
  izquierda) y `ExtensorDeDevolucionesDeObra.ValoresDeLaCabecera` (en euros; lo pendiente, al precio medio en la obra hoy).
- Línea: `LineaDeUnaDevolucionDeObraDto` (checks *Dar por enviado* / *Dar por devuelto* / *Cerrar documento*, sólo al crear) y
  `GestorDeLineasDeUnaDevolucionDeObra`: en `AntesDePersistir` rechaza dar por devuelta en cumplimentación sin enviarla y valida que
  pueda recibirla, y cerrarla sin recibirla; en `DespuesDePersistir` transita con `TransitarALaEtapa` y recibe la línea o, con
  *Cerrar documento*, todo lo pendiente (`ExtensorDeDevolucionesDeObra.RecibirTodo`).
- Cerrar y reabrir: `ExtensorDeDevolucionesDeObra.AntesDeCerrar` y `GestorDeDevolucionesDeObra.AntesDeTransitar` exigen la característica
  de almacenero. *DDO: Reabrir* se define en `InzDevolucionesDeObra` y se da al rol de gestor.
- ts: `wwwroot/ts/Logistica/DevolucionesDeObra.ts` (enlace de los tres checks y recarga tras crear la línea).
