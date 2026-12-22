using System.Text;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Domain.Servicios;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>A quién va dirigido un aviso: define qué datos puede ver (anonimato, §2.8).</summary>
public static class TipoDestinatario
{
    public const string Autor = "autor";
    public const string Lider = "lider";
    public const string Brigada = "brigada";
}

/// <summary>
/// Texto de los avisos (markdown de Slack, tipo 2). Todo lo que escribe una persona se escapa
/// (<c>&amp; &lt; &gt;</c>) para que no pueda inyectar enlaces o menciones como <c>&lt;!channel&gt;</c>.
/// Nunca incluye cédulas; al líder nunca le llega la identidad del autor y al autor no le llegan el líder ni
/// el responsable por nombre.
/// </summary>
public static class ConstructorMensajesSlack
{
    private const int MaximoEnResumen = 10;

    /// <summary>Todo mensaje abre con la marca de la aplicación, para que quien lo recibe sepa de dónde viene.</summary>
    public const string Marca = "Brigada de Poda";

    /// <summary>Encabezado de todo mensaje: la marca y de qué trata el aviso (<c>:scissors: *Brigada de Poda* · Decisión final</c>).</summary>
    public static string Encabezado(string tipoAviso) => $":scissors: *{Marca}* · " + tipoAviso switch
    {
        TipoAviso.LiderAsignado => "Te asignaron como líder",
        TipoAviso.ResponsableAsignado => "Te asignaron como responsable",
        TipoAviso.AclararProcedimiento => "Aclarar procedimiento",
        TipoAviso.Cierre => "Propuesta cerrada",
        TipoAviso.PasoSeguimiento => "Pasó a seguimiento",
        TipoAviso.RechazoAsignacion or TipoAviso.RechazoProyecto => "Asignación rechazada",
        _ => "Decisión final"
    };

    public static string Escapar(string? texto)
        => (texto ?? string.Empty).Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>Prioridad cuando una misma persona recibiría varios avisos de la misma operación: gana el más completo.</summary>
    public static int Prioridad(string tipoAviso) => tipoAviso switch
    {
        TipoAviso.Cierre => 5,
        TipoAviso.DecisionFinal => 4,
        TipoAviso.AclararProcedimiento => 3,
        TipoAviso.PasoSeguimiento => 3,
        TipoAviso.RechazoAsignacion or TipoAviso.RechazoProyecto => 3,
        TipoAviso.LiderAsignado => 2,
        _ => 1
    };

    public static string Individual(string tipoAviso, string destinatario, AvisoPropuesta a, string urlApp)
    {
        var actividad = Escapar(a.Actividad);
        var enlace = destinatario == TipoDestinatario.Autor ? null : EnlacePropuesta(urlApp, a.IdRespuestaFormulario);
        var texto = new StringBuilder(Encabezado(tipoAviso)).Append('\n');

        switch (tipoAviso)
        {
            case TipoAviso.LiderAsignado:
                texto.Append($":bust_in_silhouette: Eres el *líder* de la propuesta *#{a.IdRespuestaFormulario}*: _{actividad}_.\n")
                     .Append("Te toca registrar tu decisión sobre ella.");
                break;

            case TipoAviso.ResponsableAsignado:
                texto.Append($":clipboard: Quedaste como *responsable* de la propuesta *#{a.IdRespuestaFormulario}*: _{actividad}_.");
                break;

            case TipoAviso.AclararProcedimiento:
                texto.Append($":question: La brigada pidió *aclarar el procedimiento* de la propuesta *#{a.IdRespuestaFormulario}*: _{actividad}_.\n")
                     .Append("Es una decisión neutral: la propuesta sigue en revisión hasta que la brigada y el líder decidan.");
                break;

            case TipoAviso.RechazoAsignacion:
                texto.Append($":no_entry: El líder rechazó la asignación de la propuesta *#{a.IdRespuestaFormulario}* (_{actividad}_) y quedó a cargo de *{Escapar(a.NombreLiderNuevo)}*.")
                     .Append($"\nJustificación: _{Escapar(a.Justificacion)}_");
                break;

            case TipoAviso.RechazoProyecto:
                texto.Append($":no_entry: El líder del proyecto *{Escapar(a.NombreProyecto)}* rechazó la asignación de la propuesta *#{a.IdRespuestaFormulario}* (_{actividad}_).")
                     .Append("\nQueda sin líder y sin proyecto: asigna un líder o asocia otro proyecto.")
                     .Append($"\nJustificación: _{Escapar(a.Justificacion)}_");
                break;

            case TipoAviso.PasoSeguimiento:
                texto.Append($":mag: La propuesta *#{a.IdRespuestaFormulario}* (_{actividad}_) pasó a *seguimiento*.")
                     .Append(PrimerSeguimiento(a, "\n"));
                break;

            default:
                var decision = Etiqueta(a.DecisionFinal);
                texto.Append(a.Cerrada
                    ? $":white_check_mark: La propuesta *#{a.IdRespuestaFormulario}* (_{actividad}_) quedó *cerrada* con la decisión final *{decision}*."
                    : $":white_check_mark: La propuesta *#{a.IdRespuestaFormulario}* (_{actividad}_) tiene decisión final: *{decision}*.");

                if (destinatario != TipoDestinatario.Autor && !string.IsNullOrEmpty(a.Concordancia))
                {
                    texto.Append($"\nConcordaron: {Concordaron(a.Concordancia)}.");
                }

                texto.Append(PrimerSeguimiento(a, "\n"));

                if (tipoAviso == TipoAviso.Cierre && a.Personas is not null && a.HorasMes is not null)
                {
                    texto.Append($"\nImpacto registrado: {a.Personas} persona(s) y {a.HorasMes:0.##} horas al mes por persona.");
                }

                break;
        }

        if (enlace is not null)
        {
            texto.Append('\n').Append(enlace);
        }

        return texto.ToString();
    }

    /// <summary>Un solo mensaje para varias propuestas de una acción en bloque (decisión #45).</summary>
    public static string Resumen(string tipoAviso, string destinatario, IReadOnlyList<AvisoPropuesta> avisos, string urlApp)
    {
        var ids = avisos.Select(a => a.IdRespuestaFormulario).Distinct().OrderBy(i => i, IdRespuesta.OrdenNatural).ToList();
        var lista = string.Join(", ", ids.Take(MaximoEnResumen).Select(i => $"#{i}"));
        if (ids.Count > MaximoEnResumen)
        {
            lista += $" y {ids.Count - MaximoEnResumen} más";
        }

        var n = ids.Count;
        var texto = new StringBuilder(Encabezado(tipoAviso)).Append('\n').Append(tipoAviso switch
        {
            TipoAviso.LiderAsignado => $":bust_in_silhouette: Eres el *líder* de *{n}* propuestas nuevas y te toca registrar tu decisión: {lista}.",
            TipoAviso.ResponsableAsignado => $":clipboard: Quedaste como *responsable* de *{n}* propuestas: {lista}.",
            TipoAviso.AclararProcedimiento => $":question: La brigada pidió *aclarar el procedimiento* de *{n}* propuestas (decisión neutral, siguen en revisión): {lista}.",
            TipoAviso.PasoSeguimiento => $":mag: *{n}* propuestas pasaron a *seguimiento*: {lista}.",
            TipoAviso.RechazoAsignacion or TipoAviso.RechazoProyecto => $":no_entry: El líder rechazó la asignación de *{n}* propuestas: {lista}.",
            TipoAviso.Cierre => destinatario == TipoDestinatario.Autor
                ? $":white_check_mark: *{n}* de tus propuestas quedaron cerradas."
                : $":white_check_mark: Se cerraron *{n}* propuestas: {lista}.",
            _ => destinatario == TipoDestinatario.Autor
                ? $":white_check_mark: *{n}* de tus propuestas tienen decisión final."
                : $":white_check_mark: *{n}* propuestas tienen decisión final: {lista}."
        });

        if (destinatario != TipoDestinatario.Autor)
        {
            texto.Append('\n').Append($"<{urlApp.TrimEnd('/')}/|Ir a la aplicación>");
        }

        return texto.ToString();
    }

    /// <summary>«En seguimiento: el primer seguimiento es el dd/MM/yyyy.» (fecha de Bogotá), o nada si no hay seguimiento.</summary>
    private static string PrimerSeguimiento(AvisoPropuesta a, string separador)
        => a.FechaSeguimiento is { } fecha
            ? $"{separador}En seguimiento: el primer seguimiento es el {CalendarioLaboral.FechaEnBogota(fecha):dd/MM/yyyy}."
            : string.Empty;

    private static string EnlacePropuesta(string urlApp, string id)
        => $"<{urlApp.TrimEnd('/')}/propuesta/{Uri.EscapeDataString(id)}|Ir a la propuesta>";

    private static string Etiqueta(string? decision)
        => string.IsNullOrWhiteSpace(decision) ? "sin definir" : decision.Replace('_', ' ');

    private static string Concordaron(string concordancia) => concordancia switch
    {
        Concordancia.BrigadaYLider => "brigada y líder",
        Concordancia.UsuarioYLider => "líder y la decisión sugerida en el formulario",
        Concordancia.Confirmacion => "confirmación de la brigada",
        _ => "las decisiones registradas"
    };
}
