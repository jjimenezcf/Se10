# Instalación de SE10 en un equipo de desarrollo (Windows)

Este manual explica cómo descargar, configurar y arrancar SE10 desde cero. Hay **tres repositorios/piezas** que deben estar en su sitio:

| Pieza | De dónde sale |
|-------|---------------|
| **SE10** (esta aplicación) | https://github.com/jjimenezcf/Se10.git — rama `main` |
| **VeriFactu** (librería de facturación de la AEAT) | https://github.com/jjimenezcf/VeriFactu.git — rama **`v-2026-10-17`** |
| **Java**: JRE portable + `FirmaDss.jar` + librerías DSS | No están en Git: se copian ya hechas del `wwwroot\lib` del sitio test o se generan en local (apartado 4) |

> **Por qué la rama `v-2026-10-17` de VeriFactu:** SE10 usa funciones que no existen en el VeriFactu original (por ejemplo `GetHuellaFromQueryAeatResponse`, `Settings.SetBasePath` o `Blockchain.ReloadBlockchainsFromDisk`). Si se usa otra versión, `ServicioSepa` no compila (errores `CS0234`, `CS1501`, `CS0117`).

---

## 1. Requisitos previos

| Programa | Versión | Para qué |
|----------|---------|----------|
| [Git](https://git-scm.com/download/win) | cualquiera reciente | Descargar los repositorios |
| [.NET 10 SDK](https://dotnet.microsoft.com/download) | 10.x | Compilar y ejecutar |
| [SQL Server](https://www.microsoft.com/sql-server/sql-server-downloads) | 2019 o superior (Express o LocalDB valen) | Base de datos |
| [Node.js](https://nodejs.org/) | LTS | Compilar el TypeScript |
| [JDK](https://adoptium.net/) | **17** (o 21) | Generar el JRE portable y compilar la firma XAdES |
| Visual Studio 2022/2026 o VS Code | opcional | Editar y depurar |
| [Visual C++ Redistributable x64](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist) | último | Lo necesitan Magick.NET y Tesseract |
| [LibreOffice](https://www.libreoffice.org/) | opcional | Conversión a PDF; basta la versión recortada del apartado 5.1, que se busca en `C:\LibreOffice\program\soffice.exe` |

### 1.1 Comprobar qué hay instalado

En PowerShell:

```powershell
git --version; dotnet --list-sdks; node --version; java -version; javac -version; jlink --version
Get-Service MSSQL* | Select-Object Name, Status     # instancias de SQL Server (ver apartado 3)
sqllocaldb info                                     # instancias LocalDB
```

`dotnet --list-sdks` debe mostrar una versión **10.x**; tener solo la 8 o la 9 no basta.

### 1.2 Instalar lo que falte con winget

Abre PowerShell **como administrador** y ejecuta:

```powershell
$o = '--source','winget','--accept-package-agreements','--accept-source-agreements'
winget install -e --id Git.Git @o
winget install -e --id Microsoft.DotNet.SDK.10 @o
winget install -e --id OpenJS.NodeJS.LTS @o
winget install -e --id EclipseAdoptium.Temurin.17.JDK @o
winget install -e --id Microsoft.VCRedist.2015+.x64 @o
```

- **`--source winget` es necesario en la red corporativa:** sin él, winget consulta también la Microsoft Store (`msstore`), que falla con `0x8a15005e: El certificado de servidor no coincide...` y no instala nada.
- Si un paquete ya está instalado, winget lo actualiza; no pasa nada por ejecutarlo de nuevo.
- **Al terminar, cierra PowerShell y abre una consola nueva**: las consolas abiertas no ven el `PATH` actualizado y `git`, `node` o `java` seguirán sin reconocerse. Repite la comprobación del apartado 1.1.

---

## 2. Descargar los repositorios (¡importa la ubicación!)

`ServicioSepa/ServicioXml.csproj` referencia VeriFactu con una **ruta relativa**:

```
..\..\..\..\Documents\GitHub\VeriFactu\NetCore\VeriFactu.Net.Core.csproj
```

Eso exige esta disposición de carpetas (sustituye `<usuario>` por tu usuario de Windows):

```
C:\Users\<usuario>\source\repos\Se10                 ← SE10
C:\Users\<usuario>\Documents\GitHub\VeriFactu        ← VeriFactu (solución VeriFactu.sln)
```

Abre una consola (PowerShell) y ejecuta:

```powershell
# 1. VeriFactu, en la rama v-2026-10-17
mkdir "$env:USERPROFILE\Documents\GitHub" -Force
cd "$env:USERPROFILE\Documents\GitHub"
git clone https://github.com/jjimenezcf/VeriFactu.git
cd VeriFactu
git checkout v-2026-10-17
git pull

# 2. SE10
mkdir "$env:USERPROFILE\source\repos" -Force
cd "$env:USERPROFILE\source\repos"
git clone https://github.com/jjimenezcf/Se10.git
```

Comprueba que VeriFactu está en la rama correcta:

```powershell
cd "$env:USERPROFILE\Documents\GitHub\VeriFactu"
git branch --show-current     # debe mostrar: v-2026-10-17
```

### Si prefieres otra disposición de carpetas

Edita la referencia en estos dos ficheros de SE10 y apúntala a donde hayas clonado VeriFactu:

- `ServicioSepa/ServicioXml.csproj` (línea del `ProjectReference` a `VeriFactu.Net.Core.csproj`)
- `SistemaDeElementos/SistemaDeElementos.sln` (proyecto `VeriFactu.Net.Core`)

No hagas commit de ese cambio: es propio de tu equipo.

### Para actualizar más adelante

```powershell
cd "$env:USERPROFILE\Documents\GitHub\VeriFactu"; git fetch; git checkout v-2026-10-17; git pull
cd "$env:USERPROFILE\source\repos\Se10"; git pull
```

---

## 3. Base de datos y configuración

El fichero `appsettings.json` **no está en Git** (contiene claves). Créalo en `SistemaDeElementos\appsettings.json`:

```json
{
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*",
  "UsarBundle": "false",

  "ConnectionStrings": {
    "CadenaDeConexion": "Server=localhost\\SQLEXPRESS;Database=Se10;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },

  "DatosIniciales": {
    "urlBase": "https://localhost:44396"
  },

  "App": {
    "CorsOrigins": "http://localhost:3000"
  }
}
```

- **El nombre de la clave es `CadenaDeConexion`** (es el valor de `Literal.CadenaDeConexion` en el código). Ojo: el ejemplo del `README.md` usa `DefaultConnection`, que **no** es el nombre que lee la aplicación.
- Ajusta `Server=` a tu instancia. Mira el resultado de `Get-Service MSSQL*` (apartado 1.1):

  | Servicio que aparece | Valor de `Server=` en el JSON |
  |----------------------|-------------------------------|
  | `MSSQLSERVER` (instancia por defecto) | `localhost` |
  | `MSSQL$SQLEXPRESS` | `localhost\\SQLEXPRESS` |
  | `MSSQL$<NOMBRE>` | `localhost\\<NOMBRE>` |
  | Solo LocalDB (`sqllocaldb info` muestra `MSSQLLocalDB`) | `(localdb)\\MSSQLLocalDB` |

  En JSON la barra invertida se escribe doble (`\\`). El ejemplo de arriba usa `SQLEXPRESS`; si tu equipo tiene la instancia por defecto, cámbialo a `localhost` o la conexión fallará.
- `DatosIniciales:urlBase` se guarda en la variable `CFG_UrlBase` al crear la BD y debe coincidir con el puerto en que arrancas (apartado 6): `https://localhost:44396`.
- `App:CorsOrigins`: orígenes (separados por comas) a los que se permite llamar a la API, p. ej. el frontend móvil en desarrollo. Si no lo necesitas, puedes omitirlo.
- `ServidorDeCorreo` (descrita en el `README.md`) no impide arrancar, pero **conviene configurarla**: cuando algo falla, la aplicación avisa por correo al soporte. Sin ella, el aviso falla y solo queda el error en consola y en `C:\Temp\Excepciones\<año>\<mes>\<día>`.
- `SistemaDeElementos/appsettings.json` ya está en `.gitignore`, así que Git no lo subirá. No ejecutes `git update-index --assume-unchanged` ni `appsettings-ignorar.bat`: el fichero no está versionado y el comando da error.

**Crea la base de datos vacía antes del primer arranque.** La aplicación aplica las migraciones y carga los datos iniciales ella sola, pero antes de migrar consulta la BD (`ContextoSe.InicializarDatosDeConexion` → `GestorDeMetadatos.ExisteTabla`), y si no existe se para con *`No se puede abrir la base de datos 'Se10' solicitada por el inicio de sesión`* (error 4060). En SSMS, conectado con tu usuario de Windows:

```sql
CREATE DATABASE Se10;   -- el mismo nombre que pusiste en Database= de la cadena de conexión
```

Tu usuario de Windows (el de `Trusted_Connection`) debe poder crear bases de datos (`dbcreator` o `sysadmin`). Compruébalo con `SELECT IS_SRVROLEMEMBER('sysadmin'), IS_SRVROLEMEMBER('dbcreator');`.

---

## 4. Java: firma XAdES (Facturae, UBL y demás XML firmados)

La firma de XML la hace un programa Java (`FirmaDss.jar`, basado en la librería europea DSS) que SE10 lanza como subproceso (`Ayudas/Extensiones/FirmadorXadesService.cs`). **Los `.jar` y el JRE no están en Git** y hay que generarlos una vez en cada equipo. Si no existen, la firma falla con *"No se encontró el archivo 'FirmaDss.jar'"*.

`Main.java` firma según el tipo de documento:

| Documento | Firma | Detalles |
|-----------|-------|----------|
| **Facturae** (3.2 y 3.2.2) | XAdES-EPES | Política de firma Facturae v3.1 (`SigPolicyHash` SHA-1 `Ohixl6upD6av8N7pEvDABhEL6hM=`), `SigningCertificate` clásico (no el `V2`), rol de firmante `emisor`, transformada *enveloped* y C14N inclusiva. Es lo que exige FACe: sin ello responde `INVALID_INVOICE-104`, `-118` y `-122`. |
| **UBL** (2.1 y 2.5) | XAdES-BASELINE-B | La firma va dentro de `ext:UBLExtensions/ext:UBLExtension/ext:ExtensionContent`, como primer hijo de `Invoice`. |
| Cualquier otro XML | XAdES-BASELINE-B | *Enveloped*, al final del documento. |

El programa deja un `.log` junto al XML de origen con el detalle de cada firma.

Estructura final que debe quedar (todo dentro de `SistemaDeElementos\wwwroot\lib\`):

```
wwwroot\lib\
├── jre\                         ← JRE portable (lo generas con jlink)
│   └── bin\java.exe
└── jar\
    └── xades\
        ├── FirmaDss.jar         ← lo compilas tú
        ├── lib\                 ← librerías DSS 6.4 (~25 MB)
        │   └── *.jar
        └── src\
            └── Main.java        ← ya está en Git
```

### Vía rápida: copiar las carpetas ya generadas

Las carpetas `jar` y `jre` ya están generadas en el sitio **test** de flow0, en `C:\inetpub\test\wwwroot\lib` (unos 35 MB y 47 MB), y en el `wwwroot\lib` de cualquier desarrollador que ya las tenga. Basta con copiarlas a tu `SistemaDeElementos\wwwroot\lib`:

```powershell
$origen  = '\\flow0.secify.support\c$\inetpub\test\wwwroot\lib'
$destino = "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos\wwwroot\lib"
robocopy "$origen\jar" "$destino\jar" /E
robocopy "$origen\jre" "$destino\jre" /E
```

Copia las dos: `FirmaDss.jar` está compilado para ese JRE (Java 17). Después ve directamente al apartado 4.5 para comprobarlo. Los apartados 4.1 a 4.4 solo hacen falta si no tienes acceso a esas carpetas o si cambias de versión de DSS o de `Main.java`; en este último caso basta con el 4.3 y luego el 4.6.

### 4.1 JDK 17 (o 21)

Ya lo instalaste en el apartado 1.2 (Temurin 17). Comprueba en una consola nueva:

```powershell
java -version
javac -version
jlink --version
```

### 4.2 Librerías DSS 6.4 → `lib\`

1. Descarga el paquete *DSS demo bundle 6.4* (~600 MB) del repositorio de artefactos de la Comisión Europea y descomprímelo en `C:\Temp\dss-demo-bundle-6.4`:

```powershell
mkdir C:\Temp -Force | Out-Null
cd C:\Temp
curl.exe -L -o dss-demo-bundle-6.4.zip https://ec.europa.eu/digital-building-blocks/artifact/repository/esignaturedss/eu/europa/ec/joinup/sd-dss/dss-demo-bundle/6.4/dss-demo-bundle-6.4.zip
mkdir dss-demo-bundle-6.4 -Force | Out-Null
tar -xf dss-demo-bundle-6.4.zip -C dss-demo-bundle-6.4
```

   La antigua página `.../DSS/webapp-demo/downloads` ya no existe (da error 404). Si este enlace cambia, las versiones están en  
   https://ec.europa.eu/digital-building-blocks/artifact/service/rest/repository/browse/esignaturedss/eu/europa/ec/joinup/sd-dss/dss-demo-bundle/
2. Ejecuta el script que copia las librerías necesarias, indicándole la carpeta donde descomprimiste el paquete:

```powershell
cd "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos\wwwroot\lib\jar\xades\src"
.\ImportarLibrerias64.bat "C:\Temp\dss-demo-bundle-6.4"
```

   - El primer parámetro es la carpeta del paquete descomprimido. Si la ruta lleva espacios, ponla entre comillas.
   - En el paquete 6.4 los `.jar` de DSS **no vienen sueltos**: están dentro de `apache-tomcat-11.0.18\webapps\ROOT.war`, que Tomcat solo despliega al arrancar. El script lo detecta y extrae `WEB-INF\lib` del `.war` a `%TEMP%\dss-war-lib` con `tar` (incluido en Windows 10/11). Si le pasas una carpeta que ya contiene los `.jar` sueltos, los usa directamente.
   - El segundo parámetro, opcional, es la carpeta destino. Si no lo indicas, usa `wwwroot\lib\jar\xades\lib`.
   - El script **borra antes los `.jar` que hubiera en el destino** para no mezclar versiones (por ejemplo la 6.1 con la 6.4).
   - Copia `dss-*`, `specs-*`, `bc*`, `xmlsec-*`, `jakarta.xml.bind-api-*`, `jaxb-*`, `txw2-*`, `stax2-api-*`, `woodstox-core-*`, `commons-*`, `guava-*` y `slf4j-api-*`; al terminar indica cuántas librerías ha copiado y avisa de las que no encuentre.

> Alternativa: pídele la carpeta `lib` ya hecha a otro desarrollador del equipo.

Comprueba que el script termina con `Copiadas N librerias`. **Si da `ERROR`, no sigas con el apartado 4.3**: `javac` fallará con decenas de errores `package eu.europa.esig.dss... does not exist` y `jar` generará un `FirmaDss.jar` vacío (unos 300 bytes) que habrá que borrar.

Si el compilador pide alguna librería más (error `package ... does not exist` con las librerías ya copiadas), cópiala a mano desde `%TEMP%\dss-war-lib\WEB-INF\lib`.

### 4.3 Compilar `FirmaDss.jar`

```powershell
cd "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos\wwwroot\lib\jar\xades"

mkdir bin -Force | Out-Null
javac -encoding UTF-8 --release 17 -cp "lib/*" -d bin src\Main.java
jar cfe FirmaDss.jar Main -C bin .
```

Debe aparecer `FirmaDss.jar` en esa carpeta, de unos 7 KB; si mide unos cientos de bytes es que `javac` falló y está vacío. (La carpeta `bin` es temporal; puedes borrarla.)

- `--release 17` es obligatorio aunque compiles con un JDK 21 o superior: el JRE de los servidores es Java 17 y no carga clases compiladas para una versión posterior (`UnsupportedClassVersionError`).
- El `FirmaDss.jar` solo contiene `Main.class`; las librerías DSS se cargan desde `lib\` por el *classpath* (`FirmaDss.jar;lib/*`).

### 4.4 JRE portable con jlink

Genera un JRE mínimo (~35 MB) compartido por todos los `.jar` de `wwwroot\lib\jar\`. Usa la ruta **absoluta** de tu repositorio:

**JDK 17:**
```powershell
jlink --no-header-files --no-man-pages --compress=2 `
      --add-modules java.base,java.xml,java.logging,java.naming,java.security.jgss,java.security.sasl `
      --output "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos\wwwroot\lib\jre"
```

**JDK 21 o superior** (cambia la sintaxis de `--compress`):
```powershell
jlink --no-header-files --no-man-pages --compress=zip-6 `
      --add-modules java.base,java.xml,java.logging,java.naming,java.security.jgss,java.security.sasl `
      --output "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos\wwwroot\lib\jre"
```

Resultado: `wwwroot\lib\jre\bin\java.exe`. Si no existe esa carpeta `jre`, la aplicación usa el `java` del `PATH` del sistema, así que también funciona con un JDK instalado.

### 4.5 Comprobar

`FirmadorXadesService.PuedeFirmarConJar()` devuelve `true` cuando `FirmaDss.jar`, `lib\*.jar` y Java están en su sitio.

Para probar la firma sin la aplicación, lanza el jar a mano sobre un XML cualquiera (el certificado es un `.pfx`/`.p12`):

```powershell
cd "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos\wwwroot\lib\jar\xades"
..\..\jre\bin\java.exe -cp "FirmaDss.jar;lib/*" Main C:\Temp\factura.xml C:\Temp\factura_firmada.xml C:\Temp\certificado.pfx <clave>
```

Debe terminar con código 0. Si falla, el motivo está en `C:\Temp\factura.log`. Una Facturae firmada debe contener `politica_de_firma_formato_facturae_v3_1`; se puede validar (firma y códigos DIR3) en el validador de FACe.

### 4.6 Servidores: el jar no viaja con los despliegues

Las carpetas `lib\jar` y `lib\jre` **no se empaquetan**: ni `desplieguePreProductivo.exe` ni `DespliegueTotal.exe` las copian. En una instalación nueva hay que copiarlas una vez al `wwwroot\lib` del sitio (por ejemplo desde el sitio test, con el `robocopy` de la vía rápida).

Además, **cada vez que cambie `Main.java`** hay que recompilar `FirmaDss.jar` (apartado 4.3) y copiarlo a mano a todos los sitios después del despliegue; si no, los servidores seguirán firmando con el jar anterior aunque el despliegue diga *CORRECTO*. Este script lo copia a los sitios de flow0, guarda el anterior con la fecha y comprueba que quedan iguales:

```powershell
$jar   = "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos\wwwroot\lib\jar\xades\FirmaDss.jar"
$hash  = (Get-FileHash $jar).Hash
$fecha = Get-Date -Format yyyyMMdd
foreach ($sitio in 'Acromur','secify','test','arkenos','Caifantasia','interiorismo','femdek','futurines','albertomartinez','ceom','jhm') {
    $destino = "\\flow0.secify.support\c$\inetpub\$sitio\wwwroot\lib\jar\xades"
    if (-not (Test-Path "$destino\FirmaDss.jar.$fecha.anterior")) { Copy-Item "$destino\FirmaDss.jar" "$destino\FirmaDss.jar.$fecha.anterior" }
    Copy-Item $jar "$destino\FirmaDss.jar" -Force
    "{0,-16} {1}" -f $sitio, $(if ((Get-FileHash "$destino\FirmaDss.jar").Hash -eq $hash) { 'OK' } else { 'DISTINTO' })
}
```

Si se añaden sitios, la lista es la misma que despliega `DespliegueTotal.exe`. Las librerías de `lib\` y el `jre\` solo hay que volver a copiarlos si cambia la versión de DSS o de Java.

---

## 5. Otras dependencias locales (opcionales)

| Qué | Dónde se configura |
|-----|--------------------|
| LibreOffice (conversión a PDF) | Parámetro `ARC_Ruta_LibreOffice` del archivador (por defecto `C:\LibreOffice\program\soffice.exe`). Ver 5.1 |
| Tesseract (OCR) | El idioma español (`tessdata\spa.traineddata`) **ya está en Git**, en `SistemaDeElementos\tessdata`; la aplicación lo busca en `.\tessdata` junto al ejecutable. En un despliegue en IIS debe existir `C:\inetpub\<sitio>\tessdata\spa.traineddata` |
| Ruta del gestor documental | Variable `CFG_Servidor_Archivos` (se guarda en la base de datos) |
| Ficheros de VeriFactu / SII | Variable `CFG_Ruta_Ficheros_De_Sii` |

### 5.1 LibreOffice recortado (solo para convertir a PDF)

SE10 usa LibreOffice únicamente en modo consola (`soffice --headless --convert-to pdf`) para pasar a PDF documentos docx, xlsx, txt y html (`Ayudas\Extensiones\ExtensorDePdf.cs`). Para eso no hace falta instalarlo ni el paquete completo:

- **Zip ya preparado:** `LibreOffice_26.8.1_recortado.zip` (159 MB; descomprimido, unos 450 MB y 2.850 ficheros) en `SistemaDeElementos\Publicacion\` del equipo desde el que se publica. No está en Git (está en `.gitignore`): pídeselo a quien publica. Descomprímelo en `C:\` para que quede `C:\LibreOffice\program\soffice.exe`; no hay que instalar nada ni cambiar el parámetro `ARC_Ruta_LibreOffice`.
- **Qué lleva:** solo lo que usa la conversión: el núcleo (`program\mergedlo.dll` y las librerías que carga), los filtros de Writer y Calc, las tipografías, la configuración (`share\config\soffice.cfg`, `share\registry`), las plantillas de estilos (`share\template`) y los idiomas español e inglés. Se han quitado la ayuda, los diccionarios, Python, Impress/Draw/Base, la interfaz gráfica, el resto de idiomas y el instalador `.msi`.
- **Comprobado:** convierte un docx, un xlsx, un txt y un html con el mismo resultado que el LibreOffice completo.
- **Para otra versión de LibreOffice:** extrae el `.msi` sin instalarlo (`msiexec /a LibreOffice_X_Win_x86-64.msi TARGETDIR=C:\LibreOffice_nuevo /qn`) y recórtalo con [`RecortarLibreOffice.ps1`](../../Despliegues/RecortarLibreOffice.ps1), cuya cabecera explica qué no se debe quitar. No quites más a mano: sin algunas librerías que parecen innecesarias (Java, Firebird) el arranque falla con el código `-1073741515`, y sin `share\template` cambia la tipografía de los html.

Sin LibreOffice, la conversión a PDF usa ConvertApi si hay clave (parámetro `ARC_Clave_ConvertApi`); si no hay ninguno de los dos, la aplicación avisa de que no puede convertir.

---

## 6. Compilar y arrancar

La primera vez, confía en el certificado HTTPS de desarrollo (acepta el aviso de Windows):

```powershell
dotnet dev-certs https --trust
```

```powershell
cd "$env:USERPROFILE\source\repos\Se10\SistemaDeElementos"

dotnet restore
dotnet build -c Debug
dotnet run --launch-profile Local
```

Usa el perfil **`Local`** (solo `localhost`). El perfil por defecto, `MVCSistemaDeElementos`, escucha además en `http://10.70.1.75:5000`, la IP de un equipo concreto; en cualquier otro equipo falla al arrancar con *`SocketException (10049): La dirección solicitada no es válida en este contexto`*. Si necesitas acceder desde otro dispositivo de la red (p. ej. el móvil), añade la IP de **tu** equipo: `dotnet run --urls "https://localhost:44396;http://localhost:5000;http://<tu-ip>:5000"`.

Abre `https://localhost:44396`. Es el mismo puerto que usa Visual Studio (perfil *IIS Express*) y el que la aplicación guarda en la variable `CFG_UrlBase` (desde `DatosIniciales:urlBase`), que se usa para construir enlaces y redirecciones (p. ej. el cambio de contraseña del primer acceso). Si arrancas en otro puerto, cambia también `CFG_UrlBase` o las redirecciones llevarán a un puerto donde no hay nada (`ERR_CONNECTION_REFUSED`). Con Visual Studio: abre `SistemaDeElementos\SistemaDeElementos.sln`, deja `SistemaDeElementos` como proyecto de inicio y pulsa F5.

La primera ejecución tarda más porque aplica las migraciones y carga los datos iniciales. Cuando en la consola aparezca `Now listening on: https://localhost:44396`, abre esa dirección y entra con el usuario administrador; en el primer acceso la aplicación pide cambiar la contraseña. No cierres la consola: al cerrarla se detiene la aplicación (para pararla, `Ctrl+C`).

No arranques a la vez desde Visual Studio (IIS Express) y con `dotnet run`: los dos usan el puerto 44396.

**Si el primer arranque falla, la aplicación borra la base de datos** (`Program.InicializarBD` → `BorrarBd`) para no dejarla a medias. Antes de reintentar, vuelve a crearla vacía (`CREATE DATABASE Se10;`). El error completo queda en `C:\Temp\Excepciones\<año>\<mes>\<día>\`.

**Antes de `git pull`**: al compilar, LibMan reescribe algunos ficheros de `wwwroot\lib` (p. ej. `leaflet.js`) con otros saltos de línea y git los ve modificados, lo que impide el `pull`. Descártalos con `git restore SistemaDeElementos/wwwroot/lib`.

---

## 7. Problemas frecuentes

| Síntoma | Causa y solución |
|---------|------------------|
| `CS0234: The type or namespace name 'Business' does not exist in the namespace 'VeriFactu.Net.Core.Src'`, `CS1501`, `CS0117` en `ServicioSepa\Verifactu.cs` | VeriFactu no está en la rama `v-2026-10-17`. Haz `git checkout v-2026-10-17 && git pull` en la carpeta de VeriFactu y recompila. |
| `Referenced project ... VeriFactu.Net.Core.csproj does not exist` | VeriFactu no está en `C:\Users\<usuario>\Documents\GitHub\VeriFactu`. Clónalo ahí o edita la referencia (apartado 2). |
| `No se puede abrir la base de datos 'Se10'` / `Cannot open database` (error 4060) en `ContextoSe.InicializarDatosDeConexion` | La BD no existe: créala vacía (apartado 3). |
| Error de inicio de sesión / error de conexión | Revisa `CadenaDeConexion` en `appsettings.json` (apartado 3, valor de `Server=`) y que SQL Server esté arrancado. |
| Advertencias `NU1902`/`NU1903` (`System.Security.Cryptography.Pkcs`), `CS0114` en VeriFactu, `CS0105` | Son avisos conocidos; no impiden compilar ni arrancar. |
| La aplicación arranca pero `ConnectionString` viene vacía | La clave se llama `DefaultConnection` en vez de `CadenaDeConexion`. |
| `No se encontró el archivo 'FirmaDss.jar'` | Falta el apartado 4 (compilar el jar y copiar `lib`). |
| La firma falla porque no encuentra Java (`java` no se reconoce) | Falta `wwwroot\lib\jre` y no hay Java en el `PATH`. Haz el paso 4.4 o instala el JDK. |
| `UnsupportedClassVersionError` al firmar | `FirmaDss.jar` se compiló para un Java más nuevo que el JRE. Recompila con `--release 17` (apartado 4.3). |
| FACe rechaza la Facturae con `INVALID_INVOICE-104`, `-118` o `-122` (firma) | El sitio firma con un `FirmaDss.jar` anterior a la firma XAdES-EPES de Facturae. Cópialo a los sitios (apartado 4.6). |
| Errores de TypeScript al compilar | Instala Node.js (LTS) y revisa `tsconfig.json`. Con Visual Studio el TypeScript se compila al construir el proyecto. |
| Tras iniciar sesión redirige a `https://localhost:<otro puerto>/...` y da `ERR_CONNECTION_REFUSED` | `CFG_UrlBase` no coincide con el puerto en que arrancas. Arranca en el 44396 (`--launch-profile Local`) o corrige la variable: `UPDATE ENTORNO.VARIABLE SET VALOR='https://localhost:44396' WHERE NOMBRE='CFG_UrlBase'` y reinicia la aplicación. |
| `SocketException (10049): La dirección solicitada no es válida` al arrancar | El perfil por defecto escucha en una IP de otro equipo: usa `dotnet run --launch-profile Local` (apartado 6). |
| `DllNotFoundException` de Magick.NET o Tesseract | Instala el Visual C++ Redistributable x64. |
