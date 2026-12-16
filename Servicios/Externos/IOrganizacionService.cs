namespace BrigadaDePoda.Api.Servicios.Externos;

/// <summary>Subárea de la estructura organizacional externa.</summary>
public class SubareaOrganizacional
{
    public string Subarea { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
}

/// <summary>
/// Área de la estructura organizacional externa con sus subáreas.
/// Las áreas y subáreas no se persisten en la base de datos de la aplicación: son un dato
/// maestro de la organización (ver D-02 en la especificación).
/// </summary>
public class AreaOrganizacional
{
    public string Area { get; init; } = string.Empty;
    public string Label { get; init; } = string.Empty;
    public IReadOnlyList<SubareaOrganizacional> Subareas { get; init; } = Array.Empty<SubareaOrganizacional>();
}

/// <summary>Vinculo de dependencia laboral (colaborador - jefe inmediato) de una fuente externa.</summary>
public class VinculoOrganizacional
{
    public string Documento { get; init; } = string.Empty;
    public string? DocumentoJefeInmediato { get; init; }
    public bool EsJefe { get; init; }
}

/// <summary>
/// Frontera con la fuente de estructura organizacional (Talento Humano). En v1 se implementa con
/// datos mock; el contrato no cambia al conectar el servicio real.
/// </summary>
public interface IOrganizacionService
{
    Task<bool> EsJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default);

    Task<string?> ResolverJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<string>> ObtenerDocumentosColaboradoresAsync(
        string documentoJefe,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VinculoOrganizacional>> ObtenerEstructuraAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Documentos de quienes son jefe inmediato de alguien en la estructura (tanda 4, R-LID-03): la fuente de la
    /// lista de líderes disponibles. Sin repetidos.
    /// </summary>
    Task<IReadOnlyList<string>> ObtenerDocumentosLideresAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Áreas de la organización con sus subáreas. La relación es jerárquica: cada área trae
    /// la lista de sus subáreas.
    /// </summary>
    Task<IReadOnlyList<AreaOrganizacional>> ObtenerAreasAsync(CancellationToken cancellationToken = default);
}
