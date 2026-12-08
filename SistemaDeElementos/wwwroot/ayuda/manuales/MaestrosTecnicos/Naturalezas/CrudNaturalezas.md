# Naturalezas contables

Una **naturaleza** clasifica contablemente lo que se compra o se vende: **clase**, **sigla**, nombre (*Naturaleza contable*), **unidad** por
defecto y sus **cuenta de gasto** y **cuenta de ingreso**. Las líneas de facturas, pedidos y unitarios llevan naturaleza, y de ella salen las
cuentas de los **preasientos**.

## ¿Cómo hago...?

### ...para que una factura se pueda contabilizar?

Todas sus líneas de base han de tener naturaleza, y la naturaleza su **cuenta de gasto** (facturas recibidas) o **de ingreso** (emitidas).
Si falta la cuenta, el preasiento no se genera.

### ...para que un unitario se pueda mover en un almacén?

Su naturaleza ha de ser de la clase **Material**: sólo los materiales entran y salen de los almacenes (compras a almacén, ventas,
salidas de obra, regularizaciones) y tienen apuntes de existencias en los preasientos de almacén. Los servicios y la mano de obra no.

### ...para que una naturaleza se declare en el modelo 233 de la guardería?

Con el **módulo de guarderías activo**, la creación y la edición muestran, debajo de la cuenta de ingreso, el check **Incluir en el
Modelo 233**. Marcado, las líneas de factura de esa naturaleza (la cuota de escolaridad, el comedor...) son las que suman como gastos
del niño en el [modelo 233](../../Guarderias/Modelo233/CrudModelo233.md) y las que la IA considera *sujetas a subvención*.

Al guardar se añade o se quita la naturaleza del parámetro `GUARDERIA_NATURALEZAS_DEL_MODELO233` de facturas emitidas, pero **sólo si
usted es administrador parametrizador**; si no lo es, el check vuelve a mostrar lo que hay en el parámetro. Sin el módulo de
guarderías el check no aparece.

### ¿Por qué no me deja cambiar la clase de una naturaleza?

Una naturaleza de la clase **Material** no puede pasar a otra clase si alguno de sus unitarios tiene **movimientos de almacén**: el
mensaje indica algunos de esos unitarios. Si de verdad hay que cambiarla, cree una naturaleza nueva para lo que no es material y
asígnesela a los unitarios que correspondan. El cambio contrario (de otra clase a Material) sí se permite.

---

#### Detalle técnico

- Controlador: `NaturalezasController` (Controllers/MaestrosTecnicos). Vista: `Views/MaestrosTecnico/CrudNaturalezas.cshtml`. Dto:
  `NaturalezaDto`. Descriptor: `DescriptorDeNaturalezas`.
- *Incluir en el Modelo 233*: `NaturalezaDto.IncluirEnModelo233` (no se guarda en la tabla). `GestorDeNaturalezas` lo calcula del
  parámetro al mapear y, tras persistir (`DespuesDePersistirElementoDto`), lo aplica con `GeneradorDelModelo233.IncluirNaturalezaEnElModelo233`.
  El Dto implementa `IPropiedadesNoRenderizables` para que `DescriptorDeTabla` no lo pinte sin el módulo de guarderías.
