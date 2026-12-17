using System.Text;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>
/// Tipos de proyecto y proyectos (tanda 3 §2.6). El líder responsable de un proyecto se elige de la lista de líderes
/// (tanda 4, R-LID-05); inactivar un proyecto no lo desasocia de las propuestas existentes.
/// </summary>
public class ProyectoService
{
    private readonly AppDbContext _db;
    private readonly ILideresService _lideres;
    private readonly ICurrentUser _usuario;
    private readonly TimeProvider _reloj;

    public ProyectoService(AppDbContext db, ILideresService lideres, ICurrentUser usuario, TimeProvider reloj)
    {
        _db = db;
        _lideres = lideres;
        _usuario = usuario;
        _reloj = reloj;
    }

    // ---------------------------------------------------------------- tipos de proyecto

    public async Task<IReadOnlyList<TipoProyectoResponse>> ListarTiposAsync(bool incluirInactivos, CancellationToken ct = default)
        => await _db.TipoProyecto.AsNoTracking()
            .Where(t => incluirInactivos || t.TipEstado)
            .OrderBy(t => t.TipLabel)
            .Select(t => new TipoProyectoResponse(t.TipIdTipoProyecto, t.TipTipoProyecto, t.TipLabel, t.TipSemilla, t.TipEstado))
            .ToListAsync(ct);

    public async Task<TipoProyectoResponse> CrearTipoAsync(string label, CancellationToken ct = default)
    {
        label = (label ?? string.Empty).Trim();
        var codigo = Codigo(label);
        if (codigo.Length == 0)
        {
            throw Invalido("label", "El nombre del tipo de proyecto es obligatorio.");
        }

        if (await _db.TipoProyecto.AnyAsync(t => t.TipTipoProyecto == codigo, ct))
        {
            throw new ErrorNegocioException("TIPO_PROYECTO_DUPLICADO", "Ya existe un tipo de proyecto con ese nombre.", 409);
        }

        var tipo = new TipoProyecto
        {
            TipTipoProyecto = codigo,
            TipLabel = label,
            TipUsuarioCreacion = Actor(),
            TipFechaCreacion = Ahora()
        };
        _db.TipoProyecto.Add(tipo);
        await _db.SaveChangesAsync(ct);
        return Mapear(tipo);
    }

    public async Task<TipoProyectoResponse> RenombrarTipoAsync(long id, string label, CancellationToken ct = default)
    {
        var tipo = await ObtenerTipoAsync(id, ct);
        label = (label ?? string.Empty).Trim();
        if (label.Length == 0)
        {
            throw Invalido("label", "El nombre del tipo de proyecto es obligatorio.");
        }

        tipo.TipLabel = label;
        tipo.TipUsuarioModificacion = Actor();
        tipo.TipFechaModificacion = Ahora();
        await _db.SaveChangesAsync(ct);
        return Mapear(tipo);
    }

    /// <summary>Inactiva un tipo. Los semilla no se pueden inactivar: tienen reglas asociadas.</summary>
    public async Task InactivarTipoAsync(long id, CancellationToken ct = default)
    {
        var tipo = await ObtenerTipoAsync(id, ct);
        if (tipo.TipSemilla)
        {
            throw new ErrorNegocioException(
                "TIPO_PROYECTO_SEMILLA", "Los tipos «Organizacional» y «Brigada» tienen reglas asociadas y no se pueden inactivar.", 409);
        }

        if (await _db.Proyecto.AnyAsync(p => p.PryEstado && p.PryTipIdTipoProyecto == id, ct))
        {
            throw new ErrorNegocioException("EN_USO", "El tipo tiene proyectos activos: inactívelos o cámbieles el tipo antes.", 409);
        }

        tipo.TipEstado = false;
        tipo.TipUsuarioModificacion = Actor();
        tipo.TipFechaModificacion = Ahora();
        await _db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- proyectos

    public async Task<IReadOnlyList<ProyectoDetalleResponse>> ListarAsync(bool incluirInactivos, CancellationToken ct = default)
    {
        var proyectos = await _db.Proyecto.AsNoTracking()
            .Include(p => p.PryTipTipoProyecto)
            .Where(p => incluirInactivos || p.PryEstado)
            .OrderBy(p => p.PryProyecto)
            .ToListAsync(ct);

        var conteos = await _db.PropuestaProyecto.AsNoTracking()
            .Where(x => x.PprEstado)
            .GroupBy(x => x.PprPryIdProyecto)
            .Select(g => new { Id = g.Key, N = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.N, ct);

        return proyectos.Select(p => Mapear(p, conteos.GetValueOrDefault(p.PryIdProyecto))).ToList();
    }

    public async Task<ProyectoDetalleResponse> CrearAsync(ProyectoRequest solicitud, CancellationToken ct = default)
    {
        var (nombre, tipo, liderDocumento, liderNombre) = await ValidarAsync(solicitud, null, ct);
        var proyecto = new Proyecto
        {
            PryProyecto = nombre,
            PryTipTipoProyecto = tipo,
            PryIdDocumentoLider = liderDocumento,
            PryNombreLider = liderNombre,
            PryUsuarioCreacion = Actor(),
            PryFechaCreacion = Ahora()
        };
        _db.Proyecto.Add(proyecto);
        await _db.SaveChangesAsync(ct);
        return Mapear(proyecto, 0);
    }

    public async Task<ProyectoDetalleResponse> ActualizarAsync(long id, ProyectoRequest solicitud, CancellationToken ct = default)
    {
        var proyecto = await _db.Proyecto.Include(p => p.PryTipTipoProyecto)
                           .FirstOrDefaultAsync(p => p.PryIdProyecto == id, ct)
                       ?? throw new ErrorNegocioException("NOT_FOUND", "El proyecto no existe.", 404);

        var (nombre, tipo, liderDocumento, liderNombre) = await ValidarAsync(solicitud, proyecto, ct);
        proyecto.PryProyecto = nombre;
        proyecto.PryTipTipoProyecto = tipo;
        proyecto.PryIdDocumentoLider = liderDocumento;
        proyecto.PryNombreLider = liderNombre;
        proyecto.PryUsuarioModificacion = Actor();
        proyecto.PryFechaModificacion = Ahora();
        await _db.SaveChangesAsync(ct);

        var propuestas = await _db.PropuestaProyecto.CountAsync(x => x.PprEstado && x.PprPryIdProyecto == id, ct);
        return Mapear(proyecto, propuestas);
    }

    /// <summary>
    /// Mueve proyectos activos a otro tipo activo (tanda 4, R-PRY-06). <b>No toca el líder</b> (y no exige uno: los de la semilla no lo tienen) ni
    /// las propuestas ya asociadas, que conservan su líder; desde el movimiento, al asociar el proyecto rigen las reglas del tipo nuevo
    /// (R-PRY-02 y R-PRY-03). Cada proyecto se resuelve por separado.
    /// </summary>
    public async Task<IReadOnlyList<ResultadoEnBloque>> MoverTipoAsync(
        IReadOnlyCollection<long> ids, long idTipoProyecto, CancellationToken ct = default)
    {
        if (ids is null || ids.Count == 0)
        {
            throw Invalido("ids", "Elija al menos un proyecto.");
        }

        var destino = await _db.TipoProyecto.FirstOrDefaultAsync(t => t.TipIdTipoProyecto == idTipoProyecto && t.TipEstado, ct)
                      ?? throw Invalido("idTipoProyecto", "El tipo de proyecto de destino no existe o está inactivo.");

        var distintos = ids.Distinct().ToList();
        var proyectos = await _db.Proyecto.Where(p => distintos.Contains(p.PryIdProyecto)).ToDictionaryAsync(p => p.PryIdProyecto, ct);
        var resultados = new List<ResultadoEnBloque>();
        foreach (var id in distintos)
        {
            if (!proyectos.TryGetValue(id, out var proyecto))
            {
                resultados.Add(new ResultadoEnBloque(id, false, "NOT_FOUND", "El proyecto no existe."));
            }
            else if (!proyecto.PryEstado)
            {
                resultados.Add(new ResultadoEnBloque(id, false, "PROYECTO_INACTIVO", $"El proyecto «{proyecto.PryProyecto}» está inactivo."));
            }
            else if (proyecto.PryTipIdTipoProyecto == destino.TipIdTipoProyecto)
            {
                resultados.Add(new ResultadoEnBloque(id, false, "MISMO_TIPO", $"El proyecto «{proyecto.PryProyecto}» ya es de tipo «{destino.TipLabel}»."));
            }
            else
            {
                proyecto.PryTipIdTipoProyecto = destino.TipIdTipoProyecto;
                proyecto.PryUsuarioModificacion = Actor();
                proyecto.PryFechaModificacion = Ahora();
                resultados.Add(new ResultadoEnBloque(id, true, null, null));
            }
        }

        await _db.SaveChangesAsync(ct);
        return resultados;
    }

    /// <summary>Inactiva el proyecto; no lo desasocia de las propuestas existentes.</summary>
    public async Task InactivarAsync(long id, CancellationToken ct = default)
    {
        var proyecto = await _db.Proyecto.FirstOrDefaultAsync(p => p.PryIdProyecto == id, ct)
                       ?? throw new ErrorNegocioException("NOT_FOUND", "El proyecto no existe.", 404);

        proyecto.PryEstado = false;
        proyecto.PryUsuarioModificacion = Actor();
        proyecto.PryFechaModificacion = Ahora();
        await _db.SaveChangesAsync(ct);
    }

    // ---------------------------------------------------------------- reglas

    /// <summary>
    /// Valida nombre, tipo y líder. El líder debe estar en la lista de líderes (R-LID-05, <c>422 LIDER_INVALIDO</c>), pero al editar
    /// un proyecto solo se revalida si el líder cambia: un líder ya guardado fuera de la lista se conserva.
    /// </summary>
    private async Task<(string Nombre, TipoProyecto Tipo, string? LiderDocumento, string? LiderNombre)> ValidarAsync(
        ProyectoRequest solicitud, Proyecto? actual, CancellationToken ct)
    {
        var nombre = (solicitud.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            throw Invalido("nombre", "El nombre del proyecto es obligatorio.");
        }

        var tipo = await _db.TipoProyecto.FirstOrDefaultAsync(t => t.TipIdTipoProyecto == solicitud.IdTipoProyecto && t.TipEstado, ct)
                   ?? throw Invalido("idTipoProyecto", "El tipo de proyecto no existe o está inactivo.");

        var documento = solicitud.DocumentoLider?.Trim() ?? string.Empty;
        string? liderDocumento;
        string? liderNombre;
        if (actual is not null && documento.Length > 0 && documento == actual.PryIdDocumentoLider)
        {
            liderDocumento = actual.PryIdDocumentoLider;
            liderNombre = actual.PryNombreLider;
        }
        else
        {
            var lider = await _lideres.ObtenerAsync(documento, ct)
                        ?? throw new ErrorNegocioException(
                            "LIDER_INVALIDO", "El líder responsable debe estar en la lista de líderes.", 422);
            liderDocumento = lider.Documento;
            liderNombre = lider.Nombre;
        }

        var clave = nombre.ToLower();
        var idActual = actual?.PryIdProyecto;
        var duplicado = await _db.Proyecto.AnyAsync(
            p => p.PryEstado && p.PryProyecto.ToLower() == clave && p.PryIdProyecto != idActual, ct);
        if (duplicado)
        {
            throw new ErrorNegocioException("PROYECTO_DUPLICADO", "Ya existe un proyecto activo con ese nombre.", 409);
        }

        return (nombre, tipo, liderDocumento, liderNombre);
    }

    private async Task<TipoProyecto> ObtenerTipoAsync(long id, CancellationToken ct)
        => await _db.TipoProyecto.FirstOrDefaultAsync(t => t.TipIdTipoProyecto == id, ct)
           ?? throw new ErrorNegocioException("NOT_FOUND", "El tipo de proyecto no existe.", 404);

    /// <summary>Código estable a partir del nombre: minúsculas, sin tildes, con guion bajo.</summary>
    internal static string Codigo(string label)
    {
        var normal = NormalizadorTexto.Normalizar(label);
        var sb = new StringBuilder();
        foreach (var c in normal)
        {
            sb.Append(char.IsLetterOrDigit(c) ? c : '_');
        }

        return string.Join('_', sb.ToString().Split('_', StringSplitOptions.RemoveEmptyEntries));
    }

    private static TipoProyectoResponse Mapear(TipoProyecto t)
        => new(t.TipIdTipoProyecto, t.TipTipoProyecto, t.TipLabel, t.TipSemilla, t.TipEstado);

    private static ProyectoDetalleResponse Mapear(Proyecto p, int propuestas)
        => new(p.PryIdProyecto, p.PryProyecto, p.PryTipIdTipoProyecto,
            p.PryTipTipoProyecto?.TipTipoProyecto ?? string.Empty, p.PryTipTipoProyecto?.TipLabel ?? string.Empty,
            p.PryIdDocumentoLider, p.PryNombreLider, p.PryEstado, propuestas);

    private static ErrorNegocioException Invalido(string campo, string mensaje)
        => GestionPropuestaService.ValidacionInvalida(campo, mensaje);

    private string Actor() => string.IsNullOrWhiteSpace(_usuario.Documento) ? "sistema" : _usuario.Documento;

    private DateTime Ahora() => _reloj.GetUtcNow().UtcDateTime;
}
