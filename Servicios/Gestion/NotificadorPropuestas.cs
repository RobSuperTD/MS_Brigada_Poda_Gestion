using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>
/// Arma y envía los avisos por Slack (tanda 3 §2.8) <b>después</b> de confirmar el cambio, en la misma solicitud y
/// sin cola ni reintentos (decisión #45). Un mensaje por destinatario: el correo sale siempre de
/// <c>clb_correoorganizacional</c> por cédula; sin correo no se llama al microservicio. El resultado de cada
/// envío queda como evento <c>notificacion_slack</c>, en una transacción propia y con el mismo id de operación.
/// <b>Nunca lanza</b>: un fallo de Slack no afecta a la operación.
/// </summary>
public sealed class NotificadorPropuestas : INotificadorPropuestas
{
    public const string SinCorreo = "SIN_CORREO";

    private readonly AppDbContext _db;
    private readonly IPersonaActivaService _personas;
    private readonly ISlackNotifier _slack;
    private readonly IRegistradorEventos _eventos;
    private readonly IOptions<OpcionesSlack> _opciones;
    private readonly ILogger<NotificadorPropuestas> _logger;

    public NotificadorPropuestas(
        AppDbContext db,
        IPersonaActivaService personas,
        ISlackNotifier slack,
        IRegistradorEventos eventos,
        IOptions<OpcionesSlack> opciones,
        ILogger<NotificadorPropuestas> logger)
    {
        _db = db;
        _personas = personas;
        _slack = slack;
        _eventos = eventos;
        _opciones = opciones;
        _logger = logger;
    }

    /// <summary>Un aviso concreto para una persona sobre una propuesta.</summary>
    private sealed record Entrega(string Documento, string Destinatario, string Tipo, AvisoPropuesta Aviso);

    /// <summary>Un mensaje a enviar: individual o resumen de varias propuestas.</summary>
    private sealed record Mensaje(string Documento, string Destinatario, string Tipo, IReadOnlyList<Entrega> Entregas, string Texto);

    private sealed record Resultado(Mensaje Mensaje, bool Enviado, string? Error);

    public async Task NotificarAsync(IReadOnlyList<AvisoPropuesta> avisos, CancellationToken cancellationToken = default)
    {
        if (avisos.Count == 0)
        {
            return;
        }

        try
        {
            var mensajes = Armar(avisos);
            if (mensajes.Count == 0)
            {
                return;
            }

            // Los destinatarios se avisan en paralelo (cada llamada con su tiempo máximo).
            var resultados = await Task.WhenAll(mensajes.Select(m => EnviarAsync(m, cancellationToken)));
            await RegistrarAsync(resultados, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "No se pudieron procesar los avisos de Slack; la operación ya estaba confirmada.");
        }
    }

    // ---------------------------------------------------------------- qué mensajes salen

    private List<Mensaje> Armar(IReadOnlyList<AvisoPropuesta> avisos)
    {
        var entregas = new List<Entrega>();
        foreach (var aviso in avisos)
        {
            foreach (var (documento, destinatario) in Destinatarios(aviso))
            {
                entregas.Add(new Entrega(documento, destinatario, aviso.Tipo, aviso));
            }
        }

        // Una persona recibe un solo aviso por propuesta y operación: gana el más completo.
        var unicas = entregas
            .GroupBy(e => (e.Aviso.IdRespuestaFormulario, e.Aviso.Operacion, e.Documento))
            .Select(g => g.OrderByDescending(e => ConstructorMensajesSlack.Prioridad(e.Tipo)).First())
            .ToList();

        var url = _opciones.Value.UrlApp;
        var mensajes = new List<Mensaje>();
        foreach (var grupo in unicas.GroupBy(e => (e.Documento, e.Destinatario, e.Tipo)))
        {
            var lista = grupo.ToList();
            var propuestas = lista.Select(e => e.Aviso.IdRespuestaFormulario).Distinct().Count();
            var texto = propuestas > 1
                ? ConstructorMensajesSlack.Resumen(grupo.Key.Tipo, grupo.Key.Destinatario, lista.Select(e => e.Aviso).ToList(), url)
                : ConstructorMensajesSlack.Individual(grupo.Key.Tipo, grupo.Key.Destinatario, lista[0].Aviso, url);

            mensajes.Add(new Mensaje(grupo.Key.Documento, grupo.Key.Destinatario, grupo.Key.Tipo, lista, texto));
        }

        return mensajes;
    }

    /// <summary>
    /// Destinatarios de cada aviso (§2.8): las partes involucradas, incluso quien ejecutó la acción. Solo se avisa a quien existe
    /// (por ejemplo, una propuesta sin responsable no avisa a ninguno); una persona con dos papeles recibe un solo mensaje.
    /// <list type="bullet">
    /// <item>Responsable asignado: el responsable. Líder asignado: el líder.</item>
    /// <item>Pidieron aclarar el procedimiento, o la propuesta pasó a seguimiento: el líder y el responsable (no el autor).</item>
    /// <item>Decisión final (y cierre): el autor, el líder y el responsable.</item>
    /// </list>
    /// </summary>
    private static IEnumerable<(string Documento, string Destinatario)> Destinatarios(AvisoPropuesta a)
    {
        var candidatos = a.Tipo switch
        {
            TipoAviso.RechazoAsignacion => new (string?, string)[] { (a.DocumentoResponsable, TipoDestinatario.Brigada) },
            // R-DEC-14: el responsable; si no hay, toda la brigada (alguien tiene que reasignar).
            TipoAviso.RechazoProyecto => string.IsNullOrWhiteSpace(a.DocumentoResponsable)
                ? a.DocumentosBrigada.Select(d => ((string?)d, TipoDestinatario.Brigada)).ToArray()
                : new (string?, string)[] { (a.DocumentoResponsable, TipoDestinatario.Brigada) },
            TipoAviso.LiderAsignado => new[] { (a.DocumentoLider, TipoDestinatario.Lider) },
            TipoAviso.ResponsableAsignado => new[] { (a.DocumentoResponsable, TipoDestinatario.Brigada) },
            TipoAviso.AclararProcedimiento or TipoAviso.PasoSeguimiento => new[]
            {
                (a.DocumentoLider, TipoDestinatario.Lider),
                (a.DocumentoResponsable, TipoDestinatario.Brigada)
            },
            _ => new[]
            {
                (a.DocumentoAutor, TipoDestinatario.Autor),
                (a.DocumentoLider, TipoDestinatario.Lider),
                (a.DocumentoResponsable, TipoDestinatario.Brigada)
            }
        };

        var vistos = new HashSet<string>();
        foreach (var (documento, destinatario) in candidatos)
        {
            var doc = documento?.Trim();
            if (string.IsNullOrEmpty(doc) || !vistos.Add(doc))
            {
                continue;
            }

            yield return (doc, destinatario);
        }
    }

    // ---------------------------------------------------------------- envío

    private async Task<Resultado> EnviarAsync(Mensaje mensaje, CancellationToken ct)
    {
        string? correo;
        try
        {
            correo = await _personas.ObtenerCorreoAsync(mensaje.Documento, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "No se pudo consultar el correo de un destinatario.");
            return new Resultado(mensaje, false, "FUENTE_CORREO_NO_DISPONIBLE");
        }

        if (string.IsNullOrWhiteSpace(correo))
        {
            return new Resultado(mensaje, false, SinCorreo);
        }

        var envio = await _slack.EnviarDmAsync(correo, mensaje.Texto, ct);
        return new Resultado(mensaje, envio.Enviado, envio.Error);
    }

    // ---------------------------------------------------------------- evento notificacion_slack

    /// <summary>Un evento por propuesta y mensaje, en una transacción propia (R-EVT-02, excepción de Slack). Sin correo ni cédula.</summary>
    private async Task RegistrarAsync(IReadOnlyList<Resultado> resultados, CancellationToken ct)
    {
        var ids = resultados.SelectMany(r => r.Mensaje.Entregas).Select(e => e.Aviso.IdRespuestaFormulario).Distinct().ToList();
        var fichas = await _db.Propuesta
            .Where(p => p.PreIdRespuestaFormulario != null && ids.Contains(p.PreIdRespuestaFormulario.Value) && p.PreEstado)
            .ToDictionaryAsync(p => p.PreIdRespuestaFormulario!.Value, ct);

        foreach (var resultado in resultados)
        {
            foreach (var entrega in resultado.Mensaje.Entregas)
            {
                if (!fichas.TryGetValue(entrega.Aviso.IdRespuestaFormulario, out var ficha))
                {
                    continue;
                }

                var estado = resultado.Enviado ? "enviada" : "fallida";
                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, TipoEventoPropuesta.NotificacionSlack,
                    resultado.Enviado
                        ? $"Aviso por Slack enviado ({Rol(resultado.Mensaje.Destinatario)})."
                        : $"No se pudo enviar el aviso por Slack ({Rol(resultado.Mensaje.Destinatario)}): {resultado.Error}.",
                    ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
                    new
                    {
                        tipoDestinatario = resultado.Mensaje.Destinatario,
                        evento = entrega.Tipo,
                        estado,
                        error = resultado.Error,
                        agrupado = resultado.Mensaje.Entregas.Count > 1
                    },
                    entrega.Aviso.Operacion, Sistema: true), ct);
            }
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "No se pudo registrar el resultado de los avisos de Slack.");
            _db.ChangeTracker.Clear();
        }
    }

    private static string Rol(string destinatario) => destinatario switch
    {
        TipoDestinatario.Autor => "autor",
        TipoDestinatario.Lider => "líder",
        _ => "brigada"
    };
}
