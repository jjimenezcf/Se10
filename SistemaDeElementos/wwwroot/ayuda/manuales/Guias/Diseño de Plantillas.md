# Diseño de plantillas de impresión (Word)

Esta guía explica cómo funciona el mecanismo de impresión por plantillas de Se10 (un `.docx` con
etiquetas `{{{...}}}` que el sistema sustituye por datos reales) y cómo diseñar una plantilla nueva de
principio a fin: desde darla de alta en la aplicación hasta escribir el procedimiento almacenado (PA)
que le da de comer datos. Se basa en el código real del motor
(`ServicioDeReportes/Base/ApiDePlantillas.cs`, `GestoresDeNegocio/SistemaDocumental/ServicioDeImpresion.cs`,
`ServicioDeDatos/_Elemento/PaSql.cs`) y en los ejemplos reales del repositorio (`ServicioDeDatos/Ventas/Factura/Plt_Emision_De_Factura.sql`
y `Plt_Por_Tipo_Anexo_de_factura_de_desarrollo.sql`, además de los ficheros de prueba
`SistemaDeElementos/Documentación/Plantillas/Test_FacturasPlt.docx` y `Test_FacturasPlt_2.docx`).


## 1. Dos clases de plantilla, y cuándo usar cada una

| Clase | Se define en | Se aplica a | Nombre de PA que genera el sistema |
|---|---|---|---|
| **Plantilla de negocio** (`PlantillaDeNegocioDtm`) | Ficha "Plantillas" del propio negocio (p.ej. Facturas emitidas) | Cualquier elemento del negocio, sin distinguir tipo | `Plt_De_Negocio_<Nombre normalizado>` |
| **Plantilla por tipo** (`PlantillaPorTipoDtm`) | Ficha del Tipo concreto dentro del negocio | Solo elementos de ese Tipo | `Plt_Por_Tipo_<Nombre normalizado>` |

El nombre del PA no se escribe a mano: sale de `NombrePa => $"Plt_De_Negocio_{Nombre.NormalizarFichero()}"`
(`ServicioDeDatos/Negocio/NegocioDtm.cs:56`) o `Plt_Por_Tipo_...` (`ServicioDeDatos/_Elemento/TipoDeElementoDtm.cs:455`),
donde `NormalizarFichero()` cambia espacios y comas por `_` (`Ayudas/Extensiones/Extensiones.cs:372`). Es
decir: si al crear la plantilla le pones de Nombre "Factura de Word", el PA se llamará
`Plt_De_Negocio_Factura_de_Word`, sin que tengas que decidirlo tú.

Usa "Plantilla por tipo" cuando el mismo negocio tiene variantes que necesitan un documento distinto
(p.ej. una "Factura" normal y un "Anexo" de desarrollo de horas, como en
`Plt_Por_Tipo_Anexo_de_factura_de_desarrollo.sql`). Usa "Plantilla de negocio" para el caso general (una
factura, un pedido, un contrato...).

## 2. Cómo se imprime — flujo completo

1. El usuario, con un elemento abierto, pide imprimir. Si hay varias plantillas aplicables se le muestra
   un diálogo para elegir; si solo hay una, se usa directamente.
2. El cliente llama a `BaseController.epImprimir` (`SistemaDeElementos/Controllers/BaseController.cs:497`),
   que delega en `Imprimir(idNegocio, parametros)` (línea 528) con el `IdPlantilla`, `idElemento` y la
   `Clase` de plantilla elegidos.
3. Se instancia `new ServicioDeImpresion(Contexto, negocio, idElemento, idPlantilla).Imprimir(clase)`
   (`GestoresDeNegocio/SistemaDocumental/ServicioDeImpresion.cs:46-96`), que hace en orden:
   1. Localiza la plantilla (`PlantillaDeNegocioDtm`/`PlantillaPorTipoDtm`) y descarga su `.docx`.
   2. Lee la `AccionDtm` asociada (`accion.Esquema` + `accion.Pa`) — debe ser de clase `PA`.
   3. Ejecuta el PA (`ExtensorDePlantillas.LeerDatos`) y parsea su primer result-set, el **descriptor**
      (ver punto 3).
   4. Inyecta automáticamente en `datosDelObjeto` los datos **del propio elemento** (bajo la clave del
      nombre del Dtm sin sufijo, p.ej. `FacturaEmt`) y de sus **ampliaciones** (`VerifactuDtm`,
      `IrpfEmtDtm`, `PeriodoEmtDtm`... cada una bajo su propio nombre) — sin que el PA tenga que
      devolver nada de esto (ver punto 4.a).
   5. Calcula los **detalles** del elemento (`DetallesDelObjeto`): Hitos, Observaciones, Direcciones y
      los "tipos de detalle" propios del negocio (ver punto 4.c).
   6. Copia la plantilla al fichero de salida y llama a `GenerarDocumentoDocx`, que abre el `.docx` con
      `DocumentFormat.OpenXml` y aplica, sobre el cuerpo y cada pie de página, en este orden:
      `ProcesarParte` (etiquetas del PA + etiquetas del Dto + fórmulas) → `ProcesarMapeosDeTablasDelPa`
      (tablas del PA) → `ProcesarMapeosDeDetalles` / `ProcesarMapeosDeExtensiones` (tablas de detalle:
      Detalles, Hitos, Observaciones, Direcciones).

No hay ningún motor de plantillas de terceros (nada de Mustache/Handlebars/RazorEngine): es una
implementación propia, basada en buscar/reemplazar sobre los `Descendants<Text>()` del documento OOXML.
El delimitador `{{{ }}}` son literalmente las constantes `Simbolos.PltInicio`/`PltCierre`
(`Ayudas/Extensiones/ClasesComunes.cs:67,69`), no un motor de secciones/helpers.

## 3. El contrato del procedimiento almacenado (PA)

Todo PA de plantilla recibe siempre `@IdNegocio INT, @IdElemento INT` y su **primer result-set** es un
descriptor de 4 filas fijas `(orden, tipo, dato)`:

| `tipo` | `dato` | Significado |
|---|---|---|
| `pltFormulasDePlantilla` | `-1` (sin fórmulas propias) o lista de claves | Actualmente la única fórmula soportada es `impresaEl` → se sustituye por `DateTime.Now` formateado `dd-MM-yyyy` |
| `pltDatosDePlantilla` | `'1:alias1,2:alias2,...'` | Qué **result-set** (por posición, contando desde el siguiente al descriptor) alimenta cada **alias escalar** — una sola fila de datos |
| `pltFilasDeTabla` | `'3:nombreTabla1,7:NombreTabla2'` | Qué result-set alimenta cada **tabla repetida** — puede haber varias filas de datos |
| `pltMapeosDeTabla` | `'nombreTabla1:col0=Columna,col1=OtraColumna\|nombreTabla2:...'` | Para cada tabla, qué columna real del SELECT corresponde a cada placeholder `colN` del Word |

**El índice es la posición secuencial del SELECT dentro del PA**, da igual si es escalar o de tabla — los
result-sets se numeran 1, 2, 3... en el orden en que aparecen las consultas después del descriptor,
mezclando escalares y tablas según haga falta. Ejemplo real
(`ServicioDeDatos/Ventas/Factura/Plt_Emision_De_Factura.sql:8-21`):

```sql
select 0 as orden, 'pltFormulasDePlantilla' as tipo, RTRIM(-1) as dato
union
select 1 as orden, 'pltDatosDePlantilla' as tipo, '1:factura,2:cliente,3:sociedad, 6:documento, 7:cobrado' as dato
union
select 2 as orden, 'pltFilasDeTabla' as tipo, '4:lineasdefactura,5:Cobros' as dato
union
select 3 as orden, 'pltMapeosDeTabla' as tipo,
       'lineasdefactura:col0=Concepto,col1=Cantidad,col2=Unidad,col3=Precio,col4=Importe,col5=Iva,col6=Total' + '|' +
       'cobros:col0=Fecha,col1=Importe,col2=Pendiente,col3=Resto'
       as dato
```

Aquí el result-set 1 es "factura" (escalar), 2 "cliente" (escalar), 3 "sociedad" (escalar), el 4
"lineasdefactura" (tabla), el 5 "cobros" (tabla), el 6 "documento" (escalar) y el 7 "cobrado" (escalar) —
en ese orden exacto tienen que ir los `SELECT` en el cuerpo del PA, cada uno precedido de un comentario
que diga qué es (por legibilidad, no lo lee el motor).

### 3.1 Alta automática del PA (no lo creas tú a mano)

Cuando das de alta una plantilla nueva desde la aplicación (`GestorDePlantillasDeNegocio.AntesDePersistir`,
`GestoresDeNegocio/Negocio/GestorDePlantillasDeNegocio.cs:48-77`), el sistema:

1. Crea automáticamente el PA con `Contexto.CrearPAParaDatosPlantilla(esquema, plantilla.NombrePa)`
   (`ServicioDeDatos/_Elemento/PaSql.cs:57-104`), con este esqueleto de ejemplo (6 result-sets: 3
   "fuentes" escalares, "documento", y dos tablas):

   ```sql
   CREATE PROCEDURE <esquema>.<NombrePa>
     @IdNegocio INT,
     @IdElemento INT
   AS
   BEGIN
       -- Descriptor de información para una plantilla
       select tipo, dato
       from (
             select 0 as orden, 'pltFormulasDePlantilla' as tipo, RTRIM(-1) as dato
             union
             select 1 as orden, 'pltDatosDePlantilla' as tipo, '1:fuente_1, 2:fuente_2, 3:fuente_3, 4:documento' as dato
             union
             select 2 as orden, 'pltFilasDeTabla' as tipo, '5:tabla_1,6:Tabla_2' as dato
             union
             select 3 as orden, 'pltMapeosDeTabla' as tipo,
                 'tabla_1:col0=columna_1,col1=columna_2,col2=columna_2,col3=column_4' + '|' +
                 'tabla_2:col0=columna_1,col1=columna_2,col2=columna_2,col3=column_4'
                 as dato)
          as descriptor
       order by orden

       -- Consulta para obtener los datos de la fuente_1
       select 'campo1' as campo1,'campo2' as campo2
       -- Consulta para obtener los datos de la fuente_2
       select 'campo1' as campo1,'campo2' as campo2
       -- Consulta para obtener los datos de la fuente_3
       select 'campo1' as campo1,'campo2' as campo2
       -- Consulta para obtener los datos del documento
       select 'titulo del documento' as titulo, 'DateTime.Now' as impresaEl
       -- Consulta para obtener tablas: Tabla_1
       select 'columna 1' as columna_1, 'columna 2' as columna_2, 'columna 3' as columna_3, 'columna 4' as columna_4
       -- Consulta para obtener tablas: Tabla_2
       select 'columna 1' as columna_1, 'columna 2' as columna_2, 'columna 3' as columna_3, 'columna 4' as columna_4
   END
   ```

   Este esqueleto es solo un punto de partida: **tu trabajo es editarlo por completo** — decidir cuántos
   alias/tablas necesitas de verdad (pueden ser menos, más o ninguno, si te basta con las etiquetas
   automáticas del punto 4.a), ajustar el descriptor a esa cantidad exacta, y sustituir cada `SELECT` de
   ejemplo por la consulta real. Esto se edita directamente en la base de datos (SSMS), no desde la
   aplicación.
2. Crea una `AccionDtm` (`Nombre = "Plantilla: <nombre>"`, `ClaseDeAccion = PA`) que enlaza la plantilla
   con ese PA.
3. Si no subiste tú un `.docx`, crea uno **vacío** (`ApiDePlantillas.CrearLaPlantilla`) para que lo
   rellenes y lo vuelvas a subir; si subiste uno, lo usa tal cual.
4. Da de alta el permiso de uso de la plantilla (clase `Plantilla`).

Si renombras la plantilla, el sistema renombra el PA y el archivo a la vez (`RenombrarPa`,
`GestorDePlantillasDeNegocio.cs:108`); si la borras, borra el PA, la Acción y el archivo. **No renombres
el PA a mano en la base de datos**: hazlo cambiando el Nombre de la plantilla en la aplicación.

## 4. De dónde salen las etiquetas del Word

Hay varios orígenes de etiquetas, y no se excluyen entre sí — se pueden combinar libremente en el mismo
documento.

### 4.a. Automáticas del elemento y sus ampliaciones — `{{{Prefijo.Campo}}}`

Al imprimir, el sistema vuelca **todas** las propiedades del Dto del propio elemento (p.ej.
`FacturaEmtDto`) bajo la clave `FacturaEmt` (el nombre del Dtm sin el sufijo `Dtm`), y hace lo mismo con
cada **ampliación** que tenga el negocio (`VerifactuDtm` → `{{{Verifactu.Campo}}}`, `IrpfEmtDtm` →
`{{{IrpfEmtDto.Campo}}}`...). No hace falta que el PA devuelva nada de esto: es automático, por
reflexión sobre el Dto (`ServicioDeImpresion.cs:65-81`).

**Para saber qué etiquetas tienes disponibles de este tipo, no las adivines**: en la ficha de la
plantilla (`ModeloDeDto/Negocio/PlantillaDeNegocioDto.cs:107-120`) hay un enlace **"Etiquetas
disponibles"** que descarga un fichero de texto (`.txt`) con el listado completo y actualizado de
etiquetas del negocio, en tres bloques: 1) etiquetas de un solo dato (el propio elemento y sus
ampliaciones), 2) etiquetas de tabla (detalles/Hitos/Observaciones/Direcciones, con su fila marcadora y
sus columnas), 3) datos maestros (punto 4.c) — lo genera `ApiDeEtiquetas.CrearFicheroDeEtiquetas`
(`ServicioDeReportes/Base/ApiDeEtiquetas.cs`). Es el fichero que hay que mirar primero siempre, antes de
escribir una sola etiqueta a mano.

Formato de sustitución según el tipo .NET de la propiedad (`ApiDePlantillas.cs:431-449`):

| Tipo .NET | Cómo se imprime |
|---|---|
| `string` / `null` | Tal cual |
| `int` | `.ToString()` |
| `decimal` | `.ToString()` — **sin separador de miles ni símbolo de moneda**, con la coma/punto decimal de la cultura del servidor |
| `DateTime` | `.ToString()` **con la cultura del servidor** (normalmente incluye la hora, no es solo `dd-MM-yyyy`) |
| `bool` | `"Si"` / `"No"` |
| `enum` | `.Descripcion()` (el atributo `[Description]` del valor) |

> Si necesitas un formato concreto (fecha corta sin hora, moneda con símbolo, etc.), **no uses la etiqueta
> automática**: trae ese dato ya formateado como texto desde el PA (ver 4.b), con
> `FORMAT(...)`/`CONVERT(...)` en SQL — así es como lo hacen los dos PA reales del repositorio
> (`FORMAT(FACTURADA_EL, 'dd-MM-yyyy')`, `FORMAT(..., 'N2')`). Para el caso concreto de redondear un
> importe a N decimales sí hay un atajo sin tocar el PA: sigue leyendo.

#### Redondear un número sin tocar el PA — `{{{Prefijo.Campo,N}}}`

Si lo único que te hace falta es redondear un `int`/`decimal`/`float`/`double` a un número fijo de
decimales, añade `,N` al final de la etiqueta (`N` = nº de decimales, un entero ≥ 0):

```
{{{FacturaEmt.APagar,2}}}   ->  1.234,57   (con la cultura del servidor, formato "N2": separador de miles + 2 decimales)
{{{FacturaEmt.APagar,0}}}   ->  1.235      (redondea al entero más próximo)
```

Es una pasada independiente (`ApiDePlantillas.ProcesarFormatosDeDto`) que se ejecuta antes que la
sustitución normal de 4.a, y **solo** actúa si se cumplen las dos condiciones a la vez:

1. `N` es un entero válido (no negativo). `{{{FacturaEmt.APagar,abc}}}` o `{{{FacturaEmt.APagar,-1}}}`
   no cumplen esto.
2. El valor de esa propiedad es numérico (`int`, `decimal`, `float` o `double`). Si es texto, fecha,
   booleano o enumerado (p.ej. `{{{FacturaEmt.Nombre,2}}}`), no cumple esto.

**Si cualquiera de las dos falla, la etiqueta se deja tal cual, sin sustituir nada** — no se imprime un
número a medio formatear ni se rompe el resto del documento. Esto solo existe para las etiquetas de 4.a
(el propio elemento y sus ampliaciones); no está implementado para los alias del PA (4.b, que ya puedes
formatear tú mismo en el `SELECT`) ni para los datos maestros (4.c).

### 4.b. Explícitas del PA — `{{{alias.campo}}}`

Cualquier alias que definas en `pltDatosDePlantilla` (ver punto 3) da acceso a `{{{alias.NombreDeColumna}}}`
para cada columna que devuelva su `SELECT`. Estos valores llegan **ya como texto** (tal como los
devuelve SQL Server) y se sustituyen literalmente vía expresión regular sobre el XML
(`ProcesarEtiquetasDeUnPa`, `ApiDePlantillas.cs:189-205`) — el motor no aplica ningún formato adicional,
así que el formateo (fechas, decimales, `N2`, moneda...) es responsabilidad tuya en el propio `SELECT`.

Usa este mecanismo para todo lo que **no** esté ya en el Dto del elemento ni en sus ampliaciones: datos
de otros terceros relacionados (cliente, sociedad/emisor...), agregados calculados, o cualquier dato que
necesites con un formato concreto.

### 4.c. Datos maestros — `{{{maestro.<clave>....}}}`

Todo lo que el punto 4.b resuelve escribiendo un `JOIN` a mano en el PA (cliente, sociedad emisora,
centro gestor...) tiene, para los casos más habituales, una alternativa que **no toca el PA en
absoluto**: el registro extensible `GestoresDeNegocio.SistemaDocumental.DefinicionesDeMaestros.Registro`
(`GestoresDeNegocio/SistemaDocumental/GestorDeMaestros.cs`). Al imprimir, `ServicioDeImpresion` instancia
`new GestorDeMaestros(Contexto, Elemento)` (igual que ya hacía con `DetallesDelObjeto`) y comprueba, para
cada entrada del registro, si el elemento implementa la interfaz de la que sale esa clave; si es así, cala
sus datos (`DatosPrincipales`, `Direcciones`, `CuentasBancarias`) sin que el PA tenga que pedirlos.

Los cinco maestros dados de alta hoy:

| Clave | Sale de... | Interfaz que lo activa | Tiene Direcciones/CuentasBancarias |
|---|---|---|---|
| `cliente` | `ClienteDto` | `IUsaCliente` / `IPuedeUsarCliente` | Sí |
| `proveedor` | `ProveedorDto` | `IUsaProveedor` / `IPuedeUsarProveedor` | Sí |
| `solicitante` | `InterlocutorDto` | `IUsaSolicitante` | Sí |
| `MiCg` | `CentroGestorDto` (el Centro Gestor del propio elemento) | `IUsaCg` | No (solo `DatosPrincipales`) |
| `MiSociedad` | `SociedadDto` (la Sociedad titular de ese Centro Gestor) | `IUsaCg` (vía `MiCg.IdSociedad`) | Sí |

`IUsaCg` la implementa cualquier elemento que herede de `ElementoConCgDtm`/`ElementoDeProcesoDtm`
(`ServicioDeDatos/_Elemento/ElementoDtm.cs`) — es decir, la mayoría de los negocios de proceso del
sistema, no solo facturas. Igual que en 4.a, no hace falta que el PA sepa nada de esto: si la interfaz
está implementada, la etiqueta funciona sola.

**No todas las propiedades del Dto del maestro llegan con valor por esta vía.** `GestorDeMaestros` llama a
`LeerElementoPorId(id)` sin parámetros adicionales, y algunas propiedades de `ClienteDto`/`ProveedorDto`/
`SociedadDto`... solo se rellenan cuando el `Gestor` correspondiente recibe un parámetro puntual que la
impresión no pasa (p.ej. `ClienteDto.NIF`, `ProveedorDto.RazonSocial`) — esas propiedades se excluyen a
propósito del listado de "Etiquetas disponibles" (`ApiDeEtiquetas.PropiedadesSinValorDesdeElMaestro`) para
no inducir a poner una etiqueta que siempre imprime vacío. El caso real: `ClienteDto.VAT` sí llega por
`{{{maestro.cliente.VAT}}}`, pero puede venir vacío (el NIF de verdad cuelga del `Interlocutor` del
cliente — persona o sociedad — y calcularlo así no es una propiedad plana del Dto); para ese dato hay que
tirar de PA (4.b) con el mismo `JOIN` que ya hace en C# `ClienteDtm.NIF(contexto)`: `VAT` si lo tiene, si
no el NIF de la Persona o la Sociedad del interlocutor.

Gramática de la etiqueta, según qué parte del maestro se referencia:

```
{{{maestro.<clave>.<Campo>}}}
                                    -> propiedad directa de DatosPrincipales

{{{maestro.<clave>.direccion.<Campo>}}}
{{{maestro.<clave>.direccion.[<Calificador>].<Campo>}}}
                                    -> <Campo> (de DireccionDto) de la primera dirección de la lista,
                                       o de la primera cuya Calificador coincida (p.ej. "fiscal")

{{{maestro.<clave>.cuentabancaria.<Campo>}}}
{{{maestro.<clave>.cuentabancaria.[<Clase>].<Campo>}}}
                                    -> <Campo> (de CuentaDeXxxDto) de la primera cuenta de la lista,
                                       o de la primera cuya Clase coincida (p.ej. "Ingreso")
```

Ejemplos reales usados en `Plantilla_Factura_de_Word_III.docx`:
`{{{maestro.cliente.VAT}}}`, `{{{maestro.cliente.direccion.[fiscal].Expresion}}}`,
`{{{maestro.MiSociedad.Nombre}}}`, `{{{maestro.MiSociedad.cuentabancaria.[Ingreso].Cuenta}}}`,
`{{{maestro.MiCg.Nombre}}}`.

El motor que resuelve estas etiquetas (`ApiDePlantillas.ProcesarEtiquetasDeMaestros`,
`ApiDePlantillas.cs`) es **distinto** del de 4.a/4.b: en vez de recorrer un diccionario cerrado de claves
conocidas, recorre el texto del documento buscando cualquier `{{{maestro....}}}`, lo parsea con una
expresión regular y lo resuelve dinámicamente contra el registro — por eso admite el filtro `[...]`, que
no existe en ningún otro tipo de etiqueta del sistema.

**Añadir un maestro nuevo** (Iva, Irpf, Unitario, Juzgado...) es una entrada más en
`DefinicionesDeMaestros.Registro`, con su `Clave`, cómo sacar su Id a partir del elemento (`LeerId`) y
cómo cargar sus datos (`CargarDatosPrincipales`, y opcionalmente `CargarDirecciones`/`CargarCuentasBancarias`
si aplica) — el resto de `GestorDeMaestros` y de `ProcesarEtiquetasDeMaestros` no cambia.

### 4.d. PA vs maestro: qué alternativa usar para traer datos de terceros

Desde el punto 4.c hay dos formas legítimas de traer datos de un tercero relacionado (cliente, sociedad,
centro gestor...) a la plantilla — no son excluyentes, se puede usar una para unos datos y otra para
otros en el mismo documento:

| | **PA** (4.b) | **Maestro** (4.c) |
|---|---|---|
| Trabajo por plantilla | Escribir y mantener el `JOIN`/`SELECT` en cada PA que lo necesite | Ninguno — ya está resuelto una vez para todo el sistema |
| Formateo (fechas, decimales, moneda) | Total control con `FORMAT`/`CONVERT` en SQL | El de 4.a (tipo .NET → texto), sin control fino |
| Filtrado de listas (direcciones/cuentas) | Cualquier condición SQL | Solo "primera de la lista" o "primera con un campo = valor" (`[filtro]`) |
| Alcance | Cualquier dato alcanzable por SQL | Solo lo que ya esté en el registro (hoy: cliente, proveedor, solicitante, MiCg, MiSociedad) |
| Reutilización | Ninguna — cada PA repite su propio join | Automática en cualquier plantilla de cualquier negocio que tenga la interfaz correspondiente |

**Regla práctica**: si lo que necesitas ya está en el registro de maestros y te vale el formateo por
defecto, usa el maestro — es menos código y no hay que tocar el PA. Si necesitas un dato que el registro
no cubre todavía, un formato concreto, o filtrar una lista con una condición que `[filtro]` no permite
expresar, tráelo por el PA (4.b) como hasta ahora.

### 4.e. Tablas repetidas — dos mecanismos distintos, no los confundas

**Tablas que vienen del PA** (`pltFilasDeTabla` + `pltMapeosDeTabla`): la fila de datos usa placeholders
**genéricos** `{{{col0}}}`, `{{{col1}}}`... — sin prefijo de tabla — que se mapean a la columna real
mediante el propio `pltMapeosDeTabla` (`nombreTabla:col0=Concepto,col1=Importe`).

**Tablas de "detalle"** (`Hitos`, `Observaciones`, `Direcciones`, o cualquier "tipo de detalle" propio
del negocio — p.ej. líneas de factura si estuvieran modeladas como detalle en vez de venir del PA): la
fila de datos usa **el nombre de la propiedad .NET tal cual**, sin `colN` (`{{{Concepto}}}`,
`{{{Fecha}}}`...) — se resuelven por reflexión sobre el objeto (`CrearFilasEnLaTabla`,
`ApiDePlantillas.cs:360-395`), no por un mapeo explícito. No hace falta tocar el PA para estas: se
inyectan solas si el negocio usa flujo/observaciones/direcciones o tiene ese tipo de detalle definido.

### 4.f. Estructura de la tabla en Word — el patrón de 3 filas

En ambos mecanismos, la tabla del Word tiene que tener exactamente esta forma (verificado directamente
sobre el código de `CrearLineasEnLaTabla`/`CrearFilasEnLaTabla`, `ApiDePlantillas.cs:360-421`):

1. **Fila marcadora**: una celda cuyo contenido sea exactamente `{{{nombreTabla}}}` (o `{{{Hitos}}}`,
   `{{{Observaciones}}}`... para las de detalle) — el resto de celdas de esa fila pueden ir vacías. Esta
   fila se localiza buscando el texto exacto en todo el documento, y se borra al procesar.
2. **Fila de cabecera** (opcional pero recomendada): los rótulos de columna en texto normal, sin
   etiquetas — es la que ve el usuario final como cabecera de la tabla impresa.
3. **Fila plantilla** (tiene que ser la **última** fila de la tabla): una celda por columna, cada una con
   **únicamente** el placeholder — `{{{col0}}}`, `{{{col1}}}`... o `{{{NombrePropiedad}}}` según el
   mecanismo —, sin texto adicional en la misma celda. El motor clona esta fila una vez por cada
   registro devuelto, sustituye los placeholders, inserta las copias justo antes de la fila plantilla, y
   al final borra la fila plantilla original (que ya no tiene utilidad) junto con la fila marcadora.

Ejemplo real tal cual está en `SistemaDeElementos/Documentación/Plantillas/Test_FacturasPlt.docx`:

```
{{{lineasdefactura}}}
Concepto    Cantidad    Unidad    Precio    Importe    IVA    Total
{{{col0}}}  {{{col1}}}  {{{col2}}} {{{col3}}} {{{col4}}} {{{col5}}} {{{col6}}}
```

### 4.g. Etiquetas que no se resuelven

Si escribes una etiqueta `{{{alias.campo}}}`/`{{{Prefijo.Campo}}}` cuyo alias no está en el descriptor, o
cuyo campo no existe en el Dto/PA, **el motor la deja tal cual, sin avisar** — no da error, simplemente no
la toca. Es fácil de comprobar: en `SistemaDeElementos/Documentación/Plantillas/Docu_Facturas.pdf`
(resultado de una impresión de prueba) queda literalmente impreso `{{{nada.es}}}` en medio del texto,
porque ese alias no existe. **Revisa siempre el resultado impreso de una plantilla nueva buscando `{{{`
sobrante** — es la señal de que algo no se ha mapeado.

Las etiquetas `{{{maestro....}}}` (4.c) se comportan igual en cuanto a NO bloquear la generación del
documento — se dejan tal cual, igual que las demás —, pero además anotan un aviso en la traza del
contexto (`Contexto.AnotarTraza`, `ApiDePlantillas.ProcesarEtiquetasDeMaestros`) indicando exactamente qué
etiqueta no se pudo resolver (clave de maestro inexistente, campo inexistente, o filtro `[...]` sin
ninguna coincidencia en la lista). Sigue sin ser un error que detenga la impresión: es solo un rastro
adicional para depurar, que las demás etiquetas del sistema no dejan.

## 5. Checklist antes de subir una plantilla a producción

1. Descargar el fichero de "Etiquetas disponibles" del negocio y comprobar qué etiquetas automáticas
   (4.a, con `,N` si necesitas redondear un importe) y qué datos maestros (4.c) cubren ya lo que
   necesitas, antes de tocar el PA.
2. Para lo que no cubran 4.a/4.c, decidir el descriptor del PA (4.d ayuda a decidir cuándo toca PA en vez
   de maestro): cuántos alias escalares (4.b) y cuántas tablas (4.e) hacen falta de verdad, y con qué
   índices de result-set.
3. Reescribir el PA generado por el sistema (3.1): un `SELECT` por índice, en el orden exacto del
   descriptor, formateando en SQL (`FORMAT`/`CONVERT`) todo lo que necesite un formato concreto. Si al
   final no queda ningún alias/tabla propio del negocio, el PA puede quedar reducido al descriptor +
   boilerplate genérico.
4. Diseñar el `.docx` con las clases de etiquetas que hagan falta, respetando el patrón de 3 filas (4.f)
   en cualquier tabla repetida.
5. **Guarda el `.docx` desde Word de verdad antes de subirlo** (no uses el fichero recién escrito a
   máquina sin abrirlo nunca en Word): el corrector ortográfico puede partir una etiqueta larga en varios
   `<w:t>`, incluso el propio delimitador `{{{` en fragmentos de un carácter. El motor ya lo tolera,
   pero solo se puede confirmar probando el fichero tal como sale de Word.
6. Imprimir sobre un elemento real y revisar el documento resultado buscando `{{{` sobrante (4.g) y
   comprobando formatos de fecha/decimales.
7. Repetir el punto 6 con un elemento "límite" (sin datos opcionales, con varias líneas, con importes a
   cero...) antes de darlo por bueno.
