using BrigadaDePoda.Api.Servicios.Externos.Brigada;

namespace BrigadaDePoda.Api.Servicios.Externos.Personas;

/// <summary>
/// <see cref="IIdentityService"/> sobre la base de empleados activos (PostgreSQL de talento humano) y los
/// miembros de la brigada de SuperIdentity: reemplaza al mock de identidad. Nombre, cargo, área y subárea salen
/// de <see cref="IPersonaActivaService"/>; pertenecer a la brigada, de <see cref="IMiembrosBrigadaService"/>.
/// <b>Nunca expone el correo</b> (<c>/api/organizacion/persona/{documento}</c> lo devolvería a cualquier usuario
/// autenticado); las notificaciones lo leen directamente de <see cref="IPersonaActivaService.ObtenerCorreoAsync"/>.
/// </summary>
public sealed class PersonasIdentityService : IIdentityService
{
    private readonly IPersonaActivaService _personas;
    private readonly IMiembrosBrigadaService _brigada;

    public PersonasIdentityService(IPersonaActivaService personas, IMiembrosBrigadaService brigada)
    {
        _personas = personas;
        _brigada = brigada;
    }

    /// <summary><c>null</c> si el documento no es de una persona activa.</summary>
    public async Task<PersonaIdentidad?> ObtenerPersonaAsync(string documento, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            return null;
        }

        var persona = await _personas.ObtenerPorDocumentoAsync(documento.Trim(), cancellationToken);
        if (persona is null)
        {
            return null;
        }

        return new PersonaIdentidad
        {
            Documento = persona.Documento,
            Nombre = persona.Nombre,
            Cargo = persona.Cargo,
            Area = persona.Area,
            Subarea = persona.Subarea,
            EsMiembroComite = await EsMiembroComiteAsync(persona.Documento, cancellationToken)
        };
    }

    public async Task<bool> EsMiembroComiteAsync(string documento, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            return false;
        }

        var miembros = await _brigada.ObtenerAsync(cancellationToken);
        return miembros.Any(m => string.Equals(m.Documento, documento.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    public async Task<IReadOnlyList<string>> ObtenerDocumentosPorAreaAsync(
        string? area, string? subarea, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(area) && string.IsNullOrWhiteSpace(subarea))
        {
            return Array.Empty<string>();
        }

        var todas = await _personas.ObtenerTodasAsync(cancellationToken);
        return todas
            .Where(p => (string.IsNullOrWhiteSpace(area) || string.Equals(p.Area, area.Trim(), StringComparison.OrdinalIgnoreCase))
                        && (string.IsNullOrWhiteSpace(subarea) || string.Equals(p.Subarea, subarea.Trim(), StringComparison.OrdinalIgnoreCase)))
            .Select(p => p.Documento)
            .ToList();
    }
}
