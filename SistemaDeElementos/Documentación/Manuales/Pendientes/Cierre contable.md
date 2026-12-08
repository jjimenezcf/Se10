# Cierre contable: puntos a revisar

Sacado de `wwwroot/ayuda/manuales/Procesos/Proceso de cierre contable.md` (no se muestra en la aplicación).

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
