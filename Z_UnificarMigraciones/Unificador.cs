using System.Diagnostics;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;

enum Paso { Validar, CopiaDeSeguridad, Regenerar, ProbarBdNueva, ProbarEnLocalhost, PararProduccion, AplicarMigraciones, UnificarHistorial, Arrancar }

// Lo que hay que recordar entre ejecuciones para poder reanudar una unificación
class Estado
{
    public Paso? UltimoCompletado { get; set; }
    public string Carpeta { get; set; }
    public List<string> MigracionesAnteriores { get; set; }
    public string CopiaDeLaBd { get; set; }
    public string CopiaDelProyecto { get; set; }
    public string MigracionInicial { get; set; }
    // ejecutable con las migraciones anteriores, para aplicarlas cuando ya no están en el proyecto
    public string Migrador { get; set; }
    public bool BdNuevaCreada { get; set; }
    public bool AppsettingsCambiado { get; set; }
    public bool ProduccionParada { get; set; }
    public bool HistorialModificado { get; set; }
}

// Automatiza 'Documentación\ScriptSql\Unificar Migraciones\00-Unificar migraciones.txt'
static class Unificador
{
    const string BdDeTest = "SE_TEST";
    const string BdDeRespaldo = "SE_TEST_BACK";
    // No empieza por SE_ ni AB_ para que los scripts 01, 02 y 05 no la incluyan
    const string BdNueva = "ZZ_UNIFICACION_NUEVA";
    const string Vswhere = @"C:\Program Files (x86)\Microsoft Visual Studio\Installer\vswhere.exe";

    internal static string DirectorioDelRepositorio = @"C:\Users\jjimenez\source\repos\Se10";
    internal static string DirectorioDeTrabajo = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Z_UnificarMigraciones");
    // null si no hay consola desde la que confirmar
    internal static Func<string> LeerRespuesta = () => Console.IsInputRedirected ? null : Console.ReadLine() ?? "";

    static readonly object Cerrojo = new();
    static StreamWriter _log;
    static Proyecto _proyecto;
    static Estado _estado;

    static string RutaDelEstado => Path.Combine(DirectorioDeTrabajo, "estado.json");
    static BaseDeDatos Bd => new(_proyecto.CadenaDeConexion(), Escribir);

    public static int Ejecutar(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

        int codigo = Unificar(args);

        // Si se lanza con doble clic, que la ventana no se cierre sin ver el resultado
        if (!Console.IsInputRedirected)
        {
            Console.WriteLine("Presiona una tecla para salir...");
            Console.ReadKey();
        }
        return codigo;
    }

    internal static int Unificar(string[] args)
    {
        bool soloComprobar = false, deshacer = false, nueva = false;
        Paso? desde = null;
        Paso hasta = Paso.Arrancar;
        try
        {
            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i].ToLowerInvariant())
                {
                    case "--comprobar": soloComprobar = true; break;
                    case "--deshacer": deshacer = true; break;
                    case "--nueva": nueva = true; break;
                    case "--desde": desde = LeerPaso(args, ++i); break;
                    case "--hasta": hasta = LeerPaso(args, ++i); break;
                    default: throw new ArgumentException($"Opción desconocida: {args[i]}");
                }
            }
        }
        catch (ArgumentException e)
        {
            Console.WriteLine(e.Message);
            MostrarAyuda();
            return 2;
        }

        _proyecto = new Proyecto(DirectorioDelRepositorio);
        Directory.CreateDirectory(DirectorioDeTrabajo);
        string rutaDelLog = Path.Combine(DirectorioDeTrabajo, $"UnificarMigraciones_{DateTime.Now:yyyyMMdd_HHmmss}.log");
        using var log = new StreamWriter(rutaDelLog) { AutoFlush = true };
        _log = log;

        Paso? pasoEnCurso = null;
        ConsoleCancelEventHandler alCancelar = (_, _) => RestaurarAppsettings();
        Console.CancelKeyPress += alCancelar;
        try
        {
            _estado = CargarEstado();
            if (soloComprobar)
            {
                Comprobar();
                Escribir("Comprobaciones correctas. No se ha modificado nada.");
                return 0;
            }

            // por si una ejecución anterior se cerró mientras se probaba en localhost
            RestaurarAppsettings();

            if (deshacer)
                return Deshacer();

            if (nueva || _estado.UltimoCompletado == Paso.Arrancar)
            {
                if (_estado.ProduccionParada && _estado.UltimoCompletado != Paso.Arrancar)
                    throw new FalloDeUnificacion("Hay una unificación con producción parada sin terminar: termínala antes de empezar otra.");
                if (_estado.CopiaDelProyecto != null && _estado.UltimoCompletado != Paso.Arrancar)
                    throw new FalloDeUnificacion("La unificación anterior ya ha tocado las migraciones: usa --deshacer antes de empezar otra.");
                _estado = new Estado();
            }

            Paso siguiente = _estado.UltimoCompletado is Paso ultimo ? ultimo + 1 : Paso.Validar;
            Paso inicio = desde ?? siguiente;
            if (inicio > siguiente)
                throw new FalloDeUnificacion($"No se puede empezar en {inicio}: el siguiente paso pendiente es {siguiente}.");
            if (inicio > hasta)
                throw new FalloDeUnificacion($"El paso inicial ({inicio}) es posterior a --hasta {hasta}.");
            if (_estado.HistorialModificado && inicio < Paso.UnificarHistorial)
                throw new FalloDeUnificacion("El historial de las BD ya se ha modificado: no se puede volver atrás de UnificarHistorial.");

            _estado.Carpeta ??= Directory.CreateDirectory(Path.Combine(DirectorioDeTrabajo, $"{DateTime.Now:yyyyMMdd_HHmmss}")).FullName;
            if (_estado.UltimoCompletado != null)
                Escribir($"Se continúa la unificación en curso desde el paso {inicio}. Carpeta: {_estado.Carpeta}");

            var total = Stopwatch.StartNew();
            for (Paso paso = inicio; paso <= hasta; paso++)
            {
                pasoEnCurso = paso;
                Titulo($"{(int)paso + 1}/{Enum.GetValues<Paso>().Length} {paso}");
                // al repetir un paso, los posteriores vuelven a estar pendientes
                _estado.UltimoCompletado = paso == Paso.Validar ? null : paso - 1;
                GuardarEstado();
                var cronometro = Stopwatch.StartNew();
                EjecutarPaso(paso);
                _estado.UltimoCompletado = paso;
                GuardarEstado();
                Escribir($"{paso} correcto en {cronometro.Elapsed:mm\\:ss}");
            }
            pasoEnCurso = null;

            if (hasta == Paso.Arrancar)
            {
                Titulo($"UNIFICACIÓN CORRECTA en {total.Elapsed:hh\\:mm\\:ss}");
                Escribir($"Migración inicial: {_estado.MigracionInicial}");
                Escribir("Pendiente: confirmar en git las migraciones y los scripts 04 y 05.");
            }
            else
                Titulo($"Detenido tras {hasta}. Lanza el programa sin opciones para continuar.");
            Escribir($"Log: {rutaDelLog}");
            return 0;
        }
        catch (Exception e)
        {
            Titulo("UNIFICACIÓN DETENIDA");
            // de un error no previsto interesa también dónde se ha producido
            Escribir(e is FalloDeUnificacion or SqlException or IOException or UnauthorizedAccessException or JsonException ? e.Message : e.ToString());
            Escribir(ConsejoTrasFallo(pasoEnCurso));
            Escribir($"Log: {rutaDelLog}");
            return 1;
        }
        finally
        {
            RestaurarAppsettings();
            Console.CancelKeyPress -= alCancelar;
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

            UnificarMigraciones: sustituye todas las migraciones por una InitialCreate nueva y ajusta el historial de las BD.

              Sin opciones      Empieza, o continúa la unificación en curso; pide confirmación antes de cada acción delicada
              --comprobar       Solo comprueba los requisitos, sin modificar nada (no compila)
              --desde <paso>    Repite desde ese paso (nunca uno posterior al pendiente)
              --hasta <paso>    Termina en ese paso
              --nueva           Olvida una unificación a medias que aún no haya tocado las migraciones
              --deshacer        Recupera las migraciones anteriores (solo si no se ha modificado el historial de las BD)

            Pasos: {string.Join(", ", Enum.GetNames<Paso>())}
            """);
    }

    static string ConsejoTrasFallo(Paso? paso)
    {
        if (_estado?.HistorialModificado == true && paso == Paso.UnificarHistorial)
            return "ATENCIÓN: los sitios están PARADOS y el historial puede haber quedado a medias. No los arranques. " +
                   "Corrige la causa y relanza sin opciones. Para volver atrás, en cada BD afectada: DELETE FROM ENTORNO.__Migraciones; " +
                   "INSERT INTO ENTORNO.__Migraciones SELECT * FROM ENTORNO.__Migraciones_Backup;";
        if (paso == Paso.AplicarMigraciones)
            return "ATENCIÓN: los sitios están PARADOS. Corrige la causa y relanza sin opciones. Si una BD ha quedado mal, restaura su copia " +
                   "'..._antes_de_migrar_...' (la ruta está en el log).";
        if (paso == Paso.Arrancar)
            return "ATENCIÓN: el historial ya está unificado pero los sitios pueden seguir parados. Corrige la causa y relanza sin opciones " +
                   "(o ejecuta DespliegueTotal.exe --desde Desplegar).";
        if (_estado?.ProduccionParada == true)
            return "ATENCIÓN: los sitios pueden estar PARADOS. Corrige la causa y relanza sin opciones.";
        if (_estado?.CopiaDelProyecto != null)
            return "Producción no se ha tocado. Corrige la causa y relanza sin opciones, o recupera las migraciones anteriores con --deshacer.";
        return "No se han modificado las migraciones ni el historial de ninguna BD.";
    }

    static void EjecutarPaso(Paso paso)
    {
        switch (paso)
        {
            case Paso.Validar: Validar(); break;
            case Paso.CopiaDeSeguridad: CopiaDeSeguridad(); break;
            case Paso.Regenerar: Regenerar(); break;
            case Paso.ProbarBdNueva: ProbarBdNueva(); break;
            case Paso.ProbarEnLocalhost: ProbarEnLocalhost(); break;
            case Paso.PararProduccion: PararProduccion(); break;
            case Paso.AplicarMigraciones: AplicarMigraciones(); break;
            case Paso.UnificarHistorial: UnificarHistorial(); break;
            case Paso.Arrancar: Arrancar(); break;
        }
    }

    // ---------------------------------------------------------------- pasos

    static void Comprobar()
    {
        Titulo("Comprobaciones");
        if (_estado.UltimoCompletado is Paso ultimo)
            Escribir($"Hay una unificación en curso: último paso completado {ultimo}. Carpeta: {_estado.Carpeta}");
        if (_estado.CopiaDelProyecto == null || _estado.UltimoCompletado == Paso.Arrancar)
            ComprobarProyectoYBases(_proyecto.Migraciones());
    }

    static SortedDictionary<string, List<string>> ComprobarProyectoYBases(List<string> migraciones)
    {
        ComprobarAppsettings();
        var (rama, cambios) = EstadoDelRepositorio();
        Escribir($"Repositorio: {rama}, {cambios} fichero(s) sin confirmar{(cambios > 0 ? " (conviene confirmarlos antes de unificar)" : "")}");
        Escribir($"Migraciones del proyecto: {migraciones.Count}, la última {migraciones.LastOrDefault()}");
        if (migraciones.Count < 2)
            throw new FalloDeUnificacion("No hay migraciones que unificar.");

        List<string> sinRegion = _proyecto.ObjetosSqlSinRegion();
        if (sinRegion.Count > 0)
            throw new FalloDeUnificacion("Estos objetos se crean en alguna migración y no están en 'Región 1.txt' ni 'Región 2.txt': " + string.Join(", ", sinRegion));
        Escribir("Los objetos SQL de las migraciones están en los ficheros de las regiones");

        Escribir($"Servidor: {Bd.DescripcionDelServidor()}");
        return ComprobarBases(migraciones);
    }

    static void ComprobarAppsettings()
    {
        string bd = _proyecto.BdDelAppsettings();
        if (!bd.Equals(BdDeTest, StringComparison.OrdinalIgnoreCase))
            throw new FalloDeUnificacion($"El appsettings.json apunta a {bd}: debe apuntar a {BdDeTest}.");
        Escribir($"appsettings.json apunta a {BdDeTest}");
    }

    // Equivale a revisar el script 01. Devuelve las migraciones que le faltan a cada BD atrasada
    static SortedDictionary<string, List<string>> ComprobarBases(List<string> migraciones)
    {
        Escribir("Script 01 - última migración aplicada en cada BD:");
        Bd.EjecutarScript(Proyecto.LeerTexto(_proyecto.Script("01")).texto);

        var historiales = Bd.Historiales();
        if (!historiales.ContainsKey(BdDeTest) || historiales[BdDeTest] == null)
            throw new FalloDeUnificacion($"No existe {BdDeTest} o no tiene tabla de migraciones.");

        var pendientes = new SortedDictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        var problemas = new List<string>();
        foreach (var (bd, filas) in historiales)
        {
            // el respaldo se vuelve a restaurar desde test
            if (bd.Equals(BdDeRespaldo, StringComparison.OrdinalIgnoreCase))
                continue;
            if (filas == null)
            {
                Escribir($"AVISO: {bd} no tiene ENTORNO.__Migraciones, no se tocará");
                continue;
            }
            var aplicadas = filas.Select(f => f.MigrationId).ToHashSet();
            var faltan = migraciones.Where(m => !aplicadas.Contains(m)).ToList();
            var sobran = aplicadas.Where(m => !migraciones.Contains(m)).OrderBy(m => m).ToList();
            if (sobran.Count > 0)
                problemas.Add($"{bd}: tiene aplicadas migraciones que no están en el proyecto: {string.Join(", ", sobran)}");
            else if (faltan.Count > 0 && aplicadas.Count == 0)
                problemas.Add($"{bd}: tiene la tabla de migraciones vacía");
            else if (faltan.Count > 0 && aplicadas.Any(m => string.CompareOrdinal(m, faltan[0]) > 0))
                problemas.Add($"{bd}: le falta {faltan[0]} pero tiene aplicadas otras posteriores");
            else if (faltan.Count > 0)
                pendientes[bd] = faltan;
        }
        if (problemas.Count > 0)
            throw new FalloDeUnificacion("Hay BD que no se pueden unificar sin revisarlas:\n  " + string.Join("\n  ", problemas));

        if (pendientes.Count == 0)
            Escribir($"Todas las BD con historial tienen aplicadas las {migraciones.Count} migraciones");
        foreach (var (bd, faltan) in pendientes)
            Escribir($"PENDIENTE: a {bd} le faltan {faltan.Count} migración(es), desde {faltan[0]}");
        return pendientes;
    }

    static void Validar()
    {
        List<string> migraciones = _proyecto.Migraciones();
        _proyecto.BloqueDeRegion(1);
        _proyecto.BloqueDeRegion(2);
        ComprobarProyectoYBases(migraciones);
        Compilar();
        ComprobarModeloSinCambios();
        _estado.MigracionesAnteriores = migraciones;
    }

    static void CopiaDeSeguridad()
    {
        ComprobarAppsettings();
        // la BD de test es la referencia de las comparaciones: tiene que estar al día antes de copiarla
        List<string> migraciones = _proyecto.Migraciones();
        if (ComprobarBases(migraciones).TryGetValue(BdDeTest, out List<string> faltan))
        {
            Confirmar("MIGRAR", $"A {BdDeTest} le faltan {faltan.Count} migración(es): se va a hacer una copia de seguridad y aplicarlas.");
            CopiarAntesDeMigrar(BdDeTest);
            Compilar();
            Ef("database", "update");
            ComprobarMigrada(BdDeTest, migraciones);
        }
        Escribir($"Copia de seguridad de {BdDeTest}...");
        _estado.CopiaDeLaBd = Bd.CopiaDeSeguridad(BdDeTest, $"{BdDeTest}_unificacion_{DateTime.Now:yyyyMMdd_HHmmss}.bak");
        Escribir($"Copia verificada en el servidor: {_estado.CopiaDeLaBd}");
        CopiarHistoriales();
    }

    static void CopiarHistoriales()
    {
        Escribir("Script 02 - copia de la tabla de migraciones:");
        Bd.EjecutarScript(Proyecto.LeerTexto(_proyecto.Script("02")).texto);

        var copias = Bd.Historiales("__Migraciones_Backup");
        var mal = Bd.Historiales().Where(h => h.Value != null && (copias[h.Key] == null || !copias[h.Key].SequenceEqual(h.Value))).Select(h => h.Key).ToList();
        if (mal.Count > 0)
            throw new FalloDeUnificacion("La copia de la tabla de migraciones no coincide en: " + string.Join(", ", mal));
        Escribir("Copia de las tablas de migraciones comprobada");
    }

    static void Regenerar()
    {
        // si se repite el paso, primero se recupera lo que había
        if (_estado.CopiaDelProyecto != null)
        {
            _proyecto.RestaurarCopia(_estado.CopiaDelProyecto);
            Escribir("Recuperadas las migraciones anteriores");
        }

        List<string> migraciones = _proyecto.Migraciones();
        if (ComprobarProyectoYBases(migraciones).ContainsKey(BdDeTest))
            throw new FalloDeUnificacion($"A {BdDeTest} le faltan migraciones: repite desde CopiaDeSeguridad.");
        Compilar();
        ComprobarModeloSinCambios();
        _estado.MigracionesAnteriores = migraciones;

        Confirmar("BORRAR", $"Se van a borrar del proyecto las {migraciones.Count} migraciones y se creará una InitialCreate nueva.");
        string copia = Path.Combine(_estado.Carpeta, $"Antes_{DateTime.Now:HHmmss}");
        _proyecto.GuardarCopia(copia);
        _estado.CopiaDelProyecto = copia;
        GuardarEstado();
        Escribir($"Copia de las migraciones en {copia}");

        Escribir("Guardando las migraciones actuales en un ejecutable, para aplicarlas a las BD atrasadas con los sitios parados...");
        _estado.Migrador = Path.Combine(_estado.Carpeta, "MigracionesAnteriores.exe");
        Ef("migrations", "bundle", "--output", _estado.Migrador, "--force");

        _proyecto.BorrarMigraciones();
        // hay que compilar sin migraciones: si no, la nueva se calcularía contra el snapshot antiguo y saldría vacía
        Compilar();
        Escribir("Creando la migración InitialCreate...");
        Ef("migrations", "add", "InitialCreate");
        _proyecto.ModificarMigracionInicial();
        Escribir("Incluidas las dos regiones y comentada la tabla MENU_SE");
        Compilar();
        ComprobarModeloSinCambios();

        var (id, version) = _proyecto.MigracionInicial();
        _proyecto.ActualizarScripts(id, version);
        _estado.MigracionInicial = id;
        Escribir($"Migración inicial {id} (EF {version}); actualizados los scripts 04 y 05");
    }

    static void ProbarBdNueva()
    {
        ComprobarAppsettings();
        ComprobarSoloMigracionNueva();
        Compilar();

        if (Bd.Existe(BdNueva))
        {
            if (!_estado.BdNuevaCreada)
                throw new FalloDeUnificacion($"Ya existe la BD {BdNueva} y no la ha creado esta unificación: revísala y bórrala.");
            Bd.Borrar(BdNueva);
        }
        Escribir($"Creando la BD vacía {BdNueva} solo con la migración inicial...");
        Bd.CrearVacia(BdNueva, BdDeTest);
        _estado.BdNuevaCreada = true;
        GuardarEstado();
        // 'database update' la aplica igual que la aplicación al arrancar. El contexto se crea con la BD del appsettings y
        // --connection lo dirige a la nueva (el script de 'migrations script' no separa bien los lotes de las funciones)
        Ef("database", "update", "--connection", Bd.CadenaPara(BdNueva));
        if (Bd.Historiales(soloLaBd: BdNueva)[BdNueva]?.Count != _proyecto.Migraciones().Count)
            throw new FalloDeUnificacion($"La migración no se ha aplicado en {BdNueva}.");

        Comparar(BdDeTest, BdNueva);

        Bd.Borrar(BdNueva);
        _estado.BdNuevaCreada = false;
        Escribir($"Borrada {BdNueva}");
    }

    static void ProbarEnLocalhost()
    {
        ComprobarAppsettings();
        Confirmar("RESTAURAR", $"Se va a sobrescribir la BD {BdDeRespaldo} con la copia de {BdDeTest} ({_estado.CopiaDeLaBd}).");
        Escribir($"Restaurando {BdDeRespaldo}...");
        Bd.Restaurar(_estado.CopiaDeLaBd, BdDeRespaldo);

        Escribir("Script 04 - indicar la migración inicial:");
        _proyecto.ActualizarScripts(_estado.MigracionInicial, _proyecto.MigracionInicial().version);
        Bd.EjecutarScript(Proyecto.LeerTexto(_proyecto.Script("04")).texto);
        ComprobarRespaldo();

        _estado.AppsettingsCambiado = true;
        GuardarEstado();
        _proyecto.ApuntarAppsettings(BdDeTest, BdDeRespaldo);
        Escribir($"appsettings.json apunta a {BdDeRespaldo}");
        try
        {
            Confirmar("OK", "Ejecuta ahora la aplicación en localhost, comprueba que arranca y funciona, y ciérrala.");
        }
        finally
        {
            RestaurarAppsettings();
        }
        ComprobarRespaldo();
        Comparar(BdDeTest, BdDeRespaldo);
    }

    static void ComprobarRespaldo()
    {
        List<Fila> filas = Bd.Historiales().GetValueOrDefault(BdDeRespaldo);
        if (filas == null || filas.Count != 1 || filas[0].MigrationId != _estado.MigracionInicial)
            throw new FalloDeUnificacion($"El historial de {BdDeRespaldo} no es solo {_estado.MigracionInicial}.");
    }

    static void Comparar(string referencia, string otra)
    {
        Escribir($"Comparando {referencia} con {otra}...");
        List<string> diferencias = Bd.Comparar(referencia, otra);
        if (diferencias.Count == 0)
        {
            Escribir("Sin diferencias");
            return;
        }

        string informe = Path.Combine(_estado.Carpeta, $"Diferencias_{otra}_{DateTime.Now:HHmmss}.txt");
        File.WriteAllLines(informe, diferencias);
        foreach (string diferencia in diferencias.Take(40))
            Escribir("  " + diferencia);
        Escribir($"{diferencias.Count} diferencia(s). Informe completo: {informe}");
        Confirmar("SEGUIR", "Revisa las diferencias. Continúa solo si todas son esperadas.");
    }

    static void PararProduccion()
    {
        ComprobarAppsettings();
        ComprobarSoloMigracionNueva();
        Compilar();
        ComprobarModeloSinCambios();
        if (!File.Exists(_proyecto.Desplegador))
            throw new FalloDeUnificacion($"No existe {_proyecto.Desplegador}");

        Desplegar("--comprobar", "--hasta", "Descomprimir");
        Confirmar("PRODUCCION", "Se va a publicar, copiar el zip y PARAR TODOS LOS SITIOS. Después se aplicarán las migraciones pendientes y se unificará el historial de las BD.");
        _estado.ProduccionParada = true;
        GuardarEstado();
        Desplegar("--si", "--hasta", "Descomprimir");
    }

    static void ComprobarSoloMigracionNueva()
    {
        var (id, _) = _proyecto.MigracionInicial();
        if (id != _estado.MigracionInicial)
            throw new FalloDeUnificacion($"La migración inicial del proyecto ({id}) no es la de esta unificación ({_estado.MigracionInicial}).");
        var posteriores = _proyecto.Migraciones().Skip(1).ToList();
        if (posteriores.Count > 0)
            Escribir($"AVISO: hay migraciones posteriores, que se aplicarán al arrancar: {string.Join(", ", posteriores)}");
    }

    // Con los sitios parados, para que la versión publicada no trabaje contra un esquema que no es el suyo
    static void AplicarMigraciones()
    {
        if (!_estado.ProduccionParada)
            throw new FalloDeUnificacion("Los sitios no se han parado: repite desde PararProduccion.");
        ComprobarAppsettings();
        var pendientes = ComprobarBases(_estado.MigracionesAnteriores);
        if (pendientes.Count == 0)
            return;
        if (!File.Exists(_estado.Migrador))
            throw new FalloDeUnificacion($"No existe el ejecutable de las migraciones anteriores ({_estado.Migrador}).");

        Confirmar("MIGRAR", $"Se va a hacer una copia de seguridad y aplicar las migraciones pendientes a: {string.Join(", ", pendientes.Keys)}");
        foreach (string bd in pendientes.Keys)
        {
            CopiarAntesDeMigrar(bd);
            Escribir($"Aplicando {pendientes[bd].Count} migración(es) a {bd}...");
            var salida = new List<string>();
            int codigo = Lanzar(_estado.Migrador, ["--connection", Bd.CadenaPara(bd)], _proyecto.Startup, linea => { salida.Add(linea); _log.WriteLine(linea); });
            if (codigo != 0)
            {
                foreach (string linea in salida.TakeLast(30))
                    Console.WriteLine(linea);
                throw new FalloDeUnificacion($"No se han podido aplicar las migraciones a {bd} (código {codigo}).");
            }
            ComprobarMigrada(bd, _estado.MigracionesAnteriores);
        }
    }

    static void CopiarAntesDeMigrar(string bd)
    {
        Escribir($"Copia de seguridad de {bd}...");
        Escribir($"Copia verificada en el servidor: {Bd.CopiaDeSeguridad(bd, $"{bd}_antes_de_migrar_{DateTime.Now:yyyyMMdd_HHmmss}.bak")}");
    }

    static void ComprobarMigrada(string bd, List<string> migraciones)
    {
        var aplicadas = Bd.Historiales(soloLaBd: bd)[bd]?.Select(f => f.MigrationId).ToHashSet();
        if (aplicadas == null || !aplicadas.SetEquals(migraciones))
            throw new FalloDeUnificacion($"Tras aplicar las migraciones, el historial de {bd} no es el esperado.");
        Escribir($"{bd} tiene aplicadas las {migraciones.Count} migraciones");
    }

    static void UnificarHistorial()
    {
        if (!_estado.ProduccionParada)
            throw new FalloDeUnificacion("Los sitios no se han parado: repite desde PararProduccion.");
        ComprobarSoloMigracionNueva();
        var nueva = new Fila(_estado.MigracionInicial, _proyecto.MigracionInicial().version);
        _proyecto.ActualizarScripts(nueva.MigrationId, nueva.ProductVersion);

        Escribir("Script 01 - antes de unificar:");
        Bd.EjecutarScript(Proyecto.LeerTexto(_proyecto.Script("01")).texto);

        bool Unificada(List<Fila> filas) => filas.Count == 1 && filas[0] == nueva;
        var historiales = Bd.Historiales().Where(h => h.Value != null).ToList();
        var problemas = historiales
            .Where(h => !Unificada(h.Value))
            .Where(h => !h.Value.Select(f => f.MigrationId).ToHashSet().SetEquals(_estado.MigracionesAnteriores))
            .Select(h => h.Key)
            .ToList();
        if (problemas.Count > 0)
            throw new FalloDeUnificacion("El historial de estas BD no es el que había al empezar, no se puede unificar sin revisarlas: " + string.Join(", ", problemas));

        // Se renueva la copia justo antes del cambio, salvo que ya haya alguna BD unificada: se perdería su copia buena
        if (!historiales.Any(h => !h.Key.Equals(BdDeRespaldo, StringComparison.OrdinalIgnoreCase) && Unificada(h.Value)))
            CopiarHistoriales();

        Confirmar("UNIFICAR", $"Se va a dejar como único historial '{nueva.MigrationId}' ({nueva.ProductVersion}) en: {string.Join(", ", historiales.Select(h => h.Key))}");
        _estado.HistorialModificado = true;
        GuardarEstado();
        Escribir("Script 05 - unificar migraciones:");
        Bd.EjecutarScript(Proyecto.LeerTexto(_proyecto.Script("05")).texto);

        Escribir("Script 01 - después de unificar:");
        Bd.EjecutarScript(Proyecto.LeerTexto(_proyecto.Script("01")).texto);
        var mal = Bd.Historiales().Where(h => h.Value != null && !Unificada(h.Value)).Select(h => h.Key).ToList();
        if (mal.Count > 0)
            throw new FalloDeUnificacion("No se ha unificado el historial de: " + string.Join(", ", mal));
        Escribir("Todas las BD tienen como único historial la migración inicial");
    }

    static void Arrancar()
    {
        Desplegar("--si", "--desde", "Desplegar");
        _estado.ProduccionParada = false;
    }

    static int Deshacer()
    {
        if (_estado.HistorialModificado)
            throw new FalloDeUnificacion("El historial de las BD ya se ha modificado: no se puede deshacer automáticamente.");
        if (_estado.CopiaDelProyecto == null)
            throw new FalloDeUnificacion("No hay ninguna unificación en curso que haya tocado las migraciones.");

        Confirmar("DESHACER", $"Se van a recuperar las migraciones guardadas en {_estado.CopiaDelProyecto}.");
        _proyecto.RestaurarCopia(_estado.CopiaDelProyecto);
        bool paradaProduccion = _estado.ProduccionParada;
        if (_estado.BdNuevaCreada && Bd.Existe(BdNueva))
            Bd.Borrar(BdNueva);
        _estado = new Estado();
        GuardarEstado();
        Escribir("Migraciones y scripts 04 y 05 recuperados.");
        if (paradaProduccion)
            Escribir("ATENCIÓN: los sitios pueden estar parados. Publica con DespliegueTotal.exe el código ya recuperado " +
                     "(las BD pueden tener ya aplicadas las migraciones que les faltaban).");
        return 0;
    }

    // ---------------------------------------------------------------- estado

    static Estado CargarEstado() =>
        File.Exists(RutaDelEstado) ? JsonSerializer.Deserialize<Estado>(File.ReadAllText(RutaDelEstado)) : new Estado();

    static void GuardarEstado() =>
        File.WriteAllText(RutaDelEstado, JsonSerializer.Serialize(_estado, new JsonSerializerOptions { WriteIndented = true }));

    static void RestaurarAppsettings()
    {
        if (_estado?.AppsettingsCambiado != true)
            return;
        if (_proyecto.BdDelAppsettings().Equals(BdDeRespaldo, StringComparison.OrdinalIgnoreCase))
        {
            _proyecto.ApuntarAppsettings(BdDeRespaldo, BdDeTest);
            Escribir($"appsettings.json vuelve a apuntar a {BdDeTest}");
        }
        _estado.AppsettingsCambiado = false;
        GuardarEstado();
    }

    // ---------------------------------------------------------------- herramientas

    static void Confirmar(string palabra, string explicacion)
    {
        Escribir("");
        Escribir(explicacion);
        Console.Write($"Escribe {palabra} para continuar: ");
        string respuesta = LeerRespuesta() ?? throw new FalloDeUnificacion($"No hay consola para confirmar '{palabra}'.");
        _log.WriteLine($"{DateTime.Now:HH:mm:ss} Respuesta a la confirmación {palabra}: {respuesta}");
        if (respuesta.Trim() != palabra)
            throw new FalloDeUnificacion($"No se ha confirmado ({palabra}).");
    }

    static void Compilar()
    {
        Escribir("Compilando SistemaDeElementos (Release, sin TypeScript)...");
        var salida = new List<string>();
        int codigo = Lanzar("dotnet", ["build", _proyecto.Csproj, "-c", "Release", "-p:TypeScriptCompileBlocked=true", "-v:minimal", "-nologo"],
            _proyecto.Raiz, linea => { salida.Add(linea); _log.WriteLine(linea); });
        if (codigo != 0)
        {
            foreach (string linea in salida.Where(l => l.Contains(": error")).Distinct().Take(20))
                Console.WriteLine(linea);
            throw new FalloDeUnificacion($"La compilación ha fallado (código {codigo}). Si es por falta de memoria, cierra algún Visual Studio.");
        }
    }

    static int LanzarEf(string[] argumentos, Action<string> alEscribir) =>
        Lanzar("dotnet", ["ef", .. argumentos, "--startup-project", _proyecto.Startup, "--configuration", "Release", "--no-build"],
            _proyecto.DirectorioDeMigraciones, alEscribir, variables: [("DOTNET_ROLL_FORWARD", "LatestMajor"), ("TypeScriptCompileBlocked", "true")]);

    static void Ef(params string[] argumentos)
    {
        // la salida incluye toda la traza de EF: a la consola solo va si falla
        var salida = new List<string>();
        int codigo = LanzarEf(argumentos, linea => { salida.Add(linea); _log.WriteLine(linea); });
        if (codigo != 0)
        {
            foreach (string linea in salida.TakeLast(30))
                Console.WriteLine(linea);
            // solo el comando: entre los argumentos puede ir una cadena de conexión
            throw new FalloDeUnificacion($"'dotnet ef {string.Join(' ', argumentos.Take(2))}' ha fallado (código {codigo}).");
        }
    }

    // Si el modelo tuviera cambios sin migración, la InitialCreate los incluiría pero las BD no los tienen
    static void ComprobarModeloSinCambios()
    {
        Ef("migrations", "has-pending-model-changes");
        Escribir("El modelo no tiene cambios pendientes de migración");
    }

    static void Desplegar(params string[] argumentos)
    {
        Escribir($"DespliegueTotal.exe {string.Join(' ', argumentos)}");
        int codigo = Lanzar(_proyecto.Desplegador, argumentos, _proyecto.Raiz, Escribir, Encoding.UTF8);
        if (codigo != 0)
            throw new FalloDeUnificacion($"DespliegueTotal.exe ha terminado con código {codigo}.");
    }

    static (string rama, int cambios) EstadoDelRepositorio()
    {
        var rama = new List<string>();
        var cambios = new List<string>();
        Lanzar("git", ["rev-parse", "--abbrev-ref", "HEAD"], _proyecto.Raiz, rama.Add);
        Lanzar("git", ["status", "--porcelain"], _proyecto.Raiz, cambios.Add);
        return (rama.FirstOrDefault() ?? "?", cambios.Count);
    }

    static int Lanzar(string programa, string[] argumentos, string directorio, Action<string> alEscribir, Encoding codificacion = null,
        params (string nombre, string valor)[] variables)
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
        foreach (var (nombre, valor) in variables)
            inicio.Environment[nombre] = valor;

        using Process proceso = Process.Start(inicio);
        proceso.StandardInput.Close();

        DataReceivedEventHandler receptor = (_, e) =>
        {
            if (e.Data == null)
                return;
            lock (Cerrojo)
                alEscribir(e.Data);
        };
        proceso.OutputDataReceived += receptor;
        proceso.ErrorDataReceived += receptor;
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
        _log?.WriteLine($"{DateTime.Now:HH:mm:ss} {linea}");
    }
}
