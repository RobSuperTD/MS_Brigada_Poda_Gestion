using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace MS_Brigada_De_Poda.Tests.Integracion;

public class PersonasEndpointTests : IAsyncLifetime
{
    private readonly ApiFactorySinFuncionalidades _factory = new();

    public async Task InitializeAsync() => await _factory.InitializeAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Cliente(string documento)
    {
        var cliente = _factory.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Usuario-Fake", documento);
        return cliente;
    }

    [Fact]
    public async Task Personas_BuscaPorNombre_YNuncaExponeElCorreo()
    {
        var respuesta = await Cliente("1000000301").GetAsync("/api/personas?q=l%C3%ADder%20sint%C3%A9tico");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("total").GetInt32().Should().Be(5);
        var primero = cuerpo.GetProperty("items")[0];
        primero.GetProperty("tieneCorreo").GetBoolean().Should().BeTrue();
        primero.GetProperty("cargo").GetString().Should().NotBeNullOrEmpty();
        primero.TryGetProperty("correo", out _).Should().BeFalse("el correo nunca viaja al frontend");
        (await respuesta.Content.ReadAsStringAsync()).Should().NotContain("@");
    }

    [Fact]
    public async Task Personas_SoloLaBrigada_UnColaboradorRecibe403()
    {
        var respuesta = await Cliente("1000000302").GetAsync("/api/personas?q=a");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task MiembrosBrigada_DevuelveElCatalogo_YSincronizaElEspejo()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var espejo = new PersonaRolEspejo(db, TimeProvider.System);
            await espejo.AsegurarAsync(new MiembroBrigada("1000000999", "Miembro Sintético", "CARGO", "AREA", null));
        }

        var respuesta = await Cliente("1000000301").GetAsync("/api/miembros-brigada");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        cuerpo.GetProperty("total").GetInt32().Should().Be(1);
        var miembro = cuerpo.GetProperty("items")[0];
        miembro.GetProperty("documento").GetString().Should().Be("1000000999");
        miembro.GetProperty("nombre").GetString().Should().Be("Miembro Sintético");
    }

    [Fact]
    public async Task MiembrosBrigada_SoloLaBrigada_UnColaboradorRecibe403()
    {
        var respuesta = await Cliente("1000000302").GetAsync("/api/miembros-brigada");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
