using System.Diagnostics;
using System.Globalization;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

enum Paso { Publicar, Empaquetar, Copiar, Descomprimir, Desplegar }

// Lo único que distingue a un despliegue de otro: los scripts del servidor que ejecuta
// ZipYaDescomprimido: el zip ya está descomprimido en Se (lo dejó un despliegue anterior, p. ej. el de test) y solo se
// ejecutan los dos últimos pasos; SitioProbado es el sitio cuyo SistemaDeElementos.dll debe ser idéntico al de Se
record Destino(string Nombre, string Alcance, string ScriptDescomprimir, string ScriptDesplegar,
    bool ZipYaDescomprimido = false, string SitioProbado = null);

class FalloDeDespliegue : Exception
{
    public FalloDeDespliegue(string mensaje) : base(mensaje) { }
}

// Compartido por Z_DespliegueTotal, Z_DesplieguePreproductivo y Z_DespliegueTrasProbar
static class Desplegador
{
    const string Servidor = "flow0.secify.support";
    const string DirectorioDelRepositorio = @"C:\Users\jjimenez\source\repos\Se10";
    const string DirectorioDePublicacion = @"C:\Prepublicacion";
    const string DirectorioRemoto = @"C:\Prepublicacion";
    const string NombreDelZip = "publicacion.zip";
    // Junto al zip del servidor: de qué código se generó y su SHA256, para no volver a publicarlo si ya está subido
    const string NombreDeLaHuella = "publicacion.zip.huella";
    const string PerfilDePublicacion = "Secify";
    const string Vswhere = @"C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe";
    const string MarcaDeSalida = "##SALIDA##";
    const int GigasLibresMinimos = 5;
    const int ReintentosDeLaCopia = 3;
    const int SegundosParaQueParen = 120;

    // Fragmentos remotos: los sitios, grupos y directorios se leen del script de despliegue para no mantener aquí otra lista de clientes
    static string LeerSitiosDelScript => $$"""
        $fallos = 0
        $script = [IO.File]::ReadAllText('{{DirectorioRemoto}}\{{_destino.ScriptDesplegar}}')
        $directorios = @([regex]::Matches($script, '(?im)^set DIR\d+=(.+?)\s*$') | ForEach-Object { $_.Groups[1].Value.TrimEnd('\') })
        $sitios = @([regex]::Matches($script, '(?i)Start-WebSite\s+([^\s"]+)') | ForEach-Object { $_.Groups[1].Value })
        $grupos = @([regex]::Matches($script, '(?i)Start-WebAppPool\s+-Name\s+([^\s"]+)') | ForEach-Object { $_.Groups[1].Value })
        if (-not $directorios -or -not $sitios -or -not $grupos) { 'FALLO: no se han podido leer los sitios del script de despliegue'; $fallos++ }
        """;

    // Cuenta en $fallos los directorios con algún fichero que no es igual al de Se
    static string CompararDirectorios => $$"""
        $origen = '{{DirectorioRemoto}}\Se'
        $ficheros = @(Get-ChildItem -LiteralPath $origen -Recurse -File)
        if ($ficheros.Count -eq 0) { "FALLO: $origen está vacío"; $fallos++ }
        foreach ($directorio in $directorios) {
            $distintos = 0; $ejemplo = $null
            foreach ($fichero in $ficheros) {
                $copia = [IO.FileInfo](Join-Path $directorio $fichero.FullName.Substring($origen.Length + 1))
                if (-not $copia.Exists -or $copia.Length -ne $fichero.Length -or $copia.LastWriteTimeUtc -ne $fichero.LastWriteTimeUtc) {
                    $distintos++
                    if (-not $ejemplo) { $ejemplo = $copia.FullName }
                }
            }
            if ($distintos -gt 0) { "FALLO: $directorio tiene $distintos fichero(s) sin actualizar, por ejemplo $ejemplo"; $fallos++ }
            else { "OK $directorio ($($ficheros.Count) ficheros)" }
        }
        """;

    static readonly string Proyecto = $@"{DirectorioDelRepositorio}\SistemaDeElementos\SistemaDeElementos.csproj";
    static readonly string ProyectoDelEmpaquetador = $@"{DirectorioDelRepositorio}\Z_EmpaquetarPublicacion\Z_EmpaquetarSitioWeb.csproj";
    static readonly string Empaquetador = $@"{DirectorioDelRepositorio}\Z_EmpaquetarPublicacion\bin\Release\net10.0\win-x86\Z_EmpaquetarSitioWeb.exe";
    static readonly string ZipLocal = $@"{DirectorioDePublicacion}\{NombreDelZip}";
    static readonly string DirectorioCompartido = $@"\\{Servidor}\c$\{DirectorioRemoto.Substring(3)}";

    static readonly object Cerrojo = new();
    static StreamWriter _log;
    static Destino _destino;
    static string _huellaDelCodigo;

    public static int Ejecutar(string[] args, Destino destino)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        _destino = destino;

        int codigo = Desplegar(args);

        // Si se lanza con doble clic, que la ventana no se cierre sin ver el resultado
        if (!Console.IsInputRedirected)
        {
            Console.WriteLine("Presiona una tecla para salir...");
            Console.ReadKey();
        }
        return codigo;
    }

    static int Desplegar(string[] args)
    {
        bool soloComprobar = false, soloVerificar = false, sinConfirmar = false, forzar = false;
        Paso desde = _destino.ZipYaDescomprimido ? Paso.Descomprimir : Paso.Publicar, hasta = Paso.Desplegar;

        try
        {
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--comprobar": soloComprobar = true; break;
                    case "--verificar": soloVerificar = true; break;
                    case "--si": sinConfirmar = true; break;
                    case "--forzar": forzar = true; break;
                    case "--desde": desde = LeerPaso(args, ++i); break;
                    case "--hasta": hasta = LeerPaso(args, ++i); break;
                    default: throw new ArgumentException($"Opción desconocida: {args[i]}");
                }
            }
            if (desde > hasta)
                throw new ArgumentException($"--desde {desde} es posterior a --hasta {hasta}");
            if (_destino.ZipYaDescomprimido && desde < Paso.Descomprimir)
                throw new ArgumentException($"{_destino.Nombre} parte de un zip ya descomprimido: --desde no puede ser anterior a {Paso.Descomprimir}");
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(e.Message);
            MostrarAyuda();
            return 2;
        }

        string directorioDeLogs = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Z_Despliegue");
        Directory.CreateDirectory(directorioDeLogs);
        string rutaDelLog = Path.Combine(directorioDeLogs, $"{_destino.Nombre}_{DateTime.Now:yyyyMMdd_HHmmss}.log");
        _log = new StreamWriter(rutaDelLog) { AutoFlush = true };

        Paso? pasoEnCurso = null;
        bool desplegado = false;
        try
        {
            if (soloVerificar)
            {
                desplegado = true;
                Verificar();
                Escribir("Verificación correcta.");
                return 0;
            }

            // Si el zip del servidor ya es de este mismo código (p. ej. falló al parar la cola), no se publica, empaqueta ni copia otra vez
            if (desde == Paso.Publicar && !_destino.ZipYaDescomprimido)
            {
                _huellaDelCodigo = HuellaDelCodigo();
                if (!forzar && hasta >= Paso.Descomprimir && ZipSubidoEsDeEsteCodigo())
                {
                    Escribir($"El zip del servidor ya es de este código: se empieza en {Paso.Descomprimir} (usa --forzar para publicarlo de nuevo)");
                    desde = Paso.Descomprimir;
                }
            }

            Comprobar(desde, hasta);
            if (soloComprobar)
            {
                Escribir("Comprobaciones correctas. No se ha modificado nada.");
                return 0;
            }

            if (hasta >= Paso.Descomprimir && !sinConfirmar && !Confirmar())
            {
                Escribir("Cancelado. No se ha modificado nada.");
                return 3;
            }

            Stopwatch total = Stopwatch.StartNew();
            for (Paso paso = desde; paso <= hasta; paso++)
            {
                pasoEnCurso = paso;
                Titulo($"{(int)paso + 1}/5 {paso}");
                Stopwatch cronometro = Stopwatch.StartNew();
                EjecutarPaso(paso);
                Escribir($"{paso} correcto en {cronometro.Elapsed:mm\\:ss}");
            }
            pasoEnCurso = null;

            if (hasta == Paso.Desplegar)
            {
                desplegado = true;
                Titulo("Verificación");
                Verificar();
            }

            Titulo($"{_destino.Nombre} CORRECTO en {total.Elapsed:hh\\:mm\\:ss}");
            Escribir($"Log: {rutaDelLog}");
            return 0;
        }
        catch (Exception e) when (e is FalloDeDespliegue or IOException or UnauthorizedAccessException)
        {
            Titulo($"{_destino.Nombre} FALLIDO");
            Escribir(e.Message);
            Escribir(ConsejoTrasFallo(pasoEnCurso, desplegado));
            Escribir($"Log: {rutaDelLog}");
            return 1;
        }
    }

    static Paso LeerPaso(string[] args, int indice)
    {
        if (indice >= args.Length || !Enum.TryParse(args[indice], ignoreCase: true, out Paso paso) || !Enum.IsDefined(paso))
            throw new ArgumentException($"Paso no válido. Valores: {string.Join(", ", Enum.GetNames<Paso>())}");
        return paso;
    }

    static void MostrarAyuda()
    {
        Console.WriteLine($"""

            {_destino.Nombre}: publica SistemaDeElementos en {Servidor} ({_destino.Alcance}).

              Sin opciones      Ejecuta todos los pasos; pide confirmación antes de tocar el servidor
              --comprobar       Solo comprueba los requisitos, sin modificar nada
              --verificar       Solo verifica lo desplegado en el servidor, sin modificar nada
              --desde <paso>    Empieza en ese paso (para reanudar tras un fallo)
              --hasta <paso>    Termina en ese paso
              --si              No pide confirmación
              --forzar          Publica, empaqueta y copia aunque el zip del servidor ya sea de este código

            Pasos: {string.Join(", ", Enum.GetNames<Paso>())}
            """);
    }

    static string ConsejoTrasFallo(Paso? paso, bool desplegado)
    {
        if (desplegado)
            return "ATENCIÓN: lo desplegado en el servidor no es correcto. Revisa los sitios indicados.";

        switch (paso)
        {
            case Paso.Descomprimir:
                return "ATENCIÓN: las colas pueden haber quedado bloqueadas y los sitios parados. Revisa la salida antes de reintentar. " +
                       $"El zip ya está subido: al relanzar sin opciones se detecta y se empieza en {Paso.Descomprimir} (o usa --desde {Paso.Descomprimir}).";
            case Paso.Desplegar:
                return "ATENCIÓN: los sitios pueden seguir parados. Corrige la causa y reanuda con: --desde Desplegar";
            default:
                return "Los sitios del servidor no se han tocado: siguen funcionando con la versión anterior.";
        }
    }

    static bool Confirmar()
    {
        if (Console.IsInputRedirected)
            throw new FalloDeDespliegue("No hay consola para confirmar. Usa --si para desplegar sin confirmación.");

        Console.WriteLine();
        Console.WriteLine($"Esto parará y actualizará {_destino.Alcance} en {Servidor}.");
        Console.Write("Escribe PUBLICAR para continuar: ");
        return Console.ReadLine()?.Trim() == "PUBLICAR";
    }

    static void EjecutarPaso(Paso paso)
    {
        switch (paso)
        {
            case Paso.Publicar: Publicar(); break;
            case Paso.Empaquetar: Empaquetar(); break;
            case Paso.Copiar: Copiar(); break;
            case Paso.Descomprimir: Descomprimir(); break;
            case Paso.Desplegar: DesplegarSitios(); break;
        }
    }

    // Stop-WebAppPool vuelve antes de que el w3wp termine, y si el xcopy llega a tiempo de encontrar alguna dll todavía cargada no la copia
    // ("Infracción al compartir"). Por eso antes de copiar se espera a que los procesos de los sitios hayan terminado, y si tras la copia
    // queda algún fichero sin actualizar se paran otra vez los servicios y se repite el script de despliegue
    static void DesplegarSitios()
    {
        PararYEsperarALosSitios();
        for (int reintento = 0; ; reintento++)
        {
            EjecutarScriptRemoto(_destino.ScriptDesplegar);
            int sinActualizar = DirectoriosSinActualizar();
            if (sinActualizar == 0)
                return;
            if (reintento == ReintentosDeLaCopia)
                throw new FalloDeDespliegue($"Tras {ReintentosDeLaCopia} reintento(s) sigue habiendo {sinActualizar} directorio(s) sin actualizar.");

            Escribir($"Hay {sinActualizar} directorio(s) sin actualizar (algún fichero bloqueado): se paran otra vez los servicios y se repite la copia " +
                     $"(reintento {reintento + 1} de {ReintentosDeLaCopia})");
            PararYEsperarALosSitios();
        }
    }

    static void PararYEsperarALosSitios()
    {
        EjecutarRemoto($$"""
            {{LeerSitiosDelScript}}
            Import-Module WebAdministration
            foreach ($sitio in $sitios) { if ((Get-WebsiteState -Name $sitio).Value -eq 'Started') { Stop-WebSite -Name $sitio } }
            foreach ($grupo in $grupos) { if ((Get-WebAppPoolState -Name $grupo).Value -eq 'Started') { Stop-WebAppPool -Name $grupo } }

            # quedan vivos: grupos aún no parados, sus w3wp y cualquier proceso que se ejecute desde los directorios de los sitios
            $patrones = @($grupos | ForEach-Object { '-ap "' + [regex]::Escape($_) + '"' })
            function Vivos {
                $procesos = @(Get-CimInstance Win32_Process | Where-Object {
                    $proceso = $_
                    ($proceso.Name -eq 'w3wp.exe' -and @($patrones | Where-Object { $proceso.CommandLine -match $_ }).Count -gt 0) -or
                    ($proceso.ExecutablePath -and @($directorios | Where-Object { $proceso.ExecutablePath.StartsWith($_ + '\', [StringComparison]::OrdinalIgnoreCase) }).Count -gt 0)
                })
                $grupos = @($grupos | Where-Object { (Get-WebAppPoolState -Name $_).Value -ne 'Stopped' })
                $procesos.Count + $grupos.Count
            }

            $limite = (Get-Date).AddSeconds({{SegundosParaQueParen}})
            while (($vivos = Vivos) -gt 0 -and (Get-Date) -lt $limite) { Start-Sleep -Seconds 2 }
            if ($vivos -gt 0) { "AVISO: tras {{SegundosParaQueParen}} s quedan $vivos grupo(s) o proceso(s) de los sitios sin parar: se copia igualmente" }
            else { "Servicios parados y sus procesos terminados" }
            "{{MarcaDeSalida}}0"
            """);
    }

    // Directorios de los sitios con algún fichero distinto de los de Se
    static int DirectoriosSinActualizar() => EjecutarRemoto($$"""
            {{LeerSitiosDelScript}}
            {{CompararDirectorios}}
            "{{MarcaDeSalida}}$fallos"
            """);

    static void Comprobar(Paso desde, Paso hasta)
    {
        Titulo($"Comprobaciones de {_destino.Nombre}");

        // Con el zip ya descomprimido no se publica nada, así que el estado del repositorio no importa
        if (!_destino.ZipYaDescomprimido)
        {
            var (rama, cambios) = EstadoDelRepositorio();
            Escribir($"Repositorio: {rama}, {cambios} fichero(s) sin confirmar{(cambios > 0 ? " (SE PUBLICAN TAL COMO ESTÁN)" : "")}");
        }

        if (desde <= Paso.Publicar && hasta >= Paso.Publicar)
            Escribir($"MSBuild: {BuscarMsBuild()}");
        if (desde == Paso.Copiar && !File.Exists(ZipLocal))
            throw new FalloDeDespliegue($"No existe el zip: {ZipLocal}");

        if (hasta >= Paso.Copiar)
        {
            if (!Directory.Exists(DirectorioCompartido))
                throw new FalloDeDespliegue($"No se puede acceder a {DirectorioCompartido}");
            Escribir($"Acceso a {DirectorioCompartido}: correcto");

            // Lo descomprimido en Se tiene que ser lo que se ha probado: mismo SistemaDeElementos.dll que el del sitio de pruebas
            string comprobacionDeSe = !_destino.ZipYaDescomprimido ? "" : $$"""
                $dll = '{{DirectorioRemoto}}\Se\SistemaDeElementos.dll'
                if (-not (Test-Path -LiteralPath $dll)) { "FALLO: no existe $dll (el zip no está descomprimido)"; $fallos++ }
                else {
                    Import-Module WebAdministration
                    $ruta = [Environment]::ExpandEnvironmentVariables((Get-Website -Name '{{_destino.SitioProbado}}').PhysicalPath)
                    $probada = Join-Path $ruta 'SistemaDeElementos.dll'
                    if (-not (Test-Path -LiteralPath $probada)) { "FALLO: no existe $probada"; $fallos++ }
                    elseif ((Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash -ne (Get-FileHash -LiteralPath $probada -Algorithm SHA256).Hash) {
                        "FALLO: el SistemaDeElementos.dll de Se no es el desplegado en {{_destino.SitioProbado}}: no es lo que has probado"; $fallos++ }
                    else { "OK: Se\SistemaDeElementos.dll es idéntico al de {{_destino.SitioProbado}}" }
                }
                """;

            // Todos los despliegues comparten el zip y la carpeta Se, así que cualquiera en curso impide lanzar otro
            int fallos = EjecutarRemoto($$"""
                $fallos = 0
                $principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
                if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { 'FALLO: el usuario no es administrador del servidor'; $fallos++ }
                foreach ($script in '{{_destino.ScriptDescomprimir}}', '{{_destino.ScriptDesplegar}}') {
                    if (-not (Test-Path -LiteralPath "{{DirectorioRemoto}}\$script")) { "FALLO: no existe $script"; $fallos++ }
                }
                $enCurso = Get-CimInstance Win32_Process -Filter "Name='cmd.exe'" | Where-Object { $_.CommandLine -match '0[123]-(Descomprimir|Parar|Desplegar)|20 - Preproductivo' }
                if ($enCurso) { 'FALLO: hay un despliegue en curso o una ventana de sus scripts abierta en el servidor'; $fallos++ }
                {{comprobacionDeSe}}
                $libres = (Get-PSDrive C).Free / 1GB
                'Disco libre en el servidor: {0:N1} GB' -f $libres
                if ($libres -lt {{GigasLibresMinimos}}) { 'FALLO: poco espacio en disco'; $fallos++ }
                "{{MarcaDeSalida}}$fallos"
                """);
            if (fallos != 0)
                throw new FalloDeDespliegue("El servidor no cumple las comprobaciones.");
        }
    }

    static (string rama, int cambios) EstadoDelRepositorio()
    {
        var rama = new List<string>();
        var cambios = new List<string>();
        Lanzar("git", ["-C", DirectorioDelRepositorio, "rev-parse", "--abbrev-ref", "HEAD"], DirectorioDelRepositorio, rama.Add);
        Lanzar("git", ["-C", DirectorioDelRepositorio, "status", "--porcelain"], DirectorioDelRepositorio, cambios.Add);
        return (rama.FirstOrDefault() ?? "?", cambios.Count);
    }

    static string BuscarMsBuild()
    {
        // No vale dotnet publish: la compilación de TypeScript necesitaría node.exe, que Visual Studio aporta por su cuenta
        var rutas = new List<string>();
        if (File.Exists(Vswhere))
            Lanzar(Vswhere, ["-latest", "-requires", "Microsoft.Component.MSBuild", "-find", @"MSBuild\**\Bin\MSBuild.exe"], DirectorioDelRepositorio, rutas.Add);
        return rutas.FirstOrDefault(File.Exists) ?? throw new FalloDeDespliegue("No se encuentra el MSBuild de Visual Studio.");
    }

    static void Publicar()
    {
        int codigo = Lanzar(BuscarMsBuild(),
            [Proyecto, "/restore", "/p:Configuration=Release", "/p:DeployOnBuild=true", $"/p:PublishProfile={PerfilDePublicacion}", "/v:minimal", "/nologo"],
            DirectorioDelRepositorio, Escribir);
        if (codigo != 0)
            throw new FalloDeDespliegue($"La publicación ha fallado (código {codigo}).");
        if (!File.Exists($@"{DirectorioDePublicacion}\SistemaDeElementos.dll"))
            throw new FalloDeDespliegue($"La publicación no ha dejado SistemaDeElementos.dll en {DirectorioDePublicacion}.");
    }

    static void Empaquetar()
    {
        // Se compila en vez de usar el exe de SistemaDeElementos\Publicacion, que es para el paso a paso manual y espera una tecla
        int codigo = Lanzar("dotnet", ["build", ProyectoDelEmpaquetador, "-c", "Release", "-r", "win-x86", "--no-self-contained", "-v:quiet", "-nologo"],
            DirectorioDelRepositorio, Escribir);
        if (codigo != 0 || !File.Exists(Empaquetador))
            throw new FalloDeDespliegue($"No se ha podido compilar el empaquetador (código {codigo}).");

        DateTime inicio = DateTime.Now;
        int errores = 0;
        codigo = Lanzar(Empaquetador, [], Path.GetDirectoryName(Empaquetador), linea =>
        {
            Escribir(linea);
            if (linea.StartsWith("ERROR"))
                errores++;
        });

        if (codigo != 0 || errores > 0)
            throw new FalloDeDespliegue($"El empaquetado ha fallado (código {codigo}, {errores} error(es)).");
        if (!File.Exists(ZipLocal) || File.GetLastWriteTime(ZipLocal) < inicio)
            throw new FalloDeDespliegue($"El empaquetador no ha generado {ZipLocal}.");

        using ZipArchive zip = ZipFile.OpenRead(ZipLocal);
        if (zip.GetEntry("SistemaDeElementos.dll") == null)
            throw new FalloDeDespliegue("El zip no contiene SistemaDeElementos.dll.");
        Escribir($"Zip: {zip.Entries.Count} ficheros, {new FileInfo(ZipLocal).Length / 1024 / 1024} MB");
    }

    static void Copiar()
    {
        string destino = $@"{DirectorioCompartido}\{NombreDelZip}";
        string temporal = destino + ".subiendo";
        string huella = $@"{DirectorioCompartido}\{NombreDeLaHuella}";

        // mientras se sustituye el zip, la huella anterior ya no lo describe
        File.Delete(huella);

        Escribir($"Copiando a {destino}...");
        File.Copy(ZipLocal, temporal, overwrite: true);

        string hashLocal;
        using (FileStream zip = File.OpenRead(ZipLocal))
            hashLocal = Convert.ToHexString(SHA256.HashData(zip));

        var salida = new List<string>();
        EjecutarRemoto($$"""
            (Get-FileHash -LiteralPath '{{DirectorioRemoto}}\{{NombreDelZip}}.subiendo' -Algorithm SHA256).Hash
            "{{MarcaDeSalida}}0"
            """, salida.Add);

        if (!string.Equals(salida.FirstOrDefault()?.Trim(), hashLocal, StringComparison.OrdinalIgnoreCase))
            throw new FalloDeDespliegue("El zip copiado no coincide con el local (SHA256 distinto).");

        File.Move(temporal, destino, overwrite: true);
        Escribir($"Copia verificada, SHA256 {hashLocal}");

        // Solo se sabe de qué código es el zip si en esta ejecución se ha publicado (no al reanudar desde Empaquetar o Copiar)
        if (_huellaDelCodigo != null)
            File.WriteAllLines(huella, [$"codigo={_huellaDelCodigo}", $"zip={hashLocal}"]);
    }

    // Huella del árbol de trabajo tal como se publica: commit, cambios sin confirmar y ficheros nuevos no ignorados
    static string HuellaDelCodigo()
    {
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        void Anadir(string texto) => sha.AppendData(Encoding.UTF8.GetBytes(texto + "\n"));

        // los avisos de git (p. ej. de fin de línea) salen por la salida de error y no forman parte de la huella
        Action<string> ignorar = _ => { };
        var nuevos = new List<string>();
        int codigo = Lanzar("git", ["-C", DirectorioDelRepositorio, "rev-parse", "HEAD"], DirectorioDelRepositorio, Anadir, alEscribirErrores: ignorar)
                   | Lanzar("git", ["-C", DirectorioDelRepositorio, "diff", "HEAD", "--binary"], DirectorioDelRepositorio, Anadir, alEscribirErrores: ignorar)
                   | Lanzar("git", ["-C", DirectorioDelRepositorio, "ls-files", "--others", "--exclude-standard"], DirectorioDelRepositorio, nuevos.Add, alEscribirErrores: ignorar);
        if (codigo != 0)
            throw new FalloDeDespliegue("No se ha podido calcular la huella del código con git.");

        foreach (string nuevo in nuevos.OrderBy(n => n, StringComparer.Ordinal))
        {
            Anadir(nuevo);
            string ruta = Path.Combine(DirectorioDelRepositorio, nuevo);
            if (File.Exists(ruta))
                sha.AppendData(File.ReadAllBytes(ruta));
        }
        return Convert.ToHexString(sha.GetHashAndReset());
    }

    static bool ZipSubidoEsDeEsteCodigo()
    {
        string huella = $@"{DirectorioCompartido}\{NombreDeLaHuella}";
        if (!File.Exists(huella))
            return false;

        var valores = File.ReadAllLines(huella).Select(l => l.Split('=', 2)).Where(p => p.Length == 2).ToDictionary(p => p[0], p => p[1].Trim());
        if (!valores.TryGetValue("codigo", out string codigo) || codigo != _huellaDelCodigo || !valores.TryGetValue("zip", out string hashDelZip))
            return false;

        // el zip ha de seguir siendo el que describe la huella
        var salida = new List<string>();
        EjecutarRemoto($$"""
            $zip = '{{DirectorioRemoto}}\{{NombreDelZip}}'
            if (Test-Path -LiteralPath $zip) { (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash }
            "{{MarcaDeSalida}}0"
            """, salida.Add);
        return string.Equals(salida.FirstOrDefault()?.Trim(), hashDelZip, StringComparison.OrdinalIgnoreCase);
    }

    static void Descomprimir()
    {
        EjecutarScriptRemoto(_destino.ScriptDescomprimir);
        if (!File.Exists($@"{DirectorioCompartido}\Se\SistemaDeElementos.dll"))
            throw new FalloDeDespliegue(@"Tras ejecutar el script no existe Se\SistemaDeElementos.dll en el servidor.");
    }

    static void EjecutarScriptRemoto(string script)
    {
        // Con la entrada en NUL los pause del script no se quedan esperando
        int codigo = EjecutarRemoto($$"""
            Set-Location '{{DirectorioRemoto}}'
            cmd.exe /d /c 'call "{{DirectorioRemoto}}\{{script}}" < NUL' 2>&1 | ForEach-Object { "$_" }
            "{{MarcaDeSalida}}$LASTEXITCODE"
            """);
        if (codigo != 0)
            throw new FalloDeDespliegue($"'{script}' ha terminado con código {codigo}.");
    }

    static void Verificar()
    {
        // Los sitios y directorios se leen del script de despliegue para no mantener aquí otra lista de clientes
        int fallos = EjecutarRemoto($$"""
            {{LeerSitiosDelScript}}
            {{CompararDirectorios}}

            Import-Module WebAdministration
            foreach ($sitio in $sitios) {
                $estado = (Get-WebsiteState -Name $sitio).Value
                if ($estado -ne 'Started') { "FALLO: el sitio $sitio está $estado"; $fallos++ }
            }
            foreach ($grupo in $grupos) {
                $estado = (Get-WebAppPoolState -Name $grupo).Value
                if ($estado -ne 'Started') { "FALLO: el grupo de aplicaciones $grupo está $estado"; $fallos++ }
            }
            "OK estados revisados: $(@($sitios).Count) sitios y $(@($grupos).Count) grupos de aplicaciones"
            "{{MarcaDeSalida}}$fallos"
            """);
        if (fallos != 0)
            throw new FalloDeDespliegue($"La verificación ha detectado {fallos} problema(s).");
    }

    // El bloque debe terminar escribiendo MarcaDeSalida seguida de un número: si no llega, la conexión o el bloque han fallado
    static int EjecutarRemoto(string bloque, Action<string> alEscribir = null)
    {
        string comando = $$"""
            $ErrorActionPreference = 'Stop'
            $ProgressPreference = 'SilentlyContinue'
            [Console]::OutputEncoding = [Text.Encoding]::UTF8
            Invoke-Command -ComputerName {{Servidor}} -ScriptBlock {
            {{bloque}}
            }
            """;

        int? resultado = null;
        // Con -EncodedCommand PowerShell escribe los errores en CLIXML; así se evitan el problema de las comillas y ese formato
        string base64 = Convert.ToBase64String(Encoding.Unicode.GetBytes(comando));
        Lanzar("powershell.exe",
            ["-NoProfile", "-NonInteractive", "-Command", $"& ([scriptblock]::Create([Text.Encoding]::Unicode.GetString([Convert]::FromBase64String('{base64}'))))"],
            DirectorioDelRepositorio,
            linea =>
            {
                if (linea.StartsWith(MarcaDeSalida))
                    resultado = int.TryParse(linea.AsSpan(MarcaDeSalida.Length), out int valor) ? valor : -1;
                else
                    (alEscribir ?? Escribir)(linea);
            },
            Encoding.UTF8);

        return resultado ?? throw new FalloDeDespliegue($"Se ha perdido la ejecución remota en {Servidor} antes de terminar.");
    }

    // alEscribirErrores: si se indica, la salida de error va ahí y no se mezcla con la normal
    static int Lanzar(string programa, string[] argumentos, string directorio, Action<string> alEscribir, Encoding codificacion = null, Action<string> alEscribirErrores = null)
    {
        codificacion ??= Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
        var inicio = new ProcessStartInfo(programa)
        {
            WorkingDirectory = directorio,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = codificacion,
            StandardErrorEncoding = codificacion,
        };
        foreach (string argumento in argumentos)
            inicio.ArgumentList.Add(argumento);

        using Process proceso = Process.Start(inicio);
        proceso.StandardInput.Close();

        DataReceivedEventHandler Receptor(Action<string> escribir) => (_, e) =>
        {
            if (e.Data == null)
                return;
            lock (Cerrojo)
                escribir(e.Data);
        };
        proceso.OutputDataReceived += Receptor(alEscribir);
        proceso.ErrorDataReceived += Receptor(alEscribirErrores ?? alEscribir);
        proceso.BeginOutputReadLine();
        proceso.BeginErrorReadLine();
        proceso.WaitForExit();
        return proceso.ExitCode;
    }

    static void Titulo(string texto)
    {
        Escribir("");
        Escribir($"=== {texto} ===");
    }

    static void Escribir(string linea)
    {
        Console.WriteLine(linea);
        _log.WriteLine($"{DateTime.Now:HH:mm:ss} {linea}");
    }
}
