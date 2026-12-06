# Manual: desplegar SistemaDeElementos en flow0

Cómo publicar una versión en el servidor `flow0.secify.support` con los programas de despliegue, qué hace cada paso, cómo reanudar
tras un fallo y qué fallos ya conocemos.

Los programas **no sustituyen a los scripts `.cmd` del servidor**: los ejecutan. Lo que antes se hacía a mano (publicar en Visual
Studio, empaquetar, copiar el zip, lanzar los scripts y comprobar) lo hace el programa de principio a fin, y los scripts se pueden
seguir usando a mano como siempre.

## Los tres programas

Están en `SistemaDeElementos\Publicacion` y comparten el mismo motor (`Z_DespliegueTotal\Desplegador.cs`). Sólo cambian los scripts
del servidor que ejecutan:

| Programa | Qué despliega | Scripts que ejecuta | Cuándo |
|---|---|---|---|
| `desplieguePreProductivo.exe` | Sólo el sitio de preproductivo (`test.se`, BD `SE_TEST`) | `20 - Preproductivo Descomprimir y parar servicios.cmd` y `20 - Preproductivo Desplegar y arrancar servicios.cmd` | Siempre primero, para probar |
| `despliegueTrasProbar.exe` | Todos los sitios de producción, con **lo mismo que se ha probado en test.se** | `03-Parar servicios sin descomprimir.cmd` y `02-Desplegar y arrancar servicios.cmd` | Después de probar en test.se |
| `DespliegueTotal.exe` | Todos los sitios de producción, publicando de nuevo | `01-Descomprimir y parar servicios.cmd` y `02-Desplegar y arrancar servicios.cmd` | Cuando no se pasa por preproductivo |

El flujo recomendado es **`desplieguePreProductivo` → probar en test.se → `despliegueTrasProbar`**. `despliegueTrasProbar` no publica
ni empaqueta nada: parte de lo que dejó descomprimido en `C:\Prepublicacion\Se` el despliegue de preproductivo, y antes de empezar
comprueba que su `SistemaDeElementos.dll` es idéntico (SHA256) al del sitio `test.se`. Si no lo es (por ejemplo, alguien ha
descomprimido otra cosa en medio) se niega a desplegar.

> Se publica **el árbol de trabajo tal como está**, con los cambios sin confirmar. Las comprobaciones lo avisan:
> `Repositorio: main, 28 fichero(s) sin confirmar (SE PUBLICAN TAL COMO ESTÁN)`.

## Requisitos

- En el equipo de desarrollo: Visual Studio (se usa su `MSBuild.exe`, que compila también el TypeScript; `dotnet publish` no vale
  porque no encuentra `node.exe`), `git` y acceso a `\\flow0.secify.support\c$\Prepublicacion`.
- Ser **administrador** de flow0 y poder usar PowerShell remoto (`Invoke-Command -ComputerName flow0.secify.support`).
- Memoria libre suficiente para compilar: con varios Visual Studio abiertos la publicación puede fallar por falta de memoria (ver
  *Fallos conocidos*).

## Uso

```powershell
cd C:\Users\jjimenez\source\repos\Se10\SistemaDeElementos\Publicacion
.\desplieguePreProductivo.exe --comprobar    # sólo comprueba, no toca nada
.\desplieguePreProductivo.exe                # despliega; pide escribir PUBLICAR antes de tocar el servidor
```

También se pueden lanzar con doble clic: al terminar esperan una tecla para que se vea el resultado.

| Opción | Qué hace |
|---|---|
| *(sin opciones)* | Ejecuta todos los pasos. Antes de tocar el servidor pide escribir `PUBLICAR`. |
| `--comprobar` | Sólo hace las comprobaciones. No modifica nada. |
| `--verificar` | Sólo verifica lo que hay desplegado en el servidor. No modifica nada. |
| `--si` | No pide confirmación (para lanzarlo sin consola). |
| `--desde <paso>` | Empieza en ese paso, para reanudar tras un fallo. |
| `--hasta <paso>` | Termina en ese paso (por ejemplo `--hasta Copiar` sube el zip sin tocar los sitios). |
| `--forzar` | Publica, empaqueta y copia aunque el zip del servidor ya sea de este mismo código. |

Pasos: `Publicar`, `Empaquetar`, `Copiar`, `Descomprimir`, `Desplegar`.

## Qué hace cada paso

| # | Paso | Quién lo hace | Detalle |
|---|---|---|---|
| — | Comprobaciones | el programa | Rama y ficheros sin confirmar; MSBuild; acceso a la carpeta del servidor; que el usuario es administrador de flow0; que existen los dos scripts; que **no hay otro despliegue en curso ni una ventana de sus scripts abierta** en el servidor; espacio libre (mínimo 5 GB); en `despliegueTrasProbar`, que `Se` es lo probado en test.se. |
| 1 | Publicar | el programa | `MSBuild SistemaDeElementos.csproj /p:Configuration=Release /p:DeployOnBuild=true /p:PublishProfile=Secify`: deja la publicación en `C:\Prepublicacion`. |
| 2 | Empaquetar | el programa | Compila `Z_EmpaquetarPublicacion` y lo ejecuta: genera `C:\Prepublicacion\publicacion.zip` y comprueba que contiene `SistemaDeElementos.dll`. (El `Z_EmpaquetarSitioWeb.exe` de la carpeta `Publicacion` es el del paso a paso manual y no se usa.) |
| 3 | Copiar | el programa | Sube el zip a `\\flow0.secify.support\c$\Prepublicacion` como `publicacion.zip.subiendo`, compara su SHA256 con el local y sólo entonces lo renombra. Deja al lado `publicacion.zip.huella` (huella del código y SHA256 del zip). |
| 4 | Descomprimir | **tu script** de descomprimir | Bloquea las colas de las BD (reintenta si la cola está ejecutando), descomprime el zip en `C:\Prepublicacion\Se` y para los sitios y grupos de aplicaciones. El programa comprueba después que existe `Se\SistemaDeElementos.dll`. |
| 5 | Desplegar | el programa + **tu script** de desplegar | Ver el apartado siguiente. |
| — | Verificación | el programa | Que cada fichero de `Se` está en cada directorio de los sitios con el mismo tamaño y fecha, y que los sitios y grupos de aplicaciones están arrancados. |

Los scripts se ejecutan en flow0 con PowerShell remoto, desde `C:\Prepublicacion` y con la entrada en `NUL`
(`cmd.exe /d /c 'call "<script>" < NUL'`), para que sus `pause` no se queden esperando. Su código de salida decide si el paso ha ido
bien.

**Si el código no ha cambiado no se vuelve a publicar.** Si al relanzar la huella del servidor coincide con la del código actual (commit,
cambios sin confirmar y ficheros nuevos) y el zip sigue siendo el que describe, se empieza directamente en `Descomprimir`. Es lo que
pasa al relanzar tras un fallo en Descomprimir o Desplegar. `--forzar` lo evita.

### El paso Desplegar: espera y reintento de la copia

`Stop-WebAppPool` vuelve antes de que termine el proceso `w3wp.exe` del grupo. Si el `xcopy` empieza mientras ese proceso aún tiene
cargada alguna dll, no la copia (**«Infracción al compartir»**) y el sitio arranca con la versión anterior. Por eso el programa:

1. **Para y espera.** Para los sitios y grupos que sigan arrancados y espera (hasta 120 s, mirando cada 2 s) a que no quede ninguno de
   estos procesos:
   - un `w3wp.exe` cuya línea de comandos lleve `-ap "<grupo>"` de alguno de los grupos;
   - cualquier proceso que se ejecute desde el directorio de alguno de los sitios (por si se aloja fuera de proceso);
   - un grupo de aplicaciones que todavía no esté en `Stopped`.

   En la salida aparece `Servicios parados y sus procesos terminados`, o un `AVISO` si pasados los 120 s queda alguno (y se copia de
   todos modos).
2. **Ejecuta tu script de desplegar**: `xcopy` de `Se` a cada sitio, arranca sitios y grupos y desbloquea las colas.
3. **Compara** cada directorio con `Se`. Si alguno tiene ficheros sin actualizar, vuelve al punto 1 (parar y esperar) y repite el
   script, **hasta 3 reintentos**. Si sigue fallando, termina con error.

Los directorios, sitios y grupos **se leen de tu script de desplegar** (`set DIRn=…`, `Start-WebSite <sitio>`,
`Start-WebAppPool -Name <grupo>`), así que al añadir un cliente a los scripts (ver *Manual - Crear un sitio web nuevo*, paso 6) el
programa lo tiene en cuenta sin cambiar su código.

## Si falla

El mensaje final dice en qué estado ha quedado el servidor:

| Falla en | Estado del servidor | Qué hacer |
|---|---|---|
| Comprobaciones, Publicar, Empaquetar o Copiar | Los sitios no se han tocado: siguen con la versión anterior. | Corregir la causa y relanzar. |
| Descomprimir | Las colas pueden haber quedado bloqueadas y los sitios parados. | Revisar la salida y relanzar sin opciones (detecta que el zip ya está subido y empieza en Descomprimir) o con `--desde Descomprimir`. |
| Desplegar | Los sitios pueden seguir parados. | Corregir la causa y relanzar con `--desde Descomprimir` (vuelve a parar, descomprimir y copiar) o `--desde Desplegar`. |
| Verificación | Lo desplegado no es correcto. | Revisar los sitios indicados. `--verificar` repite la verificación sin tocar nada. |

## Fallos conocidos

- **«Infracción al compartir» / `FALLO: C:\inetpub\… tiene N fichero(s) sin actualizar`.** Una dll seguía cargada al copiar. Desde
  diciembre de 2026 el programa espera a que terminen los procesos y reintenta la copia (ver arriba). Si aun así falla tras los 3
  reintentos, relanzar con `--desde Descomprimir`.
- **`hay un despliegue en curso o una ventana de sus scripts abierta en el servidor`.** Hay una ventana de `cmd` de alguno de los
  scripts abierta en flow0 (por ejemplo, de un despliegue manual que se quedó en un `pause`). Cerrarla y relanzar.
- **`ERROR: No se ha podido para la cola en SE_X`** al descomprimir. Hay otro semáforo en la variable `AK_SEMAFORO_PROCESO`,
  normalmente un `EJEC` huérfano de la cola. Comprobarlo con un `SELECT` en `NEGOCIO.SEMAFORO_PROCESO` de esa BD, borrar la fila
  `EJEC` si no hay ningún proceso ejecutándose de verdad y relanzar con `--desde Descomprimir`.
- **Publicar falla con `OutOfMemoryException` o `HRESULT 0x8007000E`** (al compilar Migraciones). Falta memoria en el equipo de
  desarrollo: cerrar algún Visual Studio y relanzar. `dotnet build-server shutdown` no basta.
- **`bundle.js`** no lo genera el despliegue: lo regenera la propia aplicación al arrancar.

## Logs

Cada ejecución deja su log en `%LOCALAPPDATA%\Z_Despliegue\<Programa>_<aaaammdd_hhmmss>.log`; la ruta se muestra al terminar.

## Cambiar los programas

El código está en `Z_DespliegueTotal\Desplegador.cs` (compartido) y en el `Program.cs` de `Z_DespliegueTotal`,
`Z_DesplieguePreproductivo` y `Z_DespliegueTrasProbar` (sólo dicen qué scripts usar). Tras cambiarlo hay que recompilar los tres
ejecutables en `SistemaDeElementos\Publicacion` y borrar los `.pdb`:

```powershell
cd C:\Users\jjimenez\source\repos\Se10
foreach ($p in 'Z_DesplieguePreproductivo\Z_DesplieguePreproductivo.csproj', 'Z_DespliegueTotal\Z_DespliegueTotal.csproj', 'Z_DespliegueTrasProbar\Z_DespliegueTrasProbar.csproj') {
    dotnet publish $p -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o SistemaDeElementos\Publicacion
}
Remove-Item SistemaDeElementos\Publicacion\*.pdb
```

Los scripts `.cmd` viven en `C:\Prepublicacion` de flow0; en `Documentación\Despliegues` hay una copia que puede no estar al día. Los
que se ejecutan son los del servidor.
