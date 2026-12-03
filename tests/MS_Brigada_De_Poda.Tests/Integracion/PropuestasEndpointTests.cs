using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace MS_Brigada_De_Poda.Tests.Integracion;

/// <summary>
/// Pruebas de integracion por endpoint: se levanta la API completa (WebApplicationFactory) con
/// la base de datos en memoria y la autenticacion simulada, y se ejercita el contrato HTTP.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _nombreBase = Guid.NewGuid().ToString();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // El proyecto de pruebas no tiene el appsettings.Development.json de la API, asi que
        // se replica aqui la configuracion minima: autenticacion simulada y mocks externos.
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["Auth:Enabled"] = "true",
                ["Auth:Simular"] = "true",
                ["Auth:Simulado:Documento"] = "1000000301",
                ["Auth:Simulado:Nombre"] = "Usuario Simulado",
                ["Auth:Simulado:Rol"] = "COMITE",
                ["Auth:Simulado:PermitirCambioPorCabecera"] = "true",
                ["ExternalServices:Identity"] = "mock",
                ["ExternalServices:Organizacion"] = "mock",
                ["ExternalServices:Mocks:Identity:DocumentosComite:0"] = "1000000304",
                ["ExternalServices:Mocks:Identity:DocumentosComite:1"] = "1000000301",
                ["ExternalServices:Mocks:Organizacion:RelacionJefeColaborador:1000000304:0"] = "1000000301",
                ["ExternalServices:Mocks:Organizacion:RelacionJefeColaborador:1000000304:1"] = "1000000303",
                ["Seed:EjecutarAlIniciar"] = "false"
            }));

        builder.ConfigureServices(services =>
        {
            // Se sustituye PostgreSQL por el proveedor en memoria.
            var registros = services
                .Where(d => d.ServiceType == typeof(DbContextOptions<AppDbContext>)
                            || d.ServiceType == typeof(DbContextOptions))
                .ToList();

            foreach (var registro in registros)
            {
                services.Remove(registro);
            }

            services.AddDbContext<AppDbContext>(options => options
                .UseInMemoryDatabase(_nombreBase)
                .ConfigureWarnings(w => w.Ignore(
                    Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning)));
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        await SemillarAsync(db);
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
    }

    /// <summary>Datos minimos para que los endpoints tengan contenido.</summary>
    private static async Task SemillarAsync(AppDbContext db)
    {
        if (await db.Camino.AnyAsync())
        {
            return;
        }

        db.Camino.AddRange(
            new Camino { CamCamino = "automatizar", CamTipoCamino = "sugerido" },
            new Camino { CamCamino = "automatizar", CamTipoCamino = "decidido" },
            new Camino { CamCamino = "pendiente", CamTipoCamino = "decidido" });

        db.Criticidad.AddRange(
            new Criticidad { CriCriticidad = "baja", CriValorPuntajeMinimo = 0 },
            new Criticidad { CriCriticidad = "media", CriValorPuntajeMinimo = 6 },
            new Criticidad { CriCriticidad = "alta", CriValorPuntajeMinimo = 8 });

        db.Proceso.Add(new Proceso { ProProceso = "Producir", ProTipoProceso = "critico" });
        db.Frecuencia.Add(new Frecuencia { FreFrecuencia = "semanal" });
        db.TipoSituacion.Add(new TipoSituacion { SitTipoSituacion = "una dificultad" });
        db.Control.Add(new Control { ConControl = "no" });
        db.GrupoDuplicado.Add(new GrupoDuplicado { GruGrupoDuplicado = "D01" });

        await db.SaveChangesAsync();

        db.Propuesta.Add(new Propuesta
        {
            PreIdDocumentoCreador = "1000000303",
            PreNombreCreador = "Colaborador Demo",
            PreActividadProceso = "Consolidar ventas de las regionales",
            PreQuePasa = "Se copia a mano cada semana.",
            PreEstadoPropuesta = EstadoPropuesta.Nueva,
            PreValorHorasMesTotal = 38.97m,
            PreValorHorasAnoTotal = 467.64m,
            PreUsuarioCreacion = "1000000303",
            PreFechaCreacion = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
    }
}

/// <summary>Pruebas de integracion del contrato HTTP de propuestas.</summary>
public class PropuestasEndpointTests : IAsyncLifetime
{
    // Cada test usa su propia instancia (y su propia base en memoria): los casos no comparten
    // estado y se pueden ejecutar en cualquier orden.
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.InitializeAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient CrearCliente(string documento)
    {
        var cliente = _factory.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Usuario-Simulado", documento);
        return cliente;
    }

    [Fact]
    public async Task GetPropuestas_SinCabeceraDeActor_UsaElDocumentoSimuladoPorDefecto()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.GetAsync("/api/propuestas?alcance=backlog");

        // Con la autenticacion simulada siempre hay un actor: el configurado por defecto.
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var perfil = await cliente.GetFromJsonAsync<JsonElement>("/api/me");
        perfil.GetProperty("documento").GetString().Should().Be("1000000301");
    }

    [Fact]
    public async Task GetPropuestas_AlcanceMio_DevuelveSoloLasPropias()
    {
        var cliente = CrearCliente("1000000303");

        var respuesta = await cliente.GetAsync("/api/propuestas?alcance=mio");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("items").GetArrayLength().Should().Be(1);
        cuerpo.GetProperty("total").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task GetPropuestas_AlcanceInvalido_Responde400()
    {
        var cliente = CrearCliente("1000000303");

        var respuesta = await cliente.GetAsync("/api/propuestas?alcance=inventado");

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("error").GetProperty("code").GetString().Should().Be("ALCANCE_INVALIDO");
    }

    [Fact]
    public async Task GetPropuestas_ConFiltroDeCriticidad_AplicaElFiltro()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/propuestas?alcance=backlog&criticidad=alta");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task GetResumen_RespondeConLosTotalesDelAlcance()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/propuestas/resumen?alcance=backlog");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("total").GetInt32().Should().Be(1);
        cuerpo.GetProperty("horasMesTotal").GetDecimal().Should().Be(38.97m);
    }

    [Fact]
    public async Task GetDetalle_DevuelveLaPropuestaYSuLineaDeTiempo()
    {
        var cliente = CrearCliente("1000000303");

        var listado = await cliente.GetFromJsonAsync<JsonElement>("/api/propuestas?alcance=mio");
        var id = listado.GetProperty("items")[0].GetProperty("idPropuesta").GetInt64();

        var respuesta = await cliente.GetAsync($"/api/propuestas/{id}");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("propuesta").GetProperty("actividadProceso").GetString()
            .Should().Be("Consolidar ventas de las regionales");
        cuerpo.TryGetProperty("lineaTiempo", out _).Should().BeTrue();
    }

    [Fact]
    public async Task GetDetalle_DeUnaPropuestaAjena_Responde404()
    {
        var cliente = CrearCliente("99999999");

        var respuesta = await cliente.GetAsync("/api/propuestas/999999");

        // No se revela la existencia del recurso (404, no 403).
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task PatchClasificacion_SinPermisoDeComite_Responde403()
    {
        var cliente = CrearCliente("1000000303");

        var listado = await cliente.GetFromJsonAsync<JsonElement>("/api/propuestas?alcance=mio");
        var id = listado.GetProperty("items")[0].GetProperty("idPropuesta").GetInt64();

        var respuesta = await cliente.PatchAsync(
            $"/api/propuestas/{id}/clasificacion",
            new StringContent("{\"criticidadId\":3}", Encoding.UTF8, "application/json"));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task PatchClasificacion_ConPermisoDeComite_PersisteYRegistraElEvento()
    {
        var cliente = CrearCliente("1000000304");

        var listado = await cliente.GetFromJsonAsync<JsonElement>("/api/propuestas?alcance=backlog");
        var id = listado.GetProperty("items")[0].GetProperty("idPropuesta").GetInt64();

        var respuesta = await cliente.PatchAsync(
            $"/api/propuestas/{id}/clasificacion",
            new StringContent("{\"criticidadId\":3,\"responsable\":\"Comite\"}", Encoding.UTF8, "application/json"));

        respuesta.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var detalle = await cliente.GetFromJsonAsync<JsonElement>($"/api/propuestas/{id}");
        detalle.GetProperty("propuesta").GetProperty("criticidad").GetString().Should().Be("alta");
        detalle.GetProperty("propuesta").GetProperty("puntajeCriticidad").GetDecimal().Should().Be(8m);

        var eventos = detalle.GetProperty("lineaTiempo").GetArrayLength();
        eventos.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task PatchEstado_TransicionInvalida_Responde409()
    {
        var cliente = CrearCliente("1000000304");

        var listado = await cliente.GetFromJsonAsync<JsonElement>("/api/propuestas?alcance=backlog");
        var id = listado.GetProperty("items")[0].GetProperty("idPropuesta").GetInt64();

        var respuesta = await cliente.PatchAsync(
            $"/api/propuestas/{id}/estado",
            new StringContent("{\"estado\":\"ejecutada\"}", Encoding.UTF8, "application/json"));

        // nueva -> ejecutada no es una transicion permitida.
        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("error").GetProperty("code").GetString().Should().Be("TRANSICION_INVALIDA");
    }

    [Fact]
    public async Task PostAccionesMasivas_ConAccionInvalida_Responde400()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.PostAsync(
            "/api/propuestas/acciones-masivas",
            new StringContent("{\"idsPropuesta\":[1],\"accion\":\"inventada\"}", Encoding.UTF8, "application/json"));

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("error").GetProperty("code").GetString().Should().Be("ACCION_INVALIDA");
    }

    [Fact]
    public async Task GetExportar_DevuelveElCsvConLaCabecera()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/propuestas/exportar?alcance=backlog");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        respuesta.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");

        var csv = await respuesta.Content.ReadAsStringAsync();
        csv.Should().Contain("Actividad o proceso");
        csv.Should().Contain("Consolidar ventas de las regionales");
    }

    [Fact]
    public async Task GetMe_DevuelveElPerfilYLosPermisos()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/me");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("documento").GetString().Should().Be("1000000304");
        cuerpo.GetProperty("permisos").EnumerateArray().Select(p => p.GetString())
            .Should().Contain("propuesta.gestionar");
    }

    [Fact]
    public async Task GetCatalogos_TipoInvalido_Responde400()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/catalogos/inventado");

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("error").GetProperty("code").GetString().Should().Be("CATALOGO_INVALIDO");
    }

    [Fact]
    public async Task GetHealth_RespondeOk()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.GetAsync("/api/health");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
