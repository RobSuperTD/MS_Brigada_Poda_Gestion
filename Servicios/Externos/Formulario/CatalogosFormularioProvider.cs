using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios.Externos.Formulario;

/// <summary>Carga los catálogos contra los que se normaliza el contenido del formulario.</summary>
public interface ICatalogosFormularioProvider
{
    Task<CatalogosFormulario> ObtenerAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Lee los catálogos de PostgreSQL (tipo de situación, afectación, herramienta, control) y las áreas de la
/// organización. Se guardan en memoria unos minutos: cambian muy poco.
/// </summary>
public sealed class CatalogosFormularioProvider : ICatalogosFormularioProvider
{
    private static readonly TimeSpan Vigencia = TimeSpan.FromMinutes(5);
    private static readonly object Candado = new();
    private static (CatalogosFormulario Catalogos, DateTime Hasta)? _cache;

    private readonly AppDbContext _db;
    private readonly IOrganizacionService _organizacion;
    private readonly TimeProvider _reloj;

    public CatalogosFormularioProvider(AppDbContext db, IOrganizacionService organizacion, TimeProvider reloj)
    {
        _db = db;
        _organizacion = organizacion;
        _reloj = reloj;
    }

    public async Task<CatalogosFormulario> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var ahora = _reloj.GetUtcNow().UtcDateTime;
        lock (Candado)
        {
            if (_cache is { } vigente && ahora < vigente.Hasta)
            {
                return vigente.Catalogos;
            }
        }

        var tipos = await _db.TipoSituacion.Where(t => t.SitEstado).AsNoTracking()
            .Select(t => new { t.SitTipoSituacion, t.SitLabel }).ToListAsync(cancellationToken);
        var afectaciones = await _db.Afectacion.Where(t => t.AfeEstado).AsNoTracking()
            .Select(t => new { t.AfeAfectacion, t.AfeLabel }).ToListAsync(cancellationToken);
        var herramientas = await _db.Herramienta.Where(t => t.HerEstado).AsNoTracking()
            .Select(t => new { t.HerHerramienta, t.HerLabel }).ToListAsync(cancellationToken);
        var controles = await _db.Control.Where(t => t.ConEstado).AsNoTracking()
            .Select(t => new { t.ConControl, t.ConLabel }).ToListAsync(cancellationToken);
        var areas = await _organizacion.ObtenerAreasAsync(cancellationToken);

        var catalogos = new CatalogosFormulario
        {
            TiposSituacion = CatalogosFormulario.Indexar(tipos.Select(t => (t.SitTipoSituacion, t.SitLabel))),
            Afectaciones = CatalogosFormulario.Indexar(afectaciones.Select(t => (t.AfeAfectacion, t.AfeLabel))),
            Herramientas = CatalogosFormulario.Indexar(herramientas.Select(t => (t.HerHerramienta, t.HerLabel))),
            Controles = CatalogosFormulario.Indexar(controles.Select(t => (t.ConControl, t.ConLabel))),
            Areas = CatalogosFormulario.Indexar(areas.Select(a => (a.Area, a.Label)))
        };

        lock (Candado)
        {
            _cache = (catalogos, ahora + Vigencia);
        }

        return catalogos;
    }
}
