using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MS_Brigada_De_Poda.Tests.Soporte;
using Xunit;

namespace MS_Brigada_De_Poda.Tests.Integracion;

/// <summary>
/// Modo nuevo (funcionalidades apagadas): respuestas controladas, un líder <c>20000001</c> (colaborador, no
/// miembro de la brigada) y un autor <c>20000002</c> cuyo jefe es ese líder.
/// </summary>
public class ApiFactoryGestion : ApiFactorySinFuncionalidades
{
    public RespuestasFalsas Respuestas { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Fake:Usuarios:4:Documento"] = "20000001",
            ["Auth:Fake:Usuarios:4:Nombre"] = "Líder de Prueba",
            ["Auth:Fake:Usuarios:4:Area"] = "PRODUCCION",
            ["Auth:Fake:Usuarios:4:Subarea"] = "PRODUCCION SUPER",
            ["Auth:Fake:Usuarios:4:Rol"] = "COLABORADOR",
            ["Auth:Fake:Usuarios:4:EsMiembroComite"] = "false",
            ["Auth:Fake:Usuarios:4:Colaboradores:0"] = "20000002",
            ["Auth:Fake:Usuarios:5:Documento"] = "20000002",
            ["Auth:Fake:Usuarios:5:Nombre"] = "Autor de Prueba",
            ["Auth:Fake:Usuarios:5:Area"] = "PRODUCCION",
            ["Auth:Fake:Usuarios:5:Subarea"] = "PRODUCCION SUPER",
            ["Auth:Fake:Usuarios:5:Rol"] = "COLABORADOR",
            ["Auth:Fake:Usuarios:5:EsMiembroComite"] = "false",
            ["Auth:Fake:Usuarios:5:DocumentoJefe"] = "20000001"
        }));

        Respuestas.Agregar(500, "20000002", "Eliminar");
        Respuestas.Agregar(501, "20000002", "Simplificar - Optimizar");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IRespuestaFormularioRepository>();
            services.AddSingleton<IRespuestaFormularioRepository>(Respuestas);
        });
    }
}

internal static class RespuestasFalsasExtensiones
{
    public static void Agregar(this RespuestasFalsas repositorio, long id, string autor, string camino)
        => repositorio.Respuestas[id] = GestionHarness.Respuesta(id, autor, camino);
}

public class GestionEndpointTests : IAsyncLifetime
{
    private const string Brigada = "1000000301";
    private const string Lider = "20000001";
    private const string Ajeno = "1000000302";

    private readonly ApiFactoryGestion _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.InitializeAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var espejo = new PersonaRolEspejo(db, TimeProvider.System);
        await espejo.AsegurarAsync(new MiembroBrigada("700001", "Miembro Uno", "ANALISTA", "AREA", null));
        await espejo.AsegurarAsync(new MiembroBrigada("700002", "Miembro Dos", "JEFE", "AREA", null));
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Cliente(string documento)
    {
        var cliente = _factory.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Usuario-Fake", documento);
        return cliente;
    }

    private static StringContent Json(object cuerpo)
        => new(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta)
        => await respuesta.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Backlog_LaBrigadaVeLasRespuestasComoSinGestionar_ConElLiderDerivado()
    {
        var respuesta = await Cliente(Brigada).GetAsync("/api/propuestas?alcance=backlog");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var cuerpo = await Leer(respuesta);
        cuerpo.GetProperty("total").GetInt32().Should().Be(2);
        var item = cuerpo.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetInt64() == 500);
        item.GetProperty("sinGestionar").GetBoolean().Should().BeTrue();
        item.GetProperty("estado").GetString().Should().Be("nueva");
        item.GetProperty("autor").GetProperty("documento").GetString().Should().Be("20000002");
        item.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Lider);
        item.GetProperty("lider").GetProperty("confirmado").GetBoolean().Should().BeFalse();
        cuerpo.GetProperty("fuente").GetProperty("desactualizada").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Backlog_UnColaboradorRecibe403()
    {
        (await Cliente(Ajeno).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AlcanceLider_ElLiderVeSusPropuestas_SinAutorNiResponsable()
    {
        var respuesta = await Cliente(Lider).GetAsync("/api/propuestas?alcance=lider");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var texto = await respuesta.Content.ReadAsStringAsync();
        var cuerpo = JsonDocument.Parse(texto).RootElement;
        cuerpo.GetProperty("total").GetInt32().Should().Be(2);
        texto.Should().NotContain("20000002", "el autor es anónimo para el líder");
        cuerpo.GetProperty("items")[0].TryGetProperty("autor", out var autor).Should().BeTrue();
        autor.ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task AlcanceLider_UnColaboradorQueNoEsLider_NoVeNada()
    {
        var cuerpo = await Leer(await Cliente(Ajeno).GetAsync("/api/propuestas?alcance=lider"));

        cuerpo.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task AlcancesHeredados_EquipoYMio_Responden404Deshabilitada()
    {
        foreach (var alcance in new[] { "equipo", "mio" })
        {
            var respuesta = await Cliente(Brigada).GetAsync($"/api/propuestas?alcance={alcance}");

            respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("FUNCIONALIDAD_DESHABILITADA");
        }
    }

    [Fact]
    public async Task FlujoCompleto_LiderDecide_BrigadaQuedaBloqueada_YLaLineaDeTiempoRespetaLosRoles()
    {
        // El autor sugirió «eliminar»: el líder (derivado) decide «eliminar» → decisión final sin la brigada.
        var decision = await Cliente(Lider).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "eliminar" }));
        decision.StatusCode.Should().Be(HttpStatusCode.OK);
        var detalle = await Leer(decision);
        detalle.GetProperty("estado").GetString().Should().Be("en_proceso");
        detalle.GetProperty("decisionFinal").GetString().Should().Be("eliminar");
        detalle.GetProperty("lider").GetProperty("confirmado").GetBoolean().Should().BeTrue();
        detalle.GetProperty("autor").ValueKind.Should().Be(JsonValueKind.Null, "la vista del líder no trae al autor");

        var bloqueada = await Cliente(Brigada).PatchAsync("/api/propuestas/500/decision-brigada", Json(new { camino = "simplificar" }));
        bloqueada.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Leer(bloqueada)).GetProperty("error").GetProperty("code").GetString().Should().Be("DECISION_FINAL_EXISTENTE");

        var brigada = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/500/eventos"));
        var tiposBrigada = brigada.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("tipo").GetString()).ToList();
        tiposBrigada.Should().Equal("ingresada_formulario", "responsable_asignado", "lider_asignado", "decision_lider", "decision_final");

        var lider = await Leer(await Cliente(Lider).GetAsync("/api/propuestas/500/eventos"));
        var tiposLider = lider.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("tipo").GetString()).ToList();
        tiposLider.Should().Equal("ingresada_formulario", "lider_asignado", "decision_lider", "decision_final");
    }

    [Fact]
    public async Task DecisionDelLider_UnoQueNoEsElLider_Recibe403()
    {
        var respuesta = await Cliente(Ajeno).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "eliminar" }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("FORBIDDEN");
    }

    [Fact]
    public async Task DecisionDeBrigada_ValidaElCamino()
    {
        var respuesta = await Cliente(Brigada).PatchAsync("/api/propuestas/501/decision-brigada", Json(new { camino = "no_se" }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task Detalle_UnoQueNoEsBrigadaNiLider_Recibe404ConElSobreEstandar()
    {
        var respuesta = await Cliente(Ajeno).GetAsync("/api/propuestas/500");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Detalle_DeLaBrigada_TraeElContenidoYElAutor()
    {
        var detalle = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/501"));

        detalle.GetProperty("actividad").GetString().Should().Be("Actividad 501");
        detalle.GetProperty("decisionUsuario").GetString().Should().Be("simplificar");
        detalle.GetProperty("autor").GetProperty("documento").GetString().Should().Be("20000002");
        detalle.GetProperty("horasMes").GetDecimal().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Consultar_NuncaCreaLaFicha()
    {
        var cliente = Cliente(Brigada);
        await cliente.GetAsync("/api/propuestas?alcance=backlog");
        await cliente.GetAsync("/api/propuestas/500");
        await cliente.GetAsync("/api/propuestas/500/eventos");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // La semilla de la fábrica deja una fila heredada (sin ID de Forms): no cuenta.
        db.Propuesta.Count(p => p.PreIdRespuestaFormulario != null).Should().Be(0);
        db.EventoPropuesta.Count(e => e.EvtOrigen == "sistema").Should().Be(0);
    }

    [Fact]
    public async Task Bloque_AsignaResponsable_YReportaElResultadoDeCadaPropuesta()
    {
        var respuesta = await Cliente(Brigada).PostAsync(
            "/api/propuestas/bulk/responsable", Json(new { ids = new[] { 500, 501, 999 }, documento = "700002" }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var resultados = (await Leer(respuesta)).GetProperty("resultados").EnumerateArray().ToList();
        resultados.Select(r => r.GetProperty("ok").GetBoolean()).Should().Equal(true, true, false);
        resultados[2].GetProperty("codigo").GetString().Should().Be("NOT_FOUND");

        var detalle = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/501"));
        detalle.GetProperty("responsable").GetProperty("documento").GetString().Should().Be("700002");
    }

    [Fact]
    public async Task Bloque_ConUnaAccionDesconocida_Responde409()
    {
        var respuesta = await Cliente(Brigada).PostAsync("/api/propuestas/bulk/inventada", Json(new { ids = new[] { 500 } }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ImpactoYCierre_ElFlujoCompletoPorHttp()
    {
        var brigada = Cliente(Brigada);
        await Cliente(Lider).PatchAsync("/api/propuestas/501/decision-lider", Json(new { camino = "simplificar" }));
        // Usuario = líder = simplificar → decisión final; ahora la brigada registra el impacto y cierra.

        var sinImpacto = await brigada.PostAsync("/api/propuestas/501/cerrar", Json(new { }));
        sinImpacto.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Leer(sinImpacto)).GetProperty("error").GetProperty("code").GetString().Should().Be("IMPACTO_REQUERIDO");

        var impacto = await brigada.PatchAsync("/api/propuestas/501/impacto", Json(new { cantidadPersonas = 3, horasMes = 12.5 }));
        impacto.StatusCode.Should().Be(HttpStatusCode.OK);

        var cierre = await brigada.PostAsync("/api/propuestas/501/cerrar", Json(new { }));
        cierre.StatusCode.Should().Be(HttpStatusCode.OK);
        var detalle = await Leer(cierre);
        detalle.GetProperty("estado").GetString().Should().Be("cerrada");
        detalle.GetProperty("impacto").GetProperty("personas").GetInt32().Should().Be(3);
    }

    [Fact]
    public async Task Comentario_QuedaEnLaLineaDeTiempoDeLaBrigada_NoEnLaDelLider()
    {
        await Cliente(Brigada).PostAsync("/api/propuestas/500/comentarios", Json(new { comentario = "Revisar con calidad." }));
        await Cliente(Lider).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "simplificar" }));

        var brigada = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/500/eventos?tipos=comentario"));
        var lider = await Leer(await Cliente(Lider).GetAsync("/api/propuestas/500/eventos?tipos=comentario"));

        brigada.GetProperty("total").GetInt32().Should().Be(1);
        lider.GetProperty("total").GetInt32().Should().Be(0);
    }
}
