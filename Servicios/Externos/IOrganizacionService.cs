namespace BrigadaDePoda.Api.Servicios.Externos;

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
}
