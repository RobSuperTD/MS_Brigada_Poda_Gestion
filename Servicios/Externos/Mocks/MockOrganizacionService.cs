using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Externos.Mocks;

public class OpcionesMockOrganizacion
{
    /// <summary>Relacion jefe -> colaboradores (documentos).</summary>
    public Dictionary<string, string[]> RelacionJefeColaborador { get; set; } = new();

    /// <summary>Documentos que no tienen jefe inmediato.</summary>
    public string[] DocumentosSinJefe { get; set; } = Array.Empty<string>();
}

/// <summary>
/// Implementación mock de la estructura organizacional. Se reemplaza por
/// <c>TalentoHumanoService</c> cuando la fuente real esté disponible (ver D-02).
/// </summary>
public class MockOrganizacionService : IOrganizacionService
{
    private readonly OpcionesMockOrganizacion _opciones;

    public MockOrganizacionService(IOptions<OpcionesMockOrganizacion> opciones)
    {
        _opciones = opciones.Value;
    }

    public Task<bool> EsJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
        => Task.FromResult(_opciones.RelacionJefeColaborador.ContainsKey(documento));

    public Task<string?> ResolverJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
    {
        var jefe = _opciones.RelacionJefeColaborador
            .Where(par => par.Value.Contains(documento, StringComparer.OrdinalIgnoreCase))
            .Select(par => par.Key)
            .FirstOrDefault();

        return Task.FromResult(jefe);
    }

    public Task<IReadOnlyList<string>> ObtenerDocumentosColaboradoresAsync(
        string documentoJefe,
        CancellationToken cancellationToken = default)
    {
        var colaboradores = _opciones.RelacionJefeColaborador.TryGetValue(documentoJefe, out var lista)
            ? lista
            : Array.Empty<string>();

        return Task.FromResult<IReadOnlyList<string>>(colaboradores);
    }

    public Task<IReadOnlyList<VinculoOrganizacional>> ObtenerEstructuraAsync(CancellationToken cancellationToken = default)
    {
        var vinculos = new List<VinculoOrganizacional>();

        foreach (var par in _opciones.RelacionJefeColaborador)
        {
            vinculos.Add(new VinculoOrganizacional
            {
                Documento = par.Key,
                DocumentoJefeInmediato = null,
                EsJefe = true
            });

            foreach (var colaborador in par.Value)
            {
                vinculos.Add(new VinculoOrganizacional
                {
                    Documento = colaborador,
                    DocumentoJefeInmediato = par.Key,
                    EsJefe = false
                });
            }
        }

        foreach (var documento in _opciones.DocumentosSinJefe)
        {
            if (!vinculos.Any(v => v.Documento == documento))
            {
                vinculos.Add(new VinculoOrganizacional { Documento = documento, EsJefe = false });
            }
        }

        return Task.FromResult<IReadOnlyList<VinculoOrganizacional>>(vinculos);
    }

    public Task<IReadOnlyList<string>> ObtenerDocumentosLideresAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>(_opciones.RelacionJefeColaborador
            .Where(par => par.Value.Length > 0)
            .Select(par => par.Key)
            .ToList());

    public Task<IReadOnlyList<AreaOrganizacional>> ObtenerAreasAsync(CancellationToken cancellationToken = default)
    {
        var areas = EstructuraOrganizacionalMock.Areas
            .Select(area => new AreaOrganizacional
            {
                Area = area.Area,
                Label = area.Label,
                Subareas = area.Subareas
                    .Select(subarea => new SubareaOrganizacional
                    {
                        Subarea = subarea.Item1,
                        Label = subarea.Item2
                    })
                    .ToList()
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<AreaOrganizacional>>(areas);
    }
}
