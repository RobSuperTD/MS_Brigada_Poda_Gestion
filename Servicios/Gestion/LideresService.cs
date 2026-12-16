using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Personas;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>
/// Lista de líderes disponibles (tanda 4, R-LID-03 a R-LID-05): las personas que figuran como jefe inmediato de alguien
/// en la estructura organizacional y que además son personal activo. Es la única lista que alimenta todos los selectores
/// de líder (el líder de la propuesta, el de un proyecto y el nuevo líder al rechazar) y la que valida las asignaciones.
/// </summary>
public interface ILideresService
{
    /// <summary>Líderes disponibles, ordenados por nombre y sin repetidos.</summary>
    Task<IReadOnlyList<PersonaActiva>> ListarAsync(CancellationToken cancellationToken = default);

    /// <summary>El líder con ese documento, o <c>null</c> si no está en la lista.</summary>
    Task<PersonaActiva?> ObtenerAsync(string? documento, CancellationToken cancellationToken = default);

    Task<bool> EsLiderAsync(string? documento, CancellationToken cancellationToken = default);
}

/// <summary>
/// Une la estructura de jefes (<see cref="IOrganizacionService"/>, con su caché) con las personas activas
/// (<see cref="IPersonaActivaService"/>, con el suyo): no tiene caché propio. Si alguna fuente no responde
/// lanza <c>503 FUENTE_NO_DISPONIBLE</c>.
/// </summary>
public sealed class LideresService : ILideresService
{
    private readonly IOrganizacionService _organizacion;
    private readonly IPersonaActivaService _personas;
    private readonly ILogger<LideresService> _log;

    public LideresService(IOrganizacionService organizacion, IPersonaActivaService personas, ILogger<LideresService> log)
    {
        _organizacion = organizacion;
        _personas = personas;
        _log = log;
    }

    public async Task<IReadOnlyList<PersonaActiva>> ListarAsync(CancellationToken cancellationToken = default)
    {
        IReadOnlyList<string> documentos;
        try
        {
            documentos = await _organizacion.ObtenerDocumentosLideresAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "No se pudo leer la estructura organizacional para armar la lista de líderes.");
            throw GestionPropuestaService.FuenteNoDisponible("la estructura organizacional");
        }

        IReadOnlyList<PersonaActiva> activos;
        try
        {
            activos = await _personas.ObtenerTodasAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogError(ex, "No se pudo leer el personal activo para armar la lista de líderes.");
            throw GestionPropuestaService.FuenteNoDisponible("el personal activo");
        }

        var lideres = documentos
            .Where(d => !string.IsNullOrWhiteSpace(d))
            .Select(d => d.Trim())
            .ToHashSet(StringComparer.Ordinal);

        return activos
            .Where(p => lideres.Contains(p.Documento))
            .OrderBy(p => p.Nombre, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<PersonaActiva?> ObtenerAsync(string? documento, CancellationToken cancellationToken = default)
    {
        var buscado = documento?.Trim();
        if (string.IsNullOrEmpty(buscado))
        {
            return null;
        }

        return (await ListarAsync(cancellationToken)).FirstOrDefault(p => p.Documento == buscado);
    }

    public async Task<bool> EsLiderAsync(string? documento, CancellationToken cancellationToken = default)
        => await ObtenerAsync(documento, cancellationToken) is not null;
}
