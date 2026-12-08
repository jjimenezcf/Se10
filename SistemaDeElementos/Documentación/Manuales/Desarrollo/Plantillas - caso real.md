# Diseño de plantillas: caso real

Sacado de `wwwroot/ayuda/manuales/Guias/Diseño de Plantillas.md` (no se muestra en la aplicación).

## Apéndice — Caso real: plantilla de factura de Un Abogado

Este caso tiene tres versiones sucesivas de la misma plantilla, y es el mejor ejemplo del punto 4.d (PA
vs maestro) porque el mismo dato (cliente, sociedad emisora) se resuelve de las dos formas en distintas
versiones: la v1 lo trae todo por PA (4.b, la única alternativa que había en ese momento), la v2 migra el
cliente a maestro (4.c) en cuanto ese mecanismo existió, y la v3 migra también la sociedad y elimina del
PA hasta la última línea de SQL específica de factura.

### v1 — todo por PA

Contexto: un despacho de abogacía (una base de datos de un cliente real) ya tenía dado de alta, desde la
aplicación, una plantilla de negocio llamada "Factura de Word" sobre el negocio de Facturas emitidas —
lo que había generado automáticamente el PA esqueleto `NEGOCIO.Plt_De_Negocio_Factura_de_Word` (punto
3.1) con las 3 fuentes/documento/2 tablas de ejemplo. El encargo fue: a partir de una factura real en
PDF (la del cliente Carmen María Mercader Conesa, nº 39/2026) y del listado de etiquetas descargado desde
la ficha de la plantilla (`Etiquetas_de_FacturaEmt...docx`), sustituir cada dato concreto de esa factura
por la etiqueta correspondiente, terminando el PA para que aporte lo que falte.

#### Lectura de la factura de ejemplo

La factura tenía: cabecera del despacho (nombre, "Abogado", CIF, dirección, email, teléfono), nº de
factura y fecha, datos del cliente (nombre, NIF, dirección), una tabla de un solo concepto con su base
imponible, el desglose de totales (base/IVA/total), la forma de pago y un IBAN, y un pie con la cláusula
de protección de datos y la firma.

#### Qué salió del listado de etiquetas sin tocar el PA (4.a)

El listado de etiquetas mostraba que `FacturaEmtDto` ya trae, entre otras, `NumeroFactura`,
`FacturadaEl`, `Cliente`, `TotalSinIva`, `TotalIva` y `APagar` — así que nº de factura, fecha, nombre del
cliente y los tres totales se resolvieron directamente con `{{{FacturaEmt.NumeroFactura}}}`,
`{{{FacturaEmt.FacturadaEl}}}`, `{{{FacturaEmt.Cliente}}}`, `{{{FacturaEmt.TotalSinIva}}}`,
`{{{FacturaEmt.TotalIva}}}`, `{{{FacturaEmt.APagar}}}`, sin escribir ni una línea de SQL para ellos.

#### Qué hubo que traer explícitamente en el PA (4.b)

Lo que **no** estaba en el Dto ni en sus ampliaciones se resolvió con dos alias nuevos, siguiendo el
mismo patrón de joins que ya usan `Plt_Emision_De_Factura.sql` y
`Plt_Por_Tipo_Anexo_de_factura_de_desarrollo.sql` (`TERCEROS.CLIENTE`/`SOCIEDAD` + `TERCEROS.*_DIRECCION`
+ `CALLEJERO.*`):

- `{{{cliente.nif}}}` y `{{{cliente.direccion}}}` — NIF (`TERCEROS.CLIENTE.VAT`) y dirección fiscal del
  cliente que factura.
- `{{{sociedad.nombre}}}`, `{{{sociedad.nif}}}`, `{{{sociedad.direccion}}}`, `{{{sociedad.telefono}}}`,
  `{{{sociedad.email}}}` — datos del despacho emisor (`TERCEROS.SOCIEDAD`, vía `TERCEROS.CENTRO_GESTOR`
  para llegar desde la factura hasta su sociedad).
- `{{{sociedad.iban}}}` — la cuenta de cobro activa del despacho, uniendo `TERCEROS.SOCIEDAD_CUENTA` con
  `CONTABILIDAD.CUENTA_BANCARIA` y recomponiendo el IBAN con espacios cada 4 caracteres en el propio
  SQL.
- `{{{sociedad.piedefactura}}}` — el texto de aviso RGPD + despedida + firma, tomado de
  `TERCEROS.SOCIEDAD_PARAMETRO.PIE_DE_FACTURA` (el campo que la propia aplicación ya ofrece en "Mi
  sociedad" con la ayuda "Indique qué mostrar en la impresión del pie de una factura") — así el pie
  entero es un único tag, editable desde la aplicación sin volver a tocar la plantilla.

#### La tabla de conceptos (4.e/4.f)

Un único alias de tabla `lineasdefactura`, alimentado por `VENTA.FACTURA_EMT_LINEA`, con el patrón de 3
filas: marcadora `{{{lineasdefactura}}}`, cabecera "CONCEPTO / DESCRIPCIÓN" / "BASE IMPONIBLE", y fila
plantilla `{{{col0}}}` / `{{{col1}}}` mapeados en `pltMapeosDeTabla` a `Concepto`/`BaseImponible`.

#### Descriptor final de la v1

```
pltDatosDePlantilla : '1:cliente,2:sociedad,4:documento'
pltFilasDeTabla     : '3:lineasdefactura'
pltMapeosDeTabla    : 'lineasdefactura:col0=Concepto,col1=BaseImponible'
```

(El alias `documento`, índice 4, se dejó definido por convención aunque el cuerpo del documento no lo
usa — el rótulo "FACTURA" se dejó como texto fijo del Word en vez de `{{{documento.titulo}}}`, ya que no
cambia de una factura a otra.)

#### Limitaciones conocidas de la v1, pendientes de validar contra la base de datos real

- El `CALIFICADOR = 'fiscal'` de las direcciones, y que la cuenta bancaria de cobro esté marcada
  `ACTIVA = 1` con `CLASE in ('Ingreso','Ambas')`, son supuestos razonados por analogía con
  `Plt_Emision_De_Factura.sql`, no verificados contra esa base de datos (no hay acceso a esa base de
  datos desde este entorno).
- El "IVA (21 %)" del rótulo de totales quedó fijo como texto, porque no existe una etiqueta de
  porcentaje de IVA a nivel de factura — si en el futuro se necesita dinámico, habría que añadirlo como
  alias nuevo en el PA.
- `{{{FacturaEmt.FacturadaEl}}}` se dejó como etiqueta automática del Dto por simplicidad, pero según
  4.a eso imprime la fecha con el formato de cultura del servidor (probablemente con hora). Si al probar
  la impresión aparece con hora, hay que sustituirla por un alias `factura.fecha` calculado en el PA con
  `FORMAT(FACTURADA_EL, 'dd-MM-yyyy')`, como hace el ejemplo real del sistema.

Ficheros de la v1: `SistemaDeElementos/Documentación/Plantillas/Alberto/Plantilla_Factura_de_Word.docx`
y `Plt_De_Negocio_Factura_de_Word.sql`.

### v2 — el cliente migra a maestro, la sociedad se queda en el PA

En cuanto existió el registro de maestros (4.c), con las claves `cliente`/`proveedor`/`solicitante`, se
hizo una segunda versión que sustituye únicamente la parte de cliente: `FacturaEmtDtm` implementa
`IUsaCliente`, así que su NIF y dirección fiscal dejan de necesitar una consulta propia en el PA.

- `{{{cliente.nif}}}` → `{{{maestro.cliente.VAT}}}`
- `{{{cliente.direccion}}}` → `{{{maestro.cliente.direccion.[fiscal].Expresion}}}`

El PA pierde por completo la consulta "cliente" (nombre/NIF/dirección) y su entrada en el descriptor; la
sociedad emisora se queda exactamente igual que en la v1, porque en ese momento el registro de maestros
todavía no tenía ninguna clave para el centro gestor/sociedad (eso llegó con la v3).

Descriptor de la v2 (`sociedad` pasa a índice 1, la tabla a 2, `documento` a 3 — un índice menos que la
v1 porque ya no hay consulta de cliente):

```
pltDatosDePlantilla : '1:sociedad,3:documento'
pltFilasDeTabla     : '2:lineasdefactura'
pltMapeosDeTabla    : 'lineasdefactura:col0=Concepto,col1=BaseImponible'
```

Ficheros de la v2: `SistemaDeElementos/Documentación/Plantillas/Alberto/Plantilla_Factura_de_Word_II.docx`
y `Plt_De_Negocio_Factura_de_Word_II.sql`.

### v3 — sociedad y centro gestor también migran a maestro; el PA se queda sin SQL de negocio

Con las claves `MiCg`/`MiSociedad` ya en el registro (resolviendo la sociedad titular del centro gestor
del elemento sin que el PA tenga que hacer el `JOIN FACTURA_EMT → CENTRO_GESTOR → SOCIEDAD`), la v3
sustituye también la sociedad emisora, y de paso las líneas de factura pasan a salir de
`{{{LineaDeUnaFae}}}` como tabla de "detalle" automática (4.e) en vez de venir del PA — esto último no es
nuevo del punto 4.c, ya existía (`LineaDeUnaFaeDtm` ya era un `IDetalle` de `FacturaEmt`), simplemente no
se había usado en las versiones anteriores.

- `{{{sociedad.nombre}}}` / `.nif` / `.direccion` / `.telefono` / `.email` → `{{{maestro.MiSociedad.Nombre}}}` /
  `.Nif` / `.direccion.[fiscal].Expresion` / `.Telefono` / `.eMail`
- `{{{sociedad.iban}}}` → `{{{maestro.MiSociedad.cuentabancaria.[Ingreso].Cuenta}}}`
- `{{{lineasdefactura}}}` + `{{{col0}}}`/`{{{col1}}}` → `{{{LineaDeUnaFae}}}` + `{{{Concepto}}}`/`{{{BaseImponible}}}`
- Se añade además `{{{maestro.MiCg.Nombre}}}`/`{{{maestro.MiCg.Codigo}}}` como referencia interna (no
  estaba en la factura original, es una demostración de ese maestro).

Lo único que **no** migró: `{{{sociedad.piedefactura}}}` (el aviso RGPD + despedida + firma). Ese texto
sale de `TERCEROS.SOCIEDAD_PARAMETRO.PIE_DE_FACTURA`, que es una **ampliación** de `SociedadDtm`
(`ParametrosDeMiSociedadDtm : Ampliacion<SociedadDtm>`), no una propiedad directa de `SociedadDto` — el
maestro `MiSociedad` de hoy solo expone `DatosPrincipales`/`Direcciones`/`CuentasBancarias` de la sociedad,
no sus ampliaciones. En la v3 ese pie quedó como texto fijo en el Word en vez de una etiqueta; si se
quisiera mantener dinámico habría que traerlo todavía por PA, o ampliar el maestro el día que haga falta
en más de un sitio.

Descriptor de la v3 — sin ninguna línea de SQL específica de factura, solo boilerplate genérico (el
alias `documento`, idéntico en cualquier PA del sistema, y una tabla sin usar que existe solo porque el
descriptor exige al menos un bloque bien formado en `pltFilasDeTabla`/`pltMapeosDeTabla`, ver
`ExtensorDePlantillas.MapearCampoDatos`/`MapearCampoFilas`, que no admiten cadena vacía):

```
pltDatosDePlantilla : '1:documento'
pltFilasDeTabla     : '2:tablasinuso'
pltMapeosDeTabla    : 'tablasinuso:col0=col0'
```

Ficheros de la v3: `SistemaDeElementos/Documentación/Plantillas/Alberto/Plantilla_Factura_de_Word_III.docx`
y `Plt_De_Negocio_Factura_de_Word_III.sql`.

### Un bug real que salió al probar la v3

Al validar la v3 apareció un caso que la v1/v2 no ejercitaban: dos etiquetas `{{{maestro....}}}` en el
mismo run de texto de Word (p.ej. `"{{{maestro.MiSociedad.eMail}}} – {{{maestro.MiSociedad.Telefono}}}"`
escrito del tirón en una sola línea). La primera versión de `ProcesarEtiquetasDeMaestros` solo resolvía la
primera etiqueta de cada bloque de texto y avanzaba al siguiente sin volver a mirarlo, dejando la segunda
sin sustituir. Se corrigió reescribiendo el método para que recorra, en una sola pasada, **todas** las
ocurrencias `{{{...}}}` de un mismo bloque de texto (agrupando primero los `<w:t>` partidos por el
corrector ortográfico de Word, igual que ya hacía el resto del motor). Queda como aviso para quien añada
un maestro nuevo: probar siempre con al menos dos etiquetas `{{{maestro...}}}` en la misma línea del
Word, no solo una por párrafo.

### Un bug más real, esta vez con el `.docx` de producción de verdad

El aviso anterior se quedó corto. Al procesar el `.docx` real de otra plantilla del mismo despacho
(subida y editada a mano en Word), aparecieron etiquetas sin sustituir a pesar del arreglo de la v3.
Inspeccionando el XML del fichero real se vio el motivo: Word puede partir el propio delimitador `{{{` en
fragmentos de **un solo carácter** (`"{"` + `"{{"` + el resto de la etiqueta en un tercer `<w:t>`), así
que ni siquiera un disparador genérico que buscara `"{{{"` completo en un nodo lo detectaba — el
delimitador no aparecía entero en NINGÚN nodo individual.

La corrección definitiva (`ObtenerTextoCompletoParaMaestros`) dejó de intentar reconocer el delimitador a
trozos: ahora dispara con cualquier `"{"` suelto y fusiona sin más hasta el final del **párrafo** que
contiene ese nodo — límite seguro porque ninguna etiqueta cruza un salto de párrafo. De paso se
encontraron y arreglaron dos fallos gemelos en código que no era mío pero comparte el mismo defecto:

- `ProcesarMapeosDeTablasDelPa` / `ProcesarMapeosDeDetalles` / `ProcesarMapeosDeExtensiones` buscaban la
  fila marcadora de una tabla (`{{{LineaDeUnaFae}}}`, `{{{Hitos}}}`...) con una igualdad exacta sobre un
  único `<w:t>` — nunca la encontraban si Word había partido el marcador. Ahora usan el mismo fusionador
  (`BuscarMarcadoresFusionados`).
- `CrearFilasEnLaTabla` / `RemplazarMarcador`, al rellenar cada fila de datos, escribían el valor solo en
  el primer `<w:t>` de la celda y no vaciaban el resto — si la celda llegaba partida (le pasó a
  `{{{BaseImponible}}}` en el caso real), el resultado era basura tipo `"733,88 €BaseImponible}}}"`.
  Ahora fusionan toda la celda antes de sustituir y vacían los fragmentos sobrantes.

Validado sobre el `.docx` real (no uno sintético) reproduciendo exactamente sus `<w:t>` partidos: las 25
comprobaciones (motor aislado + partición simulada + v3 + fichero real) pasan. Lección para el futuro:
cualquier prueba de este motor que use un `.docx` escrito a mano en el propio código (como los ejemplos
de este manual) es optimista — no reproduce cómo trocea Word un documento editado de verdad. Antes de dar
por buena una plantilla nueva, ábrela en Word, guárdala, y solo entonces pruébala.

### v4 (informal) — el NIF del cliente no siempre está en `ClienteDto.VAT`

Al usar `{{{maestro.cliente.VAT}}}` en una plantilla propia, apareció un caso más: `VAT` puede venir
vacío, porque el NIF "de verdad" no siempre es una propiedad plana del cliente — cuelga de su
`Interlocutor` (persona física o sociedad), exactamente igual que resuelve en C# el propio sistema:

```csharp
// ExtensorDeClientes.cs
cliente.VAT.IsNullOrEmpty() ? cliente.Interlocutor(contexto).NIF(contexto) : cliente.VAT
// ExtensordeInterlocutores.cs
interlocutor.EsPersona ? interlocutor.Persona(contexto).NIF... : interlocutor.Sociedad(contexto).NIF...
```

Eso no es un dato que el maestro `cliente` pueda dar (no es una propiedad de `ClienteDto`, es un cálculo
sobre tres tablas distintas según el caso) — es exactamente el ejemplo que pone el punto 4.d: cuando el
dato no está en el registro de maestros, se trae por PA (4.b). El PA de esta plantilla
(`Plt_De_Negocio_Factura_propia.sql`) queda reducido a un único alias:

```sql
select top(1) COALESCE(cli.VAT, per.NIF, soc.NIF) as nif
from VENTA.FACTURA_EMT f
inner join TERCEROS.CLIENTE cli on cli.ID = f.ID_CLIENTE
left join TERCEROS.INTERLOCUTOR interl on interl.ID = cli.ID_INTERLOCUTOR
left join TERCEROS.PERSONA per on per.ID = interl.ID_PERSONA
left join TERCEROS.SOCIEDAD soc on soc.ID = interl.ID_SOCIEDAD
where f.ID = @IdElemento
```

con la etiqueta `{{{cliente.nif}}}` en el Word (alias del PA, sin el prefijo `maestro.` — no es un dato
maestro). Ficheros: `Plt_De_Negocio_Factura_propia.sql`.

Esta misma sesión fue también la que pidió el sufijo `{{{Prefijo.Campo,N}}}` del punto 4.a (redondear
`{{{FacturaEmt.APagar,2}}}` sin tener que traer el total ya formateado por PA), motivada por el mismo
"100,000000000" que ya se veía en las versiones anteriores de esta factura.
