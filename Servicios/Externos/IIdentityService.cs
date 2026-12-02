namespace BrigadaDePoda.Api.Servicios.Externos;

/// <summary>Datos de una persona que vive en una fuente externa (SuperIdentity / Talento Humano).</summary>
public class PersonaIdentidad
{
    public string Documento { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Correo { get; init; }
    public string? Cargo { get; init; }
    public string? Nivel { get; init; }
    public string? Area { get; init; }
    public string? Subarea { get; init; }
    public bool EsMiembroComite { get; init; }
}

/// <summary>
/// Frontera con la fuente de identidad. En v1 se implementa con datos mock (§13 de la especificación);
/// el contrato no cambia al conectar SuperIdentity.
/// </summary>
public interface IIdentityService
{
    Task<PersonaIdentidad?> ObtenerPersonaAsync(string documento, CancellationToken cancellationToken = default);

    Task<bool> EsMiembroComiteAsync(string documento, CancellationToken cancellationToken = default);
}
