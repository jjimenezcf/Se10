using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

class FalloDeUnificacion : Exception
{
    public FalloDeUnificacion(string mensaje) : base(mensaje) { }
}

// Todo lo que la unificación lee o cambia en el árbol de trabajo
class Proyecto
{
    public const string Snapshot = "ContextoSeModelSnapshot.cs";
    const string NombreDeCadena = "CadenaDeConexion";

    public Proyecto(string raiz) => Raiz = raiz;

    public string Raiz { get; }
    public string DirectorioDeMigraciones => Path.Combine(Raiz, "Migraciones");
    public string Migrations => Path.Combine(DirectorioDeMigraciones, "Migrations");
    public string Startup => Path.Combine(Raiz, "SistemaDeElementos");
    public string Csproj => Path.Combine(Startup, "SistemaDeElementos.csproj");
    public string Appsettings => Path.Combine(Startup, "appsettings.json");
    public string Scripts => Path.Combine(Startup, "Documentación", "ScriptSql", "Unificar Migraciones");
    public string Desplegador => Path.Combine(Startup, "Publicacion", "DespliegueTotal.exe");

    public string Script(string prefijo) =>
        Directory.GetFiles(Scripts, prefijo + "-*.sql").SingleOrDefault()
        ?? throw new FalloDeUnificacion($"No existe el script {prefijo}-*.sql en {Scripts}");

    // Se respeta la codificación de cada fichero: los .sql antiguos están en Latin1 y el resto en UTF-8 con o sin BOM
    public static (string texto, Encoding codificacion) LeerTexto(string ruta)
    {
        byte[] bytes = File.ReadAllBytes(ruta);
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            return (Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3), new UTF8Encoding(true));
        try
        {
            var utf8 = new UTF8Encoding(false, throwOnInvalidBytes: true);
            return (utf8.GetString(bytes), utf8);
        }
        catch (DecoderFallbackException)
        {
            return (Encoding.Latin1.GetString(bytes), Encoding.Latin1);
        }
    }

    public string CadenaDeConexion()
    {
        var opciones = new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        using JsonDocument json = JsonDocument.Parse(LeerTexto(Appsettings).texto, opciones);
        if (json.RootElement.TryGetProperty("ConnectionStrings", out JsonElement cadenas) && cadenas.TryGetProperty(NombreDeCadena, out JsonElement cadena))
            return cadena.GetString();
        throw new FalloDeUnificacion($"No se encuentra ConnectionStrings:{NombreDeCadena} en {Appsettings}");
    }

    public string BdDelAppsettings() => new SqlConnectionStringBuilder(CadenaDeConexion()).InitialCatalog;

    // Solo cambia el nombre de la BD en la línea activa de la cadena de conexión; las comentadas no se tocan
    public void ApuntarAppsettings(string desde, string hasta)
    {
        var (texto, codificacion) = LeerTexto(Appsettings);
        string[] lineas = texto.Split('\n');
        int[] activas = Enumerable.Range(0, lineas.Length).Where(i => lineas[i].TrimStart().StartsWith($"\"{NombreDeCadena}\"")).ToArray();
        if (activas.Length != 1)
            throw new FalloDeUnificacion($"En {Appsettings} debe haber una y solo una línea activa \"{NombreDeCadena}\" (hay {activas.Length}).");

        var patron = new Regex($@"((?:Database|Initial Catalog)\s*=\s*){Regex.Escape(desde)}(?=\s*[;""])", RegexOptions.IgnoreCase);
        if (!patron.IsMatch(lineas[activas[0]]))
            throw new FalloDeUnificacion($"La cadena de conexión activa no apunta a {desde}.");

        lineas[activas[0]] = patron.Replace(lineas[activas[0]], "${1}" + hasta);
        File.WriteAllText(Appsettings, string.Join('\n', lineas), codificacion);

        if (!BdDelAppsettings().Equals(hasta, StringComparison.OrdinalIgnoreCase))
            throw new FalloDeUnificacion($"Tras modificar el appsettings no apunta a {hasta}: revísalo a mano.");
    }

    // Los .cs de las migraciones y el snapshot; los .txt de las regiones y los ficheros antiguos excluidos del csproj no cuentan
    public static List<string> FicherosDeMigraciones(string directorio) =>
        Directory.GetFiles(directorio, "*.cs")
            .Where(f => Path.GetFileName(f) == Snapshot || Regex.IsMatch(Path.GetFileName(f), @"^\d{14}_"))
            .OrderBy(f => f, StringComparer.Ordinal)
            .ToList();

    public static List<string> MigracionesEn(string directorio) =>
        FicherosDeMigraciones(directorio)
            .Where(f => f.EndsWith(".Designer.cs"))
            .Select(f => Regex.Match(File.ReadAllText(f), @"\[Migration\(""([^""]+)""\)\]"))
            .Where(m => m.Success)
            .Select(m => m.Groups[1].Value)
            .OrderBy(id => id, StringComparer.Ordinal)
            .ToList();

    public List<string> Migraciones() => MigracionesEn(Migrations);

    public (string id, string version) MigracionInicial()
    {
        List<string> migraciones = Migraciones();
        string id = migraciones.FirstOrDefault();
        if (id == null || !id.EndsWith("_InitialCreate"))
            throw new FalloDeUnificacion($"La primera migración del proyecto no es una InitialCreate: {id ?? "no hay ninguna"}");
        Match version = Regex.Match(File.ReadAllText(Path.Combine(Migrations, id + ".Designer.cs")), @"HasAnnotation\(""ProductVersion"",\s*""([^""]+)""\)");
        if (!version.Success)
            throw new FalloDeUnificacion($"No se encuentra el ProductVersion en {id}.Designer.cs");
        return (id, version.Groups[1].Value);
    }

    public string BloqueDeRegion(int numero)
    {
        string ruta = Path.Combine(Migrations, $"Región {numero}.txt");
        if (!File.Exists(ruta))
            throw new FalloDeUnificacion($"No existe {ruta}");

        List<string> lineas = Lineas(LeerTexto(ruta).texto);
        int inicio = lineas.FindIndex(l => l.Trim() == $"#region region a incluir {numero}");
        int fin = inicio < 0 ? -1 : lineas.FindIndex(inicio, l => l.Trim() == "#endregion");
        if (fin < 0)
            throw new FalloDeUnificacion($"En {ruta} no está completo el bloque '#region region a incluir {numero}' ... '#endregion'");
        return string.Join("\n", lineas.GetRange(inicio, fin - inicio + 1));
    }

    // Funciones, vistas, procedimientos... que alguna migración crea con SQL y no están en las regiones: se perderían al unificar
    public List<string> ObjetosSqlSinRegion()
    {
        const string objeto = @"\s+(?:FUNCTION|VIEW|PROCEDURE|PROC|TRIGGER|SEQUENCE|TYPE|SYNONYM)\s+(\[?\w+\]?\s*\.\s*\[?\w+\]?|\[?\w+\]?)";
        static IEnumerable<string> Buscar(string texto, string verbo) =>
            Regex.Matches(texto, verbo + objeto, RegexOptions.IgnoreCase)
                .Select(m => Regex.Replace(m.Groups[1].Value, @"[\[\]\s]", "").ToUpperInvariant());

        var codigo = FicherosDeMigraciones(Migrations)
            .Where(f => !f.EndsWith(".Designer.cs") && Path.GetFileName(f) != Snapshot)
            .Select(f => LeerTexto(f).texto)
            // lo que hay en Down deshace la migración: sus DROP no significan que el objeto haya desaparecido
            .Select(t => t.Split("protected override void Down(")[0])
            .ToList();

        var enRegiones = Buscar(BloqueDeRegion(1) + "\n" + BloqueDeRegion(2), @"CREATE(?:\s+OR\s+ALTER)?").ToHashSet();
        var borrados = codigo.SelectMany(t => Buscar(t, @"DROP")).ToHashSet();
        return codigo.SelectMany(t => Buscar(t, @"CREATE(?:\s+OR\s+ALTER)?"))
            .Distinct()
            .Where(o => !enRegiones.Contains(o) && !borrados.Contains(o))
            .OrderBy(o => o)
            .ToList();
    }

    static List<string> Lineas(string texto) => texto.Replace("\r\n", "\n").Split('\n').ToList();

    // Incluye las dos regiones y comenta la creación y el borrado de MENU_SE, que es una vista
    public static string PrepararMigracionInicial(string codigo, string region1, string region2)
    {
        if (codigo.Contains("#region region a incluir"))
            throw new FalloDeUnificacion("La migración inicial ya tiene las regiones incluidas.");

        List<string> lineas = Lineas(codigo);
        int Buscar(Func<string, bool> condicion, int desde, string que)
        {
            int indice = lineas.FindIndex(desde, l => condicion(l.Trim()));
            return indice >= 0 ? indice : throw new FalloDeUnificacion($"En la migración inicial no se encuentra {que}.");
        }
        int Up() => Buscar(l => l.StartsWith("protected override void Up("), 0, "el método Up");
        int Down() => Buscar(l => l.StartsWith("protected override void Down("), 0, "el método Down");

        void ComentarSentencia(string sentencia, Func<string, bool> esElFinal, int desde, int hasta)
        {
            var inicios = Enumerable.Range(desde, hasta - desde)
                .Where(i => lineas[i].Trim() == $"migrationBuilder.{sentencia}(" && lineas[i + 1].Trim() == "name: \"MENU_SE\",")
                .ToList();
            if (inicios.Count != 1)
                throw new FalloDeUnificacion($"Se esperaba un {sentencia} de MENU_SE y hay {inicios.Count}.");

            int inicio = inicios[0];
            int fin = Buscar(esElFinal, inicio, $"el final del {sentencia} de MENU_SE");
            int margen = lineas[inicio].Length - lineas[inicio].TrimStart().Length;
            for (int i = inicio; i <= fin; i++)
                if (lineas[i].Length > margen)
                    lineas[i] = lineas[i][..margen] + "//" + lineas[i][margen..];
        }

        ComentarSentencia("CreateTable", l => l == "});", Up(), Down());
        ComentarSentencia("DropTable", l => l.EndsWith(");"), Down(), lineas.Count - 1);

        if (lineas.Any(l => !l.TrimStart().StartsWith("//") && Regex.IsMatch(l, @"(table|principalTable):\s*""MENU_SE""")))
            throw new FalloDeUnificacion("La migración inicial tiene índices o claves ajenas sobre MENU_SE: revísala a mano.");

        // La región 2 se inserta antes para no desplazar la posición de la 1, que está más arriba
        int indices = Buscar(l => l.StartsWith("migrationBuilder.CreateIndex("), Up(), "el primer CreateIndex");
        if (indices > Down() || lineas.Take(indices).Last(l => l.Trim().Length > 0).Trim() != "});")
            throw new FalloDeUnificacion("El primer CreateIndex no va detrás de la creación de las tablas: revisa la migración a mano.");
        lineas.InsertRange(indices, Lineas(region2).Append(""));

        int tablas = Buscar(l => l.StartsWith("migrationBuilder.CreateTable("), Up(), "el primer CreateTable");
        lineas.InsertRange(tablas, Lineas(region1).Append(""));

        return string.Join("\r\n", lineas);
    }

    public void ModificarMigracionInicial()
    {
        string ruta = Path.Combine(Migrations, MigracionInicial().id + ".cs");
        var (codigo, codificacion) = LeerTexto(ruta);
        File.WriteAllText(ruta, PrepararMigracionInicial(codigo, BloqueDeRegion(1), BloqueDeRegion(2)), codificacion);
    }

    // Deja en los scripts 04 y 05 la migración inicial nueva
    public void ActualizarScripts(string id, string version)
    {
        void Sustituir(string ruta, string patron, string valor)
        {
            var (texto, codificacion) = LeerTexto(ruta);
            var expresion = new Regex(patron, RegexOptions.IgnoreCase);
            if (expresion.Matches(texto).Count != 1)
                throw new FalloDeUnificacion($"No se ha podido actualizar {Path.GetFileName(ruta)}: no tiene el formato esperado.");
            File.WriteAllText(ruta, expresion.Replace(texto, "${1}" + valor + "${2}"), codificacion);
        }

        Sustituir(Script("04"), @"(VALUES\s*\(\s*')[^']*_InitialCreate(')", id);
        Sustituir(Script("04"), @"(_InitialCreate'\s*,\s*')[^']*(')", version);
        Sustituir(Script("05"), @"(@MigracionInicial\s+NVARCHAR\(150\)\s*=\s*')[^']*(')", id);
        Sustituir(Script("05"), @"(@VersionEf\s+NVARCHAR\(150\)\s*=\s*')[^']*(')", version);
    }

    // Copia de las migraciones y de los scripts que la unificación modifica, para poder deshacer
    public void GuardarCopia(string destino)
    {
        string migraciones = Directory.CreateDirectory(Path.Combine(destino, "Migrations")).FullName;
        foreach (string fichero in FicherosDeMigraciones(Migrations))
            File.Copy(fichero, Path.Combine(migraciones, Path.GetFileName(fichero)), overwrite: true);
        string scripts = Directory.CreateDirectory(Path.Combine(destino, "Scripts")).FullName;
        foreach (string fichero in new[] { Script("04"), Script("05") })
            File.Copy(fichero, Path.Combine(scripts, Path.GetFileName(fichero)), overwrite: true);
    }

    public void BorrarMigraciones()
    {
        foreach (string fichero in FicherosDeMigraciones(Migrations))
            File.Delete(fichero);
    }

    public void RestaurarCopia(string origen)
    {
        string migraciones = Path.Combine(origen, "Migrations");
        List<string> anteriores = MigracionesEn(migraciones);
        if (anteriores.Count == 0)
            throw new FalloDeUnificacion($"La copia de {migraciones} está vacía: no se restaura nada.");

        // Solo se descarta lo que la propia unificación ha podido generar
        var ajenas = Migraciones().Where(m => !anteriores.Contains(m) && !m.EndsWith("_InitialCreate")).ToList();
        if (ajenas.Count > 0)
            throw new FalloDeUnificacion($"Hay migraciones creadas después de la copia ({string.Join(", ", ajenas)}): restaura a mano desde {origen}");

        BorrarMigraciones();
        foreach (string fichero in Directory.GetFiles(migraciones))
            File.Copy(fichero, Path.Combine(Migrations, Path.GetFileName(fichero)));
        foreach (string fichero in Directory.GetFiles(Path.Combine(origen, "Scripts")))
            File.Copy(fichero, Path.Combine(Scripts, Path.GetFileName(fichero)), overwrite: true);
    }
}
