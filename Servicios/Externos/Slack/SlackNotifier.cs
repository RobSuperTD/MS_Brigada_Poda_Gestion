using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Externos.Slack;

/// <summary>Resultado de un envío: nunca lanza, para que un fallo de Slack no afecte a la operación de negocio.</summary>
/// <param name="Error">Motivo corto y sin datos personales (p. ej. <c>HTTP_500</c>, <c>TIMEOUT</c>).</param>
public sealed record ResultadoEnvioSlack(bool Enviado, string? Error = null);

/// <summary>Envío de un mensaje directo (DM) de Slack a una persona, por su correo (tanda 3 §3.9).</summary>
public interface ISlackNotifier
{
    /// <summary><c>true</c> si el envío es real (MS_Mensajeria) y no el simulado.</summary>
    bool EsReal { get; }

    Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default);
}

public sealed class OpcionesMensajeria
{
    public const string Seccion = "Mensajeria";

    /// <summary>Base de MS_Mensajeria, sin la barra final: <c>https://…/MS_Mensajeria/Api</c>.</summary>
    public string UrlBase { get; set; } = string.Empty;

    /// <summary>Tiempo máximo de cada llamada: corre dentro de la solicitud del usuario (decisión #45).</summary>
    public int TimeoutSegundos { get; set; } = 10;
}

/// <summary>Opciones propias de este proyecto para los avisos.</summary>
public sealed class OpcionesSlack
{
    public const string Seccion = "Slack";

    /// <summary>
    /// Si tiene valor, <b>todos</b> los DM se redirigen a este correo (con el destinatario original en el texto).
    /// Solo para desarrollo y pruebas; en producción debe quedar vacío.
    /// </summary>
    public string? CorreoPruebas { get; set; }

    /// <summary>Dirección de la aplicación, para el enlace de los mensajes a líder y brigada.</summary>
    public string UrlApp { get; set; } = "https://app.administracionsuper.com/Brigada_Poda_Gestion/";
}

/// <summary>Registra el mensaje en el log en lugar de enviarlo (desarrollo y pruebas).</summary>
public sealed class MockSlackNotifier : ISlackNotifier
{
    private readonly ILogger<MockSlackNotifier> _logger;

    public MockSlackNotifier(ILogger<MockSlackNotifier> logger)
    {
        _logger = logger;
    }

    public bool EsReal => false;

    public Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default)
    {
        // El correo no se escribe en el log: es un dato personal.
        _logger.LogInformation("Slack simulado: DM de {Caracteres} caracteres.", mensaje.Length);
        return Task.FromResult(new ResultadoEnvioSlack(true));
    }
}

/// <summary>DM real a través de MS_Mensajeria (<c>POST {UrlBase}/Mensajeria/EnviarSlack</c>, header <c>App-Token</c>).</summary>
public sealed class MensajeriaSlackNotifier : ISlackNotifier
{
    public const string NombreCliente = "Mensajeria";

    private readonly IHttpClientFactory _http;
    private readonly IOptions<OpcionesMensajeria> _opciones;
    private readonly string _token;
    private readonly ILogger<MensajeriaSlackNotifier> _logger;

    public MensajeriaSlackNotifier(
        IHttpClientFactory http,
        IOptions<OpcionesMensajeria> opciones,
        string appToken,
        ILogger<MensajeriaSlackNotifier> logger)
    {
        _http = http;
        _opciones = opciones;
        _token = appToken;
        _logger = logger;
    }

    public bool EsReal => true;

    public async Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default)
    {
        try
        {
            using var solicitud = new HttpRequestMessage(HttpMethod.Post, $"{_opciones.Value.UrlBase.TrimEnd('/')}/Mensajeria/EnviarSlack")
            {
                // tipoCuerpoMensaje 2 = markdown de Slack
                Content = JsonContent.Create(new { destinatario = correo, cuerpoMensaje = mensaje, tipoCuerpoMensaje = 2 })
            };
            solicitud.Headers.Add("App-Token", _token);

            using var respuesta = await _http.CreateClient(NombreCliente).SendAsync(solicitud, cancellationToken);
            if (respuesta.IsSuccessStatusCode)
            {
                return new ResultadoEnvioSlack(true);
            }

            var codigo = (int)respuesta.StatusCode;
            if (codigo == 401)
            {
                _logger.LogError("MS_Mensajeria rechazó el App-Token (401): revise SuperIdentity:AppToken.");
            }
            else
            {
                _logger.LogWarning("MS_Mensajeria respondió {Codigo} al enviar un DM de Slack.", codigo);
            }

            return new ResultadoEnvioSlack(false, $"HTTP_{codigo}");
        }
        catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning("MS_Mensajeria no respondió dentro del tiempo máximo.");
            return new ResultadoEnvioSlack(false, "TIMEOUT");
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or InvalidOperationException)
        {
            _logger.LogWarning(ex, "No se pudo contactar a MS_Mensajeria.");
            return new ResultadoEnvioSlack(false, "SIN_CONEXION");
        }
    }
}

/// <summary>
/// Redirige todos los DM a <c>Slack:CorreoPruebas</c> cuando está configurado: nunca se escribe a un tercero
/// mientras se prueba. El texto conserva a quién iba dirigido.
/// </summary>
public sealed class SlackNotifierConRedireccion : ISlackNotifier
{
    private readonly ISlackNotifier _interno;
    private readonly string _correoPruebas;

    public SlackNotifierConRedireccion(ISlackNotifier interno, string correoPruebas)
    {
        _interno = interno;
        _correoPruebas = correoPruebas;
    }

    public bool EsReal => _interno.EsReal;

    public Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default)
    {
        var texto = $"_[Modo pruebas] Iba dirigido a: {correo.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;")}_\n\n{mensaje}";
        return _interno.EnviarDmAsync(_correoPruebas, texto, cancellationToken);
    }
}
