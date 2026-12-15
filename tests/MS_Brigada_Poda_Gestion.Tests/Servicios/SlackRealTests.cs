using BrigadaDePoda.Api.Servicios.Externos.Slack;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using Xunit.Abstractions;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>
/// Prueba de humo <b>opcional</b> del envío real por MS_Mensajeria: manda <b>un</b> DM de prueba al correo de
/// pruebas (<c>Slack:CorreoPruebas</c>), nunca a un tercero. Solo corre si están definidas
/// <c>BDP_SLACK_ENVIAR=1</c>, <c>BDP_SLACK_URL</c>, <c>BDP_SLACK_TOKEN</c> y <c>BDP_SLACK_CORREO</c>; en CI no hace
/// nada. Imprime solo el resultado, sin correos ni tokens.
/// </summary>
public class SlackRealTests
{
    private readonly ITestOutputHelper _salida;

    public SlackRealTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    [Fact]
    public async Task UnDmDePrueba_LlegaAlCorreoDePruebasPorMensajeria()
    {
        var url = Environment.GetEnvironmentVariable("BDP_SLACK_URL");
        var token = Environment.GetEnvironmentVariable("BDP_SLACK_TOKEN");
        var correo = Environment.GetEnvironmentVariable("BDP_SLACK_CORREO");
        if (Environment.GetEnvironmentVariable("BDP_SLACK_ENVIAR") != "1"
            || string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(correo))
        {
            return;
        }

        var servicios = new ServiceCollection();
        servicios.AddHttpClient(MensajeriaSlackNotifier.NombreCliente, c => c.Timeout = TimeSpan.FromSeconds(30));
        using var proveedor = servicios.BuildServiceProvider();

        var real = new MensajeriaSlackNotifier(
            proveedor.GetRequiredService<IHttpClientFactory>(),
            Options.Create(new OpcionesMensajeria { UrlBase = url, TimeoutSegundos = 30 }),
            token,
            NullLogger<MensajeriaSlackNotifier>.Instance);
        var notificador = new SlackNotifierConRedireccion(real, correo.Trim());

        var resultado = await notificador.EnviarDmAsync(
            "destinatario.original@ejemplo.invalid",
            "*Brigada de Poda · prueba de integración*\nSi ves este mensaje, MS_Mensajeria y el App-Token funcionan. No requiere ninguna acción.");

        _salida.WriteLine($"Enviado={resultado.Enviado} Error={resultado.Error ?? "-"}");
        resultado.Enviado.Should().BeTrue($"el envío real falló: {resultado.Error}");
    }
}
