# Cómo dar de alta un negocio nuevo — plantilla genérica

Esta guía es una **plantilla parametrizada**, no la crónica de un caso concreto. Describe, en un orden
de ejecución fijo, todos los ficheros que hay que tocar para dar de alta un negocio nuevo del sistema
(modelo de datos, Dto, flujo, gestores, CRUD básico, vistas, menús y alta del negocio), y cómo rellenar
cada uno a partir de un puñado de datos de entrada. Se ha extraído generalizando el alta real de dos
negocios (**Pedido**, preexistente, usado como referencia constante; y **Almacén**, dado de alta
siguiendo esta misma plantilla), así que cualquier fichero de Pedidos o de Almacenes sirve como ejemplo
concreto ya funcionando de cualquier paso de aquí.

Con los datos de entrada del punto 0 rellenos, todo lo que sigue es mecánico: cada paso dice
exactamente qué fichero tocar y con qué contenido, sustituyendo los placeholders por los datos de
entrada. Esto es lo que permite generar un negocio nuevo de una sola vez a partir de la información de
entrada, sin tener que redescubrir el patrón cada vez.

## 0. Datos de entrada

Este es el formato en el que hay que dar la información para poder generar un negocio nuevo de un
tirón. Cuanto más completo esté, menos huecos hay que rellenar a mano después.

```
Nombre del negocio   : <Nombre en castellano, con tilde si corresponde — p.ej. "Almacén">
Área / módulo        : <Logística | Ventas | Gastos | Jurídico | ... — determina namespaces, carpetas
                        y menú>
Prefijo               : <3-4 letras mayúsculas para estados/transiciones/parámetros — p.ej. "ALM">

Capacidades del elemento (qué interfaces implementa, de InterfacesDtm.cs):
- <p.ej. IPuedeUsarProveedor / IUsaProveedor>
- <p.ej. IUsaArchivo>
- <p.ej. IUsaDirecciones>
- <p.ej. IUsaExpediente, IUsaPresupuesto, IPuedeUsarResponsable, IUsaSolicitante, IPrioridad...>

¿El tipo usa permiso de interventor (IPermisoDeInterventor)?  <sí/no>

Campos particulares del Tipo (Dtm), aparte de los heredados de TipoDeElementoDtm/TipoConFlujoDtm:
- <Nombre>: <tipo .NET — si es un enumerado nuevo, se indica aquí con sus valores y Description>

Campos particulares del Elemento (Dtm), aparte de los heredados de ElementoDeProcesoDtm y de las
capacidades anteriores:
- <Nombre>: <tipo .NET>

Estados (nombre + marca inicial/terminado/cancelado si aplica):
- e1 (inicial)
- e2
- e3 (terminado)
- e4 (cancelado)
- ...

Transiciones:
- e1 --(t1)--> e2
- e2 --(t2)--> e1
- ...  (si una transición es de cancelación, indicarlo para pedir un "asunto"/motivo)

Etapas del flujo (una entrada de enum por cada agrupación de estados que el resto del sistema necesite
consultar de forma genérica; lo habitual es una etapa por estado relevante):
public enum enumEtapasDeXxx
{
    etapa1, etapa2, ...
}

Parámetros de negocio propios (aparte de las etapas), o "ninguno":
public enum enumParametrosDeXxx
{
    ...
}

Tipo(s) por defecto a crear: <nombre, sigla, clase de libro (POR_TIPO/POR_CG/POR_CG_TIPO), y valor de
cada campo particular del Tipo>

Orden en el menú: <por delante/detrás de qué otro negocio del mismo módulo, y por qué (p.ej. "hueco
para un negocio futuro")>
```

### Leyenda de los placeholders usados en esta guía

| Placeholder | Significado | Ejemplo (Almacén) |
|---|---|---|
| `Xxx` | Nombre del negocio, PascalCase, sin acentos, para nombres de clase/fichero | `Almacen` |
| `Xxxs` | Plural en castellano, tal cual se usa en textos/menús (normalmente `enumNegocio.Xxx.Plural()`) | `Almacenes` |
| `XXX` | Prefijo corto para estados/transiciones/parámetros/etapas | `ALM` |
| `<Área>` | Módulo/área de negocio (namespace, carpeta, menú) | `Logistica` |

Cuando un paso dice "cada capacidad añade lo suyo", significa que las clases satélite, las llamadas de
`ModeloDeXxx` y las propiedades del Dto a crear dependen de qué interfaces de la lista de capacidades
se hayan indicado en el punto 0 — **no se crea nada que no esté respaldado por una capacidad o un campo
particular indicado explícitamente** (evita clases/columnas que luego no se usan).

## 1. Analizar un negocio existente parecido como patrón

Antes de generar nada, localizar un negocio ya existente con una forma parecida al nuevo y usarlo como
plantilla literal para copiar estructura de clases, `using`, naming y estilo de los atributos
`IUPropiedad`. Esta propia guía usa **Pedido** (`ServicioDeDatos/Logistica/Pedidos`) como referencia
para todo lo que tiene flujo con tipo, y **Naturaleza** (`ServicioDeDatos/MaestrosTecnico`,
`NaturalezasController`/`DescriptorDeNaturalezas`/`Naturalezas.ts`) como referencia del CRUD más simple
posible, sin tipo ni flujo. Copiar un ejemplo afín es más seguro que empezar de cero, porque respeta
las convenciones del resto del sistema (nombres de tablas, sufijos, interfaces, etc.).

## 2. Modelo de datos (capa `ServicioDeDatos`)

Fichero: `ServicioDeDatos/<Área>/Xxxs/XxxDtm.cs` (+ `TipoDeXxxDtm.cs` si el negocio tiene tipo/flujo).

Un negocio "de proceso" (con tipo, estado y flujo) se compone siempre de dos piezas:

- **El Tipo** (`TipoDeXxxDtm`), hereda de `TipoConFlujoDtm` (o de `TipoDeElementoDtm` si no tiene
  flujo), y de `IPermisoDeInterventor` si el punto 0 lo indica. Lleva `Padre`, `Estado` (si tiene
  flujo), el override de `iEstado`/`Negocio`, y una propiedad por cada "campo particular del Tipo" del
  punto 0 (si ese campo es un enumerado nuevo, se define aquí mismo, con `[Description(...)]` en cada
  valor).
- **El Elemento** (`XxxDtm`), hereda de `ElementoDeProcesoDtm` (o `ElementoDtm`/`ElementoConCgDtm` si
  no usa flujo) y de una interfaz por cada capacidad del punto 0. Cada capacidad añade sus propias
  propiedades (`IPuedeUsarProveedor`/`IUsaProveedor` → `Contacto`, `IdProveedor`, `Proveedor`, más
  `Telefono`/`eMail` heredados de `IDatosDeContacto`; `IUsaArchivo` → `IdArchivo`, `Archivo`;
  `IUsaDirecciones` no añade propiedades, es un marcador). Después se añade una propiedad por cada
  "campo particular del Elemento" del punto 0.

Junto a estas dos clases principales se definen sus clases "satélite" — **solo las que respalda alguna
capacidad o el propio flujo**, no todas por sistema:

| Clase satélite | Hereda de | Cuándo hace falta |
|---|---|---|
| `EstadoDeUnXxxDtm` | `EstadoDtm`, `IInstanciaEstado` | Si el negocio tiene flujo |
| `TransicionesDeUnXxxDtm` | `TransicionDtm` | Si el negocio tiene flujo |
| `AccionesDeUnXxxDtm` | `AccionesDeTrnDtm` | Si el negocio tiene flujo |
| `AuditoriaDeUnXxxDtm` | `AuditoriaDtm` | Siempre (todo elemento se audita) |
| `ObservacionesDeUnXxxDtm` | `ObservacionDtm` | Siempre |
| `TrazasDeUnXxxDtm` | `TrazaDtm` | Siempre |
| `PermisoDelXxxDtm` | `PermisosDelElementoDtm` | Siempre |
| `DireccionDeUnXxxDtm` | `DireccionDtm` | Si implementa `IUsaDirecciones` |
| `HitosDeUnXxxDtm` | `HitoDtm` | Si tiene flujo |
| `ArchivosDeUnXxxDtm` / `ArchivadoresDeUnXxxDtm` | `VinculoDtm` | Siempre (ficheros/archivadores vinculados; independiente de si además hay un `IUsaArchivo` de fichero único) |
| `AgendaDeUnXxxDtm` | `VinculoDtm` | Solo si implementa `IPuedeUsarAgenda`/`IUsaAgenda` |

Todas se decoran con `[Table(Tablas.XXX + "_" + Sufijo.YYY, Schema = Esquemas.<Área>)]`, la tabla
principal con `[Table(Tablas.XXX, Schema = Esquemas.<Área>)]`. La constante `Tablas.XXX` se da de alta
en `ServicioDeDatos/_Elemento/Metadatos.cs` (clase `Tablas`) y **su nombre debe coincidir exactamente
con el valor del enumerado `enumNegocio`** (sin tildes), porque `ApiTipoDeElementoDtm.Negocio(Type)`
deduce el negocio a partir del nombre de la tabla de tipo.

**Ojo con los guiones bajos.** La comparación ignora mayúsculas pero no los guiones: si el negocio es `SalidaObra`, la tabla ha de ser
`SALIDAOBRA` (y sus satélites `SALIDAOBRA_TIPO`, `SALIDAOBRA_LINEA`...), no `SALIDA_OBRA`, porque `SALIDA_OBRA` no es ningún valor de
`enumNegocio`. Igual que `DEVOLUCIONVENTA` para `DevolucionVenta`. El nombre del negocio va sin preposiciones (`SalidaObra`, no
`SalidaDeObra`); las clases sí pueden llevarlas (`SalidaDeObraDtm`, `TipoDeSalidaDeObraDtm`).

**Además, declarar el negocio en el tipo y en el estado.** Todos los tipos del sistema declaran también su negocio en una propiedad
estática, y un negocio nuevo ha de hacerlo igual:

```csharp
public class EstadoDeUnaSalidaDeObraDtm : EstadoDtm, IInstanciaEstado
{
    public static new enumNegocio Negocio => enumNegocio.SalidaObra;
}

public class TipoDeSalidaDeObraDtm : TipoConFlujoDtm, IPermisoDeInterventor
{
    ...
    public static new enumNegocio Negocio => enumNegocio.SalidaObra;
}
```

`NegociosDeSe.CrearGestorDeTipoDtm` lee primero esa propiedad y sólo si vale `No_Definido` deduce el negocio de la tabla. Es la red de
seguridad para el día en que una tabla no pueda llamarse como el negocio (p.ej. una tabla heredada): con la propiedad declarada el nombre
de la tabla daría igual. Pero lo normal es seguir el estándar y que coincidan.

Al final del fichero (o de los dos, uno por partial) se añade una clase estática `partial class
ModeloDeXxx` con un método `ModelBuilder` por cada pieza: `Xxx`, `EstadosDeUnXxx`,
`TransicionesDeUnXxx`, `AccionesDeUnXxx`, `TipoDeXxx`, `Trazas`, `Auditoria`, `Archivos`,
`Observaciones`, `Permisos`, `Direcciones` (solo si hay `IUsaDirecciones`), `Historia`, `Archivadores`,
`Agenda` (solo si aplica). Estos métodos se invocan desde el `DbContext` en el paso 6.

**Regla de oro de esta capa**: cada llamada de `ModeloDeXxx.Xxx(modelBuilder)` que dependa de una
capacidad (`DefinirProveedor<XxxDtm>`, `DefinirCampoArchivo<XxxDtm>`...) tiene que corresponder a una
interfaz que `XxxDtm` implemente de verdad. Si se quita una capacidad, hay que quitar también su
llamada de mapeo — si no, EF Core falla al construir el modelo intentando mapear una propiedad o
navegación que ya no existe en la clase (pasó al retirar Proveedor/Archivo de `AlmacenDtm`).

Cada "campo particular del Elemento" del punto 0 se mapea igual: propiedad en `XxxDtm` +
`modelBuilder.Entity<XxxDtm>().Property(x => x.Campo).HasColumnName(ICampos.CAMPO).HasColumnType(IDominio.Xxx).IsRequired(bool)`
dentro de `ModeloDeXxx.Xxx(...)` — añadiendo la constante a `ICampos` si no existe ya una reutilizable.

### 2.1 `VariablesDeXxx.cs` — etapas y parámetros del negocio

Mismo directorio, fichero `VariablesDeXxx.cs`, con:

- **`enumEtapasDeXxx`**: tal cual la trae el punto 0, cada valor con `[Description("...")]`. Los ids de
  estado concretos de cada etapa no se codifican aquí: se resuelven en caliente vía parámetro de
  negocio (`enumNegocio.Xxx.Parametro(etapa)`), así que se pueden reconfigurar sin tocar código.
- **`enumParametrosDeXxx`**: tal cual el punto 0 (vacío si no hay ninguno).
- **`VariableDeXxx`** (clase estática): expone, para `XxxDtm`, `Estados(etapa)`, `Lista(etapa)`,
  `EstaEnLaEtapa(...)`, `EstaEnAlgunaDeLasEtapa(...)`, `Etapas()`, `Etapa()`, `CadenaDeEtapas()` y
  `Nombre(etapa)` — calcados de `VariableDePedidos`, cambiando el enumerado de etapas y el tipo del
  elemento; un `case` del `switch` de `Estados(etapa)` por cada valor de `enumEtapasDeXxx`, y un `if`
  por cada uno en `Etapas(XxxDtm)`.
- **Obligatorio**: en el mismo fichero, un método de extensión `Lista(this XxxDtm registro)` que expone
  al DTO en qué etapas está el registro (una por cada etapa cuyo estado actual coincide, como texto, no
  como enum — el nombre del método puede variar de negocio a negocio, ver paso 7). Es el método al que
  apunta `ListaDeEtapas` en los metadatos del paso 7, que hay que definir siempre; sin él, `Etapas` llega
  vacío al navegador y fallan todas las comprobaciones de etapa en TypeScript:
  ```csharp
  public static List<string> Lista(this XxxDtm registro) =>
      registro.CadenaDeEtapas().ToLista<string>(Simbolos.separadorDeEtapas);
  ```

## 3. Modelo de Dto (capa `ModeloDeDto`)

Fichero: `ModeloDeDto/<Área>/Xxxs/XxxDto.cs` (+ `TipoDeXxxDto.cs`).

- `TipoDeXxxDto : TipoDeElementoDto[, IPermisoDeInterventorDto]` — solo las propiedades propias del
  tipo que no estén ya en `TipoDeElementoDto` (nombre, sigla, permisos, libro de registro... ya están
  en la base): `Estado`/`IdEstado` si tiene flujo, `IdPermisoDeInterventor`/`PermisoDeInterventor` si
  aplica, y una propiedad por cada "campo particular del Tipo" del punto 0 (si es un enum, propiedad
  del tipo del enum directamente, `TipoDeControl = enumTipoControl.Enumerado`).
- `XxxDto : ElementoDeUnProcesoDto` — solo las propiedades propias del elemento que no estén ya en
  `ElementoDeUnProcesoDto` (Cg, Tipo, Estado, Nombre, Descripción, Referencia... ya están en la base):
  una propiedad (o grupo de propiedades) por cada capacidad indicada en el punto 0 que tenga reflejo en
  el Dtm, más una por cada "campo particular del Elemento".

Cada propiedad se decora con `[IUPropiedad(...)]`, que es lo que construye el formulario y la rejilla
de forma automática (`Fila`/`Columna`, `TipoDeControl`, visibilidad en alta/edición/grid, controlador y
vista a la que navegar en listas dinámicas...). La forma más fiable de rellenar estos atributos es
copiar los de la propiedad equivalente de un negocio con la misma capacidad (p.ej. copiar el bloque de
Proveedor de `PedidoDto` si el nuevo negocio también implementa `IPuedeUsarProveedor`) y ajustar solo lo
que cambie (etiquetas, controlador, negocio, obligatoriedad — recordando que una capacidad "puede usar"
(`IPuedeUsar...`) es opcional, mientras que "usa" (`IUsa...`) es obligatoria).

## 4. Registrar el negocio en `enumNegocio`

Fichero: `Ayudas/Extensiones/Negocios.cs`.

1. Añadir el valor **al final** del enumerado `enumNegocio` (nunca en medio: si el valor se persiste
   por ordinal en algún sitio, insertarlo en medio desplazaría los siguientes), con
   `[Description("Nombre del negocio")]` en castellano y con tilde si corresponde.
2. Completar (solo si el caso genérico por defecto no es correcto) los métodos de extensión:
   - `Plural` — plural correcto, si `Descripcion() + "s"` no vale.
   - `ConArticulo` — si el género/artículo no sigue la regla por defecto (`Singular(true).EndsWith("a") ? "de la" : "del"`).
   - `Controlador` — `case enumNegocio.Xxx: return enumControladores<Área>.Xxxs.ToString();`; si el
     enumerado de controladores del área todavía no tiene el valor, se añade también ahí
     (`Ayudas/Extensiones/Controladores.cs`).
   - `Icono` — por defecto devuelve `"{negocio}.svg"`; basta con añadir el fichero
     `SistemaDeElementos/wwwroot/images/menu/Xxx.svg` con ese nombre exacto (un SVG simple, un único
     `<path>` con `fill-rule="evenodd"` y sub-trazados como "agujeros" es más que suficiente si no hay
     un icono de diseño).
3. **Replicar el valor en el TypeScript** — `SistemaDeElementos/wwwroot/ts/_Literales/literales.ts`
   tiene un `enum enumNegocio` espejo del de C# (cada valor es un string igual a su nombre). Hay que
   añadir ahí también el negocio nuevo, **con el mismo nombre que en C#**:
   ```typescript
   enum enumNegocio {
       ...
       Pedido = 'Pedido',
       Preasiento = 'Preasiento',
       Xxx = 'Xxx'
   }
   ```
   No es opcional aunque el CRUD básico no lo use todavía. El fallo **no se ve al compilar ni en el
   servidor**: ocurre en el navegador. Para enviar el negocio al servidor, el código cliente (p.ej. el
   grid, al pulsar un enlace) llama a `ParsearEnumerado(enumNegocio, 'Xxx')`; si `'Xxx'` no está en el
   enumerado, devuelve `undefined` y el parámetro `enumNegocio` llega nulo al endpoint
   (p.ej. `epObtenerUrlAlProveedor` en Pedidos). Lo sufren también otras opciones genéricas que mandan
   el negocio al servidor: enlace a "registros accedidos", agenda, etc.

   **Al añadir un negocio, comparar siempre el `enumNegocio` de TypeScript con el de C#
   (`Ayudas/Extensiones/Negocios.cs`)**: no basta con añadir el nuevo, porque pueden faltar otros
   anteriores (en una revisión faltaban `Pedido`, `Cobro`, `Gasto`, `Almacen` y `Regularizacion`).
   Después de cambiar `literales.ts`, recargar el navegador sin caché (Ctrl+F5) para que cargue el
   JavaScript nuevo.

## 5. Enchufar el negocio en los "Extensores" de parametrización

Solo si el negocio tiene flujo. Los extensores permiten operar de forma genérica (por `enumNegocio`)
sobre estados, transiciones y acciones sin un `switch` distinto en cada sitio del sistema. Añadir el
caso del nuevo negocio en:

- `Servicios/GestorDeElementos/Extensores/Parametrizacion/ExtensorDeEstados.cs`
  - `Negocio(Type tipo)` — mapea `EstadoDeUnXxxDtm` → `enumNegocio.Xxx`.
  - `Estados(this ContextoSe contexto, enumNegocio negocio)` — mapea `enumNegocio.Xxx` →
    `contexto.Set<EstadoDeUnXxxDtm>()`.
- `Servicios/GestorDeElementos/Extensores/Parametrizacion/ExtensorDeTransiciones.cs`
  - `Negocio(this Type tipo)` y `SetDeTransiciones(this ContextoSe, enumNegocio)`, análogos.
- `Servicios/GestorDeElementos/Extensores/Parametrizacion/ExtensorDeAccionesDeTrn.cs`
  - `Negocio(this Type tipo)`, análogo.
- `Servicios/GestorDeElementos/Extensores/Parametrizacion/ExtensorDeTipos.cs`
  - `TiposConFlujo(this enumNegocio negocio, ContextoSe contexto)` — `case enumNegocio.Xxx: return
    contexto.Set<TipoDeXxxDtm>().Cast<TipoConFlujoDtm>();` — es el forward-lookup que le dice al resto
    del sistema cómo obtener los tipos del negocio nuevo a partir de `enumNegocio.Xxx` (lo usa, entre
    otros, el panel de control — `ExtensorDelPanelDelControl.cs` — para listar tipos con flujo). Está en
    un fichero distinto a Estados/Transiciones/Acciones/Hitos, así que se olvida con la misma facilidad
    — se quedó fuera la primera vez tanto para Almacenes como para Regularizaciones.
  - `TiposInterna(this enumNegocio negocio, ContextoSe contexto)` (privado, lo usa `Tipos(...)`, que
    cachea la lista) — `case enumNegocio.Xxx: return contexto.Set<TipoDeXxxDtm>().Cast<
    ITipoDeElementoDtm>();`. Ojo: es el **tipo** (`TipoDeXxxDtm`), no el elemento (`XxxDtm`). Es un
    switch distinto al de `TiposConFlujo` y tiene sus propios casos: añadir el negocio en los dos. Si
    falta, lanza `Se debe indicar como obtener los tipos del negocio: Xxx` (p. ej. al anotar una
    observación del trabajo sometido en el elemento).
- `Servicios/GestorDeElementos/Extensores/Elementos/ExtensorDeTrazas.cs`
  - `Trazas(this enumNegocio negocio, ContextoSe contexto)` — `case enumNegocio.Xxx: return
    contexto.Set<TrazasDeUnXxxDtm>().Cast<TrazaDtm>();`. Si falta, lanza `Se debe indicar como obtener
    las trazas del negocio: Xxx`.
- `Servicios/GestorDeElementos/Extensores/Parametrizacion/ExtensorDeObservaciones.cs`
  - `Observaciones(this enumNegocio negocio, ContextoSe contexto)` — `case enumNegocio.Xxx: return
    contexto.Set<ObservacionesDeUnXxxDtm>().Cast<ObservacionDtm>();`. Si falta, lanza `Se debe indicar
    como obtener las observaciones del negocio: Xxx`.
- `Servicios/GestorDeElementos/Extensores/Elementos/ExtensorDeHitos.cs`
  - `Negocio(Type tipo)` — mapea `HitosDeUnXxxDtm` → `enumNegocio.Xxx`.
  - `Hitos(this enumNegocio negocio, ContextoSe contexto)` — mapea `enumNegocio.Xxx` →
    `contexto.Set<HitosDeUnXxxDtm>().Cast<HitoDtm>()`. Es el mismo patrón de los tres anteriores
    (reverse-lookup por `Type` + forward-lookup por `enumNegocio`) pero para el histórico de hitos del
    flujo; se olvida fácilmente porque no está en el mismo fichero que Estados/Transiciones/Acciones —
    conviene añadir todos los extensores a la vez, no solo los tres primeros.

Resumen de los `switch` por `enumNegocio` que hay que completar (cada uno con su propio fallo en tiempo
de ejecución si falta el negocio): `Estados`, `SetDeTransiciones`, `Hitos`, `TiposConFlujo`,
`TiposInterna`, `Trazas`, `Observaciones` y, si procede, `Archivadores`/`Archivos` (5.1). Las
observaciones y las trazas no son opcionales: las usan los trabajos sometidos
(`AnotarElTrabajoEnElElemento`) y el historial de cualquier negocio, aunque el negocio no las muestre en
pantalla. Al terminar, comprobar que el negocio nuevo aparece en los siete con un `grep
"enumNegocio.Xxx"` sobre `Servicios/GestorDeElementos/Extensores`.

### 5.1 Enchufar el negocio en el extensor de archivadores/archivos

Independiente de si el negocio tiene flujo: si usa archivadores y/o archivos vinculados (satélites
`ArchivadoresDeUnXxxDtm`/`ArchivosDeUnXxxDtm` del paso 2, mapeados con
`ModeloDeXxx.Archivadores`/`ModeloDeXxx.Archivos` en el paso 6), hay que añadir el caso del negocio en
`Servicios/GestorDeElementos/Extensores/SistemaDocumental/ExtensorDeArchivadores.cs`:

- `Archivadores(this enumNegocio negocio, ContextoSe contexto)` — `case enumNegocio.Xxx: return
  contexto.Set<ArchivadoresDeUnXxxDtm>();` — solo si el negocio expone archivadores (carpetas) de
  documentación vinculados.
- `Archivos(this enumNegocio negocio, ContextoSe contexto)` — `case enumNegocio.Xxx: return
  contexto.Set<ArchivosDeUnXxxDtm>();` — solo si el negocio expone archivos vinculados directamente
  (sin pasar por un archivador).

No hace falta rellenar los dos si el negocio solo usa uno de los dos mecanismos, pero lo habitual (y lo
que corresponde si en el paso 2 se dieron de alta ambos satélites, `ArchivadoresDeUnXxxDtm` y
`ArchivosDeUnXxxDtm`) es añadir el caso en **los dos** switch — es lo que se hace, por ejemplo, para
**Almacenes** y **Regularizaciones**, que usan tanto `Archivadores` (`negocio.UsaArchivadores()` — ver
`NegociosDeSe.cs` — devuelve `true` en cuanto el Dtm tiene tabla de archivadores vinculados) como
`Archivos`. Si falta el caso correspondiente al negocio, en tiempo de ejecución lanza `Se debe indicar
como obtener los archivos vinculados/anexados al negocio: Xxx` — un fallo que solo aparece al usar la
funcionalidad de documentación de ese negocio (filtro por archivador, búsqueda de archivos...), así que
conviene añadirlo a la vez que se dan de alta los satélites del paso 2 y no dejarlo para luego (se
olvidó la primera vez para Almacenes y Regularizaciones).

## 6. Enganchar el modelo en el `DbContext`

Fichero: `ServicioDeDatos/CreadorDelMd.cs` (`ContextoSe.OnModelCreating`).

Un método privado `DefinirTablasDeXxx(ModelBuilder modelBuilder)` que invoca, en este orden, los
métodos de `ModeloDeXxx` del paso 2 — primero tipo/flujo, luego el elemento y sus satélites —, y una
llamada a él desde `OnModelCreating`, junto a las de los demás negocios del área:

```csharp
private void DefinirTablasDeXxx(ModelBuilder modelBuilder)
{
    ModeloDeXxx.EstadosDeUnXxx(modelBuilder);      // solo si tiene flujo
    ModeloDeXxx.TransicionesDeUnXxx(modelBuilder);  // solo si tiene flujo
    ModeloDeXxx.AccionesDeUnXxx(modelBuilder);      // solo si tiene flujo
    ModeloDeXxx.TipoDeXxx(modelBuilder);            // solo si tiene tipo

    ModeloDeXxx.Xxx(modelBuilder);
    ModeloDeXxx.Trazas(modelBuilder);
    ModeloDeXxx.Auditoria(modelBuilder);
    ModeloDeXxx.Archivos(modelBuilder);
    ModeloDeXxx.Observaciones(modelBuilder);
    ModeloDeXxx.Permisos(modelBuilder);
    ModeloDeXxx.Direcciones(modelBuilder);          // solo si implementa IUsaDirecciones
    ModeloDeXxx.Historia(modelBuilder);             // solo si tiene flujo
    ModeloDeXxx.Archivadores(modelBuilder);
}
```

Solo se incluyen las llamadas de las clases satélite que realmente existan (regla de oro del paso 2).
**Conviene compilar antes de generar la migración** (paso 14) para detectar cuanto antes referencias a
propiedades/navegaciones que ya no existan.

## 7. Metadatos del negocio (`MetadatosDelNegocio`)

Fichero: `Servicios/GestorDeElementos/MetadatosDelNegocio.cs`.

La clase `Metadatos` reúne, para cada `enumNegocio`, los `Type` de sus clases satélite y algunos
delegados de etapas/prioridad; la usan de forma genérica varias partes del sistema (hitos, seguridad,
plantillas...). Añadir:

```csharp
public static Metadatos MetadatosDeXxxs() => new Metadatos
{
    TipoDto = typeof(TipoDeXxxDto),                 // solo si tiene tipo
    TipoDtm = typeof(TipoDeXxxDtm),                 // solo si tiene tipo
    EstadoDtm = typeof(EstadoDeUnXxxDtm),           // solo si tiene flujo
    HitosDtm = typeof(HitosDeUnXxxDtm),             // solo si tiene flujo
    ObservacionesDtm = typeof(ObservacionesDeUnXxxDtm),
    TrazaDtm = typeof(TrazasDeUnXxxDtm),
    ArchivadoresDtm = typeof(ArchivadoresDeUnXxxDtm),
    ArchivosDtm = typeof(ArchivosDeUnXxxDtm),
    DireccionesDtm = typeof(DireccionDeUnXxxDtm),   // solo si implementa IUsaDirecciones
    TipoParametros = typeof(enumParametrosDeXxx),
    TipoEtapas = typeof(enumEtapasDeXxx),
    EstadosDeLaEtapa = etapa => VariableDeXxx.Lista((enumEtapasDeXxx)etapa),
    ListaDeEtapas = registro => ((XxxDtm)registro).Lista(),
    PlantillasPorTipoDtm = null
};
```

y el `case enumNegocio.Xxx: metadatos = MetadatosDeXxxs(); break;` dentro del `switch` de
`ObtenerMetadatos`. Si el fichero `VariablesDeXxx.cs` del paso 2.1 todavía no existe cuando se escribe
esto, se dejan `TipoParametros`/`TipoEtapas`/`EstadosDeLaEtapa`/`ListaDeEtapas` a `null` y se vuelve
aquí en cuanto se cree (no dejar el negocio así: ver más abajo por qué `ListaDeEtapas` es obligatorio) —
pero como el punto 0 ya trae las etapas y los parámetros, lo normal es poder rellenarlo todo a la
primera.

**`ListaDeEtapas` hay que definirlo SIEMPRE en los metadatos de todo negocio con flujo/etapas**, aunque
al empezar el CRUD no lo use. Sin él, el frontend no puede saber en qué etapa está el registro, y
cualquier comprobación de etapa en TypeScript (habilitar/deshabilitar edición de un grid, mostrar u
ocultar un botón, bloquear una acción...) da falso sin ningún error visible. Caso real: a Pedido le
faltaba y `Etapas` llegaba siempre vacío al navegador, así que las acciones de recepción (aspa, visto,
"Recepcionar") seguían desactivadas aunque el pedido estuviera en recepción; además, comprobaciones que
ya existían en `Pedidos.ts` ("Añadir fichero como pedido", etiqueta "Pedido el", bloqueo de "Modificar
cabecera" si está anulado) no se cumplían nunca. Se apunta al método `Lista(this XxxDtm registro)` del paso 2.1 (el nombre del método en sí
es libre — hay negocios que lo llaman `Lista()`, como Almacenes/Regularizaciones/Expedientes, y otros
`ListaDeEtapas()`, como Remesas/Facturas/Tareas/Pagos/Presupuestos —, lo único fijo es la firma
`Func<object, List<string>>` del delegado). En tiempo de ejecución, `GestorDeElementos.
DespuesDeMapearElElemento` (`Servicios/GestorDeElementos/GestorDeElementos.cs`) hace, para cualquier
negocio con flujo:
```csharp
if (Metadatos?.ListaDeEtapas != null)
    ((IElementoDeUnProcesoDto)elemento).Etapas = Metadatos.ListaDeEtapas(registro);
```
es decir, rellena la propiedad `Etapas` del Dto (heredada de `ElementoDeUnProcesoDto`) con la lista de
nombres de etapa activas para ese registro concreto — si `ListaDeEtapas` se deja a `null`, `Etapas` nunca
se rellena y el frontend no tiene forma de saber la etapa del registro. Esa propiedad viaja al cliente
dentro del Dto y el TypeScript la consulta con `EstaElEnumerado(this.Etapas, enumEtapasDeXxx,
enumEtapasDeXxx.Valor)` — el TS necesita su propia copia local de `enumEtapasDeXxx` (mismos nombres que
el enum de C#) para poder comparar. Patrón real en
`SistemaDeElementos/wwwroot/ts/Logistica/Regularizaciones.ts`: el getter `_estaRecontando` comprueba si
la etapa `RAL_Recontando` está en `this.Etapas`, y `AjustarLineasSegunEtapa()` usa ese booleano para
poner el grid de líneas en edición o en consulta según en qué etapa esté la regularización.

## 8. Crear los gestores de negocio

Carpeta: `GestoresDeNegocio/<Área>/Xxxs/`.

- `GestorDeTiposDeXxx : GestorDeTiposDeElemento<ContextoSe, TipoDeXxxDtm, TipoDeXxxDto>` — perfil de
  AutoMapper `MapearTipoDeXxx` (heredando de `MapearTipoDeElemento`), constructor que pasa
  `enumNegocio.Xxx` a la base, factory estático `Gestor(...)`, sobrecargas mínimas (`AplicarJoins`,
  `ValidarNoHayElementos`, `AntesDePersistir`), y **`PersistirTipo(contexto, nombre, idEstado, clsLibro,
  sigla, permiteCrear, ...campos particulares del Tipo con su valor por defecto)`** — inserta el tipo
  si no existe por nombre, o actualiza sus campos si ya existía y cambiaron; lo usa el inicializador del
  paso 10. Este gestor **no** se registra en el contenedor de DI: se instancia siempre vía su factory
  estático (lo usa `GestorDeXxx.GestorDeTipos`).
- `GestorDeXxx : GestorDeElementos<ContextoSe, XxxDtm, XxxDto>` — perfil de AutoMapper `MapearXxx` (un
  `.ForMember` de mapeo por cada capacidad con reflejo en el Dto), propiedades `Negocio` y
  `GestorDeTipos`, constructor, factory estático `Gestor(...)`, y sobrecargas de `AplicarJoins`
  (`.Include(x => x.Proveedor)` si aplica...), `AplicarFiltros`, `AplicarOrden`, `AplicarSeguridad`
  (filtrado por tipo/Cg estándar), `AntesDePersistir`, `DespuesDePersistir`, `AntesDeTransitar`,
  `DespuesDeTransitar`. En esta fase los métodos se dejan con un `// TODO` o llamando solo a la base: la
  lógica de negocio concreta (filtros propios, validaciones, qué pasa antes/después de persistir o de
  transitar) se completa en una fase posterior, con el detalle funcional ya decidido.
- Por último, **el gestor del elemento sí hay que registrarlo** en el contenedor de DI —
  `GestoresDeNegocio/ServiceExtensions.cs`, dentro del método `Configure<Área>` correspondiente,
  `services.AddScoped<GestorDeXxx>();` (el de tipos no se registra, ver arriba).

### 8.1 Buenas prácticas con los objetos dependientes de la cabecera (`IDetalle`)

Las líneas y cualquier otro objeto que cuelga de la cabecera (`IdElemento`) implementan `IDetalle`, por
ejemplo `LineaDeUnaXxxDtm`. Para leerlos se usa la API de detalles (`Servicios/GestorDeElementos/ApiDeDetalles.cs`),
que está cacheada; los `contexto.Set<...>` no lo están.

- **Detalles de una cabecera:** `xxx.Detalles<LineaDeUnaXxxDtm>(contexto)` ya filtra por `IdElemento`, así
  que no hace falta añadir `.Where(l => l.IdElemento == xxx.Id)`. No se usa
  `contexto.Set<LineaDeUnaXxxDtm>().Where(l => l.IdElemento == xxx.Id)` ni
  `contexto.SeleccionarTodos<LineaDeUnaXxxDtm>(nameof(IdElemento), xxx.Id)`.
  ```csharp
  // bien
  var ultimo = xxx.Detalles<LineaDeUnaXxxDtm>(contexto).Max(l => (int?)l.Orden) ?? 0;
  var total  = xxx.Detalles<LineaDeUnaXxxDtm>(contexto).Sum(l => l.Importe);
  // mal: sin caché y con un filtro que ya hace Detalles
  var ultimo = contexto.Set<LineaDeUnaXxxDtm>().Where(l => l.IdElemento == xxx.Id).Max(l => (int?)l.Orden) ?? 0;
  ```
- **Cabecera de un detalle:** `linea.DetalleDe<XxxDtm>(contexto)`. Si la navegación ya está cargada la
  devuelve, y si no la lee con caché. No se usa la navegación `linea.Elemento` directamente, porque puede
  venir null desde la caché (ver la regla de usar accesores y no navegaciones).
- **Registro en BD en los gestores:** en `AntesDePersistir` y en las validaciones del gestor, el registro
  tal como está en BD es `parametros.registroEnBd`. `PersistirRegistro` lo lee sin caché en cualquier
  operación que no sea insertar, así que no hay que volver a leerlo con
  `Contexto.SeleccionarPorId<XxxDtm>(id, usarLaCache: false)`.
  ```csharp
  if (parametros.Insertando) return;
  var enBd = (XxxDtm)parametros.registroEnBd;
  ```
- **Si se van a modificar o copiar:** los objetos que devuelve `Detalles` son los de la caché. Si se van
  a modificar (cambiar una cantidad) o copiar a otra cabecera (`Id = 0; IdElemento = otra.Id; Insertar`),
  se leen con `usarLaCache: false` para no alterar los objetos cacheados:
  `xxx.Detalles<LineaDeUnaXxxDtm>(contexto, usarLaCache: false)`.
- **Cuándo sí se usa `contexto.Set<...>`:** cuando la consulta no es «los detalles de esta cabecera», por
  ejemplo todas las líneas de devolución de una misma línea vendida (`Where(l => l.IdLineaDeVenta == id)`),
  o dentro de una expresión `IQueryable` que se traduce a SQL, como un filtro de `AplicarFiltros`.
- **Leer los detalles desde la interfaz necesita el negocio y el elemento:** el controlador de un
  `IDetalle` (`LineasDeUnaXxxController`) valida en `LeerElementos` el acceso a la cabecera con
  `ApiController.ObtenerNegocioYelemento(filtros)`, que exige dos filtros: el negocio de la cabecera
  (`enumNegocio`) y su id (`IdElemento`). Si falta el negocio da el error «Debe indicar el negocio»; si falta el
  id, «Debe indicar el elemento». Por eso una lista de una modal de edición que se carga con un controlador
  de detalles (por ejemplo la «Línea vendida» de la línea de una devolución de venta, que lee de
  `LineasDeUnaVenta`) no se puede cargar entera al abrir la modal:
  - se declara con `CargarBajoDemanda = true`, y en el `OnChange` del control del que depende se recarga
    con los dos filtros:
    ```typescript
    const filtros = new Array<ClausulaDeFiltrado>();
    filtros.push(new ClausulaDeFiltrado(literal.enumNegocio.toLowerCase(), atCriterio.igual, enumNegocio.Venta));
    filtros.push(new ClausulaDeFiltrado(ltrPropiedades.Elemento.IdElemento, atCriterio.igual, idDeLaVenta));
    ApiDeInicializacion.RecargarListaDeElementos(lista, filtros, 0);
    ```
  - al editar, el mapeo (`MapearAlPanel`) no la carga entera: lee por id sólo el elemento seleccionado
    (`MapearAlControl.ElementoDeUnaListaBajoDemanda`), y `LeerPorId` no pide el negocio.
  - la modal de edición del propio detalle se abre con `LeerPorId` y no necesita esos filtros; los necesitan
    el grid de detalles y cualquier lista que lea del controlador de detalles.

## 9. Controlador MVC, Descriptor de crud, vista y TypeScript del CRUD básico

Cuatro piezas, todas calcadas del ejemplo más simple posible (`NaturalezasController`/
`DescriptorDeNaturalezas`/`Naturalezas.ts` — un CRUD sin particularidades de filtros ni de menú), no de
uno con mucha lógica añadida como Pedidos, salvo que el punto 0 indique particularidades desde el
principio. Excepción: la acción `CrudXxxs()` del controlador y el constructor del render cacheado del
descriptor se toman del punto 1 y 2 de abajo, no de `NaturalezasController`, que no cachea el render:

1. **Controlador** — `SistemaDeElementos/Controllers/<Área>/XxxsController.cs`, hereda de
   `EntidadController<ContextoSe, XxxDtm, XxxDto>`, recibe por constructor `GestorDeXxx` (el mismo del
   paso 8) y `GestorDeErrores`, y expone `CrudXxxs()` **con caché de render por usuario** (siempre, no
   construir el descriptor en cada visita con `ViewCrud(new DescriptorDeXxx(...))` a secas):
   ```csharp
   public IActionResult CrudXxxs()
   {
       ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Contexto.Mapeador, HttpContext);

       var modo = ModoDescriptor.Mantenimiento;
       var indice = $"{Contexto.DatosDeConexion.IdUsuario.ToString()}-{modo}-{typeof(DescriptorDeXxx).FullName}";
       var cache = ServicioDeCaches.Obtener(CacheDe.RenderCrud);
       try
       {
           if (cache.ContainsKey(indice))
           {
               ViewBag.DatosDeConexion = DatosDeConexion;
               var destino = $"../{enumNameSpaceTs.<Área>}/{nameof(CrudXxxs)}";
               return base.View(destino, new DescriptorDeXxx(Contexto, (string)cache[indice]));
           }
           else
           {
               var descriptor = DescriptorDeCrud<XxxDto>.CrearDescriptor(Contexto, modo, () => new DescriptorDeXxx(Contexto, modo));
               return ViewCrud(descriptor);
           }
       }
       catch (Exception e)
       {
           return RenderizarErrorDe(indice, e);
       }
   }
   ```
   Calcado de `FacturasRecController.CrudFacturasRec` o `VentasController.CrudVentas`; el porqué de cada
   paso y el aviso de no copiar mal el `typeof(...)` del índice están en
   `ImplementacionDeUnCrudDeVisualizacion.md` (apartado del controlador). `RenderizarErrorDe` limpia la
   entrada de caché si el render falla.
2. **Descriptor de crud** — `SistemaDeElementos/Descriptores/DescriptoresDe<Área>/DescriptorDeXxx.cs`,
   hereda de `DescriptorDeCrud<XxxDto>`. Tiene **dos constructores**: el del render cacheado,
   `public DescriptorDeXxx(ContextoSe contexto, string renderCache) : base(contexto, renderCache) { }`, que
   usa el controlador cuando ya hay HTML en caché, y el normal `(ContextoSe contexto, ModoDescriptor modo)`,
   que solo llama al de la base pasando
   `nameof(XxxsController)`, `nameof(XxxsController.CrudXxxs)`, `modo` y `rutaBase` (el
   `enumNameSpaceTs` del área). Si no hay particularidades el cuerpo se deja vacío; solo se sobrescribe
   `RenderControl()` para inyectar el `<script>` que carga `Xxx.js` y llama a
   `RutaBase.CrearCrudDeXxxs(...)` (patrón calcado de `DescriptorDeNaturalezas`).
3. **Vista** — `SistemaDeElementos/Views/<Área>/CrudXxxs.cshtml`: `@model MVCSistemaDeElementos.Descriptores.DescriptorDeXxx` + `@Html.Raw(Model.RenderControl())`. El nombre del fichero tiene que
   coincidir con el nombre de la acción del controlador, porque `ViewCrud`/`View` resuelven la vista por
   convención.
4. **TypeScript** — `SistemaDeElementos/wwwroot/ts/<Área>/Xxx.ts`, dentro del `namespace` del área
   (compartido con los demás ficheros del área). Sin particularidades, mínimo indispensable —
   `CrearCrudDeXxxs(...)`, `class CrudDeXxxs extends Crud.CrudMnt`, `class CrudCreacionXxx extends
   Crud.CrudCreacion`, `class CrudEdicionXxx extends Crud.CrudEdicion` — el constructor de cada una solo
   llama a `super(...)`, sin overrides. No hace falta registrar el fichero en ningún sitio:
   `tsconfig.json` incluye `wwwroot/ts/**/*`.
5. **JSON de layout — `SistemaDeElementos/wwwroot/Json/XxxDto.json` y `TipoDeXxxDto.json`**
   (imprescindible, no opcional pese a que su ausencia no lanza ningún error al arrancar): en tiempo de
   ejecución, `ApiClasesComunes.ObtenerAtributosJson` busca por convención un fichero
   `wwwroot/Json/{NombreDelTipoDto}.json` y, si existe, sobreescribe con su contenido los atributos
   `[IUPropiedad]` de las propiedades que liste (posición en el formulario, orden del grid,
   `SeleccionarDe`/`Negocio`/`VistaDondeNavegar`/`RestrictorFijo` de las listas dinámicas...). Si el
   fichero no existe, `ObtenerAtributosJson` no falla (devuelve una lista vacía), **pero la propiedad
   `Tipo` heredada de `ElementoDeUnProcesoDto` no trae fijados `SeleccionarDe`/`Negocio`/
   `VistaDondeNavegar` en su atributo base** (son genéricos, iguales para cualquier negocio con tipo) —
   sin el override del JSON, el control `ListaDinamica` de "Tipo" no sabe de dónde traer los tipos ni a
   qué vista navegar, y falla al renderizarse con un error tipo
   `Fallo al renderizar el control de 'tipo' del tipo ListaDinamica con id table-xxxdto-nuevo-tipo`.
   Como mínimo, `XxxDto.json` necesita la entrada de `Tipo`:
   ```json
   [
     {
       "propiedad": "Tipo",
       "SeleccionarDe": "ModeloDeDto.<Área>.TipoDeXxxDto",
       "VistaDondeNavegar": "TiposDeXxx",
       "RestrictorFijo": "Negocio;Xxx;Gestor",
       "Negocio": "Xxx",
       "AutoSpan": true
     }
   ]
   ```
   El resto de entradas (posición de `CG`, `Referencia`, `Nombre`, `Estado`... en `XxxDto.json`; posición
   de `Nombre`, `Sigla`, `ClaseDeLibro`, `Estado`, permisos, campos particulares del Tipo... en
   `TipoDeXxxDto.json`) son de maquetación pura: se copian del `PedidoDto.json`/`TipoDePedidoDto.json` de
   referencia y se ajustan a las propiedades que realmente tenga el Dto nuevo.

## 10. Inicializador del flujo y del tipo por defecto (`InzXxx`)

Fichero: `Inicializador/Procesos/<Área>/InzXxx.cs` (namespace `Inicializador.<Área>`). Da de alta,
dentro de una única transacción, los estados/transiciones/tipo por defecto — materializa en base de
datos el flujo del punto 0:

- Constantes `readonly string` con el nombre de cada estado/transición/tipo, prefijadas con `XXX`.
- `Estados(contexto)`: un `GestorDeEstados.PersistirEstado(contexto, enumNegocio.Xxx, nombre, inicial:,
  terminado:, cancelado:, orden:)` por cada estado del punto 0.
- `Transiciones(contexto)`: un `GestorDeTransiciones.DefinirTransicion(contexto, enumNegocio.Xxx,
  nombre, origen, destino, asunto:)` por cada transición del punto 0 (con `asunto` si es de
  cancelación).
- `DefinirEtapas(contexto)`: por cada valor de `enumEtapasDeXxx`, resuelve el id del estado
  correspondiente con `contexto.SeleccionarEstado<EstadoDeUnXxxDtm>(nombre)` y lo graba con
  `enumNegocio.Xxx.ResetearParametro(contexto, etapa, idEstado)`.
- `Tipos(contexto)`: `GestorDeTiposDeXxx.PersistirTipo(...)` con el tipo por defecto del punto 0.
- `Permisos(contexto)` (después de `Tipos`): crea los **roles de datos de cada tipo** con
  `InzRolesDelTipo.CrearRoles(contexto, enumNegocio.Xxx, n_tipo, estadosDelGestor: [...], transicionesDelGestor: [...])`:
  - `"<Negocio>: (Gestor) <Tipo>"` (p.ej. *Devolución de obra: (Gestor) DDO: General*): gestor del tipo, los estados en los que se
    trabaja el elemento (ni terminados ni cancelados) y las transiciones del usuario.
  - `"<Negocio>: (Consultor) <Tipo>"`: consultor del tipo.
  Si no se pasan las listas, se deducen del flujo del tipo (estados alcanzables desde su estado inicial que no son terminados ni
  cancelados, y las transiciones de usuario activas que salen de ellos). Los inicializadores existentes llaman, antes del `Commit`, a
  `InzRolesDelTipo.CrearRolesDeLosTipos(contexto, enumNegocio.Xxx)`, que lo hace para todos los tipos activos del negocio. Así no hay
  que definir los roles a mano en cada implantación.
- `ModeloDeXxx(contexto)`: envuelve las llamadas en `contexto.IniciarTransaccion()`/
  `Commit`/`Rollback`.

## 11. Vistas de negocio, menús y alta del negocio

Tres altas más en `Inicializador/Negocios/`, siempre con el mismo patrón "busca dónde está el negocio
de referencia del mismo módulo y añade la línea de Xxx justo al lado, con el orden relativo que
corresponda":

1. **Vista de "Tipos de Xxx"** (solo si tiene tipo) — `SistemaDeElementos/Controllers/Negocio/TiposDeElementoController.cs`: una acción trivial que delega en el método común:
   ```csharp
   public IActionResult TiposDeXxx() => TiposDeElemento(enumNegocio.Xxx, nameof(TiposDeXxx));
   ```
2. **Constantes de vista del área** — `Ayudas/Extensiones/Controladores.cs`, clase
   `enumVistas<Área>`: una constante `nameof(...)` por cada acción de controlador a registrar como
   vista (`TiposDeXxx`, `CrudXxxs`, y `MaestrosDeXxx` si tiene inicializador de flujo). Y el
   `case enumNegocio.Xxx: return enumVistas<Área>.TiposDeXxx;` dentro del `switch` de
   `enumVistasNegocio.CrudDeTipos(enumNegocio negocio)`.
3. **Vistas** — `Inicializador/Negocios/InzVistas.cs`: en la subclase del área dentro de `enumVistas`,
   una constante `readonly string` con el nombre visible de cada vista nueva, y en
   `CrearVistasDelModuloDe<Área>` una llamada `gestor.CrearVistaSiNoExiste(nombre, controlador, accion,
   modal, tipoDto.FullName)` por cada una.
4. **Menús** — `Inicializador/Negocios/InzMenus.cs`, dentro del método del módulo: una llamada a
   `MenusDeConfiguracionDeProceso(gestor, enumNegocio.Xxx, padre: $"{Modulo}.{Configuracion}",
   vistaDeTipo, vistaDeMaestros, orden)` (crea el submenú de configuración con
   Estados/Transiciones/Tipos/Maestros) y una llamada a `GestorDeMenus.CrearMenuSiNoExiste(...)` para el
   punto de menú de gestión del propio negocio (`icono: negocio.Icono()`, `vista` = la vista de crud).
   El **orden relativo** entre negocios del mismo módulo se controla con el parámetro `orden` de estas
   llamadas — el punto 0 dice por delante/detrás de qué otro negocio va, y con qué hueco.
5. **Alta del negocio** — `Inicializador/Negocios/InzNegocio.cs` (clase `InzNegocios`): una llamada a
   `GestorDeNegocios.CrearNegocioSiNoExiste(gestor, enumNegocio.Xxx, nombre, typeof(XxxDtm),
   typeof(XxxDto), icono, esDeParametrizacion:, usaCg:, usaSeguridad:)`, junto a la de los demás
   negocios del módulo y en la posición relativa que toque. Esta es la fila que hace que el negocio
   "exista" en la tabla de Negocios, algo independiente de sus vistas/menús.

Nada de este paso llega a la base de datos por sí solo: son datos que se insertan la próxima vez que se
ejecute la inicialización general del sistema (las mismas opciones de "Inicializar entorno"/"Definir
maestros" del panel de administración que ya usan el resto de negocios).

## 12. Ejecutar el inicializador del flujo del negocio

Para que `InzXxx.ModeloDeXxx` del paso 10 se ejecute de verdad hace falta una acción en el controlador
del negocio, calcada de `PedidosController.MaestrosDePedidos`:

```csharp
public IActionResult MaestrosDeXxxs()
{
    var r = new Resultado();
    try
    {
        ApiController.CumplimentarDatosDeUsuarioDeConexion(Contexto, Mapeador, HttpContext);
        if (!Contexto.SePuedeParametrizar())
            GestorDeErrores.Emitir("Esta opción sólo se permite a parametrizadores");
        InzXxx.ModeloDeXxx(Contexto);
        ViewBag.Mensaje = "Maestros inicializados";
        r.Estado = enumEstadoPeticion.Ok;
    }
    catch (Exception e)
    {
        return RenderMensaje($"No se ha podido inicializar los maestros.{Environment.NewLine}{GestorDeErrores.Detalle(e)}");
    }
    finally
    {
        ServicioDeCaches.EliminarTodas();
    }
    return VistaDelPanelDeControl(Contexto);
}
```

Esta acción es precisamente la que se registra como vista `MaestrosDeXxx` en el paso 11.3, así que
aparece en el menú de configuración creado en el paso 11.4.

## 13. Tras el `add-migration`: la función SQL `CC_XXX_NOMBRE`

Al generar la migración (paso 14) EF Core crea, para la tabla `Xxx_OBSERVACION` (y solo esa: es la
única clase satélite con columna `Elemento`), una columna computada así:

```csharp
ELEMENTO = table.Column<string>(type: "VARCHAR(255)", nullable: true,
    computedColumnSql: "<ESQUEMA>.CC_XXX_NOMBRE(ID_ELEMENTO)")
```

Esto sale de `ObservacionDtm.cs` (`ApiDeObservaciones.DefinirCampos<TEntity, TPadre>`), que construye
el nombre de la función **por convención**, a partir del esquema y el nombre de tabla del propio
`XxxDtm` (`{Esquema}.CC_{Tabla}_NOMBRE({ID_ELEMENTO})`) — no hay nada que tocar en C# para esto, la
migración ya la referencia sola. El problema es que **la función en sí no existe todavía en ninguna
base de datos**: EF Core no crea funciones SQL, solo las referencia. Sin ella, aplicar la migración
sobre una base de datos real falla al crear la columna computada.

La función tiene que crearla la propia migración — **no** algo que se ejecute a mano aparte, porque
`update-database`/`Update-Database` tiene que poder aplicarse solo, de un tirón, sobre cualquier base
de datos (la del desarrollador, la de pruebas, la de producción...). Hay que editar el fichero de
migración recién generado (`Migraciones/Migrations/<timestamp>_<nombre>.cs`) a mano:

1. En `Up(MigrationBuilder migrationBuilder)`, insertar un `migrationBuilder.Sql(@"...")` con el
   `CREATE FUNCTION` **justo antes** de la llamada `migrationBuilder.CreateTable(name: "XXX_OBSERVACION", ...)` (la función tiene que existir ya en el momento en que SQL Server intenta crear la
   columna computada que la usa):
   ```csharp
   migrationBuilder.Sql(@"
   CREATE FUNCTION [<ESQUEMA>].[CC_XXX_NOMBRE] (@id_elemento int)
   RETURNS VarChar(250)
   AS
   begin
     declare @resultado VARCHAR(250)

     select @resultado = NOMBRE from <ESQUEMA>.<TABLA> where id = @id_elemento
     return @resultado
   END
   ");

   migrationBuilder.CreateTable(
       name: "XXX_OBSERVACION",
       ...
   ```
   Importante: esta llamada a `Sql(...)` debe contener **únicamente** la sentencia `CREATE FUNCTION` (sin
   mezclarla con otras sentencias en el mismo `Sql(...)`), porque SQL Server exige que `CREATE FUNCTION`
   sea la única sentencia del lote — cada llamada a `migrationBuilder.Sql(...)`/`CreateTable(...)` ya se
   ejecuta como un lote independiente, así que basta con no juntarla con nada más.
2. En `Down(MigrationBuilder migrationBuilder)`, añadir el `DROP FUNCTION` simétrico justo después de
   `migrationBuilder.DropTable(name: "XXX_OBSERVACION", ...)`:
   ```csharp
   migrationBuilder.DropTable(
       name: "XXX_OBSERVACION",
       schema: "<ESQUEMA>");

   migrationBuilder.Sql("DROP FUNCTION [<ESQUEMA>].[CC_XXX_NOMBRE];");
   ```
3. Además, añadir la misma función a `Migraciones/Migrations/Región 1.txt`, junto a la del negocio de
   referencia del mismo esquema (p.ej. junto a `LOGISTICA.CC_PEDIDO_NOMBRE`). Ese fichero es el bloque
   de SQL a mano que se pegó en su día dentro de la migración `InitialCreate` (dentro de
   `#region region a incluir 1`), usado para poblar de golpe una base de datos completamente nueva; se
   mantiene como catálogo de referencia de todas las funciones `CC_*` del sistema para cuando algún día
   se regenere/unifique `InitialCreate` — no es la vía por la que la función llega a ninguna base de
   datos existente, solo documentación.

Compila `Migraciones` después de editar el `.cs` de la migración a mano, para asegurarte de que el SQL
va entre comillas correctamente y no has roto la sintaxis C#.

Para Almacenes se ha insertado `CREATE FUNCTION [LOGISTICA].[CC_ALMACEN_NOMBRE]` en
`20260827140112_almacenes.cs`, justo antes de `CreateTable("ALMACEN_OBSERVACION", ...)`, con su
`DROP FUNCTION` simétrico en `Down()`, y se ha añadido también a `Región 1.txt` junto a
`LOGISTICA.CC_PEDIDO_NOMBRE`.

## 13 bis. Reglas aprendidas al dar de alta Salidas de obra

Además de la plantilla, el alta de **Salidas de obra** (`ServicioDeDatos/Logistica/SalidasDeObra`, prefijo `DSO`) dejó estas reglas,
válidas para cualquier negocio nuevo:

1. **Las transiciones del sistema se aplican por etapas, nunca por su nombre.** Los nombres de las transiciones (y de los estados) sólo
   se escriben en el inicializador del negocio (`InzXxx`): ni los extensores ni los gestores los conocen, porque el día que se cambie un
   literal el código dejaría de funcionar. El código cambia de etapa con
   `elemento.TransitarALaEtapa(contexto, enumEtapasDeXxx.Etapa.EstadosDeLaEtapa())`, que busca la única transición del sistema activa
   desde el estado actual a un estado de esa etapa. Por eso el flujo se diseña así:
   - **Una transición del sistema por cada cambio de etapa**, de una etapa a la siguiente, nunca dos del sistema desde el mismo estado
     hacia la misma etapa (`TransicionPosible` falla si hay más de una). Pueden convivir con la transición de usuario que hace el mismo
     cambio (p.ej. *DSO: Solicitar* y *DSO: Solicitar (Auto)*): `TransitarALaEtapa` filtra por `delSistema`.
   - **Si una acción salta varias etapas, se encadenan los cambios**: p.ej. servir una salida de obra que está en cumplimentación hace
     `Cumplimentacion → Solicitado` y `Solicitado → Sirviendo`, y una vez sirviéndose se sirve (todo o una parte). No se crean
     transiciones "atajo" (de cumplimentación directamente a sirviendo) ni una por cada forma de hacer la acción (servir todo, una línea,
     parte), que obligarían a transitar por nombre.
   - Los nombres son únicos en el negocio (cada transición tiene su permiso `<NEGOCIO>.TRANSICION: <nombre>`, con índice único en
     `ID_PERMISO`).
   - Si se rediseña el flujo de un negocio ya desplegado, el inicializador **desactiva** las transiciones que dejan de usarse
     (`GestorDeTransiciones.DesactivarTransicionSiExiste`; no se borran, pueden estar en los hitos), para que no queden dos del sistema
     hacia la misma etapa. Ver `InzSalidasDeObra` (patrón aplicado en Salidas de obra y Devoluciones de obra).
   - Las pruebas que simulan al usuario también transitan por etapas (`TransitarALaEtapa(..., delSistema: false)`), no por el nombre.
   - **Transitar por motivo (alternativa, sólo si de verdad hace falta).** Cuando desde un mismo estado hay varias transiciones del
     sistema posibles y cuál aplicar depende de por qué se transita (p.ej. en facturas emitidas, un cobro total o uno parcial), el
     sistema tiene otro mecanismo que tampoco usa nombres en el código: un enumerado `enumMotivoTransicion` en `VariableDeXxx`, y un
     parámetro de negocio (`XXX_Aplicar_Transicion`, expuesto como `VariableDeXxx.TransicionesPorMotivo`) con un json que dice, para cada
     motivo y estado de origen, qué transición usar (`TransicionPorMotivo`: motivo, id del estado, id de la transición). Se transita con
     `elemento.Transitar(contexto, VariableDeXxx.TransicionesPorMotivo, VariableDeXxx.enumMotivoTransicion.Motivo)` (exige una sola
     transición desde el estado actual) o `elemento.TransitarPorMotivo(...)`. Lo usan facturas emitidas y recibidas, pagos, remesas de pagos
     y contratos. **No es la opción preferida**: si el flujo se puede expresar con una transición del sistema por cambio de etapa, se sigue el
     flujo normal con `TransitarALaEtapa`, aunque una acción encadene dos cambios de estado seguidos (así se hizo en salidas y devoluciones
     de obra, que podrían haber usado motivos y no lo hacen). El motivo se reserva para cuando la elección no depende sólo de la etapa de
     destino.
2. **Reglas por función de la persona: características.** Si una acción la ha de hacer sólo una función (servir, devolver...), no se
   modela con estados sino con un permiso de la clase `Caracteristica` (`enumCaracteristica`, ver
   `wwwroot/ayuda/seguridad/ModeloDeSeguridad.md`, apartado 2.6): se comprueba en el servidor con `contexto.TieneLaCaracteristica(...)`, el
   Dto lleva un booleano (p.ej. `EsAlmacenero`) para que el ts desactive iconos y opciones, y el mensaje de error explica por qué no se
   puede y qué hacer (p.ej. "envíela con *DSO: Solicitar*").
3. **Filtros agrupados por negocio.**
   - En C#, la composición de los filtros va en una clase estática `FiltrosDe<Negocio>` (p.ej. `FiltrosDeSalidaDeObra`) con métodos de
     extensión sobre `IQueryable<XxxDtm>`. El gestor los encadena **después** de la base:
     ```csharp
     consulta = base.AplicarFiltros(consulta, filtros, parametros);
     consulta = consulta.FiltroPorUnitario(Contexto, filtros);
     return consulta;
     ```
     Es seguro aunque la cláusula no sea una columna del Dtm (p.ej. `IdExpediente` en las líneas): el filtro genérico por propiedades
     (`AplicarFiltroPorPropiedades`) se ejecuta después de todo `AplicarFiltros` y respeta los filtros marcados como `Aplicado`.
   - En ts, cada negocio tiene sus propias funciones de filtro con su prefijo (`Dso_FiltrosPorClaseDeUnitario`) y su valor en
     `enumFunctionTs`, aunque hagan lo mismo que las de otro negocio: no se reutilizan las de otro (`Ral_...`).
4. **Cachés propias: se vacían en `EliminarCaches`.** Si un gestor ha de invalidar una caché al persistir, se sobrescribe
   `EliminarCaches(registro, parametros)` (llamando a la base), no `DespuesDePersistir`: `PersistirRegistro` lo llama antes y después de
   persistir y en el `finally`, así queda limpia también si la operación falla y se hace rollback.
5. **Movimientos de almacén: sólo materiales.** Todo lo que entra o sale de un almacén ha de ser un unitario cuya naturaleza es de la clase
   `Material`: la lista dinámica de unitarios lleva `OtrosClausulasDeFiltrado` con el filtro propio del negocio, y el gestor de líneas lo
   valida antes de persistir. El preasiento de cualquier movimiento de almacén también lo exige.
6. **Un negocio nuevo que genera movimientos de almacén** toca, además de lo suyo:
   - `MovimientoDeAlmacenDtm`: una FK opcional a la línea que origina el movimiento (`IdLineaDeSalidaDeObra`, `IdSobranteDeObra`).
   - `GestorDeMovimientosDeAlmacen`: la acción con la que se permite borrar sus movimientos (`Accion_AnularSalidaDeObra`...) en
     `AntesDePersistir`, y el texto del origen en `ObtenerDocumentoDeOrigenODestino`.
   - `ExtensorDeAlmacenes.UrlDelDocumento`: a qué documento se navega desde el movimiento.
   - `ExtensorDePreasientos`: cómo se preasienta (en `PreasentarEntradaDeAlmacen` / `PreasentarSalidaDelmacen`).
   - El tipo de movimiento (`enumTiposDeMovimiento`) que usa, ya creado por `InzAlmacenes`.
7. **Detalles que no son líneas.** Si la cabecera tiene más de una clase de detalle (líneas y sobrantes), todas se declaran en
   `ApiDeDetalles` (`UsaElDetalleDe`) y cada una tiene su gestor (aunque sólo se lea), porque `Insertar`/`Eliminar` buscan el gestor del Dtm.
8. **Fechas que se piden "para cuándo".** Se ponen a hoy si no se indican y se valida que no sean anteriores a hoy sólo al crear o cuando
   cambian (al modificar otra cosa días después no debe fallar).
9. **Roles de cada tipo en el inicializador.** Todo negocio con tipo crea en su `Inz` los roles `"<Negocio>: (Gestor) <Tipo>"` y
   `"<Negocio>: (Consultor) <Tipo>"` con `InzRolesDelTipo` (ver paso 10). Los permisos de los centros gestores no van en estos roles: se
   dan por CG. Las características (p.ej. almacenero) tampoco: se asignan aparte a quien tenga esa función.

## 14. Qué queda pendiente siempre (fuera del alcance de esta plantilla)

Ni siquiera siguiendo la plantilla al pie de la letra el negocio queda operativo de punta a punta. Dos
cosas no son mecánicas y quedan fuera:

- **Migración de EF Core**: con el modelo ya enganchado al `DbContext` (paso 6), generar la migración
  (`dotnet ef migrations add ...`), completar la función `CC_XXX_NOMBRE` del paso 13 y aplicarla — sin
  esto no existen ni la tabla del negocio ni sus satélites, así que el paso 12 (y por tanto el alta de
  vistas/menús/negocio del paso 11) no se puede ejecutar de verdad hasta que se aplique.
- **Lógica de negocio real**: los `// TODO` de los gestores (paso 8) y las particularidades del CRUD —
  filtros, opciones de menú, expansores de detalle... (pasos 3 y 9) — que solo se pueden rellenar una
  vez decidido el detalle funcional que no venga en el punto 0.

## 15. Checklist de ficheros (referencia rápida)

| # | Fichero | Qué se añade |
|---|---|---|
| 2 | `ServicioDeDatos/<Área>/Xxxs/XxxDtm.cs` | `XxxDtm`, satélites, `ModeloDeXxx.Xxx/Trazas/Auditoria/Archivos/Observaciones/Permisos/Direcciones/Archivadores` |
| 2 | `ServicioDeDatos/<Área>/Xxxs/TipoDeXxxDtm.cs` | Enum de campo particular del tipo (si aplica), `EstadoDeUnXxxDtm`, `TransicionesDeUnXxxDtm`, `AccionesDeUnXxxDtm`, `TipoDeXxxDtm`, `ModeloDeXxx.EstadosDeUnXxx/TransicionesDeUnXxx/AccionesDeUnXxx/TipoDeXxx` |
| 2.1 | `ServicioDeDatos/<Área>/Xxxs/VariablesDeXxx.cs` | `enumEtapasDeXxx`, `enumParametrosDeXxx`, `VariableDeXxx`, `Lista(this XxxDtm)` |
| 2 | `ServicioDeDatos/_Elemento/Metadatos.cs` | `Tablas.XXX`, `ICampos.*` de los campos particulares |
| 3 | `ModeloDeDto/<Área>/Xxxs/XxxDto.cs` / `TipoDeXxxDto.cs` | Dtos |
| 4 | `Ayudas/Extensiones/Negocios.cs` | Valor de `enumNegocio`, `Plural`/`ConArticulo`/`Controlador` si hace falta |
| 4 | `Ayudas/Extensiones/Controladores.cs` | Valor en `enumControladores<Área>` si falta |
| 4 | `SistemaDeElementos/wwwroot/ts/_Literales/literales.ts` | Valor en `enum enumNegocio` (espejo del de C#; comparar los dos enumerados completos) — imprescindible |
| 5 | `ExtensorDeEstados.cs` / `ExtensorDeTransiciones.cs` / `ExtensorDeAccionesDeTrn.cs` / `ExtensorDeTipos.cs` (`TiposConFlujo` y `TiposInterna`) / `ExtensorDeHitos.cs` / `ExtensorDeTrazas.cs` (`Trazas`) / `ExtensorDeObservaciones.cs` (`Observaciones`) | Caso del negocio en cada `switch`/`if` |
| 5.1 | `ExtensorDeArchivadores.cs` | Caso del negocio en `Archivadores`/`Archivos` (solo los que use) |
| 6 | `ServicioDeDatos/CreadorDelMd.cs` | `DefinirTablasDeXxx` + llamada desde `OnModelCreating` |
| 7 | `Servicios/GestorDeElementos/MetadatosDelNegocio.cs` | `MetadatosDeXxxs()` (incl. `ListaDeEtapas`) + caso en el `switch` |
| 8 | `GestoresDeNegocio/<Área>/Xxxs/GestorDeTiposDeXxx.cs` / `GestorDeXxx.cs` | Gestores |
| 8 | `GestoresDeNegocio/ServiceExtensions.cs` | `services.AddScoped<GestorDeXxx>();` en `Configure<Área>` |
| 9 | `SistemaDeElementos/Controllers/<Área>/XxxsController.cs` | Controlador MVC |
| 9 | `SistemaDeElementos/Descriptores/DescriptoresDe<Área>/DescriptorDeXxx.cs` | Descriptor de crud |
| 9 | `SistemaDeElementos/Views/<Área>/CrudXxxs.cshtml` | Vista |
| 9 | `SistemaDeElementos/wwwroot/ts/<Área>/Xxx.ts` | TypeScript |
| 9 | `SistemaDeElementos/wwwroot/Json/XxxDto.json` / `TipoDeXxxDto.json` | Layout + override de `Tipo` (`SeleccionarDe`/`Negocio`/`VistaDondeNavegar`) — imprescindible |
| 4 | `SistemaDeElementos/wwwroot/images/menu/Xxx.svg` | Icono |
| 10 | `Inicializador/Procesos/<Área>/InzXxx.cs` | Estados/transiciones/tipo por defecto |
| 11 | `SistemaDeElementos/Controllers/Negocio/TiposDeElementoController.cs` | Acción `TiposDeXxx()` |
| 11 | `Inicializador/Negocios/InzVistas.cs` | Constantes + altas de vista |
| 11 | `Inicializador/Negocios/InzMenus.cs` | Menú de configuración + menú de gestión |
| 11 | `Inicializador/Negocios/InzNegocio.cs` | Alta en `NegocioDtm` |
| 12 | `SistemaDeElementos/Controllers/<Área>/XxxsController.cs` | Acción `MaestrosDeXxxs()` |
| 13 | `Migraciones/Migrations/<timestamp>_<nombre>.cs` | `Sql(CREATE FUNCTION ...)` antes de `XXX_OBSERVACION`, `Sql(DROP FUNCTION ...)` en `Down()` |
| 13 | `Migraciones/Migrations/Región 1.txt` | Catálogo: mismo `CREATE FUNCTION [<ESQUEMA>].[CC_XXX_NOMBRE]` |

## Ejemplo de referencia: Almacenes

El negocio de **Almacenes** (`ServicioDeDatos/Logistica/Almacenes`, área Logística, prefijo `ALM`) está
dado de alta siguiendo esta plantilla al completo salvo el paso 14. Sirve como ejemplo real de cada
paso:

- Capacidades: solo `IUsaDirecciones` (Proveedor y Archivo se probaron y se retiraron por no usarse
  todavía — ver la regla de oro del paso 2).
- Campo particular del Tipo: `Calculo` (`enumAlmacenCalculo`: `Fifo`, `Lifo`, `PMP`).
- Sin campos particulares del Elemento.
- Estados: `Abierto` (inicial), `En inventario`, `Cerrado` (terminado), `Cancelado` (cancelado).
- Transiciones: `Abierto --(Cerrar)--> Cerrado`, `Cerrado --(Reabrir)--> Abierto`,
  `Abierto --(Inventariar)--> En inventario`, `Abierto --(Cancelar)--> Cancelado` (con motivo).
- Etapas: `ALM_Etapa_Activo`, `ALM_Etapa_En_Inventario`, `ALM_Etapa_Cerrado`, `ALM_Etapa_Cancelado` —
  una por estado.
- Parámetros de negocio: ninguno (`enumParametrosDeAlmacenes` vacío).
- Tipo por defecto: `ALM: General`.
- Orden en el menú: por delante de Pedidos, dejando hueco detrás para un futuro negocio de Albaranes.
- Función `CC_XXX_NOMBRE`: `LOGISTICA.CC_ALMACEN_NOMBRE(@id_elemento)`, insertada dentro de
  `20260827140112_almacenes.cs` (antes de `CreateTable("ALMACEN_OBSERVACION")` en `Up()`, con su
  `DROP FUNCTION` en `Down()`), y añadida también a `Región 1.txt` junto a `LOGISTICA.CC_PEDIDO_NOMBRE`.
- JSON de layout: `AlmacenDto.json` y `TipoDeAlmacenDto.json` en `wwwroot/Json/`, con el override de
  `Tipo` (`SeleccionarDe: TipoDeAlmacenDto`, `Negocio: Almacen`, `VistaDondeNavegar: TiposDeAlmacen`) —
  sin ellos, el mantenimiento de Almacenes fallaba al renderizar el control de "Tipo".
- TypeScript: `Almacen = 'Almacen'` añadido a `enumNegocio` en `literales.ts`.
- `ExtensorDeHitos.cs`: caso `HitosDeUnAlmacenDtm`/`enumNegocio.Almacen` añadido en `Negocio(Type)` y en
  `Hitos(this enumNegocio, ContextoSe)` — se había quedado fuera al hacer el paso 5 la primera vez.
- `ExtensorDeArchivadores.cs` (paso 5.1): caso `enumNegocio.Almacen` añadido tanto en `Archivadores(...)`
  como en `Archivos(...)` — también se había quedado fuera la primera vez, igual que Regularizaciones.
- `ExtensorDeTipos.cs`: caso `enumNegocio.Almacen: return contexto.Set<TipoDeAlmacenDtm>().Cast<
  TipoConFlujoDtm>();` añadido en `TiposConFlujo(...)` — igual que los dos anteriores, se quedó fuera la
  primera vez tanto para Almacenes como para Regularizaciones.
- `ExtensorDeTipos.cs` (`TiposInterna`), `ExtensorDeTrazas.cs` (`Trazas`) y `ExtensorDeObservaciones.cs`
  (`Observaciones`): también se quedaron fuera para Almacenes, Regularizaciones y Ventas (documentos de
  venta, `enumNegocio.Venta`), y falló el trabajo "Preparar recuento" al anotar la observación en el
  almacén (`Se debe indicar como obtener los tipos del negocio: Almacen`). En `TiposInterna` el caso del
  almacén devolvía por error `AlmacenDtm` en lugar de `TipoDeAlmacenDtm`. Ahora están los tres negocios en
  los cuatro métodos (y `PlanificacionDeVenta` en `TiposInterna`).
- `ListaDeEtapas` (paso 7): `MetadatosDeAlmacenes().ListaDeEtapas = registro => ((AlmacenDtm)
  registro).Lista()`, con `Lista(this AlmacenDtm almacen)` definido en `VariablesDeAlmacenes.cs` (paso
  2.1). Mismo patrón aplicado a Regularizaciones (`VariablesDeRegularizacion.cs`), que lo usa en
  `Regularizaciones.ts` para poner en edición o en consulta el grid de líneas según la etapa
  (`RAL_Recontando`) en la que esté la regularización.
