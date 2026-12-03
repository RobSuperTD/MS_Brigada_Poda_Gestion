using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>
/// Consulta de catálogos maestros (procesos, caminos, criticidades, etc.).
///
/// Cada catálogo expone `valor` (el código técnico que se persiste) y `label` (el texto legible
/// que ve el usuario final). Las áreas y subáreas no son catálogos de esta base de datos: vienen
/// de la fuente organizacional externa y se sirven con la jerarquía área → subáreas.
/// </summary>
public class CatalogoService
{
    private readonly AppDbContext _db;
    private readonly IOrganizacionService _organizacionService;

    public CatalogoService(AppDbContext db, IOrganizacionService organizacionService)
    {
        _db = db;
        _organizacionService = organizacionService;
    }

    public async Task<object> ObtenerAsync(string tipo, CancellationToken cancellationToken = default)
    {
        return tipo.ToLowerInvariant() switch
        {
            "area" => await ObtenerAreasAsync(cancellationToken),
            "subarea" => await ObtenerSubareasAsync(cancellationToken),
            "nivel" => await _db.Nivel.Where(n => n.NivEstado)
                .OrderBy(n => n.NivNivel)
                .Select(n => new { id = n.NivIdNivel, valor = n.NivNivel, label = n.NivLabel, descripcion = n.NivDescripcionNivel })
                .ToListAsync(cancellationToken),
            "proceso" => await _db.Proceso.Where(p => p.ProEstado)
                .OrderBy(p => p.ProProceso)
                .Select(p => new { id = p.ProIdProceso, valor = p.ProProceso, label = p.ProLabel, descripcion = p.ProDescripcionProceso, tipo = p.ProTipoProceso })
                .ToListAsync(cancellationToken),
            "herramienta" => await _db.Herramienta.Where(h => h.HerEstado)
                .OrderBy(h => h.HerHerramienta)
                .Select(h => new { id = h.HerIdHerramienta, valor = h.HerHerramienta, label = h.HerLabel, descripcion = h.HerDescripcionHerramienta })
                .ToListAsync(cancellationToken),
            "camino" => await _db.Camino.Where(c => c.CamEstado)
                .OrderBy(c => c.CamTipoCamino).ThenBy(c => c.CamCamino)
                .Select(c => new { id = c.CamIdCamino, valor = c.CamCamino, label = c.CamLabel, descripcion = c.CamDescripcionCamino, tipo = c.CamTipoCamino })
                .ToListAsync(cancellationToken),
            "categoria" => await _db.Categoria.Where(c => c.CatEstado)
                .OrderBy(c => c.CatTicTipoCategoria!.TicTipoCategoria).ThenBy(c => c.CatCategoria)
                .Select(c => new { id = c.CatIdCategoria, valor = c.CatCategoria, label = c.CatLabel, descripcion = c.CatDescripcionCategoria, tipo = c.CatTicTipoCategoria!.TicTipoCategoria, tipoLabel = c.CatTicTipoCategoria!.TicLabel })
                .ToListAsync(cancellationToken),
            "tipocategoria" => await _db.TipoCategoria.Where(t => t.TicEstado)
                .OrderBy(t => t.TicTipoCategoria)
                .Select(t => new { id = t.TicIdTipoCategoria, valor = t.TicTipoCategoria, label = t.TicLabel, descripcion = t.TicDescripcionTipoCategoria })
                .ToListAsync(cancellationToken),
            "tipoevento" => await _db.TipoEvento.Where(t => t.TieEstado)
                .OrderBy(t => t.TieTipoEvento)
                .Select(t => new { id = t.TieIdTipoEvento, valor = t.TieTipoEvento, label = t.TieLabel, descripcion = t.TieDescripcionTipoEvento })
                .ToListAsync(cancellationToken),
            "estadosolicitudaprobacion" => await _db.EstadoSolicitudAprobacion.Where(e => e.EstEstado)
                .OrderBy(e => e.EstEstadoSolicitudAprobacion)
                .Select(e => new { id = e.EstIdEstadoSolicitudAprobacion, valor = e.EstEstadoSolicitudAprobacion, label = e.EstLabel, descripcion = e.EstDescripcionEstadoSolicitudAprobacion })
                .ToListAsync(cancellationToken),
            "tiposituacion" => await _db.TipoSituacion.Where(s => s.SitEstado)
                .OrderBy(s => s.SitTipoSituacion)
                .Select(s => new { id = s.SitIdTipoSituacion, valor = s.SitTipoSituacion, label = s.SitLabel, descripcion = s.SitDescripcionTipoSituacion })
                .ToListAsync(cancellationToken),
            "frecuencia" => await _db.Frecuencia.Where(f => f.FreEstado)
                .OrderBy(f => f.FreFrecuencia)
                .Select(f => new { id = f.FreIdFrecuencia, valor = f.FreFrecuencia, label = f.FreLabel, descripcion = f.FreDescripcionFrecuencia })
                .ToListAsync(cancellationToken),
            "control" => await _db.Control.Where(c => c.ConEstado)
                .OrderBy(c => c.ConControl)
                .Select(c => new { id = c.ConIdControl, valor = c.ConControl, label = c.ConLabel, descripcion = c.ConDescripcionControl })
                .ToListAsync(cancellationToken),
            "afectacion" => await _db.Afectacion.Where(a => a.AfeEstado)
                .OrderBy(a => a.AfeAfectacion)
                .Select(a => new { id = a.AfeIdAfectacion, valor = a.AfeAfectacion, label = a.AfeLabel, descripcion = a.AfeDescripcionAfectacion })
                .ToListAsync(cancellationToken),
            "criticidad" => await _db.Criticidad.Where(c => c.CriEstado)
                .OrderBy(c => c.CriValorPuntajeMinimo)
                .Select(c => new { id = c.CriIdCriticidad, valor = c.CriCriticidad, label = c.CriLabel, descripcion = c.CriDescripcionCriticidad, puntajeMinimo = c.CriValorPuntajeMinimo })
                .ToListAsync(cancellationToken),
            "grupoduplicado" => await _db.GrupoDuplicado.Where(g => g.GruEstado)
                .OrderBy(g => g.GruGrupoDuplicado)
                .Select(g => new { id = g.GruIdGrupoDuplicado, valor = g.GruGrupoDuplicado, label = g.GruLabel, descripcion = g.GruDescripcionGrupoDuplicado })
                .ToListAsync(cancellationToken),
            // Los estados del flujo no viven en una tabla propia: se sirven desde las etiquetas
            // del dominio con el mismo contrato (valor + label) que el resto de catálogos.
            // Miembros del Comité de Poda: catálogo de personas por rol (persona_rol).
            // Sirve para las listas desplegables de responsable y para el balanceo de carga.
            "miembrocomite" => await _db.PersonaRol
                .Where(p => p.PerEstado && p.PerRol!.RolEstado && p.PerRol.RolRol == RolComite.MiembroComite)
                .OrderBy(p => p.PerNombrePersona)
                .Select(p => new
                {
                    id = p.PerIdPersonaRol,
                    valor = p.PerIdDocumentoPersona,
                    label = p.PerNombrePersona,
                    descripcion = (string?)p.PerCargoPersona,
                    cargo = p.PerCargoPersona,
                    area = p.PerAreaPersona
                })
                .ToListAsync(cancellationToken),
            "estadopropuesta" => Etiquetas.EstadoPropuesta
                .Select(item => new { id = 0, valor = item.Key, label = item.Value, descripcion = (string?)null })
                .ToList(),
            "estadoola" => Etiquetas.EstadoOla
                .Select(item => new { id = 0, valor = item.Key, label = item.Value, descripcion = (string?)null })
                .ToList(),
            "tipoproceso" => Etiquetas.TipoProceso
                .Select(item => new { id = 0, valor = item.Key, label = item.Value, descripcion = (string?)null })
                .ToList(),
            _ => throw new ErrorNegocioException("CATALOGO_INVALIDO", $"El catálogo '{tipo}' no existe.")
        };
    }

    public async Task<List<object>> ObtenerTodosAsync(CancellationToken cancellationToken = default)
    {
        var tipos = new[]
        {
            "area", "subarea", "nivel", "proceso", "herramienta", "camino", "categoria",
            "tipocategoria", "tipoevento", "estadosolicitudaprobacion", "tiposituacion",
            "frecuencia", "control", "afectacion", "criticidad", "grupoduplicado",
            "estadopropuesta", "estadoola", "tipoproceso", "miembrocomite"
        };

        var resultado = new List<object>();
        foreach (var tipo in tipos)
        {
            resultado.Add(await ObtenerAsync(tipo, cancellationToken));
        }

        return resultado;
    }

    /// <summary>Áreas con sus subáreas, desde la fuente organizacional externa.</summary>
    private async Task<object> ObtenerAreasAsync(CancellationToken cancellationToken)
    {
        var areas = await _organizacionService.ObtenerAreasAsync(cancellationToken);

        return areas.Select(area => new
        {
            area = area.Area,
            label = area.Label,
            subareas = area.Subareas.Select(subarea => new
            {
                subarea = subarea.Subarea,
                label = subarea.Label
            }).ToList()
        }).ToList();
    }

    /// <summary>Subáreas planas de la fuente organizacional externa.</summary>
    private async Task<object> ObtenerSubareasAsync(CancellationToken cancellationToken)
    {
        var areas = await _organizacionService.ObtenerAreasAsync(cancellationToken);

        return areas
            .SelectMany(area => area.Subareas.Select(subarea => new
            {
                subarea = subarea.Subarea,
                label = subarea.Label,
                area = area.Area,
                areaLabel = area.Label
            }))
            .OrderBy(item => item.subarea)
            .ToList();
    }
}
