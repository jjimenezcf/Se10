# Manual: unificar las migraciones

Cómo sustituir todas las migraciones por una `InitialCreate` nueva y dejar todas las BD `SE_` y `AB_` de flow0 con ese único
historial, usando `unificarMigraciones.exe`. Para cada paso dice qué se lanza, qué debe ir saliendo, qué hay que escribir y qué hacer
si falla.

Los textos de ejemplo son de la unificación del **4 de diciembre de 2026** (45 migraciones, 10 BD atrasadas). Las fechas, nombres y
cifras cambiarán en cada ejecución.

## 1. Resumen

| # | Paso | Qué hace | Hay que escribir | Sitios web | Duró |
|---|---|---|---|---|---|
| 1 | `Validar` | Revisa requisitos, compila y comprueba el modelo | — | en marcha | 00:21 |
| 2 | `CopiaDeSeguridad` | Copia `SE_TEST` y las tablas de migraciones | `MIGRAR` (sólo si `SE_TEST` va atrasada) | en marcha | 00:02 |
| 3 | `Regenerar` | Borra las migraciones y crea la `InitialCreate` | `BORRAR` | en marcha | 03:08 |
| 4 | `ProbarBdNueva` | Crea una BD vacía sólo con la `InitialCreate` y la compara con `SE_TEST` | `SEGUIR` (si hay diferencias) | en marcha | 01:21 |
| 5 | `ProbarEnLocalhost` | Prueba la aplicación contra `SE_TEST_BACK` | `RESTAURAR`, `OK` y quizá `SEGUIR` | en marcha | 02:41 |
| 6 | `PararProduccion` | Publica, copia el zip y **para todos los sitios** | `PRODUCCION` | **se paran** | 03:02 |
| 7 | `AplicarMigraciones` | Copia y pone al día las BD atrasadas | `MIGRAR` (si hay atrasadas) | parados | 02:59 |
| 8 | `UnificarHistorial` | Deja la `InitialCreate` como único historial | `UNIFICAR` | parados | 00:18 |
| 9 | `Arrancar` | Despliega y arranca los sitios | — | **arrancan** | 00:43 |

Los sitios estuvieron parados unos **4 minutos** (desde mitad del paso 6 hasta el final del 9).

Las palabras de confirmación se escriben **en mayúsculas y tal cual**. Cualquier otra respuesta detiene el programa sin hacer esa
acción.

## 2. Antes de empezar

1. **El código que hay en el equipo es el que se va a publicar.** El paso 6 publica el árbol de trabajo tal como está. Confirma en git
   lo pendiente y, a ser posible, despliega antes en preproductivo y pruébalo (ver
   `Documentación\Despliegues\Manual - Desplegar.md`). Así además `SE_TEST` queda al día.
2. **El modelo no tiene cambios sin migración.** Si los tiene, crea antes la migración.
3. **Las funciones, vistas y procedimientos están al día en las regiones**: `Migraciones\Migrations\Región 1.txt` y `Región 2.txt`.
   El programa comprueba que *estén*, pero no que sea su última versión (eso se ve en las diferencias del paso 4).
4. **`appsettings.json` apunta a `SE_TEST`.**
5. **La aplicación está cerrada** en el equipo (Visual Studio depurando, un `dotnet run`, o una lanzada desde Claude). Este comando no
   debe devolver nada:

   ```powershell
   Get-Process SistemaDeElementos -ErrorAction SilentlyContinue
   ```

   Si devuelve algo, cierra la aplicación o mátala:

   ```powershell
   Stop-Process -Name SistemaDeElementos
   ```

6. **Acceso a flow0**: administrador del servidor, carpeta `\\flow0.secify.support\c$\Prepublicacion` accesible, **ninguna ventana de
   los scripts de despliegue abierta** allí y espacio en disco (se hace una copia de cada BD).
7. **Elige un momento sin usuarios** para los pasos 6 a 9. Los pasos 1 a 5 se pueden hacer a cualquier hora.

**Mientras la unificación esté a medias** (desde el paso 3 hasta el 9):

- No despliegues nada a mano, **tampoco en preproductivo**.
- No cambies el modelo ni crees migraciones.
- No ejecutes la aplicación contra `SE_TEST` (en el paso 5 el programa la apunta a `SE_TEST_BACK`).
- No ejecutes a mano `02-BackUp de Migraciones.sql`: machacaría la copia buena del historial.

## 3. Cómo se lanza

En PowerShell:

```powershell
cd C:\Users\jjimenez\source\repos\Se10\SistemaDeElementos\Publicacion
```

**Primero**, comprobar sin tocar nada:

```powershell
.\unificarMigraciones.exe --comprobar
```

**Segundo**, preparar y probar, sin tocar producción (pasos 1 a 5):

```powershell
.\unificarMigraciones.exe --hasta ProbarEnLocalhost
```

**Tercero**, cuando sea buen momento para parar los sitios (pasos 6 a 9):

```powershell
.\unificarMigraciones.exe
```

| Opción | Qué hace |
|---|---|
| *(sin opciones)* | Empieza, o continúa por el primer paso pendiente. Tras un fallo, repite el paso que falló. |
| `--comprobar` | Sólo comprueba. No modifica nada y no compila. |
| `--hasta <paso>` | Termina después de ese paso. |
| `--desde <paso>` | Repite desde ese paso (nunca uno posterior al pendiente). |
| `--deshacer` | Recupera las migraciones anteriores. Sólo si aún no se ha cambiado el historial de las BD (antes de `UNIFICAR`). |
| `--nueva` | Olvida una unificación a medias que todavía no haya tocado las migraciones. |

- No cierres la ventana a mitad de un paso. Al terminar pide pulsar una tecla.
- Cada ejecución deja un log en `%LOCALAPPDATA%\Z_UnificarMigraciones\UnificarMigraciones_<fecha>_<hora>.log`. La ruta sale al final.
- En esa misma carpeta están `estado.json` (por dónde va; no lo toques) y una subcarpeta por unificación con la copia de las
  migraciones anteriores (`Antes_<hora>`), los informes de diferencias y `MigracionesAnteriores.exe`.

### Cómo se ve un fallo

```
=== UNIFICACIÓN DETENIDA ===
<el motivo>
<en qué estado ha quedado todo y qué hacer>
Log: C:\Users\...\Z_UnificarMigraciones\UnificarMigraciones_....log
```

La regla general es: **corregir la causa y relanzar sin opciones**. Lee siempre la línea que empieza por `ATENCIÓN`, si sale.

## 4. `--comprobar`

Salida correcta:

```
=== Comprobaciones ===
appsettings.json apunta a SE_TEST
Repositorio: main, 0 fichero(s) sin confirmar
Migraciones del proyecto: 45, la última 20261204092628_RegularizacionConDosMovimientos
Los objetos SQL de las migraciones están en los ficheros de las regiones
Servidor: flow0\SQLEXPRESS (SQL Server 16.0.1220.3)
Script 01 - última migración aplicada en cada BD:
  NombreBaseDatos | MigrationId | ProductVersion
  ...
PENDIENTE: a SE_ARKENOS le faltan 3 migración(es), desde 20261204080027_LineasConMovimientoDeAlmacen
PENDIENTE: a SE_JHM le faltan 7 migración(es), desde 20261127074057_SalidasDeObra
Comprobaciones correctas. No se ha modificado nada.
```

Las líneas `PENDIENTE` **no son un error**: esas BD se ponen al día en el paso 7. Si todas están al día sale
`Todas las BD con historial tienen aplicadas las N migraciones`. Un `AVISO: SE_X no tiene ENTORNO.__Migraciones, no se tocará`
conviene entenderlo antes de seguir.

| Mensaje | Qué hacer |
|---|---|
| `El appsettings.json apunta a X: debe apuntar a SE_TEST.` | Corregir la cadena de conexión activa. |
| `... debe haber una y solo una línea activa "CadenaDeConexion"` | Dejar una sola línea sin comentar. |
| `No hay migraciones que unificar.` | Ya está unificado (sólo hay una). No hay nada que hacer. |
| `Estos objetos se crean en alguna migración y no están en 'Región 1.txt' ni 'Región 2.txt': ...` | Añadir su definición actual a una región: **1** (se ejecuta antes de crear las tablas) para funciones que usan las columnas calculadas; **2** (después de las tablas) para vistas, procedimientos y lo que necesite tablas. |
| `El usuario de la cadena de conexión no puede crear ni restaurar bases de datos.` | Usar en `appsettings.json` un usuario con ese permiso. |
| `No existe SE_TEST o no tiene tabla de migraciones.` | Revisar el servidor de la cadena de conexión. |
| `Hay BD que no se pueden unificar sin revisarlas:` + `tiene aplicadas migraciones que no están en el proyecto` | Esa BD la ha tocado un código distinto (otra rama, un cambio sin traer). Traer esas migraciones al proyecto o averiguar de dónde salen. |
| ... + `le falta X pero tiene aplicadas otras posteriores` | Hueco en el historial. Revisar si X está aplicada de verdad en esa BD y corregirlo antes. |
| ... + `tiene la tabla de migraciones vacía` | Revisar esa BD: si no sirve, borrarla o renombrarla; si sirve, reconstruir su historial. |
| Error de SQL Server al conectar | Comprobar red/VPN, servidor y credenciales de `appsettings.json`. |

## 5. Paso a paso

### Paso 1 · `Validar`

Repite las comprobaciones anteriores, compila y comprueba que el modelo no tenga cambios pendientes.

```
=== 1/9 Validar ===
...
Compilando SistemaDeElementos (Release, sin TypeScript)...
El modelo no tiene cambios pendientes de migración
Validar correcto en 00:21
```

| Si falla | Qué hacer |
|---|---|
| Cualquier mensaje de la tabla de `--comprobar` | Lo indicado allí. |
| `La compilación ha fallado` con `MSB3021` / `MSB3027` y `el archivo se ha bloqueado por: "SistemaDeElementos (nnnn)"` | La aplicación está abierta: cerrarla (`Stop-Process -Id nnnn`) y relanzar. |
| `La compilación ha fallado` con errores `CS...` | Corregir el código. |
| `La compilación ha fallado` con falta de memoria | Cerrar algún Visual Studio y relanzar. |
| `'dotnet ef migrations has-pending-model-changes' ha fallado` | El modelo tiene cambios sin migración: crearla, confirmar y relanzar. |

Nada se ha modificado.

### Paso 2 · `CopiaDeSeguridad`

Si a `SE_TEST` le faltan migraciones, primero pide `MIGRAR`, hace una copia y las aplica. Después copia `SE_TEST` y guarda el
historial de todas las BD en `ENTORNO.__Migraciones_Backup`.

```
=== 2/9 CopiaDeSeguridad ===
Copia de seguridad de SE_TEST...
  SQL: BACKUP DATABASE successfully processed 39097 pages in ... seconds (...)
  SQL: The backup set on file 1 is valid.
Copia verificada en el servidor: C:\Program Files\Microsoft SQL Server\MSSQL16.SQLEXPRESS\MSSQL\Backup\SE_TEST_unificacion_<fecha>_<hora>.bak
Script 02 - copia de la tabla de migraciones:
  SQL: Backup de migraciones creado para la base de datos: SE_TEST
  ... (una línea por BD)
Copia de las tablas de migraciones comprobada
CopiaDeSeguridad correcto en 00:02
```

| Si falla | Qué hacer |
|---|---|
| Error de SQL en `BACKUP` (disco lleno, ruta) | Liberar espacio en flow0 y relanzar. |
| `'dotnet ef database update' ha fallado` | Una migración no se puede aplicar en `SE_TEST`. Leer el error de SQL que sale justo encima, corregirlo y relanzar. La copia `SE_TEST_antes_de_migrar_...` permite restaurarla (ver apartado 7). |
| `La copia de la tabla de migraciones no coincide en: ...` | Revisar esas BD (permisos, tabla `__Migraciones_Backup`) y relanzar. |

### Paso 3 · `Regenerar`

Borra las migraciones del proyecto y crea la nueva. Antes guarda una copia y genera `MigracionesAnteriores.exe`, que sirve para poner
al día las BD atrasadas cuando las migraciones ya no están en el proyecto.

```
=== 3/9 Regenerar ===
...
Se van a borrar del proyecto las 45 migraciones y se creará una InitialCreate nueva.
Escribe BORRAR para continuar: BORRAR
Copia de las migraciones en C:\Users\...\Z_UnificarMigraciones\<fecha>_<hora>\Antes_<hora>
Guardando las migraciones actuales en un ejecutable, para aplicarlas a las BD atrasadas con los sitios parados...
Compilando SistemaDeElementos (Release, sin TypeScript)...
Creando la migración InitialCreate...
Incluidas las dos regiones y comentada la tabla MENU_SE
Compilando SistemaDeElementos (Release, sin TypeScript)...
El modelo no tiene cambios pendientes de migración
Migración inicial 20261204190421_InitialCreate (EF 10.0.7); actualizados los scripts 04 y 05
Regenerar correcto en 03:08
```

El ejecutable tarda unos 40 segundos sin escribir nada: es normal.

| Si falla | Qué hacer |
|---|---|
| `A SE_TEST le faltan migraciones: repite desde CopiaDeSeguridad.` | `.\unificarMigraciones.exe --desde CopiaDeSeguridad --hasta ProbarEnLocalhost` |
| `La compilación ha fallado` | Como en el paso 1. Relanzar: recupera primero las migraciones y repite. |
| `'dotnet ef migrations bundle' ha fallado` o `'dotnet ef migrations add' ha fallado` | Leer el error de encima (normalmente memoria, disco o aplicación abierta) y relanzar. |
| `En la migración inicial no se encuentra ...`, `Se esperaba un CreateTable de MENU_SE y hay N.`, `El primer CreateIndex no va detrás de la creación de las tablas`, `... índices o claves ajenas sobre MENU_SE` | La migración generada no tiene la forma que espera el programa. Ejecutar `--deshacer` y revisar (el programa o `MENU_SE`) antes de volver a empezar. |
| `No se ha podido actualizar <script>: no tiene el formato esperado.` | Alguien ha cambiado el script 04 o 05: recuperar su formato desde git y relanzar. |

Producción no se ha tocado. Para abandonar: `.\unificarMigraciones.exe --deshacer` (escribir `DESHACER`).

### Paso 4 · `ProbarBdNueva`

Crea la BD vacía `ZZ_UNIFICACION_NUEVA` sólo con la `InitialCreate`, la compara con `SE_TEST` y la borra.

```
=== 4/9 ProbarBdNueva ===
appsettings.json apunta a SE_TEST
Compilando SistemaDeElementos (Release, sin TypeScript)...
Creando la BD vacía ZZ_UNIFICACION_NUEVA solo con la migración inicial...
Comparando SE_TEST con ZZ_UNIFICACION_NUEVA...
  Solo en SE_TEST: ...
  (las 40 primeras)
184 diferencia(s). Informe completo: C:\Users\...\Diferencias_ZZ_UNIFICACION_NUEVA_<hora>.txt

Revisa las diferencias. Continúa solo si todas son esperadas.
Escribe SEGUIR para continuar: SEGUIR
Borrada ZZ_UNIFICACION_NUEVA
ProbarBdNueva correcto en 01:21
```

**Salir diferencias es normal.** `SE_TEST` arrastra objetos hechos a mano y restos antiguos que no están en las migraciones. Cómo
decidir si escribir `SEGUIR`: ver el apartado 6.

| Si falla | Qué hacer |
|---|---|
| `'dotnet ef database update' ha fallado` | La `InitialCreate` no se puede crear desde cero. El error de SQL de encima dice qué objeto: casi siempre una función, vista o procedimiento de una región que usa algo que no existe todavía (está en la región 1 y debe ir en la 2) o una columna que se ha renombrado. Corregir `Región 1.txt` / `Región 2.txt` y lanzar `.\unificarMigraciones.exe --desde Regenerar --hasta ProbarEnLocalhost` |
| `La migración no se ha aplicado en ZZ_UNIFICACION_NUEVA.` | Revisar el log y relanzar. |
| `Ya existe la BD ZZ_UNIFICACION_NUEVA y no la ha creado esta unificación` | Comprobar que no sirve, borrarla y relanzar. |
| `La migración inicial del proyecto (X) no es la de esta unificación (Y).` | Se ha tocado la carpeta de migraciones. `--desde Regenerar`. |
| `No se ha confirmado (SEGUIR).` | Has decidido no seguir: corregir la causa y `--desde Regenerar` (o `--deshacer`). |

### Paso 5 · `ProbarEnLocalhost`

```
=== 5/9 ProbarEnLocalhost ===
appsettings.json apunta a SE_TEST

Se va a sobrescribir la BD SE_TEST_BACK con la copia de SE_TEST (...).
Escribe RESTAURAR para continuar: RESTAURAR
Restaurando SE_TEST_BACK...
  SQL: ... RESTORE DATABASE successfully processed ...
Script 04 - indicar la migración inicial:
appsettings.json apunta a SE_TEST_BACK

Ejecuta ahora la aplicación en localhost, comprueba que arranca y funciona, y ciérrala.
Escribe OK para continuar:
```

En este momento, **sin cerrar la ventana del programa**:

1. Ejecuta la aplicación en localhost como siempre (por ejemplo, desde Visual Studio).
2. Comprueba que arranca sin errores, entra y abre algunos módulos.
3. **Ciérrala del todo.**
4. Vuelve a la ventana y escribe `OK`.

```
appsettings.json vuelve a apuntar a SE_TEST
Comparando SE_TEST con SE_TEST_BACK...
Sin diferencias
ProbarEnLocalhost correcto en 02:41

=== Detenido tras ProbarEnLocalhost. Lanza el programa sin opciones para continuar. ===
```

Aquí lo esperado es **`Sin diferencias`**. Si salen, no escribas `SEGUIR` sin saber por qué: la aplicación ha cambiado algo en
`SE_TEST_BACK` o alguien ha cambiado `SE_TEST` mientras tanto.

| Si falla | Qué hacer |
|---|---|
| La aplicación no arranca o falla | **No escribas `OK`**: escribe cualquier otra cosa. El `appsettings.json` se restaura solo. Corrige y relanza (repite el paso 5). |
| Al arrancar dice `There is already an object named ...` | La aplicación intenta crear las tablas: el historial de `SE_TEST_BACK` no tiene la `InitialCreate`. Igual que arriba y revisar el script 04. |
| Error al restaurar (`BD en uso`, ficheros) | Cerrar conexiones a `SE_TEST_BACK` (SSMS, aplicación) y relanzar. |
| `El historial de SE_TEST_BACK no es solo X.` | Revisar la salida del script 04 y relanzar. |
| `La compilación ha fallado` en el paso siguiente | La aplicación sigue abierta: cerrarla y relanzar. |
| Se ha cerrado la ventana del programa | Relanzar: lo primero que hace es devolver `appsettings.json` a `SE_TEST`. |

**Hasta aquí producción no se ha tocado.** Puedes dejarlo y continuar más tarde (respetando lo del apartado 2).

### Paso 6 · `PararProduccion`

Comprueba el despliegue y, tras confirmar, publica, empaqueta, copia el zip y para todos los sitios usando `DespliegueTotal.exe`.

```
Se continúa la unificación en curso desde el paso PararProduccion. Carpeta: ...
=== 6/9 PararProduccion ===
...
DespliegueTotal.exe --comprobar --hasta Descomprimir
=== Comprobaciones de DespliegueTotal ===
Repositorio: main, 94 fichero(s) sin confirmar (SE PUBLICAN TAL COMO ESTÁN)
Acceso a \\flow0.secify.support\c$\Prepublicacion: correcto
Disco libre en el servidor: 109,4 GB
Comprobaciones correctas. No se ha modificado nada.

Se va a publicar, copiar el zip y PARAR TODOS LOS SITIOS. ...
Escribe PRODUCCION para continuar: PRODUCCION
=== 1/5 Publicar ===
Publicar correcto en 00:59
=== 2/5 Empaquetar ===
Zip: 3461 ficheros, 50 MB
Empaquetar correcto en 00:48
=== 3/5 Copiar ===
Copia verificada, SHA256 ...
Copiar correcto en 00:01
=== 4/5 Descomprimir ===
Cola de la BD [SE_ACROMUR] arrancada / parada   (por cada BD)
Todos los procedimientos almacenados se ejecutaron correctamente.
Parando servicios y grupos de aplicaciones...
Listo para la copia...
Descomprimir correcto en 00:22
=== DespliegueTotal CORRECTO en 00:02:11 ===
PararProduccion correcto en 03:02
```

Es normal que haya decenas de ficheros sin confirmar (son las migraciones borradas), muchísimas líneas de compilación y copia, y un
`Presione una tecla para continuar . . .` al final de Descomprimir (no hay que pulsar nada).

| Si falla | Estado de los sitios | Qué hacer |
|---|---|---|
| `FALLO: hay un despliegue en curso o una ventana de sus scripts abierta en el servidor` | En marcha | Entrar en flow0 y **cerrar** esa ventana (no matar procesos a ciegas). Relanzar. |
| `FALLO: el usuario no es administrador del servidor`, `FALLO: poco espacio en disco`, `No se puede acceder a \\flow0...` | En marcha | Corregir y relanzar. |
| Falla en `Publicar`, `Empaquetar` o `Copiar` | En marcha (aunque el aviso diga que pueden estar parados) | Corregir (memoria, disco, aplicación abierta) y relanzar. |
| Falla en `Descomprimir` | **Pueden estar parados** y las colas bloqueadas | Corregir y relanzar sin opciones: detecta el zip ya subido y empieza en Descomprimir. |
| `ERROR: No se ha podido para la cola en SE_X` | Igual | Hay un semáforo huérfano: mirar `NEGOCIO.SEMAFORO_PROCESO` en esa BD, borrar la fila `EJEC` si no hay nada ejecutándose y relanzar. |
| `'dotnet ef migrations has-pending-model-changes' ha fallado` | En marcha | Has cambiado el modelo durante la unificación: guarda ese cambio aparte y quítalo, termina y créale la migración después. (No uses `git stash` sin indicar ficheros: se llevaría también la unificación.) |

El log detallado del despliegue está en `%LOCALAPPDATA%\Z_Despliegue`. Más fallos conocidos en
`Documentación\Despliegues\Manual - Desplegar.md`.

### Paso 7 · `AplicarMigraciones`

Por cada BD atrasada: copia de seguridad, aplica lo que le falta y comprueba el historial.

```
=== 7/9 AplicarMigraciones ===
...
PENDIENTE: a SE_ACROMUR le faltan 6 migración(es), desde 20261202181217_DevolucionesDeObra
...
Se va a hacer una copia de seguridad y aplicar las migraciones pendientes a: AB_ALBERTO_MARTINEZ, SE_ACROMUR, ...
Escribe MIGRAR para continuar: MIGRAR
Copia de seguridad de SE_ACROMUR...
Copia verificada en el servidor: ...\SE_ACROMUR_antes_de_migrar_<fecha>_<hora>.bak
Aplicando 6 migración(es) a SE_ACROMUR...
SE_ACROMUR tiene aplicadas las 45 migraciones
... (unos 15-20 segundos por BD)
AplicarMigraciones correcto en 02:59
```

Si no hay ninguna atrasada no pregunta nada.

| Si falla (**los sitios están PARADOS**) | Qué hacer |
|---|---|
| `No se han podido aplicar las migraciones a SE_X (código N).` | El error de SQL sale justo encima (el completo, en el log). Suele ser un dato de esa BD que impide la migración (duplicados al crear un índice único, nulos en una columna obligatoria...). Corregir el dato y relanzar: las BD ya migradas se saltan. |
| La BD ha quedado mal | Restaurar su copia `SE_X_antes_de_migrar_...` (apartado 7), corregir y relanzar. |
| `Tras aplicar las migraciones, el historial de SE_X no es el esperado.` | Mirar su `ENTORNO.__Migraciones`; si no se entiende, restaurar su copia. |
| `Los sitios no se han parado: repite desde PararProduccion.` | `.\unificarMigraciones.exe --desde PararProduccion` |
| `No existe el ejecutable de las migraciones anteriores` | Se ha borrado la carpeta de la unificación: abandonar (apartado 7) y empezar de nuevo. |
| No se puede arreglar pronto | Abandonar y volver a levantar los sitios (apartado 7, *Abandonar con los sitios parados*). |

### Paso 8 · `UnificarHistorial`

```
=== 8/9 UnificarHistorial ===
Script 01 - antes de unificar:
  ... (todas las BD con la última migración; SE_TEST_BACK ya con la InitialCreate)
Script 02 - copia de la tabla de migraciones:
  ...
Copia de las tablas de migraciones comprobada

Se va a dejar como único historial '20261204190421_InitialCreate' (10.0.7) en: ...
Escribe UNIFICAR para continuar: UNIFICAR
Script 05 - unificar migraciones:
  SQL: Migración inicial insertada en la base de datos: SE_TEST
  ... (una línea por BD)
Script 01 - después de unificar:
  ... (TODAS con 20261204190421_InitialCreate)
Todas las BD tienen como único historial la migración inicial
UnificarHistorial correcto en 00:18
```

**Antes de escribir `UNIFICAR`** comprueba que están todas las BD en la lista. Es el punto sin retorno automático.

| Si falla (**los sitios están PARADOS: no los arranques**) | Qué hacer |
|---|---|
| `El historial de estas BD no es el que había al empezar...` | Alguien ha cambiado esas BD. Revisar su `ENTORNO.__Migraciones`; deben tener todas las migraciones anteriores. Corregir y relanzar. |
| `Error al procesar la base de datos: SE_X - ...` y `No se ha unificado el historial de: SE_X` | El script 05 no ha podido con esa BD (se queda como estaba). Corregir la causa y relanzar: las ya unificadas se respetan. |
| Se quiere volver atrás | Apartado 7, *Volver atrás después de UNIFICAR*. |

### Paso 9 · `Arrancar`

```
=== 9/9 Arrancar ===
DespliegueTotal.exe --si --desde Desplegar
...
Servicios parados y sus procesos terminados
OK C:\inetpub\Acromur (3461 ficheros)
... (un OK por sitio)
Cola de la BD [SE_ACROMUR] arrancada   (por cada BD)
Desplegar correcto en 00:35
=== Verificación ===
OK estados revisados: 11 sitios y 11 grupos de aplicaciones
=== DespliegueTotal CORRECTO en 00:00:42 ===
Arrancar correcto en 00:43

=== UNIFICACIÓN CORRECTA en 00:07:05 ===
Migración inicial: 20261204190421_InitialCreate
Pendiente: confirmar en git las migraciones y los scripts 04 y 05.
```

| Si falla (**historial ya unificado; los sitios pueden seguir parados**) | Qué hacer |
|---|---|
| Falla en `Desplegar` | Corregir y relanzar sin opciones. Alternativa: `.\DespliegueTotal.exe --desde Desplegar` |
| `Infracción al compartir` / `tiene N fichero(s) sin actualizar` | El programa ya reintenta; si aun así falla: `.\DespliegueTotal.exe --desde Descomprimir` |
| Falla en `Verificación` | Revisar en flow0 los sitios que indique. `.\DespliegueTotal.exe --verificar` repite la comprobación sin tocar nada. |

Es preferible relanzar `.\unificarMigraciones.exe`. Si has terminado el despliegue con `DespliegueTotal.exe` a mano, la unificación
sigue figurando como pendiente del paso 9: al relanzar el programa lo repite (vuelve a parar y arrancar los sitios) y la da por
cerrada.

## 6. Cómo juzgar las diferencias del paso 4

En esta carpeta está `Diferencias de referencia SE_TEST - InitialCreate.txt`: el informe de la unificación del 4/12/2026 que se dio
por bueno. Este comando enseña sólo lo que ha cambiado respecto a él en el último informe:

```powershell
cd "C:\Users\jjimenez\source\repos\Se10\SistemaDeElementos\Documentación\ScriptSql\Unificar Migraciones"
$nuevo = Get-ChildItem "$env:LOCALAPPDATA\Z_UnificarMigraciones" -Recurse -Filter 'Diferencias_ZZ*.txt' | Sort-Object LastWriteTime | Select-Object -Last 1
Compare-Object (Get-Content '.\Diferencias de referencia SE_TEST - InitialCreate.txt' -Encoding utf8) (Get-Content $nuevo.FullName -Encoding utf8) | Format-Table -Wrap
```

(Ejecútalo en otra ventana de PowerShell, con el programa esperando en `SEGUIR`.)

- No sale nada: son las mismas diferencias. `SEGUIR`.
- `<=` (sólo en la referencia): una diferencia que ha desaparecido. Normalmente bien.
- `=>` (sólo en el informe nuevo): **diferencia nueva, hay que entenderla**:

| Diferencia nueva | Significa | Qué hacer |
|---|---|---|
| `Solo en SE_TEST: Función / Vista / Procedimiento` que **usa la aplicación** | Falta en las regiones: las BD nuevas no lo tendrían | Añadirlo a la región y `--desde Regenerar` |
| `Solo en SE_TEST:` procedimiento de utilidad hecho a mano | No forma parte de la aplicación | Esperada |
| `Solo en SE_TEST: Tabla / Columna / Índice` de un módulo en uso | Se creó a mano o no está en el modelo | **No seguir** hasta saber por qué |
| `Solo en ZZ_UNIFICACION_NUEVA:` algo reciente | A `SE_TEST` le falta | **No seguir** hasta saber por qué |
| `Distinto: Función / Vista` | La región tiene una versión y `SE_TEST` otra | Ver cuál es la buena. Si es la de `SE_TEST`, actualizar la región y `--desde Regenerar` |

Las diferencias **no afectan a las BD existentes** (la unificación sólo cambia su historial): afectan a las BD **nuevas** que se creen
a partir de la `InitialCreate`.

Las de referencia son restos conocidos de `SE_TEST`: procedimientos hechos a mano (`Plt_*`, diagramas, utilidades de `CALLEJERO` y
`dbo`), tablas antiguas (`ENTORNO.FUN_ACCION`, `FUN_ELEMENTO`, `VAR_ELEMENTO`, `PERMISO.PERMISO`), valores por defecto de columnas,
algunos índices, y el texto de varias funciones y vistas.

Si la referencia queda anticuada, sustitúyela por el informe que des por bueno.

## 7. Recuperación

### Abandonar antes de parar los sitios (pasos 1 a 5)

```powershell
.\unificarMigraciones.exe --deshacer
```

Recupera las migraciones y los scripts 04 y 05, y borra `ZZ_UNIFICACION_NUEVA` si quedó. Si el fallo fue antes del paso 3 no hay nada
que deshacer (`--nueva` para empezar de cero).

Si dice `Hay migraciones creadas después de la copia (...)`, has creado una migración durante la unificación: guárdala aparte, bórrala
del proyecto y repite.

### Abandonar con los sitios parados (pasos 6 y 7, antes de `UNIFICAR`)

1. Si alguna BD quedó mal, restaurar su copia (abajo).
2. `.\unificarMigraciones.exe --deshacer`
3. Publicar el código ya recuperado, que vuelve a arrancar los sitios: `.\DespliegueTotal.exe`

Las BD que ya se hubieran migrado en el paso 7 no hace falta restaurarlas: el código recuperado tiene esas mismas migraciones.

### Restaurar una BD desde su copia

En SSMS, con la ruta que aparece en el log:

```sql
USE master;
ALTER DATABASE [SE_X] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
RESTORE DATABASE [SE_X] FROM DISK = N'<ruta del .bak>' WITH REPLACE, RECOVERY;
ALTER DATABASE [SE_X] SET MULTI_USER;
```

Se pierde todo lo escrito en la BD después de la copia.

### Volver atrás después de `UNIFICAR`

El programa no lo hace solo. Lo normal es **no volver atrás**: corregir la causa y relanzar. Si aun así hay que hacerlo, con los
sitios parados:

1. En **cada BD** unificada, recuperar el historial:

   ```sql
   USE [SE_X];
   BEGIN TRANSACTION;
   DELETE FROM ENTORNO.__Migraciones;
   INSERT INTO ENTORNO.__Migraciones SELECT * FROM ENTORNO.__Migraciones_Backup;
   COMMIT;
   ```

2. Comprobarlo con `01-Migraciones aplicadas.sql`.
3. Recuperar las migraciones: borrar los dos ficheros `*_InitialCreate*.cs` nuevos de `Migraciones\Migrations`, copiar allí el
   contenido de `Antes_<hora>\Migrations` (en la carpeta de la unificación) y copiar `Antes_<hora>\Scripts` a esta carpeta.
4. Borrar `%LOCALAPPDATA%\Z_UnificarMigraciones\estado.json`.
5. Publicar: `.\DespliegueTotal.exe`

## 8. Después de terminar

1. **Entrar en los sitios**, sobre todo en los que iban más atrasados, y comprobar que funcionan.
2. **Confirmar en git** (revisando antes que sólo estén las migraciones, los scripts 04 y 05 y, si las tocaste, las regiones):

   ```powershell
   cd C:\Users\jjimenez\source\repos\Se10
   git status
   ```

   ```powershell
   git add -A Migraciones/Migrations "SistemaDeElementos/Documentación/ScriptSql/Unificar Migraciones"
   ```

   ```powershell
   git commit -m "chore: unificación de migraciones"
   ```

   ```powershell
   git push
   ```

3. **Otras ramas** con migraciones anteriores a la unificación: traer `main`, borrar sus migraciones y volver a crearlas.
4. **Otras BD que no estén en flow0** (locales, de otro servidor, o una copia antigua que se restaure más adelante) conservan el
   historial viejo y la aplicación fallaría al arrancar contra ellas. Para cada una: primero ponerla al día con
   `MigracionesAnteriores.exe` y después dejarle sólo la `InitialCreate` (con el script 04, cambiando `SE_TEST_BACK` por esa BD).

   ```powershell
   cd C:\Users\jjimenez\source\repos\Se10\SistemaDeElementos
   & "<carpeta de la unificación>\MigracionesAnteriores.exe" --connection "<cadena de conexión de esa BD>"
   ```

5. **Limpieza**, pasados unos días sin problemas: las copias `*_antes_de_migrar_*.bak` y `*_unificacion_*.bak` de flow0, y la
   subcarpeta de la unificación en `%LOCALAPPDATA%\Z_UnificarMigraciones` (guarda `MigracionesAnteriores.exe` si puede hacerte falta
   para el punto 4).

Si vuelves a lanzar el programa tras una unificación correcta, empieza una nueva; con una sola migración se detiene en el paso 1 con
`No hay migraciones que unificar.`

## 9. El programa

El código está en `Z_UnificarMigraciones`. El ejecutable no se guarda en git; si falta o se cambia el código, se genera así:

```powershell
cd C:\Users\jjimenez\source\repos\Se10
dotnet publish Z_UnificarMigraciones\Z_UnificarMigraciones.csproj -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o SistemaDeElementos\Publicacion
```

```powershell
Remove-Item SistemaDeElementos\Publicacion\unificarMigraciones.pdb
```
