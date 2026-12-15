using System.Net;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BrigadaDePoda.E2EHost;

// Sin sentencias de nivel superior: generarían una clase «Program» que chocaría con la de la API.
internal static class Servidor
{
    /// <summary>
    /// Variables: <c>E2E_PUERTO</c> (por defecto 5199) y <c>E2E_FRONT</c> (carpeta del frontend compilado: la que contiene index.html).
    /// </summary>
    private static async Task Main()
    {
        var puerto = int.Parse(Environment.GetEnvironmentVariable("E2E_PUERTO") ?? "5199");
        var front = Environment.GetEnvironmentVariable("E2E_FRONT");
        if (!string.IsNullOrWhiteSpace(front) && !File.Exists(Path.Combine(front, "index.html")))
        {
            throw new DirectoryNotFoundException($"E2E_FRONT no contiene index.html: {front}");
        }

        await using var fabrica = new Fabrica(puerto, string.IsNullOrWhiteSpace(front) ? null : Path.GetFullPath(front));
        _ = fabrica.Services;   // levanta la aplicación
        using (var http = new HttpClient())
        {
            // El reinicio inicial se hace por HTTP para que use la base del servidor real (no la del servidor de pruebas).
            (await http.PostAsync($"http://localhost:{puerto}/__e2e/reiniciar", null)).EnsureSuccessStatusCode();
        }

        fabrica.Mundo.Listo = true;
        Console.WriteLine($"E2E_LISTO http://localhost:{puerto}");
        await Task.Delay(Timeout.Infinite);
    }
}

/// <summary>
/// La API real (Program) en un puerto de verdad, con la base en memoria, la autenticación simulada y todas las fuentes externas
/// reemplazadas por las del <see cref="Mundo"/>.
/// </summary>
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

    public Mundo Mundo { get; } = new();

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

        // Program.cs lee estas claves al arrancar: se fijan como ajustes del host para que nada dependa del appsettings local.
        foreach (var (clave, valor) in new Dictionary<string, string>
                 {
                     ["Auth:Proveedor"] = "fake",
                     ["ExternalServices:RespuestasFormulario"] = "mock",
                     ["ExternalServices:PersonasActivas"] = "mock",
                     ["ExternalServices:Organizacion"] = "mock",
                     ["ExternalServices:MiembrosBrigada"] = "mock",
                     ["ExternalServices:Identity"] = "mock",
                     ["ExternalServices:Slack"] = "mock",
                     ["Slack:CorreoPruebas"] = "",
                     ["Mensajeria:UrlBase"] = ""
                 })
        {
            builder.UseSetting(clave, valor);
        }

        var config = new Dictionary<string, string?>
        {
            ["Auth:Enabled"] = "true",
            ["Auth:Fake:PermitirCambioPorCabecera"] = "false",
            ["Auth:Fake:ClaveFirma"] = "e2e-clave-solo-pruebas-0123456789abcdef0123456789",
            ["Seed:EjecutarAlIniciar"] = "false",
            ["Slack:UrlApp"] = "http://localhost/",
        };

        // Todas las funcionalidades heredadas apagadas: el flujo nuevo, como en producción.
        foreach (var nombre in BrigadaDePoda.Api.Funcionalidades.Funcionalidad.Todas)
        {
            config[$"Funcionalidades:{nombre}"] = "false";
        }

        var usuarios = new (string Documento, string Nombre, string Rol)[]
        {
            (Elenco.Brigada1, "Brigada Uno", "COMITE"),
            (Elenco.Brigada2, "Brigada Dos", "COMITE"),
            (Elenco.Brigada3, "Brigada Tres", "COMITE"),
            (Elenco.Lider1, "Lider Uno", "COLABORADOR"),
            (Elenco.Lider2, "Lider Dos", "COLABORADOR"),
            (Elenco.Lider3, "Lider Tres", "COLABORADOR"),
            (Elenco.Colaborador, "Colaborador Comun", "COLABORADOR")
        };
        for (var i = 0; i < usuarios.Length; i++)
        {
            var clave = $"Auth:Fake:Usuarios:{i}";
            config[$"{clave}:Documento"] = usuarios[i].Documento;
            config[$"{clave}:Nombre"] = usuarios[i].Nombre;
            config[$"{clave}:Rol"] = usuarios[i].Rol;
            config[$"{clave}:EsMiembroComite"] = (usuarios[i].Rol == "COMITE").ToString().ToLowerInvariant();
        }

        builder.ConfigureAppConfiguration(c => c.AddInMemoryCollection(config));

        builder.ConfigureServices(services =>
        {
            foreach (var d in services.Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>) || d.ServiceType == typeof(DbContextOptions)).ToList())
            {
                services.Remove(d);
            }

            services.AddDbContext<AppDbContext>(o => o
                .UseInMemoryDatabase("e2e")
                .ConfigureWarnings(w => w.Ignore(InMemoryEventId.TransactionIgnoredWarning)));

            services.RemoveAll<IRespuestaFormularioRepository>();
            services.AddSingleton<IRespuestaFormularioRepository>(Mundo.Respuestas);
            services.RemoveAll<IPersonasActivasFuente>();
            services.AddSingleton<IPersonasActivasFuente>(Mundo.Personas);
            services.RemoveAll<IOrganizacionService>();
            services.AddSingleton<IOrganizacionService>(Mundo.Organizacion);
            services.RemoveAll<IMiembrosBrigadaService>();
            services.AddSingleton<IMiembrosBrigadaService>(Mundo.Miembros);
            services.RemoveAll<ISlackNotifier>();
            services.AddSingleton<ISlackNotifier>(Mundo.Slack);

            services.AddSingleton<IStartupFilter>(new FiltroE2E(Mundo, _front));
        });
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { _kestrel?.Dispose(); }
        base.Dispose(disposing);
    }
}
