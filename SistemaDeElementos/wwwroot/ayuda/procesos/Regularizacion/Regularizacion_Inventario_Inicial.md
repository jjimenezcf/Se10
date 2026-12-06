# Flujo del negocio 'Regularizaciones de almacén' para el tipo 'Inventario Inicial'

Una regularización de almacén recoge un recuento de existencias de un almacén. El tipo **Inventario Inicial** (sigla `INV`) sirve para dar de alta el stock inicial de un almacén: al aplicarlo, cada línea del recuento genera un movimiento de stock inicial. El estado inicial del tipo es **RAL: Abierto**.

Los tres tipos de regularización (*Inventario Inicial*, *Recuentos* y *Ajustes de precio*) comparten el mismo flujo de estados.

## Flujo

```mermaid
stateDiagram-v2
    [*] --> Abierto
    Abierto --> Recontando: Iniciar
    Abierto --> Cancelado: Cancelar
    Recontando --> Aplicado: Aplicar
    Recontando --> Abierto: Devolver
```

| Estado | Etapa | Observaciones |
|---|---|---|
| RAL: Abierto | `RAL_Inicial` | Estado inicial. Se crea la regularización y se prepara; aún no hay recuento. |
| RAL: Recontando | `RAL_Recontando` | El almacén está bloqueado en inventario y se introducen las líneas del recuento. |
| RAL: Aplicado | `RAL_Cerrado` | Estado terminado: el recuento está aplicado. |
| RAL: Cancelado | `RAL_Cancelar` | Estado final: la regularización no se llevó a cabo. |

## Transiciones

### RAL: Abierto ---> RAL: Iniciar --> RAL: Recontando
Empieza el recuento.
- El almacén debe estar **abierto** (*ALM: Abierto*); si no, no deja.
- Pasa el almacén a **ALM: En inventario** (transición del sistema *Inventariar*), con lo que deja de admitir movimientos normales.
- Solo puede haber una regularización en curso (abierta o recontando) por almacén; se comprueba ya al crearla.

### RAL: Abierto ---> RAL: Cancelar --> RAL: Cancelado
Descarta la regularización. Pide el **motivo de cancelación**. No ejecuta ninguna comprobación ni cambio propio: solo cambia de estado.

### RAL: Recontando ---> RAL: Aplicar --> RAL: Aplicado
Da por bueno el recuento y lo aplica.
- En el **inventario inicial**, antes de transitar crea un movimiento de **stock inicial** por cada línea del recuento (almacén, unitario, cantidad y precio de la línea, con la fecha de creación de la regularización como fecha de realización).
- Tras transitar devuelve el almacén a **ALM: Abierto** (transición del sistema *Inventario aplicado*).

### RAL: Recontando ---> RAL: Devolver --> RAL: Abierto
Cancela el recuento y vuelve a la preparación.
- No deja si la regularización ya tiene **líneas de recuento**: hay que borrarlas antes.
- Tras transitar devuelve el almacén a **ALM: Abierto**.

## Comportamiento común a todas las transiciones
- Cada transición queda anotada en el historial (hitos) de la regularización.
- Solo pueden aplicarla los usuarios con permiso sobre la transición.
- Sólo el **almacenero** (característica `CARACTERISTICA: Almacenero`) crea, modifica o borra la regularización y sus líneas, aplica sus transiciones y prepara, importa o aplica el recuento: los movimientos de stock inicial, regularización y ajuste de precio sólo los genera él.
- Mientras la regularización está en curso el almacén no se puede cerrar ni cancelar.
- Además, pueden existir **acciones de transición** definidas por el parametrizador (se ven al pinchar la flecha en el visor de flujo del estado), que se ejecutan antes o después de las anteriores.
