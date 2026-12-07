# Sistema de Elementos (SE10)

Aplicación web ASP.NET Core 10 de gestión empresarial modular. Incluye funcionalidades de contabilidad, expedientes, facturación, logística (almacenes, compras, ventas de material y obra), guarderías, gestión documental, firma digital XAdES, OCR, envío/lectura de correo y cola de trabajos en background.

> **¿Qué hace SE10?** Para una descripción funcional del sistema (el motor parametrizable, el mapa de módulos, la logística, la IA integrada, la facturación electrónica...) lee el [Manual introductorio de SE10](SistemaDeElementos/Documentaci%C3%B3n/Manuales/Manual%20introductorio.md).

## Requisitos previos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [SQL Server](https://www.microsoft.com/sql-server) (LocalDB o instancia completa)
- [Node.js](https://nodejs.org/) (para la compilación de TypeScript)
- JDK 17+ (solo si se usa el componente de firma XAdES; ver `README_FIRMA_JAVA.md`)

> **¿Instalas SE10 por primera vez?** Sigue el manual paso a paso: [Instalación Se](<SistemaDeElementos/Documentación/Manuales/Desarrollo/Instalación Se.md>) (descarga de SE10 y de VeriFactu, base de datos, Java para la firma XAdES y arranque).

## Configuración

Crea el archivo `appsettings.json` en la raíz de `SistemaDeElementos/` con la siguiente estructura:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",

  "UsarBundle": "false",

  "ConnectionStrings": {
    "CadenaDeConexion": "Server=localhost;Database=Se10;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },

  "ServidorDeCorreo": {
    "MiServidorSmtp": {
      "sistema": "SMTP",
      "usuario": "tucuenta@tudominio.com",
      "servidor_smtp": "smtp.tudominio.com",
      "servidor_imap": "imap.tudominio.com",
      "puerto_smtp": "587",
      "puerto_imap": "993",
      "clave": "TuPasswordSeguro"
    },
    "MiServidorOffice365": {
      "sistema": "GRAPH",
      "usuario": "tucuenta@tudominio.com",
      "tenantId": "00000000-0000-0000-0000-000000000000",
      "grantType": "client_credentials",
      "clientId": "tu-client-id",
      "clientSecret": "tu-client-secret",
      "scope": "https://graph.microsoft.com/.default"
    },
    "MiServidorMailJet": {
      "sistema": "MAILJET",
      "usuario": "tucuenta@tudominio.com",
      "clientId": "tu-api-key",
      "clientSecret": "tu-api-secret"
    },
    "MiServidorSinCredenciales": {
      "sistema": "SIN_CREDENCIALES",
      "usuario": "noreply@tudominio.com",
      "servidor": "localhost"
    },
    "MiServidorConCredenciales": {
      "sistema": "CON_CREDENCIALES",
      "usuario": "tucuenta@tudominio.com",
      "servidor": "smtp.tudominio.com",
      "sslActivo": "true",
      "puerto": "587",
      "clave": "TuPasswordSeguro"
    }
  },

  "DatosIniciales": {
    "urlBase": "https://localhost:44396",
    "servidorDeCorreo": "MiServidorSmtp",
    "host": "imap.tudominio.com",
    "protocolo": "IMAP",
    "miCorreo": "tucuenta@tudominio.com",
    "clienteSecreto": "TuPasswordSeguro"
  }
}
```

> **Nota:** La clave de `ConnectionStrings` debe llamarse exactamente `CadenaDeConexion` (es el valor de `Literal.CadenaDeConexion`). Con otro nombre, como `DefaultConnection`, la aplicación no encuentra la cadena de conexión.

### Descripción de las secciones

| Sección | Propósito |
|---------|-----------|
| `ConnectionStrings` | Cadena de conexión a SQL Server para Entity Framework Core. |
| `ServidorDeCorreo` | Configuración para **envío** de correos. Puedes definir tantos servidores como necesites; cada uno es una subsección con nombre libre. |
| `DatosIniciales` | Configuración para **lectura** de correos (buzón del usuario) y datos de arranque de la aplicación. |

### Sistemas de correo soportados para envío

| Valor de `sistema` | Descripción | Campos requeridos |
|--------------------|-------------|-------------------|
| `SMTP` | Envío vía SMTP + copia a "Enviados" por IMAP (MailKit) | `usuario`, `servidor_smtp`, `servidor_imap`, `puerto_smtp`, `puerto_imap`, `clave` |
| `GRAPH` | Microsoft Graph API (Office 365 / Exchange Online) | `usuario`, `tenantId`, `grantType`, `clientId`, `clientSecret`, `scope` |
| `MAILJET` | Envío vía API de Mailjet | `usuario`, `clientId` (ApiKey), `clientSecret` (ApiSecret) |
| `CON_CREDENCIALES` | SMTP estándar con autenticación | `usuario`, `servidor`, `sslActivo`, `puerto`, `clave` |
| `SIN_CREDENCIALES` | Relay SMTP local sin auth | `usuario`, `servidor` |

### Protocolos de lectura de correo soportados

El campo `protocolo` dentro de `DatosIniciales` indica cómo se lee el buzón:

| Valor | Descripción |
|-------|-------------|
| `IMAP` | Lectura directa por IMAP (usa `host`, `miCorreo` y `clienteSecreto` como password). |
| `Auth2` | OAuth2 de Google Gmail (usa `clienteSecreto` como nombre del archivo JSON de credenciales). |
| `ApiKey` | Gmail vía API Key (usa `clienteSecreto` como API Key). |

## Cómo ejecutar

Resumen de los pasos; el detalle completo (y los problemas frecuentes) está en [Instalación Se](<SistemaDeElementos/Documentación/Manuales/Desarrollo/Instalación Se.md>).

### 1. Clonar los repositorios

SE10 necesita también **VeriFactu**, en la rama `v-2026-10-17`, y en una carpeta concreta porque `ServicioSepa/ServicioXml.csproj` lo
referencia con una ruta relativa:

```powershell
# VeriFactu → C:\Users\<usuario>\Documents\GitHub\VeriFactu
mkdir "$env:USERPROFILE\Documents\GitHub" -Force
cd "$env:USERPROFILE\Documents\GitHub"
git clone https://github.com/jjimenezcf/VeriFactu.git
cd VeriFactu; git checkout v-2026-10-17; git pull

# SE10 → C:\Users\<usuario>\source\repos\Se10
mkdir "$env:USERPROFILE\source\repos" -Force
cd "$env:USERPROFILE\source\repos"
git clone https://github.com/jjimenezcf/Se10.git
```

- Con otra rama de VeriFactu, `ServicioSepa` no compila (errores `CS0234`, `CS1501`, `CS0117`).
- Si VeriFactu está en otra carpeta, cambia la referencia en `ServicioSepa/ServicioXml.csproj` y en
  `SistemaDeElementos/SistemaDeElementos.sln` (sin hacer commit de ese cambio).

### 2. Crear `appsettings.json`

1. Crea `SistemaDeElementos/appsettings.json` con la estructura del apartado [Configuración](#configuración). No está en Git
   (está en `.gitignore`) porque lleva claves.
2. La clave de la cadena de conexión se llama **`CadenaDeConexion`**; con otro nombre la aplicación no la encuentra.
3. En `DatosIniciales:urlBase` pon `https://localhost:44396`, el puerto en que se arranca en el paso 4; se guarda en la variable
   `CFG_UrlBase` y se usa para construir enlaces y redirecciones.
4. `ServidorDeCorreo` no es obligatoria para arrancar, pero sin ella no llegan por correo los avisos de error.
5. `App:CorsOrigins` solo hace falta si un frontend externo (p. ej. el móvil en desarrollo) llama a la API.

### 3. Preparar SQL Server

1. Comprueba qué instancia tienes: `Get-Service MSSQL*` (o `sqllocaldb info` para LocalDB).
2. Ajusta `Server=` en la cadena de conexión: `localhost` (instancia por defecto), `localhost\\SQLEXPRESS`,
   `localhost\\<NOMBRE>` o `(localdb)\\MSSQLLocalDB`. En JSON la barra invertida va doble.
3. **Crea la base de datos vacía** con el mismo nombre que en `Database=`; si no existe, el arranque se para con el error 4060:

   ```sql
   CREATE DATABASE Se10;
   ```

4. Tu usuario de Windows (el de `Trusted_Connection`) debe tener `dbcreator` o `sysadmin`.

No hace falta `dotnet ef database update`: al arrancar, la aplicación aplica las migraciones y carga los datos iniciales.

### 4. Compilar y arrancar

La primera vez, confía en el certificado HTTPS de desarrollo:

```powershell
dotnet dev-certs https --trust
```

Desde la carpeta `SistemaDeElementos`:

```powershell
dotnet restore
dotnet build -c Debug
dotnet run --launch-profile Local
```

- Usa el perfil **`Local`**: el perfil por defecto escucha también en la IP de otro equipo y falla con `SocketException (10049)`.
- Con Visual Studio: abre `SistemaDeElementos/SistemaDeElementos.sln`, deja `SistemaDeElementos` como proyecto de inicio y pulsa F5.
  No arranques a la vez desde Visual Studio y con `dotnet run`: los dos usan el puerto 44396.
- La primera ejecución tarda más (migraciones y datos iniciales). **Si falla, la aplicación borra la base de datos**: vuelve a
  crearla vacía (paso 3) antes de reintentar. El error completo queda en `C:\Temp\Excepciones\<año>\<mes>\<día>\`.

### 5. Abrir la aplicación

1. Cuando la consola muestre `Now listening on: https://localhost:44396`, abre esa dirección en el navegador.
2. Entra con el usuario administrador; en el primer acceso la aplicación pide cambiar la contraseña.
3. No cierres la consola: al cerrarla se detiene la aplicación (para pararla, `Ctrl+C`).
4. Si tras iniciar sesión redirige a otro puerto (`ERR_CONNECTION_REFUSED`), `CFG_UrlBase` no coincide con el puerto en que
   arrancaste: revisa `DatosIniciales:urlBase` (paso 2).

Opcional, para la firma XAdES y la conversión a PDF: copia las librerías Java y descomprime el LibreOffice recortado (apartados 4 y 5.1
del manual de instalación).

## Estructura del repositorio

```
Se10/
├── SistemaDeElementos/          # Proyecto web ASP.NET Core MVC
│   ├── Controllers/             # Controladores por módulo funcional
│   ├── Servicios/               # Servicios de correo, errores, elementos
│   ├── GestoresDeNegocio/       # Lógica de negocio
│   ├── ServicioDeDatos/         # DbContext y repositorios
│   ├── ModeloDeDto/             # Objetos de transferencia
│   ├── Migraciones/             # Migrations de EF Core
│   ├── wwwroot/                 # Assets estáticos y TypeScript
│   └── ...
├── ServicioDeReportes/          # Generación de PDFs (QuestPDF / iText)
├── ProcesadorOcr/             # OCR con Tesseract
├── ServicioSepa/              # XML SEPA
├── ServiciosLexnet/           # Integración LexNet
└── Ayudas/Extensiones/        # Utilidades compartidas
```

## Ayuda en la aplicación (manuales de las vistas)

Cada vista tiene un manual de uso en Markdown que se muestra desde el `?` del pie de página y que la IA usa para contestar a
"¿Cómo se hace...?". Se guardan en [`SistemaDeElementos/wwwroot/ayuda/manuales`](SistemaDeElementos/wwwroot/ayuda/manuales):

| Manual | Contenido |
|--------|-----------|
| [`Crud_1_Mantenimiento.md`](SistemaDeElementos/wwwroot/ayuda/manuales/Crud_1_Mantenimiento.md) | Común a todas las vistas: el grid, los filtros y los menús |
| [`Crud_2_Creacion.md`](SistemaDeElementos/wwwroot/ayuda/manuales/Crud_2_Creacion.md) | Común: la creación de un elemento, plantillas y preguntas a la IA sobre un archivo |
| [`Crud_3_Edicion.md`](SistemaDeElementos/wwwroot/ayuda/manuales/Crud_3_Edicion.md) | Común: la edición, las ampliaciones y el visor de archivos (OCR, resumir y preguntar a la IA) |
| [`Crud_4_Filtro.md`](SistemaDeElementos/wwwroot/ayuda/manuales/Crud_4_Filtro.md) | Común: cómo escribir en los filtros de texto |
| [`Consulta_PorGuid.md`](SistemaDeElementos/wwwroot/ayuda/manuales/Consulta_PorGuid.md) | Páginas de consulta por enlace (guid) que se envían a clientes sin usuario |
| `{módulo}/{controlador}/{vista}.md` | Manual propio de cada vista |

Para saber cómo se organizan y cómo escribirlos, consulta [`LEEME.md`](SistemaDeElementos/wwwroot/ayuda/manuales/LEEME.md).

## Notas adicionales

- El proyecto usa **TypeScript** compilado a `wwwroot/js`. Revisa `tsconfig.json` si modificas los fuentes `.ts`.
- El **bundle de JavaScript** se puede activar con `"UsarBundle": "true"`. En desarrollo se recomienda `false`.
- La **firma digital XAdES** requiere un JRE portable y librerías DSS que no están en Git. Consulta `README_FIRMA_JAVA.md` para generarlas.
- La aplicación inicializa automáticamente la base de datos en el primer arranque si no detecta datos previos.

## Licencia

Proyecto privado – todos los derechos reservados.
