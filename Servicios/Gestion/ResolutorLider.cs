using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Personas;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>Origen del líder de una propuesta.</summary>
public static class OrigenLider
{
    public const string Jerarquia = "jerarquia";
    public const string Proyecto = "proyecto";
    public const string Brigada = "brigada";

    /// <summary>El líder anterior rechazó la asignación y eligió a este (tanda 4, R-DEC-13).</summary>
    public const string Rechazo = "rechazo";
}

/// <summary>
/// Líder que se muestra de una propuesta (tanda 3 §3.3): el guardado, o el derivado por jerarquía.
/// </summary>
/// <param name="Confirmado"><c>false</c> si es solo el jefe del autor calculado al leer (aún sin guardar).</param>
/// <param name="NoDisponible"><c>true</c> si la estructura de jefes no respondió y no se pudo derivar.</param>
public sealed record LiderEfectivo(
    string? Documento,
    string? Nombre,
    string? Cargo,
    string? Origen,
    bool Confirmado,
    bool NoDisponible = false)
{
    public static LiderEfectivo Ninguno { get; } = new(null, null, null, null, false);

    public bool TieneLider => Documento is not null;
}

/// <summary>
/// Calcula el líder efectivo: el guardado en la ficha o el jefe inmediato vigente del autor (R-LID-01), salvo que la propuesta esté marcada como «asignación rechazada».
/// <b>Nunca escribe.</b> Si la estructura no está disponible, devuelve «no disponible» en vez de fallar.
/// </summary>
public class ResolutorLider
{
    private readonly IOrganizacionService _organizacion;
    private readonly IPersonaActivaService _personas;
    private readonly ILogger<ResolutorLider> _log;

    public ResolutorLider(IOrganizacionService organizacion, IPersonaActivaService personas, ILogger<ResolutorLider> log)
    {
        _organizacion = organizacion;
        _personas = personas;
        _log = log;
    }

    public async Task<LiderEfectivo> ResolverAsync(
        string? documentoAutor,
        string? documentoLiderGuardado,
        string? nombreLiderGuardado,
        string? origenGuardado,
        CancellationToken cancellationToken = default,
        bool rechazoPendiente = false)
    {
        if (!string.IsNullOrWhiteSpace(documentoLiderGuardado))
        {
            var persona = await BuscarPersonaAsync(documentoLiderGuardado, cancellationToken);
            return new LiderEfectivo(
                documentoLiderGuardado,
                string.IsNullOrWhiteSpace(nombreLiderGuardado) ? persona?.Nombre ?? documentoLiderGuardado : nombreLiderGuardado,
                persona?.Cargo,
                origenGuardado ?? OrigenLider.Brigada,
                true);
        }

        // R-DEC-14: el líder de un proyecto devolvió la propuesta a la brigada; no se vuelve a derivar el jefe del autor.
        if (rechazoPendiente || string.IsNullOrWhiteSpace(documentoAutor))
        {
            return LiderEfectivo.Ninguno;
        }

        try
        {
            var jefe = await _organizacion.ResolverJefeInmediatoAsync(documentoAutor, cancellationToken);
            if (string.IsNullOrWhiteSpace(jefe))
            {
                return LiderEfectivo.Ninguno;
            }

            var persona = await BuscarPersonaAsync(jefe, cancellationToken);
            return new LiderEfectivo(jefe, persona?.Nombre ?? jefe, persona?.Cargo, OrigenLider.Jerarquia, false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "No se pudo derivar el líder por jerarquía: la estructura no está disponible.");
            return LiderEfectivo.Ninguno with { NoDisponible = true };
        }
    }

    private async Task<PersonaActiva?> BuscarPersonaAsync(string documento, CancellationToken cancellationToken)
    {
        try
        {
            return await _personas.ObtenerPorDocumentoAsync(documento, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "No se pudo consultar la persona {Documento}.", documento);
            return null;
        }
    }
}
