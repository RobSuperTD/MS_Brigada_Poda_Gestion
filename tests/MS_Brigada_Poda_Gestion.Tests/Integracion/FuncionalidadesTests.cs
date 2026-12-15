using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BrigadaDePoda.Api.Funcionalidades;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Integracion;

/// <summary>Fábrica con todas las funcionalidades apagadas: el modo nuevo (por defecto de la app).</summary>
public class ApiFactorySinFuncionalidades : ApiFactory
{
    protected override bool FuncionalidadesHabilitadas => false;
}

/// <summary>
/// R-DESH (tanda 3 §1.1): con el flag apagado el endpoint responde <c>404 FUNCIONALIDAD_DESHABILITADA</c>;
/// con el flag encendido la funcionalidad vuelve sin cambios de código.
/// </summary>
public class FuncionalidadesTests : IAsyncLifetime
{
    private readonly ApiFactorySinFuncionalidades _apagadas = new();
    private readonly ApiFactory _encendidas = new();

    public async Task InitializeAsync()
    {
        await _apagadas.InitializeAsync();
        await _encendidas.InitializeAsync();
    }

    public async Task DisposeAsync()
    {
        await _apagadas.DisposeAsync();
        await _encendidas.DisposeAsync();
    }

    private static HttpClient Cliente(ApiFactory fabrica, string documento = "1000000301")
    {
        var cliente = fabrica.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Usuario-Fake", documento);
        return cliente;
    }

    private static StringContent Json(string cuerpo = "{}")
        => new(cuerpo, Encoding.UTF8, "application/json");

    private static async Task DebeSerDeshabilitada(HttpResponseMessage respuesta)
    {
        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("error").GetProperty("code").GetString().Should().Be("FUNCIONALIDAD_DESHABILITADA");
    }

    [Fact]
    public async Task ConfigFuncionalidades_ExponeTodosLosFlagsEnCamelCase_ApagadosPorDefecto()
    {
        var respuesta = await Cliente(_apagadas).GetAsync("/api/config/funcionalidades");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var mapa = (await respuesta.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("funcionalidades");

        foreach (var nombre in Funcionalidad.Todas)
        {
            var clave = JsonNamingPolicy.CamelCase.ConvertName(nombre);
            mapa.TryGetProperty(clave, out var valor).Should().BeTrue($"debe exponer {clave}");
            valor.GetBoolean().Should().BeFalse($"{clave} está apagado por defecto");
        }
    }

    [Fact]
    public async Task ConfigFuncionalidades_ReflejaLosFlagsEncendidos()
    {
        var mapa = (await Cliente(_encendidas).GetFromJsonAsync<JsonElement>("/api/config/funcionalidades"))
            .GetProperty("funcionalidades");

        mapa.GetProperty("olas").GetBoolean().Should().BeTrue();
        mapa.GetProperty("formularioPoda").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Olas_ConFlagApagado_Responde404Deshabilitada()
    {
        await DebeSerDeshabilitada(await Cliente(_apagadas).GetAsync("/api/olas"));
    }

    [Fact]
    public async Task Olas_ConFlagEncendido_Funciona()
    {
        var respuesta = await Cliente(_encendidas).GetAsync("/api/olas");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task CrearPropuesta_ConFormularioApagado_Responde404Deshabilitada()
    {
        await DebeSerDeshabilitada(await Cliente(_apagadas).PostAsync("/api/propuestas", Json()));
    }

    [Fact]
    public async Task EditarPropuesta_ConEdicionAutorApagada_Responde404Deshabilitada()
    {
        var respuesta = await Cliente(_apagadas).PatchAsync("/api/propuestas/1", Json());

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public async Task CambiarEstado_ConCambioManualApagado_Responde404Deshabilitada()
    {
        var respuesta = await Cliente(_apagadas).PatchAsync("/api/propuestas/1/estado", Json("{\"estado\":\"cerrada\"}"));

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public async Task DecisionDelJefe_ConAprobacionApagada_Responde404Deshabilitada()
    {
        var respuesta = await Cliente(_apagadas).PostAsync("/api/propuestas/1/decision", Json());

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public async Task AprobacionesPendientes_ConAprobacionApagada_Responde404Deshabilitada()
    {
        var respuesta = await Cliente(_apagadas).GetAsync("/api/propuestas/aprobaciones/pendientes");

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public async Task Listar_AlcanceEquipo_ConAprobacionApagada_Responde404Deshabilitada()
    {
        var respuesta = await Cliente(_apagadas).GetAsync("/api/propuestas?alcance=equipo");

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public async Task Listar_AlcanceMio_ConMisPropuestasApagado_Responde404Deshabilitada()
    {
        var respuesta = await Cliente(_apagadas).GetAsync("/api/propuestas?alcance=mio");

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public async Task Clasificar_ConCaminoDecididoApagado_RechazaElCamino()
    {
        var respuesta = await Cliente(_apagadas).PatchAsync(
            "/api/propuestas/1/clasificacion", Json("{\"caminoDecididoId\":1}"));

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public async Task AccionMasiva_DeEstado_ConCambioManualApagado_Responde404Deshabilitada()
    {
        var respuesta = await Cliente(_apagadas).PostAsync(
            "/api/propuestas/acciones-masivas",
            Json("{\"idsPropuesta\":[1],\"accion\":\"estado\",\"estado\":\"cerrada\"}"));

        await DebeSerDeshabilitada(respuesta);
    }

    [Fact]
    public void Funcionalidades_UnNombreDesconocidoCuentaComoApagado()
    {
        using var servicios = _encendidas.Services.CreateScope();
        var funcionalidades = (IFuncionalidades)servicios.ServiceProvider.GetService(typeof(IFuncionalidades))!;

        funcionalidades.EstaHabilitada("NoExiste").Should().BeFalse();
        funcionalidades.EstaHabilitada(Funcionalidad.Olas).Should().BeTrue();
    }
}
