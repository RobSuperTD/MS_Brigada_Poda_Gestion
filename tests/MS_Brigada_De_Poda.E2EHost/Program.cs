using System.Net;
using System.Runtime.InteropServices;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Data.Seeds;
using BrigadaDePoda.Api.Seguridad.Proveedores;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.E2EHost;

// Sin sentencias de nivel superior: generarían una clase «Program» que chocaría con la de la API.
internal static class Servidor
{
    /// <summary>
    /// La API real con la <b>configuración de desarrollo</b> (Snowflake, personas, jerarquía, miembros de la brigada y Slack reales).
    /// Solo se cambian tres cosas: el ingreso (por cédula, sin doble factor), la base de gestión (una temporal) y la ruta del frontend.
    /// Variables: <c>E2E_PUERTO</c> (por defecto 5199) y <c>E2E_FRONT</c> (carpeta del frontend compilado: la que contiene index.html).
    /// </summary>
    private static async Task<int> Main(string[] args)
    {
        if (args.Contains("--bases"))
        {
            var restos = await BaseTemporal.ListarAsync(BaseTemporal.ConfiguracionDeDesarrollo());
            Console.WriteLine($"E2E_BASES {restos.Count} {string.Join(",", restos)}");
            return 0;
        }

        var puerto = int.Parse(Environment.GetEnvironmentVariable("E2E_PUERTO") ?? "5199");
        var front = Environment.GetEnvironmentVariable("E2E_FRONT");
        if (!string.IsNullOrWhiteSpace(front) && !File.Exists(Path.Combine(front, "index.html")))
        {
            throw new DirectoryNotFoundException($"E2E_FRONT no contiene index.html: {front}");
        }

        var configuracion = BaseTemporal.ConfiguracionDeDesarrollo();
        if (!SlackSeguro(configuracion, out var motivo))
        {
            Console.Error.WriteLine($"E2E_ABORTADO {motivo}");
            return 1;
        }

        using var parada = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; parada.Cancel(); };
        using var sigterm = PosixSignalRegistration.Create(PosixSignal.SIGTERM, contexto => { contexto.Cancel = true; parada.Cancel(); });

        await using var baseTemporal = await BaseTemporal.CrearAsync(configuracion);
        Console.WriteLine($"E2E_BASE {baseTemporal.Nombre}");
        Configurar(baseTemporal.Conexion);
        await MigrarAsync(baseTemporal.Conexion);

        await using (var fabrica = new Fabrica(puerto, string.IsNullOrWhiteSpace(front) ? null : Path.GetFullPath(front)))
        {
            _ = fabrica.Services;   // levanta la aplicación (migra la base temporal y aplica los catálogos)
            var usuarios = await RegistrarUsuariosDeIngresoAsync(fabrica.ServiciosReales);
            Console.WriteLine($"E2E_USUARIOS {usuarios}");

            using (var http = new HttpClient())
            {
                // El reinicio inicial se hace por HTTP para que use la base del servidor real (no la del servidor de pruebas).
                (await http.PostAsync($"http://localhost:{puerto}/__e2e/reiniciar", null)).EnsureSuccessStatusCode();
            }

            fabrica.Listo.Set();
            Console.WriteLine($"E2E_LISTO http://localhost:{puerto}");
            try { await Task.Delay(Timeout.Infinite, parada.Token); } catch (OperationCanceledException) { }
        }

        return 0;
    }

    /// <summary>
    /// Con <c>ExternalServices:Slack=real</c> cada decisión manda DM de verdad: solo se corre si <c>Slack:CorreoPruebas</c> los
    /// redirige a un buzón de pruebas (nunca a las personas reales de las propuestas).
    /// </summary>
    private static bool SlackSeguro(IConfiguration configuracion, out string motivo)
    {
        motivo = "";
        var real = string.Equals(configuracion["ExternalServices:Slack"], "real", StringComparison.OrdinalIgnoreCase);
        if (real && string.IsNullOrWhiteSpace(configuracion["Slack:CorreoPruebas"]))
        {
            motivo = "ExternalServices:Slack=real sin Slack:CorreoPruebas: las pruebas enviarían DM a personas reales. Defina Slack:CorreoPruebas en appsettings.Development.json.";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Lo único simulado: <c>Auth:Proveedor=fake</c> (ingreso directo por cédula) y la base de gestión temporal. Se fija con variables de
    /// entorno porque la API las lee al arrancar y estas tienen prioridad sobre los appsettings.
    /// </summary>
    private static void Configurar(string conexion)
    {
        var ajustes = new Dictionary<string, string>
        {
            ["ASPNETCORE_ENVIRONMENT"] = "Development",
            ["ConnectionStrings__Default"] = conexion,
            ["Auth__Proveedor"] = "fake",
            ["Auth__Enabled"] = "true",
            ["Auth__Fake__PermitirCambioPorCabecera"] = "false",
            ["Auth__Fake__ClaveFirma"] = "e2e-clave-solo-pruebas-0123456789abcdef0123456789",
            // La migración la hace este servidor una sola vez (ver MigrarAsync): la fábrica construye dos hosts y migrarían a la vez.
            ["Seed__EjecutarAlIniciar"] = "false",
            ["Seed__EjecutarDemo"] = "false",
        };
        // El flujo nuevo, como en producción: lo heredado apagado.
        foreach (var nombre in BrigadaDePoda.Api.Funcionalidades.Funcionalidad.Todas)
        {
            ajustes[$"Funcionalidades__{nombre}"] = "false";
        }

        foreach (var (clave, valor) in ajustes) { Environment.SetEnvironmentVariable(clave, valor); }
    }

    /// <summary>Crea el esquema y los catálogos de la base temporal con las migraciones de la aplicación (como en desarrollo).</summary>
    private static async Task MigrarAsync(string conexion)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(conexion, n => n.MigrationsHistoryTable(HistorialMigracionBpg.Tabla, AppDbContext.Esquema))
            .ReplaceService<IHistoryRepository, HistorialMigracionBpg>()
            .Options;
        await using var db = new AppDbContext(opciones);
        await db.Database.MigrateAsync();
        await SeedDatos.AplicarAsync(db, incluirDemo: false);
    }

    /// <summary>
    /// El ingreso directo por cédula necesita un «usuario simulado» por persona: todas las personas activas reales entran como
    /// colaboradores y los miembros de la brigada, como Comité (permisos 923 y 924). Nombre, jerarquía, correos y Slack siguen siendo
    /// los reales de las fuentes configuradas.
    /// </summary>
    private static async Task<string> RegistrarUsuariosDeIngresoAsync(IServiceProvider servicios)
    {
        using var scope = servicios.CreateScope();
        var miembros = await scope.ServiceProvider.GetRequiredService<IMiembrosBrigadaService>().ObtenerAsync();
        var personas = await scope.ServiceProvider.GetRequiredService<IPersonaActivaService>().ObtenerTodasAsync();

        var usuarios = new List<UsuarioSimulado>();
        var comite = miembros.Select(m => m.Documento).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var p in personas.Where(p => !comite.Contains(p.Documento)))
        {
            usuarios.Add(new UsuarioSimulado
            {
                Documento = p.Documento, Nombre = p.Nombre, Cargo = p.Cargo, Area = p.Area, Subarea = p.Subarea,
                Rol = RolUsuarioSimulado.Colaborador
            });
        }

        foreach (var m in miembros)
        {
            usuarios.Add(new UsuarioSimulado
            {
                Documento = m.Documento, Nombre = m.Nombre, Cargo = m.Cargo, Area = m.Area, Subarea = m.Subarea,
                Rol = RolUsuarioSimulado.Comite, EsMiembroComite = true
            });
        }


        // El controlador de ingreso lee IOptions<> y el manejador de autenticación, las opciones nombradas del esquema: ambas deben conocerlos.
        var monitor = scope.ServiceProvider.GetRequiredService<IOptionsMonitor<OpcionesAutenticacionFake>>();
        var instancias = new[]
        {
            scope.ServiceProvider.GetRequiredService<IOptions<OpcionesAutenticacionFake>>().Value,
            monitor.CurrentValue,
            monitor.Get("Fake")
        }.Distinct().ToList();
        foreach (var instancia in instancias)
        {
            instancia.Usuarios.Clear();
            instancia.Usuarios.AddRange(usuarios);
        }

        return $"{usuarios.Count - miembros.Count} personas y {miembros.Count} miembros de la brigada";
    }
}

/// <summary>La API real (Program) en un puerto de verdad, con la configuración de desarrollo y el frontend servido del mismo origen.</summary>
internal sealed class Fabrica : WebApplicationFactory<global::Program>
{
    private readonly int _puerto;
    private readonly string? _front;
    private IHost? _kestrel;

    public Fabrica(int puerto, string? front)
    {
        _puerto = puerto;
        _front = front;
    }

    public EstadoDeArranque Listo { get; } = new();

    /// <summary>Los servicios del host que atiende las peticiones reales (<see cref="WebApplicationFactory{T}.Services"/> es el del servidor en memoria).</summary>
    public IServiceProvider ServiciosReales => _kestrel!.Services;

    protected override IHost CreateHost(IHostBuilder builder)
    {
        // Servidor de pruebas (lo exige WebApplicationFactory) + un Kestrel real en el puerto indicado.
        var pruebas = builder.Build();
        builder.ConfigureWebHost(w => w.UseKestrel(o => o.Listen(IPAddress.Loopback, _puerto)));
        _kestrel = builder.Build();
        _kestrel.Start();
        return pruebas;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureServices(services => services.AddSingleton<IStartupFilter>(new FiltroE2E(Listo, _front)));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _kestrel?.Dispose(); }
        base.Dispose(disposing);
    }
}

/// <summary>Indica que terminó el arranque (hasta entonces <c>/__e2e/salud</c> responde 503).</summary>
internal sealed class EstadoDeArranque
{
    private volatile bool _listo;
    public bool EstaListo => _listo;
    public void Set() => _listo = true;
}
