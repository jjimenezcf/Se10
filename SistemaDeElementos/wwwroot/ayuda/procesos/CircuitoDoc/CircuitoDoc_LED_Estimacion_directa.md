# Flujo del negocio 'Circuitos documentales' para el tipo 'LED: Estimación directa'

Un lote de estimación directa agrupa las facturas emitidas, las facturas recibidas y los pagos de un periodo para la declaración en estimación directa. Su tipo está registrado en el parámetro `CAD_Tipo_Para_Estimacion_Directa`. El estado inicial del tipo es **LED: Pendiente**.

## Flujo

```mermaid
flowchart TD
    P([LED: Pendiente]) -->|LED: Contabilizar| C([LED: Contabilizado])
    P -->|LED: Tras desvincular| N([LED: No contabilizado])
    C -->|LED: Descontabilizar| N
```

| Estado | Etapa | Observaciones |
|---|---|---|
| LED: Pendiente | `CAD_Etapa_Abierto` | Estado inicial. Se le vinculan facturas y pagos. |
| LED: Contabilizado | `CAD_Etapa_Cerrado` | Estado terminado. |
| LED: No contabilizado | `CAD_Etapa_Cancelado` | Estado final: lote anulado; sus documentos vuelven a estar pendientes de estimación directa. |

## Transiciones

### LED: Pendiente ---> LED: Contabilizar --> LED: Contabilizado  (manual)
Da por contabilizado el lote. No ejecuta ninguna comprobación ni cambio propio: solo cambia de estado.

### LED: Pendiente ---> LED: Tras desvincular --> LED: No contabilizado  (sistema)
Anula el lote pendiente. La aplica el sistema al **eliminar el cierre contable** del autónomo, con la opción **Anular estimación** o cuando el lote se queda **sin documentos vinculados** (se desvincula el último).
- Tras transitar **elimina los vínculos** del lote con sus facturas emitidas, facturas recibidas y pagos: todos vuelven a estar pendientes de estimación directa.

### LED: Contabilizado ---> LED: Descontabilizar --> LED: No contabilizado  (sistema)
Deshace la contabilización. La aplica el sistema al **eliminar el cierre contable** del autónomo o con la opción **Anular estimación**.
- Antes de transitar deja la traza «Anulación de contabilización» indicando que las facturas emitidas, recibidas y pagos vuelven a estar pendientes de estimación directa.
- Tras transitar elimina los vínculos del lote con esos documentos.

> Antes la cancelación también era manual (*LED: Anular lote*, hoy desactivada). Ahora sólo la hace el sistema, para que no se pueda cancelar a mano un lote apuntado por un cierre contable.

## Comportamiento común a todas las transiciones
- Cada transición queda anotada en el historial (hitos) del circuito.
- Las manuales solo pueden aplicarlas los usuarios con permiso sobre la transición; las del sistema no aparecen al usuario.
- Además, pueden existir **acciones de transición** definidas por el parametrizador (se ven al pinchar la flecha en el visor de flujo del estado), que se ejecutan antes o después de las anteriores.
