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

    /// <summary>
    /// Resuelve varias personas en una sola llamada. La implementación por defecto itera sobre
    /// <see cref="ObtenerPersonaAsync"/>; la fuente real puede sobrescribirla con un endpoint
    /// por lote para no disparar una consulta por documento.
    /// </summary>
    async Task<IReadOnlyList<PersonaIdentidad>> ObtenerPersonasAsync(
        IReadOnlyList<string> documentos,
        CancellationToken cancellationToken = default)
    {
        var resultado = new List<PersonaIdentidad>();

        foreach (var documento in documentos)
        {
            var persona = await ObtenerPersonaAsync(documento, cancellationToken);
            if (persona is not null)
            {
                resultado.Add(persona);
            }
        }

        return resultado;
    }

    /// <summary>
    /// Documentos de las personas que pertenecen a un área (y opcionalmente a una subárea).
    /// Permite filtrar el backlog del Comité por la organización del autor sin persistirla.
    /// </summary>
    Task<IReadOnlyList<string>> ObtenerDocumentosPorAreaAsync(
        string? area,
        string? subarea,
        CancellationToken cancellationToken = default);
}
