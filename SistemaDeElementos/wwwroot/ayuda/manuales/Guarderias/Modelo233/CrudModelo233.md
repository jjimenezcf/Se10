# Modelo 233

El **modelo 233** es la *declaración informativa por gastos en guarderías o centros de educación infantil autorizados* que la guardería
presenta a la AEAT **una vez al año, en enero**, con lo que ha cobrado en el ejercicio anterior por cada niño menor de tres años. Con
esos datos Hacienda aplica a las madres la deducción por maternidad incrementada.

Esta vista guarda **una declaración por sociedad y ejercicio**: el fichero que se importa en la sede de la AEAT y, una vez presentada,
el **CSV** (código seguro de verificación) y el **justificante** en pdf que devuelve la AEAT.

| Columna | Qué es |
|---|---|
| **Declaración** | "Modelo 233 de la sociedad: (NIF) Ejercicio: (aaaa)". Al pulsarla se **descarga el fichero** generado. |
| **Sociedad** / **Ejercicio** | La guardería declarante y el año declarado. |
| **Facturas** | Facturas emitidas incluidas en la declaración. |
| **CSV** | El código de la presentación. Al pulsarlo se **descarga el justificante**. Vacío mientras no se haya presentado. |

## Antes de empezar

- En **Configuración → Negocios → Facturas emitidas → Parámetros** defina **`GUARDERIA_NATURALEZAS_DEL_MODELO233`**: los ids de las
  **naturalezas** de las líneas de factura que se declaran (la cuota de escolaridad, el comedor si se declara...), separados por comas,
  p. ej. `12,15`; un parametrizador también puede marcarlas con *Incluir en el Modelo 233* en la edición de
  [naturalezas](../../MaestrosTecnicos/Naturalezas/CrudNaturalezas.md). Sólo esas líneas suman en los gastos del niño. Si no está definido, *Crear modelo 233* da un error pidiendo que se
  defina.
- En **Guarderías → [Autorizaciones Modelo 233](../AutorizacionesModelo233/CrudAutorizacionesModelo233.md)** ha de estar la
  **autorización** de la guardería como centro de educación infantil (tipo, número, quién la expidió, fin y titular), que va en cada
  fila del fichero. La da de alta un administrador parametrizador; sin ella *Crear modelo 233* da un error.

## ¿Cómo hago...?

### ...para buscar las declaraciones?

Filtros: **Sociedad** (sólo las sociedades gestionadas que usted puede consultar; si sólo hay una ya sale seleccionada) y **Ejercicio**.
Sólo se ven las declaraciones de las sociedades que usted consulta.

### ...para generar la declaración de un ejercicio?

1. Seleccione la **Sociedad** en el filtro. La opción **Crear modelo 233** (menú de la vista) sólo se activa si usted es **interventor**
   de esa sociedad.
2. En la modal la sociedad viene fijada; indique el **Ejercicio** (4 dígitos, por defecto el año anterior) y acepte.

Antes de someter el trabajo se comprueba que:

- esté definido el parámetro de naturalezas y la sociedad tenga su autorización en *Autorizaciones Modelo 233*;
- usted sea interventor de la sociedad;
- la declaración de ese ejercicio **no esté ya presentada** (con CSV o justificante);
- haya **facturas emitidas** del ejercicio, a padres de niños de la guardería, que declarar.

La declaración se genera como **trabajo en segundo plano** (se le avisa al terminar y en su traza se ve qué se ha declarado y qué
facturas se han descartado y por qué):

- si ya había una declaración **no presentada** de ese ejercicio, se borra y se vuelve a generar;
- se toman las facturas de la sociedad con fecha en el ejercicio, ni prefacturas ni anuladas, con alguna línea de las naturalezas del
  parámetro;
- cada factura se atribuye a un niño por la **matrícula** de su contrato o, si no tiene, porque el cliente es el **padre o la madre** de un
  único niño de la guardería (si tiene varios hijos y la factura no tiene matrícula, se descarta);
- los **gastos** de cada niño son la suma de esas líneas; los **meses** que se marcan son los completos que cubre alguno de sus
  cursos (y nacido antes de empezar el mes); el importe subvencionado va a 0;
- se genera el fichero (CSV separado por `;`, el formato de importación de la AEAT, en ISO-8859-1 y con los textos en mayúsculas sin
  tildes, como exige la AEAT; la Ñ y la Ç se mantienen) y se guarda con la declaración y sus facturas.

### ...para presentarla en la AEAT?

Pulse la **Declaración** para descargar el fichero. En la sede electrónica de la AEAT, en el modelo 233, **importe el fichero**,
revíselo y preséntelo. La AEAT devuelve el **CSV** y el **justificante** en pdf.

> El fichero se genera **sin acentos**: los nombres y apellidos van en mayúsculas y sin tildes ni diéresis (`JIMÉNEZ` sale como
> `JIMENEZ`), porque la AEAT no admite vocales acentuadas; sólo se conservan la **Ñ** y la **Ç**. Está codificado en ISO-8859-1
> (ANSI), la tabla de caracteres de la AEAT: si lo abre con un editor en UTF-8, la Ñ o la Ç pueden verse mal en el editor.

### ...para dejar constancia de la presentación?

Seleccione la declaración y, en su menú, **Asociar CSV y justificante** (sólo interventores de la sociedad): indique el **CSV** y suba
el **justificante** (pdf). A partir de ese momento la declaración está **presentada** y ya **no se puede volver a generar**.

### ...para ver las facturas declaradas?

Seleccione la declaración y, en su menú, **Facturas presentadas**: se abren las facturas emitidas filtradas por esa declaración (filtro
*Modelo 233* de "Relaciones con las facturas").

---

#### Detalle técnico

- Controlador: `Modelo233Controller` (Controllers/Guarderias). Vista: `Views/Guarderias/CrudModelo233.cshtml`. Crud de consulta
  (`ModoDescriptor.Consulta`) con menú contextual y menú por elemento.
- Descriptor: `DescriptorModelo233`: filtros, modal *Crear modelo 233* (`CrearModelo233Dto`) y *Asociar CSV y justificante*
  (`CSVModelo233Dto`), opción *Facturas presentadas*.
- Endpoints: `epCrearModelo233` (somete `TrabajosDeGuarderia.SometerCrearModelo233`), `epAsociarCsvAlModelo233`,
  `epDescargarArchivoDelModelo233` (fichero o justificante, sólo para consultores de la sociedad).
- Datos: `GUARDERIA.MODELO_233` (`Modelo233Dtm`, una por sociedad y ejercicio) y `GUARDERIA.MODELO_233_FACTURA`
  (`FacturaDelModelo233Dtm`). Seguridad y filtros en `GestorDelModelo233` / `FiltrosDelModelo233`.
- Composición y fichero: `GeneradorDelModelo233`. Trabajo: `TrabajosDeGuarderia.CrearModelo233Dto`.
- ts: `wwwroot/ts/Guarderias/Modelo233.ts`: activa *Crear* según la sociedad del filtro (atributo `es-interventor` de sus opciones),
  activa las opciones por elemento según la selección, abre las modales, descarga los archivos y navega a las facturas.
