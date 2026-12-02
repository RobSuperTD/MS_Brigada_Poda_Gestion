using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>Resultado de la evaluación de las reglas de olas.</summary>
public class ResultadoResolucionOla
{
    public Ola? OlaActiva { get; init; }
    public Ola? OlaGlobalActiva { get; init; }
    public List<Ola> OlasActivas { get; init; } = new();

    /// <summary>Ola que debe cerrarse para poder crear la nueva (reglas R-OLA-01..04).</summary>
    public Ola? OlaACerrar { get; init; }

    public bool RequiereConfirmacionCierre { get; init; }

    public string? MotivoBloqueo { get; init; }
}

/// <summary>
/// Aplica las reglas de olas activas y resuelve la asociación automática de una propuesta.
/// R-OLA-01..04: solo una ola global activa; las olas con población foco pueden coexistir.
/// R-OLA-06: la propuesta se asocia a la ola cuya población foco corresponde al autor.
/// </summary>
public class ResolutorOla
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _timeProvider;

    public ResolutorOla(AppDbContext db, TimeProvider timeProvider)
    {
        _db = db;
        _timeProvider = timeProvider;
    }

    public DateOnly Hoy => DateOnly.FromDateTime(_timeProvider.GetUtcNow().UtcDateTime);

    public async Task<List<Ola>> ObtenerActivasAsync(CancellationToken cancellationToken = default)
    {
        var hoy = Hoy;

        return await _db.Ola
            .Where(o => o.OlaEstado
                        && o.OlaEstadoOla != EstadoOla.Cerrada
                        && o.OlaFechaInicio <= hoy
                        && o.OlaFechaFin >= hoy)
            .Include(o => o.OlaPoblaciones)
            .ToListAsync(cancellationToken);
    }

    public async Task<ResultadoResolucionOla> EvaluarCreacionAsync(
        bool tienePoblacionFoco,
        CancellationToken cancellationToken = default)
    {
        var activas = await ObtenerActivasAsync(cancellationToken);
        var global = activas.FirstOrDefault(o => o.OlaPoblaciones.Count == 0);

        if (!tienePoblacionFoco)
        {
            // R-OLA-04: no se puede crear una ola global si hay cualquier ola activa.
            var conflicto = activas.FirstOrDefault();
            return new ResultadoResolucionOla
            {
                OlasActivas = activas,
                OlaGlobalActiva = global,
                OlaACerrar = conflicto,
                RequiereConfirmacionCierre = conflicto is not null,
                MotivoBloqueo = conflicto is null
                    ? null
                    : "Ya existe una ola en curso. Confirme el cierre para lanzar la nueva."
            };
        }

        // R-OLA-02: una ola global activa bloquea cualquier nueva ola.
        if (global is not null)
        {
            return new ResultadoResolucionOla
            {
                OlasActivas = activas,
                OlaGlobalActiva = global,
                OlaACerrar = global,
                RequiereConfirmacionCierre = true,
                MotivoBloqueo = $"La ola \"{global.OlaOla}\" esta activa sin poblacion foco. Confirme su cierre para continuar."
            };
        }

        // R-OLA-03: con olas de poblacion foco distintas se puede crear otra.
        return new ResultadoResolucionOla
        {
            OlasActivas = activas,
            OlaGlobalActiva = global
        };
    }

    /// <summary>Resuelve la ola a la que se asocia una propuesta creada por un autor (R-OLA-06).</summary>
    public async Task<Ola?> ResolverOlaParaAutorAsync(
        PersonaIdentidadResumen autor,
        CancellationToken cancellationToken = default)
    {
        var activas = await ObtenerActivasAsync(cancellationToken);
        if (activas.Count == 0)
        {
            return null;
        }

        var conPoblacion = activas.Where(o => o.OlaPoblaciones.Count > 0).ToList();

        if (conPoblacion.Count > 0)
        {
            var ola = conPoblacion.FirstOrDefault(o => Corresponde(autor, o));
            if (ola is not null)
            {
                return ola;
            }
        }

        return activas.FirstOrDefault(o => o.OlaPoblaciones.Count == 0);
    }

    private static bool Corresponde(PersonaIdentidadResumen autor, Ola ola)
    {
        foreach (var filtro in ola.OlaPoblaciones)
        {
            var valor = filtro.OlaValorFiltro ?? string.Empty;

            switch (filtro.OlaTipoFiltro)
            {
                case TipoFiltroPoblacion.Area:
                    if (string.Equals(autor.Area, valor, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }

                    break;
                case TipoFiltroPoblacion.Subarea:
                    if (string.Equals(autor.Subarea, valor, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }

                    break;
                case TipoFiltroPoblacion.Nivel:
                    if (string.Equals(autor.Nivel, valor, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }

                    break;
                case TipoFiltroPoblacion.MiembroComite:
                    if (autor.EsMiembroComite)
                    {
                        return true;
                    }

                    break;
            }
        }

        return false;
    }
}

/// <summary>Datos mínimos del autor necesarios para resolver la población foco de una ola.</summary>
public class PersonaIdentidadResumen
{
    public string Documento { get; init; } = string.Empty;
    public string? Area { get; init; }
    public string? Subarea { get; init; }
    public string? Nivel { get; init; }
    public bool EsMiembroComite { get; init; }
}
