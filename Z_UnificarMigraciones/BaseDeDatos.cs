using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

record Fila(string MigrationId, string ProductVersion);

// Operaciones sobre el servidor SQL de la cadena de conexión del appsettings
class BaseDeDatos
{
    readonly string _cadena;
    readonly Action<string> _escribir;

    public BaseDeDatos(string cadena, Action<string> escribir)
    {
        _cadena = cadena;
        _escribir = escribir;
    }

    // sin pooling para no dejar conexiones abiertas contra BD que luego se restauran o se borran
    public string CadenaPara(string bd) => new SqlConnectionStringBuilder(_cadena) { InitialCatalog = bd, Pooling = false }.ConnectionString;

    SqlConnection Abrir(string bd = "master")
    {
        var conexion = new SqlConnection(CadenaPara(bd));
        conexion.InfoMessage += (_, e) =>
        {
            foreach (SqlError mensaje in e.Errors)
                if (mensaje.Number is not (5701 or 5703))
                    _escribir($"  SQL: {mensaje.Message}");
        };
        conexion.Open();
        return conexion;
    }

    static SqlCommand Comando(SqlConnection conexion, string sql, (string nombre, object valor)[] parametros)
    {
        var comando = new SqlCommand(sql, conexion) { CommandTimeout = 0 };
        foreach (var (nombre, valor) in parametros)
            comando.Parameters.AddWithValue(nombre, valor);
        return comando;
    }

    static void Ejecutar(SqlConnection conexion, string sql, params (string, object)[] parametros)
    {
        using SqlCommand comando = Comando(conexion, sql, parametros);
        comando.ExecuteNonQuery();
    }

    static List<object[]> Consultar(SqlConnection conexion, string sql, params (string, object)[] parametros)
    {
        using SqlCommand comando = Comando(conexion, sql, parametros);
        using SqlDataReader lector = comando.ExecuteReader();
        var filas = new List<object[]>();
        while (lector.Read())
        {
            var valores = new object[lector.FieldCount];
            lector.GetValues(valores);
            filas.Add(valores.Select(v => v is DBNull ? null : v).ToArray());
        }
        return filas;
    }

    public string DescripcionDelServidor()
    {
        using SqlConnection conexion = Abrir();
        object[] fila = Consultar(conexion, """
            SELECT @@SERVERNAME, CAST(SERVERPROPERTY('ProductVersion') AS NVARCHAR(50)),
                   ISNULL(IS_SRVROLEMEMBER('sysadmin'), 0), ISNULL(HAS_PERMS_BY_NAME(NULL, NULL, 'CREATE ANY DATABASE'), 0)
            """)[0];
        if ((int)fila[2] != 1 && (int)fila[3] != 1)
            throw new FalloDeUnificacion("El usuario de la cadena de conexión no puede crear ni restaurar bases de datos.");
        return $"{fila[0]} (SQL Server {fila[1]})";
    }

    public bool Existe(string bd)
    {
        using SqlConnection conexion = Abrir();
        return Consultar(conexion, "SELECT 1 FROM sys.databases WHERE name = @bd", ("@bd", bd)).Count > 0;
    }

    // El mismo filtro que usan los scripts 01, 02 y 05. El valor es null si la BD no tiene tabla de migraciones
    public SortedDictionary<string, List<Fila>> Historiales(string tabla = "__Migraciones", string soloLaBd = null)
    {
        using SqlConnection conexion = Abrir();
        var historiales = new SortedDictionary<string, List<Fila>>(StringComparer.OrdinalIgnoreCase);
        var bases = soloLaBd != null ? [soloLaBd] : Consultar(conexion, """
            SELECT name FROM sys.databases
             WHERE state_desc = 'ONLINE' AND (name LIKE 'SE_%' OR name LIKE 'AB_%') AND name NOT IN ('master', 'tempdb', 'model', 'msdb')
            """).Select(f => (string)f[0]).ToList();

        foreach (string bd in bases)
        {
            string nombre = $"[{bd.Replace("]", "]]")}].ENTORNO.[{tabla}]";
            bool existe = Consultar(conexion, "SELECT 1 WHERE OBJECT_ID(@nombre, 'U') IS NOT NULL", ("@nombre", nombre)).Count > 0;
            historiales[bd] = existe
                ? Consultar(conexion, $"SELECT MigrationId, ProductVersion FROM {nombre} ORDER BY MigrationId").Select(f => new Fila((string)f[0], (string)f[1])).ToList()
                : null;
        }
        return historiales;
    }

    // Ejecuta uno de los scripts de la carpeta y muestra sus mensajes y resultados
    public void EjecutarScript(string sql, string bd = "master")
    {
        using SqlConnection conexion = Abrir(bd);
        foreach (string lote in Lotes(sql))
        {
            using SqlCommand comando = Comando(conexion, lote, []);
            using SqlDataReader lector = comando.ExecuteReader();
            do
            {
                if (lector.FieldCount == 0)
                    continue;
                _escribir("  " + string.Join(" | ", Enumerable.Range(0, lector.FieldCount).Select(lector.GetName)));
                while (lector.Read())
                    _escribir("  " + string.Join(" | ", Enumerable.Range(0, lector.FieldCount).Select(i => lector.GetValue(i).ToString())));
            }
            while (lector.NextResult());
        }
    }

    static IEnumerable<string> Lotes(string sql) =>
        Regex.Split(sql, @"^[ \t]*GO[ \t]*\r?$", RegexOptions.Multiline | RegexOptions.IgnoreCase).Where(l => !string.IsNullOrWhiteSpace(l));

    // Devuelve la ruta (en el servidor) de la copia
    public string CopiaDeSeguridad(string bd, string nombreDelFichero)
    {
        using SqlConnection conexion = Abrir();
        string directorio = (string)Consultar(conexion, "SELECT CAST(SERVERPROPERTY('InstanceDefaultBackupPath') AS NVARCHAR(500))")[0][0];
        // sin directorio SQL Server usa el suyo de copias de seguridad
        string ruta = string.IsNullOrEmpty(directorio) ? nombreDelFichero : Path.Combine(directorio, nombreDelFichero);
        Ejecutar(conexion, $"BACKUP DATABASE [{bd}] TO DISK = @ruta WITH COPY_ONLY, INIT, CHECKSUM", ("@ruta", ruta));
        Ejecutar(conexion, "RESTORE VERIFYONLY FROM DISK = @ruta WITH CHECKSUM", ("@ruta", ruta));
        return ruta;
    }

    public void Restaurar(string copia, string destino)
    {
        using SqlConnection conexion = Abrir();

        // si la BD de destino existe se reutilizan sus ficheros; nunca los de la BD de origen
        var actuales = Consultar(conexion, "SELECT type_desc, physical_name FROM sys.master_files WHERE database_id = DB_ID(@bd) ORDER BY file_id", ("@bd", destino))
            .Select(f => (tipo: (string)f[0] == "LOG" ? "L" : "D", ruta: (string)f[1]))
            .ToList();
        object[] directorios = Consultar(conexion, "SELECT CAST(SERVERPROPERTY('InstanceDefaultDataPath') AS NVARCHAR(500)), CAST(SERVERPROPERTY('InstanceDefaultLogPath') AS NVARCHAR(500))")[0];

        var ficheros = new List<(string logico, string tipo)>();
        using (SqlCommand comando = Comando(conexion, "RESTORE FILELISTONLY FROM DISK = @ruta", [("@ruta", copia)]))
        using (SqlDataReader lector = comando.ExecuteReader())
            while (lector.Read())
                ficheros.Add(((string)lector["LogicalName"], (string)lector["Type"]));

        var parametros = new List<(string, object)> { ("@ruta", copia) };
        var movimientos = new List<string>();
        for (int i = 0; i < ficheros.Count; i++)
        {
            var (logico, tipo) = ficheros[i];
            bool esLog = tipo == "L";
            int orden = ficheros.Take(i).Count(f => (f.tipo == "L") == esLog);
            var existentes = actuales.Where(f => (f.tipo == "L") == esLog).ToList();
            string fisico;
            if (orden < existentes.Count)
                fisico = existentes[orden].ruta;
            else
            {
                string directorio = (string)directorios[esLog ? 1 : 0]
                    ?? throw new FalloDeUnificacion("El servidor no indica sus directorios de datos: restaura la copia a mano.");
                fisico = Path.Combine(directorio, $"{destino}{(orden > 0 ? "_" + orden : "")}{(esLog ? "_log.ldf" : i == 0 ? ".mdf" : ".ndf")}");
            }
            movimientos.Add($"MOVE @logico{i} TO @fisico{i}");
            parametros.Add(($"@logico{i}", logico));
            parametros.Add(($"@fisico{i}", fisico));
        }

        bool existia = actuales.Count > 0;
        if (existia)
            Ejecutar(conexion, $"ALTER DATABASE [{destino}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE");
        try
        {
            Ejecutar(conexion, $"RESTORE DATABASE [{destino}] FROM DISK = @ruta WITH REPLACE, RECOVERY, {string.Join(", ", movimientos)}", parametros.ToArray());
        }
        finally
        {
            if (Consultar(conexion, "SELECT 1 FROM sys.databases WHERE name = @bd AND state_desc = 'ONLINE'", ("@bd", destino)).Count > 0)
                Ejecutar(conexion, $"ALTER DATABASE [{destino}] SET MULTI_USER");
        }
    }

    public void CrearVacia(string bd, string conLaIntercalacionDe)
    {
        // se lee desde la propia BD: sys.databases la da nula si está cerrada por AUTO_CLOSE
        string intercalacion;
        using (SqlConnection origen = Abrir(conLaIntercalacionDe))
            intercalacion = (string)Consultar(origen, "SELECT CAST(DATABASEPROPERTYEX(DB_NAME(), 'Collation') AS NVARCHAR(128))")[0][0];
        if (intercalacion == null || !Regex.IsMatch(intercalacion, @"^\w+$"))
            throw new FalloDeUnificacion($"No se ha podido leer la intercalación de {conLaIntercalacionDe}: {intercalacion}");

        using SqlConnection conexion = Abrir();
        Ejecutar(conexion, $"CREATE DATABASE [{bd}] COLLATE {intercalacion}");
    }

    public void Borrar(string bd)
    {
        using SqlConnection conexion = Abrir();
        Ejecutar(conexion, $"ALTER DATABASE [{bd}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE");
        Ejecutar(conexion, $"DROP DATABASE [{bd}]");
    }

    const string ConsultaDelEsquema = """
        WITH tablas AS (
            SELECT t.object_id, s.name + '.' + t.name AS nombre
              FROM sys.tables t JOIN sys.schemas s ON s.schema_id = t.schema_id
             WHERE t.is_ms_shipped = 0 AND t.name NOT IN ('__Migraciones_Backup', 'sysdiagrams')
        )
        SELECT CAST('Tabla ' + nombre AS NVARCHAR(500)) AS clave, CAST(N'' AS NVARCHAR(MAX)) AS detalle FROM tablas
        UNION ALL
        SELECT 'Columna ' + t.nombre + '.' + c.name,
               CAST(ty.name AS NVARCHAR(MAX)) + CONCAT(' (', c.max_length, ',', c.precision, ',', c.scale, ')')
               + CASE WHEN c.is_nullable = 1 THEN ' null' ELSE ' not null' END
               + CASE WHEN c.is_identity = 1 THEN ' identity' ELSE '' END
               + ISNULL(' calculada ' + cc.definition + CASE WHEN cc.is_persisted = 1 THEN ' persisted' ELSE '' END, '')
               + ISNULL(' default ' + dc.definition, '')
          FROM tablas t
          JOIN sys.columns c ON c.object_id = t.object_id
          JOIN sys.types ty ON ty.user_type_id = c.user_type_id
          LEFT JOIN sys.computed_columns cc ON cc.object_id = c.object_id AND cc.column_id = c.column_id
          LEFT JOIN sys.default_constraints dc ON dc.parent_object_id = c.object_id AND dc.parent_column_id = c.column_id
        UNION ALL
        SELECT 'Índice ' + t.nombre + '.' + i.name,
               CASE WHEN i.is_primary_key = 1 THEN 'PK ' ELSE '' END + CASE WHEN i.is_unique = 1 THEN 'único ' ELSE '' END
               + CAST(i.type_desc COLLATE DATABASE_DEFAULT AS NVARCHAR(MAX)) + ' (' + ISNULL(claves.columnas, '') + ')'
               + ISNULL(' incluye (' + incluidas.columnas + ')', '') + ISNULL(' donde ' + i.filter_definition, '')
          FROM tablas t
          JOIN sys.indexes i ON i.object_id = t.object_id AND i.type > 0 AND i.is_hypothetical = 0
         OUTER APPLY (SELECT STRING_AGG(CAST(c.name AS NVARCHAR(MAX)) + CASE WHEN ic.is_descending_key = 1 THEN ' desc' ELSE '' END, ',')
                             WITHIN GROUP (ORDER BY ic.key_ordinal) AS columnas
                        FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                       WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 0) claves
         OUTER APPLY (SELECT STRING_AGG(CAST(c.name AS NVARCHAR(MAX)), ',') WITHIN GROUP (ORDER BY c.name) AS columnas
                        FROM sys.index_columns ic JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                       WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id AND ic.is_included_column = 1) incluidas
        UNION ALL
        SELECT 'Clave ajena ' + t.nombre + '.' + fk.name,
               CAST('(' AS NVARCHAR(MAX)) + columnas.origen + ') -> ' + OBJECT_SCHEMA_NAME(fk.referenced_object_id) + '.' + OBJECT_NAME(fk.referenced_object_id)
               + ' (' + columnas.destino + ') al borrar ' + fk.delete_referential_action_desc COLLATE DATABASE_DEFAULT
          FROM tablas t
          JOIN sys.foreign_keys fk ON fk.parent_object_id = t.object_id
         CROSS APPLY (SELECT STRING_AGG(CAST(COL_NAME(k.parent_object_id, k.parent_column_id) AS NVARCHAR(MAX)), ',') WITHIN GROUP (ORDER BY k.constraint_column_id) AS origen,
                             STRING_AGG(CAST(COL_NAME(k.referenced_object_id, k.referenced_column_id) AS NVARCHAR(MAX)), ',') WITHIN GROUP (ORDER BY k.constraint_column_id) AS destino
                        FROM sys.foreign_key_columns k WHERE k.constraint_object_id = fk.object_id) columnas
        UNION ALL
        SELECT 'Restricción ' + t.nombre + '.' + ck.name, ck.definition
          FROM tablas t JOIN sys.check_constraints ck ON ck.parent_object_id = t.object_id
        UNION ALL
        SELECT CASE o.type WHEN 'V' THEN 'Vista ' WHEN 'P' THEN 'Procedimiento ' WHEN 'TR' THEN 'Trigger ' ELSE 'Función ' END
               + OBJECT_SCHEMA_NAME(o.object_id) + '.' + o.name, m.definition
          FROM sys.objects o JOIN sys.sql_modules m ON m.object_id = o.object_id
         WHERE o.is_ms_shipped = 0 AND o.type IN ('V', 'P', 'TR', 'FN', 'IF', 'TF')
        """;

    SortedDictionary<string, (string original, string normalizado)> Esquema(string bd)
    {
        using SqlConnection conexion = Abrir(bd);
        var esquema = new SortedDictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
        foreach (object[] fila in Consultar(conexion, ConsultaDelEsquema))
        {
            string detalle = (string)fila[1] ?? "";
            string normalizado = Regex.Replace(detalle, @"\bCREATE\s+OR\s+ALTER\b", "CREATE", RegexOptions.IgnoreCase);
            normalizado = Regex.Replace(normalizado, @"[\s\[\]]+", " ").Replace(" .", ".").Replace(". ", ".").Trim().ToUpperInvariant();
            esquema[(string)fila[0]] = (detalle, normalizado);
        }
        return esquema;
    }

    // Sustituye al script 03: compara en los dos sentidos tablas, columnas, índices, claves, vistas, funciones, procedimientos y triggers
    public List<string> Comparar(string referencia, string otra)
    {
        var a = Esquema(referencia);
        var b = Esquema(otra);
        if (a.Count == 0)
            throw new FalloDeUnificacion($"No se ha leído ningún objeto de {referencia}.");

        static string Resumir(string texto)
        {
            string linea = Regex.Replace(texto, @"\s+", " ").Trim();
            return linea.Length <= 200 ? linea : linea[..200] + "...";
        }

        var diferencias = new List<string>();
        diferencias.AddRange(a.Keys.Where(k => !b.ContainsKey(k)).Select(k => $"Solo en {referencia}: {k}"));
        diferencias.AddRange(b.Keys.Where(k => !a.ContainsKey(k)).Select(k => $"Solo en {otra}: {k}"));
        diferencias.AddRange(a.Keys.Where(k => b.ContainsKey(k) && a[k].normalizado != b[k].normalizado)
            .Select(k => $"Distinto: {k}\n      {referencia}: {Resumir(a[k].original)}\n      {otra}: {Resumir(b[k].original)}"));
        return diferencias;
    }
}
