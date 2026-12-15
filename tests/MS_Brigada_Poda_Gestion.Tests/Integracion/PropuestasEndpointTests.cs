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

namespace MS_Brigada_Poda_Gestion.Tests.Integracion;

/// <summary>
/// Pruebas de integracion por endpoint: se levanta la API completa (WebApplicationFactory) con
/// la base de datos en memoria y la autenticacion simulada, y se ejercita el contrato HTTP.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _nombreBase = Guid.NewGuid().ToString();

    /// <summary>Valor de todos los flags <c>Funcionalidades:*</c> en esta fábrica.</summary>
    protected virtual bool FuncionalidadesHabilitadas => true;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        // La fabrica corre con la raiz de la API (y por tanto con su appsettings local, que no se
        // versiona), asi que se replica aqui la configuracion minima: el proveedor de autenticacion fake y sus
        // usuarios simulados (comite y jefe).
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                // Hermético: nada depende del appsettings.Development.json local (no versionado), que puede apuntar
                // a fuentes reales. Todas las fuentes externas van en modo simulado.
                ["ExternalServices:RespuestasFormulario"] = "mock",
                ["ExternalServices:PersonasActivas"] = "mock",
                ["ExternalServices:Organizacion"] = "mock",
                ["ExternalServices:MiembrosBrigada"] = "mock",
                ["ExternalServices:Slack"] = "mock",
                ["Slack:CorreoPruebas"] = "",
                ["Mensajeria:UrlBase"] = "",
                ["Auth:Enabled"] = "true",
                ["Auth:Proveedor"] = "fake",
                ["Auth:Fake:UsuarioPorDefecto"] = "1000000301",
                ["Auth:Fake:PermitirCambioPorCabecera"] = "true",
                ["Auth:Fake:ClaveFirma"] = "brigada-de-poda-tests-fake-4b7e1c9d2f6a48b3a5e0d7c18f29b6a4",
                ["Auth:Fake:Usuarios:0:Documento"] = "1000000301",
                ["Auth:Fake:Usuarios:0:Nombre"] = "Usuario Simulado",
                ["Auth:Fake:Usuarios:0:Correo"] = "simulado@super.com.co",
                ["Auth:Fake:Usuarios:0:Cargo"] = "Lider de procesos",
                ["Auth:Fake:Usuarios:0:Nivel"] = "Lider de procesos",
                ["Auth:Fake:Usuarios:0:Area"] = "PRODUCCION",
                ["Auth:Fake:Usuarios:0:Subarea"] = "PRODUCCION SUPER",
                ["Auth:Fake:Usuarios:0:Rol"] = "COMITE",
                ["Auth:Fake:Usuarios:0:EsMiembroComite"] = "true",
                ["Auth:Fake:Usuarios:0:Colaboradores:0"] = "1000000303",
                ["Auth:Fake:Usuarios:1:Documento"] = "1000000304",
                ["Auth:Fake:Usuarios:1:Nombre"] = "Jefe de Prueba",
                ["Auth:Fake:Usuarios:1:Area"] = "PRODUCCION",
                ["Auth:Fake:Usuarios:1:Subarea"] = "PRODUCCION SUPER",
                ["Auth:Fake:Usuarios:1:Rol"] = "JEFE_COMITE",
                ["Auth:Fake:Usuarios:1:EsMiembroComite"] = "true",
                ["Auth:Fake:Usuarios:1:Colaboradores:0"] = "1000000302",
                ["Auth:Fake:Usuarios:2:Documento"] = "1000000302",
                ["Auth:Fake:Usuarios:2:Nombre"] = "Andres Henao Robledo",
                ["Auth:Fake:Usuarios:2:Area"] = "PRODUCCION",
                ["Auth:Fake:Usuarios:2:Subarea"] = "PRODUCCION BIANCHI",
                ["Auth:Fake:Usuarios:2:Rol"] = "COLABORADOR",
                ["Auth:Fake:Usuarios:2:EsMiembroComite"] = "false",
                ["Auth:Fake:Usuarios:2:DocumentoJefe"] = "1000000304",
                ["Auth:Fake:Usuarios:3:Documento"] = "1000000303",
                ["Auth:Fake:Usuarios:3:Nombre"] = "Andres Jose Gallo Plazas",
                ["Auth:Fake:Usuarios:3:Area"] = "PRODUCCION",
                ["Auth:Fake:Usuarios:3:Subarea"] = "PRODUCCION SUPER",
                ["Auth:Fake:Usuarios:3:Rol"] = "COLABORADOR",
                ["Auth:Fake:Usuarios:3:EsMiembroComite"] = "false",
                ["Auth:Fake:Usuarios:3:DocumentoJefe"] = "1000000304",
                ["Seed:EjecutarAlIniciar"] = "false"
            }));

        // Program.cs lee estas claves al arrancar, antes de que se apliquen las fuentes de ConfigureAppConfiguration:
        // por eso se fijan como ajustes del host (si no, ganaria el appsettings.Development.json local).
        foreach (var (clave, valor) in new Dictionary<string, string>
                 {
                     ["Auth:Proveedor"] = "fake",
                     ["ExternalServices:RespuestasFormulario"] = "mock",
                     ["ExternalServices:PersonasActivas"] = "mock",
                     ["ExternalServices:Identity"] = "mock",
                     ["ExternalServices:Organizacion"] = "mock",
                     ["ExternalServices:MiembrosBrigada"] = "mock",
                     ["ExternalServices:Slack"] = "mock",
                     ["Slack:CorreoPruebas"] = "",
                     ["Mensajeria:UrlBase"] = ""
                 })
        {
            builder.UseSetting(clave, valor);
        }

        // Las pruebas heredadas ejercitan el modo «formulario dentro de la app»: con las funcionalidades
        // encendidas siguen corriendo sin cambios (R-DESH).
        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
            BrigadaDePoda.Api.Funcionalidades.Funcionalidad.Todas.ToDictionary(
                nombre => $"Funcionalidades:{nombre}",
                _ => (string?)FuncionalidadesHabilitadas.ToString().ToLowerInvariant())));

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
            new Camino { CamCamino = "automatizar", CamLabel = "Automatizar", CamTipoCamino = "sugerido" },
            new Camino { CamCamino = "automatizar", CamLabel = "Automatizar", CamTipoCamino = "decidido" },
            new Camino { CamCamino = "pendiente", CamLabel = "Pendiente", CamTipoCamino = "decidido" });

        db.Criticidad.AddRange(
            new Criticidad { CriCriticidad = "baja", CriLabel = "Baja", CriValorPuntajeMinimo = 0 },
            new Criticidad { CriCriticidad = "media", CriLabel = "Media", CriValorPuntajeMinimo = 6 },
            new Criticidad { CriCriticidad = "alta", CriLabel = "Alta", CriValorPuntajeMinimo = 8 });

        db.Proceso.Add(new Proceso { ProProceso = "Producir", ProLabel = "Producir", ProTipoProceso = "critico" });
        db.Frecuencia.Add(new Frecuencia { FreFrecuencia = "semanal", FreLabel = "Semanal" });
        db.TipoSituacion.Add(new TipoSituacion { SitTipoSituacion = "una dificultad", SitLabel = "Una Dificultad" });
        db.Control.Add(new Control { ConControl = "no", ConLabel = "No" });

        db.TipoEvento.AddRange(
            new TipoEvento { TieTipoEvento = "creacion", TieLabel = "Propuesta Creada" },
            new TipoEvento { TieTipoEvento = "clasificacion", TieLabel = "Clasificación" });

        db.TipoCategoria.Add(new TipoCategoria { TicTipoCategoria = "macroproyecto", TicLabel = "Macroproyecto" });

        db.EstadoSolicitudAprobacion.AddRange(
            new EstadoSolicitudAprobacion { EstEstadoSolicitudAprobacion = "pendiente", EstLabel = "Pendiente" },
            new EstadoSolicitudAprobacion { EstEstadoSolicitudAprobacion = "aprobada", EstLabel = "Aprobada" });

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
        cliente.DefaultRequestHeaders.Add("X-Usuario-Fake", documento);
        return cliente;
    }

    [Fact]
    public async Task GetPropuestas_SinCabeceraDeActor_UsaElDocumentoSimuladoPorDefecto()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.GetAsync("/api/propuestas?alcance=backlog");

        // Con el proveedor fake siempre hay un actor: el configurado por defecto.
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
    public async Task GetExportar_DevuelveElXlsxConLaCabecera()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/propuestas/exportar?alcance=backlog");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        respuesta.Content.Headers.ContentType!.MediaType
            .Should().Be("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");

        var archivo = await respuesta.Content.ReadAsByteArrayAsync();

        using var libro = new ClosedXML.Excel.XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet("Backlog");

        hoja.Cell(1, 2).GetString().Should().Be("Actividad o proceso");
        hoja.Cell(2, 2).GetString().Should().Be("Consolidar ventas de las regionales");
    }

    [Fact]
    public async Task GetPropuestas_ConOrdenYDireccion_RespetaElOrden()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/propuestas?alcance=backlog&orden=actividad&direccion=asc");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var actividades = cuerpo.GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("actividadProceso").GetString())
            .ToList();

        actividades.Should().BeInAscendingOrder();
    }

    [Fact]
    public async Task GetPropuestas_ConDireccionInvalida_Responde400()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/propuestas?alcance=backlog&orden=actividad&direccion=lado");

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("error").GetProperty("code").GetString().Should().Be("ORDEN_INVALIDO");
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
    public async Task GetAreas_DevuelveLaJerarquiaAreaSubarea()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/organizacion/areas");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var areas = cuerpo.EnumerateArray().ToList();

        areas.Should().NotBeEmpty();

        // Cada área trae la lista de sus subáreas (relación jerárquica).
        var primera = areas[0];
        primera.GetProperty("area").GetString().Should().NotBeNullOrEmpty();
        primera.GetProperty("label").GetString().Should().NotBeNullOrEmpty();
        primera.GetProperty("subareas").EnumerateArray().Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetCatalogos_ExponeElLabelDeCadaItem()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/catalogos/criticidad");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var items = cuerpo.EnumerateArray().ToList();

        items.Should().NotBeEmpty();
        items.Should().OnlyContain(item => (item.GetProperty("label").GetString() ?? string.Empty).Length > 0);
    }

    [Fact]
    public async Task GetCatalogos_AreaVieneDeLaFuenteExternaConSusSubareas()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.GetAsync("/api/catalogos/area");
        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var areas = cuerpo.EnumerateArray().ToList();

        areas.Should().NotBeEmpty();
        areas.Should().OnlyContain(area => area.GetProperty("subareas").GetArrayLength() > 0);
    }

    [Fact]
    public async Task CrudGruposDuplicados_CreaEditaYDaDeBaja()
    {
        var cliente = CrearCliente("1000000304");

        // Crear
        var creado = await cliente.PostAsync(
            "/api/propuestas/grupos-duplicados",
            new StringContent("{\"nombre\":\"Consolidado de ventas\"}", Encoding.UTF8, "application/json"));
        creado.StatusCode.Should().Be(HttpStatusCode.Created);

        var grupo = await creado.Content.ReadFromJsonAsync<JsonElement>();
        var id = grupo.GetProperty("idGrupoDuplicado").GetInt64();
        grupo.GetProperty("codigo").GetString().Should().Be("D01");
        grupo.GetProperty("nombre").GetString().Should().Be("Consolidado de ventas");

        // Listar
        var listado = await cliente.GetFromJsonAsync<JsonElement>("/api/propuestas/grupos-duplicados");
        listado.GetArrayLength().Should().Be(1);

        // Editar
        var editado = await cliente.PatchAsync(
            $"/api/propuestas/grupos-duplicados/{id}",
            new StringContent("{\"nombre\":\"Consolidado regional\",\"descripcion\":\"Ajustado\"}", Encoding.UTF8, "application/json"));
        editado.StatusCode.Should().Be(HttpStatusCode.OK);

        var grupoEditado = await editado.Content.ReadFromJsonAsync<JsonElement>();
        grupoEditado.GetProperty("nombre").GetString().Should().Be("Consolidado regional");

        // Dar de baja (borrado lógico)
        var borrado = await cliente.DeleteAsync($"/api/propuestas/grupos-duplicados/{id}");
        borrado.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var listadoFinal = await cliente.GetFromJsonAsync<JsonElement>("/api/propuestas/grupos-duplicados");
        listadoFinal.GetArrayLength().Should().Be(0);
    }

    [Fact]
    public async Task PostGrupoDuplicado_SinNombre_Responde400()
    {
        var cliente = CrearCliente("1000000304");

        var respuesta = await cliente.PostAsync(
            "/api/propuestas/grupos-duplicados",
            new StringContent("{}", Encoding.UTF8, "application/json"));

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetHealth_RespondeOk()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.GetAsync("/api/health");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
