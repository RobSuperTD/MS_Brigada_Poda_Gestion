using BrigadaDePoda.Api.Servicios.Externos.Personas;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Externos.Organizacion;

/// <summary>Vínculo colaborador → jefe inmediato vigente, tal como lo devuelve la fuente.</summary>
public sealed record VinculoEstructura(string DocumentoColaborador, string DocumentoLider);

/// <summary>Estructura de jefes (en producción, <c>VW_ESTRUCTURA_FILTRADA</c> de SQL Server).</summary>
public interface IEstructuraFuente
{
    Task<IReadOnlyList<VinculoEstructura>> CargarAsync(CancellationToken cancellationToken = default);
}

public class OpcionesOrganizacion
{
    public const string Seccion = "Organizacion";

    /// <summary>Vigencia del caché de la estructura, en minutos (por defecto 10).</summary>
    public int CacheMinutos { get; set; } = 10;
}

/// <summary>
/// <see cref="IOrganizacionService"/> sobre una fuente de estructura de jefes (tanda 3 §3.4). La
/// estructura se guarda en memoria (~900 filas); las áreas y subáreas salen de las personas activas.
/// </summary>
public sealed class OrganizacionDesdeFuenteService : IOrganizacionService
{
    private readonly CacheDeCarga<Estructura> _cache;
    private readonly IPersonaActivaService _personas;

    public OrganizacionDesdeFuenteService(
        IEstructuraFuente fuente,
        IPersonaActivaService personas,
        IOptions<OpcionesOrganizacion> opciones,
        TimeProvider reloj,
        ILogger<OrganizacionDesdeFuenteService> log)
    {
        _personas = personas;
        _cache = new CacheDeCarga<Estructura>(
            async ct => new Estructura(await fuente.CargarAsync(ct)),
            TimeSpan.FromMinutes(Math.Max(1, opciones.Value.CacheMinutos)),
            reloj,
            log);
    }

    public async Task<bool> EsJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
        => (await _cache.ObtenerAsync(cancellationToken)).PorLider.ContainsKey(documento.Trim());

    public async Task<string?> ResolverJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
        => (await _cache.ObtenerAsync(cancellationToken)).JefeDe.GetValueOrDefault(documento.Trim());

    public async Task<IReadOnlyList<string>> ObtenerDocumentosColaboradoresAsync(
        string documentoJefe, CancellationToken cancellationToken = default)
        => (await _cache.ObtenerAsync(cancellationToken)).PorLider.GetValueOrDefault(documentoJefe.Trim())
           ?? (IReadOnlyList<string>)Array.Empty<string>();

    public async Task<IReadOnlyList<VinculoOrganizacional>> ObtenerEstructuraAsync(CancellationToken cancellationToken = default)
    {
        var estructura = await _cache.ObtenerAsync(cancellationToken);
        var vinculos = estructura.Vinculos
            .Select(v => new VinculoOrganizacional
            {
                Documento = v.DocumentoColaborador,
                DocumentoJefeInmediato = v.DocumentoLider,
                EsJefe = estructura.PorLider.ContainsKey(v.DocumentoColaborador)
            })
            .ToList();

        // Los jefes que no aparecen como colaboradores de otro (la cima de la estructura).
        var conJefe = vinculos.Select(v => v.Documento).ToHashSet();
        vinculos.AddRange(estructura.PorLider.Keys
            .Where(l => !conJefe.Contains(l))
            .Select(l => new VinculoOrganizacional { Documento = l, DocumentoJefeInmediato = null, EsJefe = true }));
        return vinculos;
    }

    public async Task<IReadOnlyList<string>> ObtenerDocumentosLideresAsync(CancellationToken cancellationToken = default)
        => (await _cache.ObtenerAsync(cancellationToken)).PorLider.Keys.ToList();

    public async Task<IReadOnlyList<AreaOrganizacional>> ObtenerAreasAsync(CancellationToken cancellationToken = default)
    {
        var personas = await _personas.ObtenerTodasAsync(cancellationToken);
        return personas
            .Where(p => !string.IsNullOrWhiteSpace(p.Area))
            .GroupBy(p => p.Area!, StringComparer.OrdinalIgnoreCase)
            .OrderBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => new AreaOrganizacional
            {
                Area = g.Key,
                Label = g.Key,
                Subareas = g.Where(p => !string.IsNullOrWhiteSpace(p.Subarea))
                    .Select(p => p.Subarea!)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(s => s, StringComparer.OrdinalIgnoreCase)
                    .Select(s => new SubareaOrganizacional { Subarea = s, Label = s })
                    .ToList()
            })
            .ToList();
    }

    private sealed class Estructura
    {
        public Estructura(IReadOnlyList<VinculoEstructura> vinculos)
        {
            Vinculos = vinculos
                .Where(v => !string.IsNullOrWhiteSpace(v.DocumentoColaborador) && !string.IsNullOrWhiteSpace(v.DocumentoLider)
                            && v.DocumentoColaborador.Trim() != v.DocumentoLider.Trim())
                .GroupBy(v => v.DocumentoColaborador.Trim())
                .Select(g => new VinculoEstructura(g.Key, g.First().DocumentoLider.Trim()))
                .ToList();
            JefeDe = Vinculos.ToDictionary(v => v.DocumentoColaborador, v => v.DocumentoLider);
            PorLider = Vinculos.GroupBy(v => v.DocumentoLider)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<string>)g.Select(v => v.DocumentoColaborador).ToList());
        }

        public IReadOnlyList<VinculoEstructura> Vinculos { get; }
        public IReadOnlyDictionary<string, string> JefeDe { get; }
        public IReadOnlyDictionary<string, IReadOnlyList<string>> PorLider { get; }
    }
}
