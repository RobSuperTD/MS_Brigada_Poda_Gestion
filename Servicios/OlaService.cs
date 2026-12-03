using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Dtos.Comunes;
using BrigadaDePoda.Api.Dtos.Olas;
using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>Casos de uso de las olas: crear (con reglas de cierre), listar, editar y cerrar.</summary>
public class OlaService
{
    private readonly AppDbContext _db;
    private readonly ResolutorOla _resolutorOla;
    private readonly IOrganizacionService _organizacionService;

    public OlaService(AppDbContext db, ResolutorOla resolutorOla, IOrganizacionService organizacionService)
    {
        _db = db;
        _resolutorOla = resolutorOla;
        _organizacionService = organizacionService;
    }

    public async Task<List<OlaResponse>> ListarAsync(CancellationToken cancellationToken = default)
    {
        await CerrarOlasVencidasAsync(cancellationToken);

        var olas = await _db.Ola
            .Where(o => o.OlaEstado)
            .Include(o => o.OlaPoblaciones)
            .AsNoTracking()
            .OrderByDescending(o => o.OlaFechaInicio)
            .ToListAsync(cancellationToken);

        var conteo = await _db.Propuesta
            .Where(p => p.PreEstado && p.PreOlaIdOla.HasValue)
            .GroupBy(p => p.PreOlaIdOla!.Value)
            .Select(g => new { OlaId = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.OlaId, x => x.Cantidad, cancellationToken);

        var resultado = new List<OlaResponse>();
        foreach (var ola in olas)
        {
            resultado.Add(await MapearAsync(ola, conteo.GetValueOrDefault(ola.OlaIdOla), cancellationToken));
        }

        return resultado;
    }

    /// <summary>
    /// Cierra automaticamente las olas cuya fecha de fin ya vencio (US-OL-03). Las propuestas
    /// ya creadas conservan su asociacion.
    /// </summary>
    private async Task CerrarOlasVencidasAsync(CancellationToken cancellationToken = default)
    {
        var hoy = _resolutorOla.Hoy;

        var vencidas = await _db.Ola
            .Where(o => o.OlaEstado
                        && o.OlaEstadoOla != EstadoOla.Cerrada
                        && o.OlaFechaFin < hoy)
            .ToListAsync(cancellationToken);

        if (vencidas.Count == 0)
        {
            return;
        }

        var ahora = DateTime.UtcNow;

        foreach (var ola in vencidas)
        {
            ola.OlaEstadoOla = EstadoOla.Cerrada;
            ola.OlaFechaCierre = ahora;
            ola.OlaCerradaPor = "sistema";
            ola.OlaUsuarioModificacion = "sistema";
            ola.OlaFechaModificacion = ahora;
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task<List<OlaResponse>> ListarActivasAsync(CancellationToken cancellationToken = default)
    {
        var hoy = _resolutorOla.Hoy;
        var olas = await _db.Ola
            .Where(o => o.OlaEstado
                        && o.OlaEstadoOla != EstadoOla.Cerrada
                        && o.OlaFechaInicio <= hoy
                        && o.OlaFechaFin >= hoy)
            .Include(o => o.OlaPoblaciones)
            .AsNoTracking()
            .ToListAsync(cancellationToken);

        var conteo = await _db.Propuesta
            .Where(p => p.PreEstado && p.PreOlaIdOla.HasValue)
            .GroupBy(p => p.PreOlaIdOla!.Value)
            .Select(g => new { OlaId = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.OlaId, x => x.Cantidad, cancellationToken);

        var resultado = new List<OlaResponse>();
        foreach (var ola in olas)
        {
            resultado.Add(await MapearAsync(ola, conteo.GetValueOrDefault(ola.OlaIdOla), cancellationToken));
        }

        return resultado;
    }

    public async Task<OlaResponse?> ObtenerAsync(long id, CancellationToken cancellationToken = default)
    {
        var ola = await _db.Ola
            .Include(o => o.OlaPoblaciones)
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.OlaIdOla == id && o.OlaEstado, cancellationToken);

        if (ola is null)
        {
            return null;
        }

        var cantidad = await _db.Propuesta.CountAsync(p => p.PreOlaIdOla == id && p.PreEstado, cancellationToken);
        return await MapearAsync(ola, cantidad, cancellationToken);
    }

    public async Task<OlaResponse> CrearAsync(CrearOlaRequest request, string documento, CancellationToken cancellationToken = default)
    {
        if (request.FechaFin < request.FechaInicio)
        {
            throw new ErrorNegocioException("VALIDATION_ERROR", "La fecha de fin no puede ser anterior a la fecha de inicio.");
        }

        var evaluacion = await _resolutorOla.EvaluarCreacionAsync(request.PoblacionFoco.Count > 0, cancellationToken);

        if (evaluacion.RequiereConfirmacionCierre && !request.ConfirmarCierre)
        {
            // Se informa que ola se cerraria para que la UI lo muestre antes de confirmar (US-OL-01).
            var detalles = evaluacion.OlaACerrar is null
                ? Array.Empty<ErrorCampo>()
                : new[]
                {
                    new ErrorCampo
                    {
                        Field = "olaId",
                        Message = evaluacion.OlaACerrar.OlaIdOla.ToString()
                    },
                    new ErrorCampo
                    {
                        Field = "olaNombre",
                        Message = evaluacion.OlaACerrar.OlaOla
                    }
                };

            throw new ErrorNegocioException(
                "OLA_EN_CURSO",
                evaluacion.MotivoBloqueo ?? "Ya existe una ola en curso.",
                409,
                detalles);
        }

        var ahora = DateTime.UtcNow;

        using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

        // R-OLA-05: el cierre de la ola previa ocurre en la misma transacción.
        if (evaluacion.OlaACerrar is not null)
        {
            var aCerrar = await _db.Ola.FirstAsync(o => o.OlaIdOla == evaluacion.OlaACerrar.OlaIdOla, cancellationToken);
            aCerrar.OlaEstadoOla = EstadoOla.Cerrada;
            aCerrar.OlaFechaCierre = ahora;
            aCerrar.OlaCerradaPor = documento;
            aCerrar.OlaUsuarioModificacion = documento;
            aCerrar.OlaFechaModificacion = ahora;
        }

        var estado = request.FechaInicio > _resolutorOla.Hoy ? EstadoOla.Programada : EstadoOla.Activa;

        var ola = new Ola
        {
            OlaOla = request.Nombre.Trim(),
            OlaDescripcion = request.Descripcion,
            OlaFechaInicio = request.FechaInicio,
            OlaFechaFin = request.FechaFin,
            OlaEstadoOla = estado,
            OlaUsuarioCreacion = documento,
            OlaFechaCreacion = ahora,
            OlaFechaInsercion = ahora
        };

        foreach (var filtro in request.PoblacionFoco)
        {
            if (!TipoFiltroPoblacionValido(filtro.Tipo))
            {
                throw new ErrorNegocioException("VALIDATION_ERROR", $"El tipo de filtro '{filtro.Tipo}' no es válido.");
            }

            ola.OlaPoblaciones.Add(new OlaPoblacion
            {
                OlaTipoFiltro = filtro.Tipo.Trim().ToLowerInvariant(),
                OlaValorFiltro = filtro.Valor.Trim(),
                OlaUsuarioCreacion = documento,
                OlaFechaCreacion = ahora,
                OlaFechaInsercion = ahora
            });
        }

        _db.Ola.Add(ola);
        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await MapearAsync(ola, 0, cancellationToken);
    }

    public async Task<OlaResponse> EditarAsync(long id, EditarOlaRequest request, string documento, CancellationToken cancellationToken = default)
    {
        var ola = await _db.Ola
            .Include(o => o.OlaPoblaciones)
            .FirstOrDefaultAsync(o => o.OlaIdOla == id && o.OlaEstado, cancellationToken);

        if (ola is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La ola no existe.", 404);
        }

        var ahora = DateTime.UtcNow;

        if (request.Nombre is not null)
        {
            ola.OlaOla = request.Nombre.Trim();
        }

        if (request.Descripcion is not null)
        {
            ola.OlaDescripcion = request.Descripcion;
        }

        if (request.FechaInicio.HasValue)
        {
            ola.OlaFechaInicio = request.FechaInicio.Value;
        }

        if (request.FechaFin.HasValue)
        {
            ola.OlaFechaFin = request.FechaFin.Value;
        }

        if (ola.OlaFechaFin < ola.OlaFechaInicio)
        {
            throw new ErrorNegocioException("VALIDATION_ERROR", "La fecha de fin no puede ser anterior a la fecha de inicio.");
        }

        if (request.PoblacionFoco is not null)
        {
            foreach (var actual in ola.OlaPoblaciones)
            {
                actual.OlaEstado = false;
            }

            foreach (var filtro in request.PoblacionFoco)
            {
                if (!TipoFiltroPoblacionValido(filtro.Tipo))
                {
                    throw new ErrorNegocioException("VALIDATION_ERROR", $"El tipo de filtro '{filtro.Tipo}' no es válido.");
                }

                _db.OlaPoblacion.Add(new OlaPoblacion
                {
                    OlaOlaIdOla = ola.OlaIdOla,
                    OlaTipoFiltro = filtro.Tipo.Trim().ToLowerInvariant(),
                    OlaValorFiltro = filtro.Valor.Trim(),
                    OlaUsuarioCreacion = documento,
                    OlaFechaCreacion = ahora,
                    OlaFechaInsercion = ahora
                });
            }
        }

        ola.OlaUsuarioModificacion = documento;
        ola.OlaFechaModificacion = ahora;

        await _db.SaveChangesAsync(cancellationToken);

        var cantidad = await _db.Propuesta.CountAsync(p => p.PreOlaIdOla == id && p.PreEstado, cancellationToken);
        return await MapearAsync(ola, cantidad, cancellationToken);
    }

    public async Task<OlaResponse> CerrarAsync(long id, string documento, CancellationToken cancellationToken = default)
    {
        var ola = await _db.Ola
            .Include(o => o.OlaPoblaciones)
            .FirstOrDefaultAsync(o => o.OlaIdOla == id && o.OlaEstado, cancellationToken);

        if (ola is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La ola no existe.", 404);
        }

        var ahora = DateTime.UtcNow;
        ola.OlaEstadoOla = EstadoOla.Cerrada;
        ola.OlaFechaCierre = ahora;
        ola.OlaCerradaPor = documento;
        ola.OlaUsuarioModificacion = documento;
        ola.OlaFechaModificacion = ahora;

        await _db.SaveChangesAsync(cancellationToken);

        var cantidad = await _db.Propuesta.CountAsync(p => p.PreOlaIdOla == id && p.PreEstado, cancellationToken);
        return await MapearAsync(ola, cantidad, cancellationToken);
    }

    private static bool TipoFiltroPoblacionValido(string tipo) => tipo.Trim().ToLowerInvariant() switch
    {
        TipoFiltroPoblacion.Area => true,
        TipoFiltroPoblacion.Subarea => true,
        TipoFiltroPoblacion.Nivel => true,
        TipoFiltroPoblacion.MiembroComite => true,
        _ => false
    };

    /// <summary>
    /// Resuelve la etiqueta legible del valor de la población foco (área, subárea o nivel).
    /// Las áreas y subáreas vienen de la fuente organizacional externa.
    /// </summary>
    private async Task<string> resolverValorPoblacionAsync(
        string tipo,
        string valor,
        CancellationToken cancellationToken)
    {
        if (tipo == TipoFiltroPoblacion.MiembroComite)
        {
            return string.IsNullOrWhiteSpace(valor) || valor.Equals("todos", StringComparison.OrdinalIgnoreCase)
                ? "Todos los miembros del Comité"
                : "Solo los miembros del Comité";
        }

        if (tipo == TipoFiltroPoblacion.Nivel)
        {
            var nivel = await _db.Nivel
                .Where(n => n.NivNivel == valor)
                .Select(n => n.NivLabel)
                .FirstOrDefaultAsync(cancellationToken);

            return nivel ?? valor;
        }

        var areas = await _organizacionService.ObtenerAreasAsync(cancellationToken);

        if (tipo == TipoFiltroPoblacion.Area)
        {
            return areas.FirstOrDefault(a => a.Area == valor)?.Label ?? valor;
        }

        if (tipo == TipoFiltroPoblacion.Subarea)
        {
            return areas
                .SelectMany(a => a.Subareas)
                .FirstOrDefault(s => s.Subarea == valor)?.Label ?? valor;
        }

        return valor;
    }

    private async Task<OlaResponse> MapearAsync(Ola ola, int cantidadPropuestas, CancellationToken cancellationToken) => new()
    {
        IdOla = ola.OlaIdOla,
        Nombre = ola.OlaOla,
        Descripcion = ola.OlaDescripcion,
        FechaInicio = ola.OlaFechaInicio,
        FechaFin = ola.OlaFechaFin,
        Estado = ola.OlaEstadoOla,
        EstadoLabel = Etiquetas.De(Etiquetas.EstadoOla, ola.OlaEstadoOla),
        FechaCierre = ola.OlaFechaCierre,
        CantidadPropuestas = cantidadPropuestas,
        PoblacionFoco = await MapearPoblacionAsync(ola, cancellationToken)
    };

    /// <summary>Traduce la población foco de la ola a respuestas con etiqueta legible.</summary>
    private async Task<List<PoblacionFocoResponse>> MapearPoblacionAsync(Ola ola, CancellationToken cancellationToken)
    {
        var resultado = new List<PoblacionFocoResponse>();

        foreach (var poblacion in ola.OlaPoblaciones.Where(p => p.OlaEstado))
        {
            resultado.Add(new PoblacionFocoResponse
            {
                Tipo = poblacion.OlaTipoFiltro,
                TipoLabel = Etiquetas.De(Etiquetas.TipoPoblacion, poblacion.OlaTipoFiltro),
                Valor = poblacion.OlaValorFiltro,
                ValorLabel = await resolverValorPoblacionAsync(poblacion.OlaTipoFiltro, poblacion.OlaValorFiltro, cancellationToken)
            });
        }

        return resultado;
    }
}
