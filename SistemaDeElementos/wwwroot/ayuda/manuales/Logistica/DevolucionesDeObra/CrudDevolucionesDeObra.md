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
```

| Estado | Qué significa | Qué se puede hacer |
|---|---|---|
| **DDO: En cumplimentación** | Preparándose; no ha entrado nada en el almacén. | Cambiar la cabecera y las líneas, *Enviar*, *Cancelar*. El almacenero, además, recibir. |
| **DDO: Enviado** | Enviada al almacén. | El almacenero: cambiar líneas pendientes, recibir (todo o una línea), *Rechazar*. |
| **DDO: Recibiendo** | Ya ha entrado algo. | El almacenero: añadir y recibir líneas pendientes, *Recibir* lo pendiente, anular recepciones, *Cerrar*. |
| **DDO: Cerrado** | Terminada. | Sólo consulta e impresión. |
| **DDO: Cancelado** | No se recibió. | Sólo consulta. |

**El almacenero** es quien tiene el permiso `CARACTERISTICA: Almacenero`, y además ha de gestionar el almacén (como en cualquier
movimiento de almacén). Sin la característica, los iconos de recibir y anular se ven desactivados, y si se intenta el sistema explica por
qué.

## La cabecera

- **Almacén**: a dónde vuelve el material (fija el centro gestor).
- **Expediente**: de qué obra vuelve. Ha de estar en una etapa en la que se le puedan asociar presupuestos o en ejecución, y ser de la
  misma sociedad que el almacén.
- **Devuelto el**: cuándo sale el material de la obra. Es la fecha a la que se reciben las líneas (si es posterior a hoy, hoy). No puede
  ser anterior o igual al último cierre contable de la sociedad del almacén.
- **A devolver**, **Recibido**, **Pendiente** y **Valor devuelto**: cifras calculadas de las líneas.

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

1. **Crear**: almacén, expediente y nombre. *Devuelto el* puede quedar vacía (se recibe hoy).
2. En el **Detalle** añada una línea por material: unitario (sólo **materiales**, unitarios cuya naturaleza es de la clase *Material*)
   y cantidad. Se comprueba que haya esa cantidad en la obra.
3. Cuando termine, transite con **DDO: Enviar**: la devolución pasa a *Enviado* y queda en manos del almacenero.

### ...para recibirla entera? (almacenero)

Opción **Recibir** del menú de la edición: entra todo lo pendiente en el almacén a la fecha de recepción y la devolución queda
**cerrada**. Si de algún material se devuelve más de lo que hay en la obra no se recibe nada.

### ...para recibir una línea? (almacenero)

Icono **Recibir** de la línea. La primera vez que se recibe algo la devolución pasa a **Recibiendo**.

### ...para deshacer una recepción? (almacenero)

Icono **Anular** de la línea recibida: borra su entrada en el almacén y la línea vuelve a estar pendiente. No se puede si hay un cierre
contable en la fecha de recepción o después, si su preasiento está contabilizado o si sin esa entrada el stock del almacén se quedaría
en negativo.

### ...para imprimirla?

**Imprimir seleccionado**: documento con el expediente de origen y el almacén de destino, y las líneas con su fecha de recepción y su
precio. Se anexa a los archivos de la devolución.

## Ten en cuenta

- El precio no se indica: lo calcula el sistema al recibir.
- Una devolución **cerrada** no se puede borrar ni modificar.
- Lo recibido, a su precio, **se descuenta de los gastos del expediente**.
