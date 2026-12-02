using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>Consulta de catálogos maestros (áreas, procesos, caminos, etc.).</summary>
public class CatalogoService
{
    private readonly AppDbContext _db;

    public CatalogoService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<object> ObtenerAsync(string tipo, CancellationToken cancellationToken = default)
    {
        return tipo.ToLowerInvariant() switch
        {
            "area" => await _db.Area.Where(a => a.AreEstado)
                .OrderBy(a => a.AreArea)
                .Select(a => new { id = a.AreIdArea, valor = a.AreArea, descripcion = a.AreDescripcionArea })
                .ToListAsync(cancellationToken),
            "subarea" => await _db.Subarea.Where(s => s.SubEstado)
                .OrderBy(s => s.SubSubarea)
                .Select(s => new { id = s.SubIdSubarea, valor = s.SubSubarea, descripcion = s.SubDescripcionSubarea, idArea = s.SubAreIdArea })
                .ToListAsync(cancellationToken),
            "nivel" => await _db.Nivel.Where(n => n.NivEstado)
                .OrderBy(n => n.NivNivel)
                .Select(n => new { id = n.NivIdNivel, valor = n.NivNivel, descripcion = n.NivDescripcionNivel })
                .ToListAsync(cancellationToken),
            "proceso" => await _db.Proceso.Where(p => p.ProEstado)
                .OrderBy(p => p.ProProceso)
                .Select(p => new { id = p.ProIdProceso, valor = p.ProProceso, descripcion = p.ProDescripcionProceso, tipo = p.ProTipoProceso })
                .ToListAsync(cancellationToken),
            "herramienta" => await _db.Herramienta.Where(h => h.HerEstado)
                .OrderBy(h => h.HerHerramienta)
                .Select(h => new { id = h.HerIdHerramienta, valor = h.HerHerramienta, descripcion = h.HerDescripcionHerramienta })
                .ToListAsync(cancellationToken),
            "camino" => await _db.Camino.Where(c => c.CamEstado)
                .OrderBy(c => c.CamTipoCamino).ThenBy(c => c.CamCamino)
                .Select(c => new { id = c.CamIdCamino, valor = c.CamCamino, descripcion = c.CamDescripcionCamino, tipo = c.CamTipoCamino })
                .ToListAsync(cancellationToken),
            "categoria" => await _db.Categoria.Where(c => c.CatEstado)
                .OrderBy(c => c.CatTipoCategoria).ThenBy(c => c.CatCategoria)
                .Select(c => new { id = c.CatIdCategoria, valor = c.CatCategoria, descripcion = c.CatDescripcionCategoria, tipo = c.CatTipoCategoria })
                .ToListAsync(cancellationToken),
            "tiposituacion" => await _db.TipoSituacion.Where(s => s.SitEstado)
                .OrderBy(s => s.SitTipoSituacion)
                .Select(s => new { id = s.SitIdTipoSituacion, valor = s.SitTipoSituacion, descripcion = s.SitDescripcionTipoSituacion })
                .ToListAsync(cancellationToken),
            "frecuencia" => await _db.Frecuencia.Where(f => f.FreEstado)
                .OrderBy(f => f.FreFrecuencia)
                .Select(f => new { id = f.FreIdFrecuencia, valor = f.FreFrecuencia, descripcion = f.FreDescripcionFrecuencia })
                .ToListAsync(cancellationToken),
            "control" => await _db.Control.Where(c => c.ConEstado)
                .OrderBy(c => c.ConControl)
                .Select(c => new { id = c.ConIdControl, valor = c.ConControl, descripcion = c.ConDescripcionControl })
                .ToListAsync(cancellationToken),
            "afectacion" => await _db.Afectacion.Where(a => a.AfeEstado)
                .OrderBy(a => a.AfeAfectacion)
                .Select(a => new { id = a.AfeIdAfectacion, valor = a.AfeAfectacion, descripcion = a.AfeDescripcionAfectacion })
                .ToListAsync(cancellationToken),
            "criticidad" => await _db.Criticidad.Where(c => c.CriEstado)
                .OrderBy(c => c.CriValorPuntajeMinimo)
                .Select(c => new { id = c.CriIdCriticidad, valor = c.CriCriticidad, descripcion = c.CriDescripcionCriticidad, puntajeMinimo = c.CriValorPuntajeMinimo })
                .ToListAsync(cancellationToken),
            "grupoduplicado" => await _db.GrupoDuplicado.Where(g => g.GruEstado)
                .OrderBy(g => g.GruGrupoDuplicado)
                .Select(g => new { id = g.GruIdGrupoDuplicado, valor = g.GruGrupoDuplicado, descripcion = g.GruDescripcionGrupoDuplicado })
                .ToListAsync(cancellationToken),
            _ => throw new ErrorNegocioException("CATALOGO_INVALIDO", $"El catálogo '{tipo}' no existe.")
        };
    }

    public async Task<List<object>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        var tipos = new[]
        {
            "area", "subarea", "nivel", "proceso", "herramienta", "camino", "categoria",
            "tiposituacion", "frecuencia", "control", "afectacion", "criticidad", "grupoduplicado"
        };

        var resultado = new List<object>();
        foreach (var tipo in tipos)
        {
            resultado.Add(await ObtenerAsync(tipo, cancellationToken));
        }

        return resultado;
    }
}
