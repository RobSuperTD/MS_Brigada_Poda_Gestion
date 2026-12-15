using System.Text.RegularExpressions;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace BrigadaDePoda.E2EHost;

/// <summary>
/// Base de gestión propia de la corrida: se crea vacía en el mismo servidor PostgreSQL de desarrollo (la API aplica sola las
/// migraciones al arrancar) y se borra al terminar, de modo que las pruebas nunca tocan la base de desarrollo.
/// </summary>
internal sealed partial class BaseTemporal : IAsyncDisposable
{
    public const string Prefijo = "brigada_poda_e2e_";

    private readonly string _administracion;

    private BaseTemporal(string administracion, string nombre, string conexion)
    {
        _administracion = administracion;
        Nombre = nombre;
        Conexion = conexion;
    }

    public string Nombre { get; }

    /// <summary>Cadena de conexión que usará la aplicación (la de desarrollo, apuntando a la base temporal).</summary>
    public string Conexion { get; }

    /// <summary>Carpeta del proyecto de la API (donde viven los appsettings de desarrollo).</summary>
    public static string CarpetaDeLaApi()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "BrigadaDePoda.Api.csproj"))) { return dir.FullName; }
        }

        throw new DirectoryNotFoundException("No se encontró la carpeta de BrigadaDePoda.Api.csproj.");
    }

    /// <summary>La configuración de desarrollo de la API (appsettings + variables de entorno), tal como la leería la aplicación.</summary>
    public static IConfigurationRoot ConfiguracionDeDesarrollo() => new ConfigurationBuilder()
        .SetBasePath(CarpetaDeLaApi())
        .AddJsonFile("appsettings.json", optional: true)
        .AddJsonFile("appsettings.Development.json", optional: true)
        .AddEnvironmentVariables()
        .Build();

    public static async Task<BaseTemporal> CrearAsync(IConfiguration configuracion)
    {
        var origen = configuracion.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(origen))
        {
            throw new InvalidOperationException("Falta ConnectionStrings:Default en appsettings.Development.json: es el servidor PostgreSQL donde se crea la base temporal.");
        }

        await LimpiarHuerfanasAsync(origen);

        var nombre = Prefijo + Guid.NewGuid().ToString("N")[..8];
        await EjecutarAsync(origen, $"CREATE DATABASE \"{nombre}\"");
        var constructor = new NpgsqlConnectionStringBuilder(origen) { Database = nombre };
        return new BaseTemporal(origen, nombre, constructor.ConnectionString);
    }

    /// <summary>Las bases temporales que existen ahora en el servidor (para comprobar que no quedan restos: <c>dotnet run -- --bases</c>).</summary>
    public static async Task<List<string>> ListarAsync(IConfiguration configuracion)
    {
        var nombres = new List<string>();
        await using var cn = new NpgsqlConnection(configuracion.GetConnectionString("Default"));
        await cn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT datname FROM pg_database WHERE datname LIKE 'brigada\\_poda\\_e2e\\_%' ORDER BY 1", cn);
        await using var lector = await cmd.ExecuteReaderAsync();
        while (await lector.ReadAsync()) { nombres.Add(lector.GetString(0)); }
        return nombres;
    }

    /// <summary>Borra las bases temporales de corridas anteriores que quedaron sin conexiones (por ejemplo, si se mató el proceso).</summary>
    private static async Task LimpiarHuerfanasAsync(string conexion)
    {
        var huerfanas = new List<string>();
        await using (var cn = new NpgsqlConnection(conexion))
        {
            await cn.OpenAsync();
            await using var cmd = new NpgsqlCommand(
                @"SELECT d.datname FROM pg_database d
                  WHERE d.datname LIKE 'brigada\_poda\_e2e\_%'
                    AND NOT EXISTS (SELECT 1 FROM pg_stat_activity a WHERE a.datname = d.datname)", cn);
            await using var lector = await cmd.ExecuteReaderAsync();
            while (await lector.ReadAsync()) { huerfanas.Add(lector.GetString(0)); }
        }

        foreach (var nombre in huerfanas.Where(n => NombreValido().IsMatch(n)))
        {
            await EjecutarAsync(conexion, $"DROP DATABASE IF EXISTS \"{nombre}\"");
        }
    }

    private static async Task EjecutarAsync(string conexion, string sql)
    {
        await using var cn = new NpgsqlConnection(conexion);
        await cn.OpenAsync();
        await using var cmd = new NpgsqlCommand(sql, cn);
        await cmd.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (!NombreValido().IsMatch(Nombre)) { return; }   // nunca se borra nada que no sea una base temporal de esta herramienta

        NpgsqlConnection.ClearAllPools();
        try
        {
            await EjecutarAsync(_administracion, $"DROP DATABASE IF EXISTS \"{Nombre}\" WITH (FORCE)");
            Console.WriteLine($"E2E_BASE_BORRADA {Nombre}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"E2E_BASE_SIN_BORRAR {Nombre}: {ex.Message}");
        }
    }

    [GeneratedRegex("^brigada_poda_e2e_[0-9a-f]{8}$")]
    private static partial Regex NombreValido();
}
