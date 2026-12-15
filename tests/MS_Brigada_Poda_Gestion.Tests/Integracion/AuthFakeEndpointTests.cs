using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Integracion;

/// <summary>
/// Pruebas del login del proveedor de autenticación fake: se entra solo con la cédula de un
/// usuario simulado (sin contraseña ni código de doble factor) y la sesión viaja como token.
/// </summary>
public class AuthFakeEndpointTests : IAsyncLifetime
{
    private readonly ApiFactory _factory = new();

    public async Task InitializeAsync() => await _factory.InitializeAsync();

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task LoginDirecto_ConCedulaDeUsuarioSimulado_DevuelveTokenDeSesion()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/login-directo", new { documento = "1000000301" });

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);

        var cuerpo = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        var token = cuerpo.GetProperty("data").GetProperty("accessToken").GetString();
        token.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task LoginDirecto_ConCedulaNoRegistrada_RechazaElAcceso()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/login-directo", new { documento = "99999999" });

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task TokenDeSesion_AutenticaLasPeticionesConEseUsuario()
    {
        var cliente = _factory.CreateClient();

        var login = await cliente.PostAsJsonAsync("/api/auth/login-directo", new { documento = "1000000304" });
        var cuerpo = await login.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            cuerpo.GetProperty("data").GetProperty("accessToken").GetString());

        var perfil = await cliente.GetFromJsonAsync<JsonElement>("/api/me");

        perfil.GetProperty("documento").GetString().Should().Be("1000000304");
        perfil.GetProperty("esMiembroComite").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task TokenDeSesionInvalido_NoAutentica()
    {
        var cliente = _factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "token-inventado");

        var respuesta = await cliente.GetAsync("/api/me");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Refresh_ConTokenVigente_DevuelveUnTokenNuevo()
    {
        var cliente = _factory.CreateClient();

        var login = await cliente.PostAsJsonAsync("/api/auth/login-directo", new { documento = "1000000303" });
        var cuerpo = await login.Content.ReadFromJsonAsync<JsonElement>();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            cuerpo.GetProperty("data").GetProperty("accessToken").GetString());

        var respuesta = await cliente.PostAsync("/api/auth/refresh", null);

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var refresco = await respuesta.Content.ReadFromJsonAsync<JsonElement>();
        refresco.GetProperty("data").GetProperty("accessToken").GetString().Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task FlujoDeDobleFactor_NoAplicaEnElProveedorFake()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsJsonAsync("/api/auth/validar-usuario", new { documento = "1000000301" });

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task CerrarSesion_RespondeOk()
    {
        var cliente = _factory.CreateClient();

        var respuesta = await cliente.PostAsync("/api/auth/cerrar-sesion?global=true", null);

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
