using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Externos.Mocks;

public class OpcionesMockIdentity
{
    /// <summary>Documentos que pertenecen al Comité de Poda.</summary>
    public string[] DocumentosComite { get; set; } = Array.Empty<string>();

    /// <summary>Nombre, correo, cargo, nivel y área por documento (mock).</summary>
    public Dictionary<string, PersonaMock> Personas { get; set; } = new();
}

public class PersonaMock
{
    public string Nombre { get; set; } = string.Empty;
    public string? Correo { get; set; }
    public string? Cargo { get; set; }
    public string? Nivel { get; set; }
    public string? Area { get; set; }
    public string? Subarea { get; set; }
}

/// <summary>
/// Implementación mock de la identidad. Se reemplaza por <c>SuperIdentityService</c> cuando la
/// fuente real esté disponible (ver D-01 en la especificación).
/// </summary>
public class MockIdentityService : IIdentityService
{
    private readonly OpcionesMockIdentity _opciones;

    public MockIdentityService(IOptions<OpcionesMockIdentity> opciones)
    {
        _opciones = opciones.Value;
    }

    public Task<PersonaIdentidad?> ObtenerPersonaAsync(string documento, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            return Task.FromResult<PersonaIdentidad?>(null);
        }

        if (_opciones.Personas.TryGetValue(documento, out var persona))
        {
            return Task.FromResult<PersonaIdentidad?>(new PersonaIdentidad
            {
                Documento = documento,
                Nombre = persona.Nombre,
                Correo = persona.Correo,
                Cargo = persona.Cargo,
                Nivel = persona.Nivel,
                Area = persona.Area,
                Subarea = persona.Subarea,
                EsMiembroComite = EsMiembroComite(documento)
            });
        }

        // Documento desconocido: se devuelve una identidad mínima para no bloquear el flujo.
        return Task.FromResult<PersonaIdentidad?>(new PersonaIdentidad
        {
            Documento = documento,
            Nombre = $"Colaborador {documento}",
            EsMiembroComite = EsMiembroComite(documento)
        });
    }

    public Task<bool> EsMiembroComiteAsync(string documento, CancellationToken cancellationToken = default)
        => Task.FromResult(EsMiembroComite(documento));

    public Task<IReadOnlyList<string>> ObtenerDocumentosPorAreaAsync(
        string? area,
        string? subarea,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(area) && string.IsNullOrWhiteSpace(subarea))
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }

        var documentos = _opciones.Personas
            .Where(par => (string.IsNullOrWhiteSpace(area)
                               || string.Equals(par.Value.Area, area.Trim(), StringComparison.OrdinalIgnoreCase))
                           && (string.IsNullOrWhiteSpace(subarea)
                               || string.Equals(par.Value.Subarea, subarea.Trim(), StringComparison.OrdinalIgnoreCase)))
            .Select(par => par.Key)
            .ToList();

        return Task.FromResult<IReadOnlyList<string>>(documentos);
    }

    private bool EsMiembroComite(string documento)
        => _opciones.DocumentosComite.Contains(documento, StringComparer.OrdinalIgnoreCase);
}
