using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Dtos.Comunes;
using BrigadaDePoda.Api.Dtos.Propuestas;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>Excepción de negocio con código de error de la API.</summary>
public class ErrorNegocioException : Exception
{
    public ErrorNegocioException(
        string codigo,
        string mensaje,
        int statusCode = 400,
        IReadOnlyList<ErrorCampo>? detalles = null)
        : base(mensaje)
    {
        Codigo = codigo;
        StatusCode = statusCode;
        Detalles = detalles ?? Array.Empty<ErrorCampo>();
    }

    public string Codigo { get; }
    public int StatusCode { get; }

    /// <summary>Detalles de campo del error (envoltorio §9.2 de la especificación).</summary>
    public IReadOnlyList<ErrorCampo> Detalles { get; }
}

/// <summary>
/// Casos de uso del flujo principal de propuestas: postular, listar, ver detalle con línea de
/// tiempo, clasificar, asignar acción, cambiar estado, solicitar aprobación y decidir.
/// </summary>
public class PropuestaService
{
    private readonly AppDbContext _db;
    private readonly CalculadoraHoras _calculadoraHoras;
    private readonly CalculadoraCriticidad _calculadoraCriticidad;
    private readonly ResolutorOla _resolutorOla;
    private readonly IIdentityService _identityService;
    private readonly IOrganizacionService _organizacionService;
    private readonly ICurrentUser _currentUser;

    // Catálogos de referencia (tipo de evento, tipo de categoría, estado de la solicitud).
    // Se cachean porque se consultan en cada escritura de la línea de tiempo.
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> _cacheTipoEvento = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> _cacheTipoCategoria = new();
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> _cacheEstadoSolicitud = new();

    public PropuestaService(
        AppDbContext db,
        CalculadoraHoras calculadoraHoras,
        CalculadoraCriticidad calculadoraCriticidad,
        ResolutorOla resolutorOla,
        IIdentityService identityService,
        IOrganizacionService organizacionService,
        ICurrentUser currentUser)
    {
        _db = db;
        _calculadoraHoras = calculadoraHoras;
        _calculadoraCriticidad = calculadoraCriticidad;
        _resolutorOla = resolutorOla;
        _identityService = identityService;
        _organizacionService = organizacionService;
        _currentUser = currentUser;
    }

    // ---------------------------------------------------------------- Crear

    /// <summary>Resuelve el id del catálogo de tipo de evento a partir de su código.</summary>
    private async Task<long?> ResolverTipoEventoIdAsync(string codigo, CancellationToken cancellationToken)
    {
        if (_cacheTipoEvento.TryGetValue(codigo, out var id))
        {
            return id == 0 ? null : id;
        }

        id = await _db.TipoEvento
            .Where(t => t.TieTipoEvento == codigo)
            .Select(t => (long?)t.TieIdTipoEvento)
            .FirstOrDefaultAsync(cancellationToken) ?? 0;

        _cacheTipoEvento[codigo] = id;
        return id == 0 ? null : id;
    }

    /// <summary>Resuelve el id del catálogo de tipo de categoría a partir de su código.</summary>
    private async Task<long?> ResolverTipoCategoriaIdAsync(string codigo, CancellationToken cancellationToken)
    {
        if (_cacheTipoCategoria.TryGetValue(codigo, out var id))
        {
            return id == 0 ? null : id;
        }

        id = await _db.TipoCategoria
            .Where(t => t.TicTipoCategoria == codigo)
            .Select(t => (long?)t.TicIdTipoCategoria)
            .FirstOrDefaultAsync(cancellationToken) ?? 0;

        _cacheTipoCategoria[codigo] = id;
        return id == 0 ? null : id;
    }

    /// <summary>Resuelve el id del catálogo de estado de la solicitud de aprobación.</summary>
    private async Task<long?> ResolverEstadoSolicitudIdAsync(string codigo, CancellationToken cancellationToken)
    {
        if (_cacheEstadoSolicitud.TryGetValue(codigo, out var id))
        {
            return id == 0 ? null : id;
        }

        id = await _db.EstadoSolicitudAprobacion
            .Where(e => e.EstEstadoSolicitudAprobacion == codigo)
            .Select(e => (long?)e.EstIdEstadoSolicitudAprobacion)
            .FirstOrDefaultAsync(cancellationToken) ?? 0;

        _cacheEstadoSolicitud[codigo] = id;
        return id == 0 ? null : id;
    }

    public async Task<(long IdPropuesta, long? OlaId)> CrearAsync(
        CrearPropuestaRequest request,
        CancellationToken cancellationToken = default)
    {
        var documento = _currentUser.Documento;
        if (string.IsNullOrWhiteSpace(documento))
        {
            throw new ErrorNegocioException("UNAUTHORIZED", "No hay documento autenticado.", 401);
        }

        var identidad = await _identityService.ObtenerPersonaAsync(documento, cancellationToken);
        if (identidad is null)
        {
            throw new ErrorNegocioException("IDENTIDAD_NO_ENCONTRADA", "El documento no existe en la fuente de identidad.", 403);
        }

        var frecuencia = request.FrecuenciaId.HasValue
            ? await _db.Frecuencia.FirstOrDefaultAsync(f => f.FreIdFrecuencia == request.FrecuenciaId, cancellationToken)
            : null;

        var tipoSituacion = request.TipoSituacionId.HasValue
            ? await _db.TipoSituacion.FirstOrDefaultAsync(s => s.SitIdTipoSituacion == request.TipoSituacionId, cancellationToken)
            : null;

        var caminoSugerido = request.CaminoSugeridoId.HasValue
            ? await _db.Camino.FirstOrDefaultAsync(c => c.CamIdCamino == request.CaminoSugeridoId, cancellationToken)
            : null;

        var control = request.ControlId.HasValue
            ? await _db.Control.FirstOrDefaultAsync(c => c.ConIdControl == request.ControlId, cancellationToken)
            : null;

        var calculo = _calculadoraHoras.Calcular(
            frecuencia?.FreFrecuencia,
            request.Veces,
            request.MinutosPorVez,
            request.Personas,
            request.EventosAlMes);

        // R-OLA-06: asociación automática a la ola vigente que corresponda al autor.
        var ola = await _resolutorOla.ResolverOlaParaAutorAsync(new PersonaIdentidadResumen
        {
            Documento = documento,
            Area = identidad.Area,
            Subarea = identidad.Subarea,
            Nivel = identidad.Nivel,
            EsMiembroComite = identidad.EsMiembroComite
        }, cancellationToken);

        var ahora = DateTime.UtcNow;

        // RF-01: asignacion automatica de responsable por balanceo de carga.
        var responsable = await ResolverResponsablePorBalanceoAsync(cancellationToken);

        var propuesta = new Propuesta
        {
            PreIdDocumentoCreador = documento,
            PreNombreCreador = identidad.Nombre,
            PreActividadProceso = request.ActividadProceso.Trim(),
            PreSitIdTipoSituacion = tipoSituacion?.SitIdTipoSituacion,
            PreQuePasa = request.QuePasa.Trim(),
            PreFreIdFrecuencia = frecuencia?.FreIdFrecuencia,
            PreCantidadVeces = request.Veces,
            PreValorMinutosPorVez = request.MinutosPorVez,
            PreCantidadEventosAlMes = request.EventosAlMes,
            PreCantidadPersonas = request.Personas,
            PreValorFactorMensual = calculo.FactorMensual,
            PreValorHorasMesTotal = calculo.HorasMesTotal,
            PreValorHorasAnoTotal = calculo.HorasAnoTotal,
            PreConIdControl = control?.ConIdControl,
            PreOtrasAreasInvolucradas = request.OtrasAreasInvolucradas,
            PreCamIdCaminoSugerido = caminoSugerido?.CamIdCamino,
            PreIdeaMejora = request.IdeaMejora,
            PreOlaIdOla = ola?.OlaIdOla,
            PrePerIdPersonaRol = responsable?.PerIdPersonaRol,
            PreResponsable = responsable?.PerNombrePersona,
            PreEstadoPropuesta = EstadoPropuesta.Nueva,
            PreDatosIncompletos = calculo.DatosIncompletos || request.Borrador,
            PreUsuarioCreacion = documento,
            PreFechaCreacion = ahora,
            PreFechaInsercion = ahora
        };

        await AdjuntarRelacionesAsync(propuesta, request.HerramientaIds, request.AfectacionIds, documento, ahora, cancellationToken);

        _db.Propuesta.Add(propuesta);
        await _db.SaveChangesAsync(cancellationToken);

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.Creacion, cancellationToken),
            EvtDescripcion = request.Borrador
                ? "Borrador creado desde el formulario de poda."
                : responsable is null
                    ? "Propuesta creada desde el formulario de poda."
                    : $"Propuesta creada desde el formulario de poda. Responsable asignado: {responsable.PerNombrePersona}.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);

        return (propuesta.PreIdPropuesta, propuesta.PreOlaIdOla);
    }

    private async Task AdjuntarRelacionesAsync(
        Propuesta propuesta,
        List<long> herramientaIds,
        List<long> afectacionIds,
        string documento,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        if (herramientaIds.Count > 0)
        {
            var herramientas = await _db.Herramienta
                .Where(h => herramientaIds.Contains(h.HerIdHerramienta))
                .Select(h => h.HerIdHerramienta)
                .ToListAsync(cancellationToken);

            foreach (var id in herramientas)
            {
                propuesta.PrePropuestaHerramientas.Add(new PropuestaHerramienta
                {
                    PreHerIdHerramienta = id,
                    PreUsuarioCreacion = documento,
                    PreFechaCreacion = ahora,
                    PreFechaInsercion = ahora
                });
            }
        }

        if (afectacionIds.Count > 0)
        {
            var afectaciones = await _db.Afectacion
                .Where(a => afectacionIds.Contains(a.AfeIdAfectacion))
                .ToListAsync(cancellationToken);

            foreach (var afectacion in afectaciones)
            {
                propuesta.PrePropuestaAfectaciones.Add(new PropuestaAfectacion
                {
                    PreAfeIdAfectacion = afectacion.AfeIdAfectacion,
                    PreUsuarioCreacion = documento,
                    PreFechaCreacion = ahora,
                    PreFechaInsercion = ahora
                });
            }
        }
    }

    /// <summary>
    /// Asigna un miembro del Comité como responsable de la propuesta (acción masiva
    /// «asignar» y reasignación individual).
    /// </summary>
    public async Task AsignarResponsableAsync(long id, long? responsableId, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        if (!responsableId.HasValue)
        {
            throw new ErrorNegocioException("RESPONSABLE_INVALIDO", "Debe indicar un miembro del Comité.", 422);
        }

        var responsable = await _db.PersonaRol
            .Include(p => p.PerRol)
            .FirstOrDefaultAsync(p => p.PerIdPersonaRol == responsableId.Value
                                     && p.PerEstado
                                     && p.PerRol!.RolEstado, cancellationToken);

        if (responsable is null)
        {
            throw new ErrorNegocioException(
                "RESPONSABLE_INVALIDO",
                "El responsable debe ser un miembro activo del Comité de Poda.",
                422);
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        propuesta.PrePerIdPersonaRol = responsable.PerIdPersonaRol;
        propuesta.PreResponsable = responsable.PerNombrePersona;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.Clasificacion, cancellationToken),
            EvtDescripcion = $"El Comité asignó a {responsable.PerNombrePersona} como responsable de la propuesta.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// RF-01: balanceo de carga. Elige el miembro del Comité con menos propuestas asignadas
    /// todavía en curso. La carga se mide sobre las propuestas en estados activos
    /// (<c>nueva</c>, <c>revisada</c>, <c>en_progreso</c>).
    /// </summary>
    private async Task<PersonaRol?> ResolverResponsablePorBalanceoAsync(CancellationToken cancellationToken)
    {
        var miembros = await _db.PersonaRol
            .Include(p => p.PerRol)
            .Where(p => p.PerEstado && p.PerRol!.RolEstado && p.PerRol.RolRol == RolComite.MiembroComite)
            .ToListAsync(cancellationToken);

        if (miembros.Count == 0)
        {
            return null;
        }

        var estadosActivos = new[]
        {
            EstadoPropuesta.Nueva,
            EstadoPropuesta.Revisada,
            EstadoPropuesta.EnProgreso
        };

        var cargas = await _db.Propuesta
            .Where(p => p.PreEstado
                        && p.PrePerIdPersonaRol.HasValue
                        && estadosActivos.Contains(p.PreEstadoPropuesta))
            .GroupBy(p => p.PrePerIdPersonaRol!.Value)
            .Select(g => new { Id = g.Key, Carga = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Carga, cancellationToken);

        // Menor carga; a igual carga se resuelve por documento (determinista, sin saltos).
        return miembros
            .OrderBy(m => cargas.TryGetValue(m.PerIdPersonaRol, out var carga) ? carga : 0)
            .ThenBy(m => m.PerIdDocumentoPersona, StringComparer.Ordinal)
            .First();
    }

    // ---------------------------------------------------------------- Consultas

    public async Task<(IReadOnlyList<Propuesta> Items, int Total)> ListarAsync(
        FiltroPropuestas filtro,
        CancellationToken cancellationToken = default)
    {
        var query = _db.Propuesta
            .Where(p => p.PreEstado)
            .Include(p => p.PreCamCaminoSugerido)
            .Include(p => p.PreCamCaminoDecidido)
            .Include(p => p.PreSitTipoSituacion)
            .Include(p => p.PreFreFrecuencia)
            .Include(p => p.PreConControl)
            .Include(p => p.PreCriCriticidad)
            .Include(p => p.PreGruGrupoDuplicado)
            .Include(p => p.PreProProceso)
            .Include(p => p.PreOla)
            .Include(p => p.PrePerPersonaRol)
            .Include(p => p.PrePropuestaHerramientas).ThenInclude(h => h.PreHerHerramienta)
            .Include(p => p.PrePropuestaAfectaciones).ThenInclude(a => a.PreAfeAfectacion)
            .Include(p => p.PrePropuestaCategorias).ThenInclude(c => c.PreCatCategoria)
            .AsNoTracking();

        query = await AplicarFiltrosAsync(query, filtro, cancellationToken);

        var total = await query.CountAsync(cancellationToken);
        var page = filtro.Page <= 0 ? 1 : filtro.Page;
        var pageSize = filtro.PageSize is <= 0 or > 200 ? 15 : filtro.PageSize;

        query = AplicarOrden(query, filtro);

        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
    }

    /// <summary>
    /// Convierte una fecha sin zona horaria a UTC. Las fechas del filtro llegan del query
    /// string como <c>DateTimeKind.Unspecified</c> y PostgreSQL no admite esa clase en una
    /// columna <c>timestamp with time zone</c>.
    /// </summary>
    private static DateTime AUtc(DateTime valor) => valor.Kind switch
    {
        DateTimeKind.Utc => valor,
        DateTimeKind.Local => valor.ToUniversalTime(),
        _ => DateTime.SpecifyKind(valor, DateTimeKind.Utc)
    };

    /// <summary>
    /// Aplica el orden de la tabla. La columna y la dirección llegan del clic en el encabezado
    /// (`orden` y `direccion`); sin dirección explícita se usa el orden natural (fecha desc).
    /// </summary>
    private static IQueryable<Propuesta> AplicarOrden(IQueryable<Propuesta> query, FiltroPropuestas filtro)
    {
        var orden = filtro.Orden?.Trim().ToLowerInvariant() ?? OrdenPropuesta.Fecha;
        var direccion = filtro.Direccion?.Trim().ToLowerInvariant();

        if (string.IsNullOrEmpty(direccion))
        {
            // Sin dirección: el orden natural (más recientes primero).
            return query.OrderByDescending(p => p.PreFechaCreacion);
        }

        var ascendente = direccion == DireccionOrden.Asc;

        return orden switch
        {
            OrdenPropuesta.Horas => ascendente
                ? query.OrderBy(p => p.PreValorHorasMesTotal).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreValorHorasMesTotal).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.Criticidad => ascendente
                ? query.OrderBy(p => p.PreValorPuntajeCriticidad ?? -1).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreValorPuntajeCriticidad ?? -1).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.Actividad => ascendente
                ? query.OrderBy(p => p.PreActividadProceso).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreActividadProceso).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.Autor => ascendente
                ? query.OrderBy(p => p.PreNombreCreador).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreNombreCreador).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.Estado => ascendente
                ? query.OrderBy(p => p.PreEstadoPropuesta).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreEstadoPropuesta).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.CaminoSugerido => ascendente
                ? query.OrderBy(p => p.PreCamCaminoSugerido == null ? 1 : 0)
                    .ThenBy(p => p.PreCamCaminoSugerido!.CamCamino)
                    .ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderBy(p => p.PreCamCaminoSugerido == null ? 1 : 0)
                    .ThenByDescending(p => p.PreCamCaminoSugerido!.CamCamino)
                    .ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.CaminoDecidido => ascendente
                ? query.OrderBy(p => p.PreCamCaminoDecidido == null ? 1 : 0)
                    .ThenBy(p => p.PreCamCaminoDecidido!.CamCamino)
                    .ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderBy(p => p.PreCamCaminoDecidido == null ? 1 : 0)
                    .ThenByDescending(p => p.PreCamCaminoDecidido!.CamCamino)
                    .ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.Proceso => ascendente
                ? query.OrderBy(p => p.PreProProceso!.ProProceso).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreProProceso!.ProProceso).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.Ola => ascendente
                ? query.OrderBy(p => p.PreOla!.OlaOla).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreOla!.OlaOla).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.Responsable => ascendente
                ? query.OrderBy(p => p.PreResponsable).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreResponsable).ThenByDescending(p => p.PreFechaCreacion),
            OrdenPropuesta.GrupoDuplicado => ascendente
                ? query.OrderBy(p => p.PreGruGrupoDuplicado!.GruGrupoDuplicado).ThenByDescending(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreGruGrupoDuplicado!.GruGrupoDuplicado).ThenByDescending(p => p.PreFechaCreacion),
            _ => ascendente
                ? query.OrderBy(p => p.PreFechaCreacion)
                : query.OrderByDescending(p => p.PreFechaCreacion)
        };
    }

    /// <summary>
    /// Aplica el alcance y los filtros combinables sobre una consulta de propuestas.
    /// Lo comparten el listado y el resumen estadístico para que las tarjetas nunca
    /// divergan de la tabla que describen.
    /// </summary>
    private async Task<IQueryable<Propuesta>> AplicarFiltrosAsync(
        IQueryable<Propuesta> query,
        FiltroPropuestas filtro,
        CancellationToken cancellationToken)
    {
        switch (filtro.Alcance)
        {
            case AlcancePropuesta.Backlog:
                break;
            case AlcancePropuesta.Equipo:
                var colaboradores = await _organizacionService
                    .ObtenerDocumentosColaboradoresAsync(_currentUser.Documento, cancellationToken);
                var documentos = colaboradores.ToList();
                if (documentos.Count == 0)
                {
                    return query.Where(p => false);
                }

                query = query.Where(p => documentos.Contains(p.PreIdDocumentoCreador));
                break;
            default:
                query = query.Where(p => p.PreIdDocumentoCreador == _currentUser.Documento);
                break;
        }

        // El area y la subarea pertenecen a la identidad del autor: se resuelven contra la fuente
        // externa y se traducen a un conjunto de documentos (no se persisten en la propuesta).
        if (!string.IsNullOrWhiteSpace(filtro.Area) || !string.IsNullOrWhiteSpace(filtro.Subarea))
        {
            var documentosArea = await _identityService.ObtenerDocumentosPorAreaAsync(
                filtro.Area,
                filtro.Subarea,
                cancellationToken);

            if (documentosArea.Count == 0)
            {
                return query.Where(p => false);
            }

            query = query.Where(p => documentosArea.Contains(p.PreIdDocumentoCreador));
        }

        // Los filtros de catálogo aceptan varios valores simultaneos.
        if (filtro.Estados is { Count: > 0 })
        {
            var estados = filtro.Estados.Select(e => e.Trim()).ToList();
            query = query.Where(p => estados.Contains(p.PreEstadoPropuesta));
        }

        if (filtro.CaminosDecididos is { Count: > 0 })
        {
            var caminos = filtro.CaminosDecididos.Select(c => c.Trim()).ToList();
            query = query.Where(p => p.PreCamCaminoDecidido != null && caminos.Contains(p.PreCamCaminoDecidido.CamCamino));
        }

        if (filtro.CaminosSugeridos is { Count: > 0 })
        {
            var caminos = filtro.CaminosSugeridos.Select(c => c.Trim()).ToList();
            query = query.Where(p => p.PreCamCaminoSugerido != null && caminos.Contains(p.PreCamCaminoSugerido.CamCamino));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Criticidad))
        {
            var criticidad = filtro.Criticidad.Trim();
            query = query.Where(p => p.PreCriCriticidad != null && p.PreCriCriticidad.CriCriticidad == criticidad);
        }

        if (filtro.Procesos is { Count: > 0 })
        {
            var procesos = filtro.Procesos.Select(p => p.Trim()).ToList();
            query = query.Where(p => p.PreProProceso != null && procesos.Contains(p.PreProProceso.ProProceso));
        }

        if (filtro.GrupoDuplicadoIds is { Count: > 0 })
        {
            var grupos = filtro.GrupoDuplicadoIds.ToList();
            query = query.Where(p => p.PreGruIdGrupoDuplicado.HasValue
                                    && grupos.Contains(p.PreGruIdGrupoDuplicado.Value));
        }

        if (filtro.ResponsableIds is { Count: > 0 })
        {
            var responsables = filtro.ResponsableIds.ToList();
            query = query.Where(p => p.PrePerIdPersonaRol.HasValue
                                    && responsables.Contains(p.PrePerIdPersonaRol.Value));
        }

        // "Solo mis responsables": compara por documento, porque el usuario en sesion puede
        // tener varias personas_rol asociadas.
        if (filtro.SoloMiResponsable)
        {
            var documento = _currentUser.Documento;
            query = query.Where(p => p.PrePerPersonaRol != null
                                    && p.PrePerPersonaRol.PerIdDocumentoPersona == documento);
        }

        if (filtro.OlaIds is { Count: > 0 })
        {
            var olas = filtro.OlaIds.ToList();
            query = query.Where(p => p.PreOlaIdOla.HasValue && olas.Contains(p.PreOlaIdOla.Value));
        }

        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            // La busqueda libre cubre los campos de texto que el usuario puede escribir:
            // actividad, descripcion, autor, documento, responsable e idea de mejora.
            var busqueda = filtro.Busqueda.Trim();

            query = query.Where(p => p.PreActividadProceso.Contains(busqueda)
                                     || p.PreQuePasa.Contains(busqueda)
                                     || (p.PreNombreCreador != null && p.PreNombreCreador.Contains(busqueda))
                                     || p.PreIdDocumentoCreador.Contains(busqueda)
                                     || (p.PreResponsable != null && p.PreResponsable.Contains(busqueda))
                                     || (p.PreIdeaMejora != null && p.PreIdeaMejora.Contains(busqueda)));
        }

        if (filtro.RequiereAprobacion.HasValue)
        {
            query = query.Where(p => p.PreRequiereAprobacion == filtro.RequiereAprobacion);
        }

        if (filtro.HorasMesMin.HasValue)
        {
            query = query.Where(p => p.PreValorHorasMesTotal >= filtro.HorasMesMin.Value);
        }

        if (filtro.HorasMesMax.HasValue)
        {
            query = query.Where(p => p.PreValorHorasMesTotal <= filtro.HorasMesMax.Value);
        }

        // Las fechas llegan desde el query string como DateTime sin Kind (Unspecified) y la
        // columna es `timestamp with time zone`: hay que marcarlas como UTC antes de comparar.
        if (filtro.Desde.HasValue)
        {
            query = query.Where(p => p.PreFechaCreacion >= AUtc(filtro.Desde.Value));
        }

        if (filtro.Hasta.HasValue)
        {
            query = query.Where(p => p.PreFechaCreacion <= AUtc(filtro.Hasta.Value));
        }

        return query;
    }

    public async Task<Propuesta?> ObtenerAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _db.Propuesta
            .Include(p => p.PreCamCaminoSugerido)
            .Include(p => p.PreCamCaminoDecidido)
            .Include(p => p.PreSitTipoSituacion)
            .Include(p => p.PreFreFrecuencia)
            .Include(p => p.PreConControl)
            .Include(p => p.PreCriCriticidad)
            .Include(p => p.PreGruGrupoDuplicado)
            .Include(p => p.PreProProceso)
            .Include(p => p.PreOla)
            .Include(p => p.PrePerPersonaRol)
            .Include(p => p.PrePropuestaHerramientas).ThenInclude(h => h.PreHerHerramienta)
            .Include(p => p.PrePropuestaAfectaciones).ThenInclude(a => a.PreAfeAfectacion)
            .Include(p => p.PrePropuestaCategorias).ThenInclude(c => c.PreCatCategoria)
            .FirstOrDefaultAsync(p => p.PreIdPropuesta == id && p.PreEstado, cancellationToken);
    }

    public async Task<List<EventoPropuesta>> ObtenerEventosAsync(long id, bool incluirPrivados, CancellationToken cancellationToken = default)
    {
        var query = _db.EventoPropuesta
            .Include(e => e.EvtTieTipoEvento)
            .Where(e => e.EvtPreIdPropuesta == id && e.EvtEstado)
            .AsNoTracking();

        if (!incluirPrivados)
        {
            query = query.Where(e => e.EvtVisibleParaJefe);
        }

        return await query.OrderBy(e => e.EvtFechaCreacion).ToListAsync(cancellationToken);
    }

    public async Task<List<DecisionJefe>> ObtenerDecisionesAsync(long id, CancellationToken cancellationToken = default)
    {
        return await _db.DecisionJefe
            .Where(d => d.DecPreIdPropuesta == id && d.DecEstado)
            .OrderByDescending(d => d.DecFechaDecision)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Nombre del jefe que decidió, para el feedback del autor (US-JE-04). La identidad se
    /// resuelve contra la fuente externa; si no responde, se devuelve el documento.
    /// </summary>
    public async Task<string?> ResolverNombreJefeAsync(string documento, CancellationToken cancellationToken = default)
    {
        var identidad = await _identityService.ObtenerPersonaAsync(documento, cancellationToken);
        return string.IsNullOrWhiteSpace(identidad?.Nombre) ? documento : identidad!.Nombre;
    }

    /// <summary>
    /// Solicitudes de aprobación pendientes dirigidas al jefe autenticado, con la propuesta
    /// asociada (US-JE-01). La propuesta se devuelve en su versión anónima.
    /// </summary>
    public async Task<List<SolicitudPendienteAprobacion>> ObtenerSolicitudesPendientesAsync(
        CancellationToken cancellationToken = default)
    {
        var documento = _currentUser.Documento;

        var idPendiente = await ResolverEstadoSolicitudIdAsync(EstadoSolicitudAprobacionTipo.Pendiente, cancellationToken);

        var solicitudes = await _db.SolicitudAprobacion
            .Where(s => s.SolEstado
                        && s.SolEstIdEstadoSolicitudAprobacion == idPendiente
                        && s.SolIdDocumentoDestinatario == documento)
            .OrderByDescending(s => s.SolFechaSolicitud)
            .ToListAsync(cancellationToken);

        if (solicitudes.Count == 0)
        {
            return new List<SolicitudPendienteAprobacion>();
        }

        var ids = solicitudes.Select(s => s.SolPreIdPropuesta).Distinct().ToList();

        var propuestas = await _db.Propuesta
            .Where(p => ids.Contains(p.PreIdPropuesta) && p.PreEstado)
            .Include(p => p.PreCamCaminoSugerido)
            .Include(p => p.PreCamCaminoDecidido)
            .Include(p => p.PreSitTipoSituacion)
            .Include(p => p.PreFreFrecuencia)
            .Include(p => p.PreConControl)
            .Include(p => p.PreCriCriticidad)
            .Include(p => p.PrePropuestaHerramientas).ThenInclude(h => h.PreHerHerramienta)
            .Include(p => p.PrePropuestaAfectaciones).ThenInclude(a => a.PreAfeAfectacion)
            .AsNoTracking()
            .ToDictionaryAsync(p => p.PreIdPropuesta, cancellationToken);

        var resultado = new List<SolicitudPendienteAprobacion>();

        foreach (var solicitud in solicitudes)
        {
            if (!propuestas.TryGetValue(solicitud.SolPreIdPropuesta, out var propuesta))
            {
                continue;
            }

            resultado.Add(new SolicitudPendienteAprobacion
            {
                IdSolicitud = solicitud.SolIdSolicitudAprobacion,
                IdPropuesta = solicitud.SolPreIdPropuesta,
                Comentario = solicitud.SolComentario,
                FechaSolicitud = solicitud.SolFechaSolicitud,
                Propuesta = propuesta
            });
        }

        return resultado;
    }

    // ---------------------------------------------------------------- Acciones

    public async Task EditarAsync(long id, EditarPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var esAutor = propuesta.PreIdDocumentoCreador == _currentUser.Documento;
        if (!esAutor)
        {
            throw new ErrorNegocioException("FORBIDDEN", "Solo el autor puede complementar su propuesta.", 403);
        }

        if (propuesta.PreEstadoPropuesta is EstadoPropuesta.Ejecutada or EstadoPropuesta.Cerrada)
        {
            throw new ErrorNegocioException("TRANSICION_INVALIDA", "La propuesta ya no admite cambios.", 409);
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        if (request.ActividadProceso is not null)
        {
            propuesta.PreActividadProceso = request.ActividadProceso.Trim();
        }

        if (request.QuePasa is not null)
        {
            propuesta.PreQuePasa = request.QuePasa.Trim();
        }

        if (request.IdeaMejora is not null)
        {
            propuesta.PreIdeaMejora = request.IdeaMejora;
        }

        if (request.OtrasAreasInvolucradas is not null)
        {
            propuesta.PreOtrasAreasInvolucradas = request.OtrasAreasInvolucradas;
        }

        if (request.ControlId.HasValue)
        {
            var control = await _db.Control.FirstOrDefaultAsync(c => c.ConIdControl == request.ControlId, cancellationToken);
            propuesta.PreConIdControl = control?.ConIdControl;
        }

        var frecuencia = propuesta.PreFreIdFrecuencia.HasValue
            ? await _db.Frecuencia.FirstOrDefaultAsync(f => f.FreIdFrecuencia == propuesta.PreFreIdFrecuencia, cancellationToken)
            : null;

        var calculo = _calculadoraHoras.Calcular(
            frecuencia?.FreFrecuencia,
            request.Veces ?? propuesta.PreCantidadVeces,
            request.MinutosPorVez ?? propuesta.PreValorMinutosPorVez,
            request.Personas ?? propuesta.PreCantidadPersonas,
            request.EventosAlMes ?? propuesta.PreCantidadEventosAlMes);

        propuesta.PreCantidadVeces = request.Veces ?? propuesta.PreCantidadVeces;
        propuesta.PreValorMinutosPorVez = request.MinutosPorVez ?? propuesta.PreValorMinutosPorVez;
        propuesta.PreCantidadEventosAlMes = request.EventosAlMes ?? propuesta.PreCantidadEventosAlMes;
        propuesta.PreCantidadPersonas = request.Personas ?? propuesta.PreCantidadPersonas;
        propuesta.PreValorFactorMensual = calculo.FactorMensual;
        propuesta.PreValorHorasMesTotal = calculo.HorasMesTotal;
        propuesta.PreValorHorasAnoTotal = calculo.HorasAnoTotal;
        propuesta.PreDatosIncompletos = request.Borrador == true || (calculo.DatosIncompletos && request.Borrador != false);
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        if (request.HerramientaIds is not null)
        {
            await ReemplazarHerramientasAsync(propuesta, request.HerramientaIds, documento, ahora, cancellationToken);
        }

        if (request.AfectacionIds is not null)
        {
            await ReemplazarAfectacionesAsync(propuesta, request.AfectacionIds, documento, ahora, cancellationToken);
        }

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.EdicionColaborador, cancellationToken),
            EvtDescripcion = "El autor complementó la propuesta a solicitud del Comité.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    private async Task ReemplazarHerramientasAsync(Propuesta propuesta, List<long> ids, string documento, DateTime ahora, CancellationToken cancellationToken)
    {
        var actuales = await _db.PropuestaHerramienta
            .Where(h => h.PrePreIdPropuesta == propuesta.PreIdPropuesta && h.PreEstado)
            .ToListAsync(cancellationToken);

        foreach (var actual in actuales)
        {
            actual.PreEstado = false;
        }

        var herramientas = await _db.Herramienta
            .Where(h => ids.Contains(h.HerIdHerramienta))
            .Select(h => h.HerIdHerramienta)
            .ToListAsync(cancellationToken);

        foreach (var id in herramientas)
        {
            _db.PropuestaHerramienta.Add(new PropuestaHerramienta
            {
                PrePreIdPropuesta = propuesta.PreIdPropuesta,
                PreHerIdHerramienta = id,
                PreUsuarioCreacion = documento,
                PreFechaCreacion = ahora,
                PreFechaInsercion = ahora
            });
        }
    }

    private async Task ReemplazarAfectacionesAsync(Propuesta propuesta, List<long> ids, string documento, DateTime ahora, CancellationToken cancellationToken)
    {
        var actuales = await _db.PropuestaAfectacion
            .Where(a => a.PrePreIdPropuesta == propuesta.PreIdPropuesta && a.PreEstado)
            .ToListAsync(cancellationToken);

        foreach (var actual in actuales)
        {
            actual.PreEstado = false;
        }

        var afectaciones = await _db.Afectacion
            .Where(a => ids.Contains(a.AfeIdAfectacion))
            .ToListAsync(cancellationToken);

        foreach (var afectacion in afectaciones)
        {
            _db.PropuestaAfectacion.Add(new PropuestaAfectacion
            {
                PrePreIdPropuesta = propuesta.PreIdPropuesta,
                PreAfeIdAfectacion = afectacion.AfeIdAfectacion,
                PreUsuarioCreacion = documento,
                PreFechaCreacion = ahora,
                PreFechaInsercion = ahora
            });
        }
    }

    public async Task ClasificarAsync(long id, ClasificarPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        if (request.ProcesoId.HasValue)
        {
            var proceso = await _db.Proceso.FirstOrDefaultAsync(p => p.ProIdProceso == request.ProcesoId, cancellationToken);
            propuesta.PreProIdProceso = proceso?.ProIdProceso;
            if (request.TipoProceso is not null)
            {
                propuesta.PreTipoProceso = request.TipoProceso;
            }
            else if (proceso?.ProTipoProceso is not null)
            {
                propuesta.PreTipoProceso = proceso.ProTipoProceso;
            }
        }

        if (request.CaminoDecididoId.HasValue)
        {
            var camino = await _db.Camino.FirstOrDefaultAsync(c => c.CamIdCamino == request.CaminoDecididoId, cancellationToken);
            propuesta.PreCamIdCaminoDecidido = camino?.CamIdCamino;
        }

        if (request.CriticidadId.HasValue)
        {
            var criticidad = await _db.Criticidad.FirstOrDefaultAsync(c => c.CriIdCriticidad == request.CriticidadId, cancellationToken);
            propuesta.PreCriIdCriticidad = criticidad?.CriIdCriticidad;

            // RF-04: el puntaje de criticidad es un valor calculado (reglas R-CRIT) que pertenece
            // al analisis de BI. El Comite ya no lo envia: el backend lo recalcula a partir de la
            // criticidad elegida.
            propuesta.PreValorPuntajeCriticidad = criticidad?.CriValorPuntajeMinimo
                ?? propuesta.PreValorPuntajeCriticidad;
        }

        if (request.GrupoDuplicadoId.HasValue)
        {
            var grupo = await _db.GrupoDuplicado.FirstOrDefaultAsync(g => g.GruIdGrupoDuplicado == request.GrupoDuplicadoId, cancellationToken);
            propuesta.PreGruIdGrupoDuplicado = grupo?.GruIdGrupoDuplicado;
        }

        if (request.ResponsableId.HasValue)
        {
            var responsable = await _db.PersonaRol
                .Include(p => p.PerRol)
                .FirstOrDefaultAsync(p => p.PerIdPersonaRol == request.ResponsableId.Value
                                         && p.PerEstado
                                         && p.PerRol!.RolEstado, cancellationToken);

            if (responsable is null)
            {
                throw new ErrorNegocioException(
                    "RESPONSABLE_INVALIDO",
                    "El responsable debe ser un miembro activo del Comite de Poda.",
                    422);
            }

            propuesta.PrePerIdPersonaRol = responsable.PerIdPersonaRol;
            propuesta.PreResponsable = responsable.PerNombrePersona;
        }

        if (request.AnalisisInformacion is not null)
        {
            propuesta.PreAnalisisInformacion = request.AnalisisInformacion;
        }

        if (request.MacroproyectoId.HasValue || request.ProyectoOrganizacionalId.HasValue)
        {
            await ReemplazarCategoriaAsync(
                propuesta,
                "macroproyecto",
                request.MacroproyectoId,
                documento,
                ahora,
                cancellationToken);

            await ReemplazarCategoriaAsync(
                propuesta,
                "proyecto_organizacional",
                request.ProyectoOrganizacionalId,
                documento,
                ahora,
                cancellationToken);
        }

        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.Clasificacion, cancellationToken),
            EvtDescripcion = "El Comité clasificó la propuesta.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);

        // RF-05: la aprobacion del jefe se solicita automaticamente cuando el camino decidido
        // por el Comite coincide con el camino sugerido por el autor.
        await SolicitarAprobacionSiCoincidenCaminosAsync(propuesta, documento, ahora, cancellationToken);
    }

    /// <summary>
    /// RF-05: si el camino decidido coincide con el camino sugerido, se genera la solicitud de
    /// aprobacion del jefe inmediato de forma automatica. No se duplica la solicitud si ya
    /// existe una pendiente para la propuesta.
    /// </summary>
    private async Task SolicitarAprobacionSiCoincidenCaminosAsync(
        Propuesta propuesta,
        string documento,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        if (propuesta.PreCamIdCaminoDecidido is null || propuesta.PreCamIdCaminoSugerido is null)
        {
            return;
        }

        // La comparacion es por codigo de camino, no por identificador: el camino sugerido y
        // el decidido son filas distintas del catalogo (`automatizar` sugerido y `automatizar`
        // decidido) pero significan lo mismo para el autor.
        var caminoDecidido = await _db.Camino
            .FirstOrDefaultAsync(c => c.CamIdCamino == propuesta.PreCamIdCaminoDecidido.Value, cancellationToken);

        var caminoSugerido = await _db.Camino
            .FirstOrDefaultAsync(c => c.CamIdCamino == propuesta.PreCamIdCaminoSugerido.Value, cancellationToken);

        if (caminoDecidido is null || caminoSugerido is null)
        {
            return;
        }

        if (!string.Equals(caminoDecidido.CamCamino, caminoSugerido.CamCamino, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var idPendiente = await ResolverEstadoSolicitudIdAsync(EstadoSolicitudAprobacionTipo.Pendiente, cancellationToken);

        var yaSolicitada = await _db.SolicitudAprobacion
            .AnyAsync(s => s.SolPreIdPropuesta == propuesta.PreIdPropuesta
                           && s.SolEstado
                           && s.SolEstIdEstadoSolicitudAprobacion == idPendiente, cancellationToken);

        if (yaSolicitada)
        {
            return;
        }

        var jefe = await _organizacionService.ResolverJefeInmediatoAsync(propuesta.PreIdDocumentoCreador, cancellationToken);

        if (string.IsNullOrWhiteSpace(jefe))
        {
            // Sin jefe inmediato: la propuesta queda marcada para seguimiento manual del Comite.
            propuesta.PreRequiereAprobacion = true;
            propuesta.PreUsuarioModificacion = documento;
            propuesta.PreFechaModificacion = ahora;

            _db.EventoPropuesta.Add(new EventoPropuesta
            {
                EvtPreIdPropuesta = propuesta.PreIdPropuesta,
                EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.SolicitudAprobacion, cancellationToken),
                EvtDescripcion = "El camino decidido coincide con el sugerido: se solicito la aprobacion del jefe inmediato, pero el autor no tiene jefe registrado.",
                EvtIdDocumentoActor = documento,
                EvtUsuarioCreacion = documento,
                EvtFechaCreacion = ahora,
                EvtFechaInsercion = ahora
            });

            await _db.SaveChangesAsync(cancellationToken);
            return;
        }

        _db.SolicitudAprobacion.Add(new SolicitudAprobacion
        {
            SolPreIdPropuesta = propuesta.PreIdPropuesta,
            SolIdDocumentoSolicitante = documento,
            SolIdDocumentoDestinatario = jefe,
            SolComentario = "El camino decidido por el Comité coincide con el camino sugerido por el autor.",
            SolFechaSolicitud = ahora,
            SolEstIdEstadoSolicitudAprobacion = idPendiente,
            SolUsuarioCreacion = documento,
            SolFechaCreacion = ahora,
            SolFechaInsercion = ahora
        });

        propuesta.PreRequiereAprobacion = true;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.SolicitudAprobacion, cancellationToken),
            EvtDescripcion = "El camino decidido coincide con el sugerido: se solicito automaticamente la aprobación del jefe inmediato.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Reemplaza la categoría de un tipo (macroproyecto / proyecto organizacional) manteniendo la
    /// trazabilidad: la anterior queda con estado = false (el Gobierno de Datos no permite borrar).
    /// </summary>
    private async Task ReemplazarCategoriaAsync(
        Propuesta propuesta,
        string tipoCategoria,
        long? idCategoria,
        string documento,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        if (!idCategoria.HasValue)
        {
            return;
        }

        var actuales = await _db.PropuestaCategoria
            .Include(c => c.PreCatCategoria)
            .Where(c => c.PrePreIdPropuesta == propuesta.PreIdPropuesta
                        && c.PreEstado
                        && c.PreCatCategoria != null
                        && c.PreCatCategoria.CatTicTipoCategoria!.TicTipoCategoria == tipoCategoria)
            .ToListAsync(cancellationToken);

        foreach (var actual in actuales)
        {
            actual.PreEstado = false;
            actual.PreUsuarioModificacion = documento;
            actual.PreFechaModificacion = ahora;
        }

        await AgregarCategoriaAsync(propuesta.PreIdPropuesta, idCategoria.Value, documento, ahora, cancellationToken);
    }

    private async Task AgregarCategoriaAsync(long idPropuesta, long idCategoria, string documento, DateTime ahora, CancellationToken cancellationToken)
    {
        var categoria = await _db.Categoria.FirstOrDefaultAsync(c => c.CatIdCategoria == idCategoria, cancellationToken);
        if (categoria is null)
        {
            return;
        }

        _db.PropuestaCategoria.Add(new PropuestaCategoria
        {
            PrePreIdPropuesta = idPropuesta,
            PreCatIdCategoria = idCategoria,
            PreUsuarioCreacion = documento,
            PreFechaCreacion = ahora,
            PreFechaInsercion = ahora
        });
    }

    public async Task CambiarEstadoAsync(long id, CambiarEstadoPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var estado = request.Estado.Trim().ToLowerInvariant();
        if (!EstadoPropuesta.Transiciones.ContainsKey(estado))
        {
            throw new ErrorNegocioException("ESTADO_INVALIDO", $"El estado '{estado}' no es válido.");
        }

        var estadoAnterior = propuesta.PreEstadoPropuesta;
        if (!EstadoPropuesta.Transiciones[estadoAnterior].Contains(estado))
        {
            throw new ErrorNegocioException(
                "TRANSICION_INVALIDA",
                $"No se puede pasar de '{estadoAnterior}' a '{estado}'.",
                409);
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        propuesta.PreEstadoPropuesta = estado;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(estado == EstadoPropuesta.Ejecutada
                ? TipoEventoPropuesta.Ejecucion
                : TipoEventoPropuesta.CambioEstado, cancellationToken),
            EvtDescripcion = request.Motivo ?? $"Estado actualizado de '{estadoAnterior}' a '{estado}'.",
            EvtEstadoResultante = estado,
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task ComentarAsync(long id, ComentarioPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.Comentario, cancellationToken),
            EvtDescripcion = request.Comentario.Trim(),
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Marca la propuesta para revision del jefe sin crear la solicitud de aprobacion.
    /// La solicitud se genera de forma automatica cuando el camino decidido coincide con el
    /// camino sugerido (RF-05); este metodo solo deja la marca de seguimiento.
    /// </summary>
    private async Task MarcarRequiereAprobacionAsync(
        Propuesta propuesta,
        string documento,
        DateTime ahora,
        CancellationToken cancellationToken)
    {
        propuesta.PreRequiereAprobacion = true;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.SolicitudAprobacion, cancellationToken),
            EvtDescripcion = "La propuesta quedó pendiente de aprobación del jefe inmediato.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task DecidirAsync(long id, DecisionJefeRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var decision = request.Decision.Trim().ToLowerInvariant();
        if (decision is not (DecisionJefeTipo.Aprobada or DecisionJefeTipo.Rechazada))
        {
            throw new ErrorNegocioException("DECISION_INVALIDA", "La decisión debe ser 'aprobada' o 'rechazada'.");
        }

        var documento = _currentUser.Documento;

        var esJefe = await _organizacionService.EsJefeInmediatoAsync(documento, cancellationToken);
        if (!esJefe)
        {
            throw new ErrorNegocioException("FORBIDDEN", "Solo un jefe inmediato puede decidir sobre las propuestas de su equipo.", 403);
        }

        // La justificacion es obligatoria (US-JE-02 / US-JE-03): minimo 10 caracteres.
        var justificacion = request.Justificacion?.Trim() ?? string.Empty;
        if (justificacion.Length < 10)
        {
            throw new ErrorNegocioException(
                "JUSTIFICACION_REQUERIDA",
                "La justificación es obligatoria y debe tener al menos 10 caracteres.",
                422);
        }

        // La solicitud debe estar dirigida a este jefe (solo el destinatario puede decidir).
        var idPendiente = await ResolverEstadoSolicitudIdAsync(EstadoSolicitudAprobacionTipo.Pendiente, cancellationToken);

        var solicitud = await _db.SolicitudAprobacion
            .Where(s => s.SolPreIdPropuesta == id
                        && s.SolEstIdEstadoSolicitudAprobacion == idPendiente
                        && s.SolEstado
                        && s.SolIdDocumentoDestinatario == documento)
            .OrderByDescending(s => s.SolFechaSolicitud)
            .FirstOrDefaultAsync(cancellationToken);

        if (solicitud is null)
        {
            throw new ErrorNegocioException(
                "SOLICITUD_NO_ENCONTRADA",
                "No hay una solicitud de aprobación pendiente dirigida a usted para esta propuesta.",
                409);
        }

        var ahora = DateTime.UtcNow;

        _db.DecisionJefe.Add(new DecisionJefe
        {
            DecSolIdSolicitudAprobacion = solicitud.SolIdSolicitudAprobacion,
            DecPreIdPropuesta = propuesta.PreIdPropuesta,
            DecIdDocumentoJefe = documento,
            DecDecision = decision,
            DecJustificacion = justificacion,
            DecFechaDecision = ahora,
            DecUsuarioCreacion = documento,
            DecFechaCreacion = ahora,
            DecFechaInsercion = ahora
        });

        solicitud.SolEstIdEstadoSolicitudAprobacion = await ResolverEstadoSolicitudIdAsync(
            decision == DecisionJefeTipo.Aprobada
                ? EstadoSolicitudAprobacionTipo.Aprobada
                : EstadoSolicitudAprobacionTipo.Rechazada,
            cancellationToken);
        solicitud.SolUsuarioModificacion = documento;
        solicitud.SolFechaModificacion = ahora;

        propuesta.PreRequiereAprobacion = false;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(decision == DecisionJefeTipo.Aprobada
                ? TipoEventoPropuesta.Aprobacion
                : TipoEventoPropuesta.Rechazo, cancellationToken),
            EvtDescripcion = decision == DecisionJefeTipo.Aprobada
                ? "El jefe inmediato aprobó la propuesta."
                : "El jefe inmediato rechazó la propuesta.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task EliminarAsync(long id, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var documento = _currentUser.Documento;
        var ahora = DateTime.UtcNow;

        // El Gobierno de Datos prohíbe el borrado físico: se da de baja con estado = false.
        propuesta.PreEstado = false;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        await _db.SaveChangesAsync(cancellationToken);
    }

    // ---------------------------------------------------------------- Acciones masivas

    /// <summary>
    /// Aplica una acción a varias propuestas del backlog de una sola vez (US-CM-01/03/04).
    /// Devuelve el detalle de cada propuesta procesada para que la UI reporte incidencias.
    /// </summary>
    public async Task<List<ResultadoAccionMasiva>> AccionMasivaAsync(
        AccionMasivaRequest request,
        CancellationToken cancellationToken = default)
    {
        var accion = request.Accion?.Trim().ToLowerInvariant() ?? string.Empty;
        if (accion is not (AccionMasivaTipo.Estado or AccionMasivaTipo.Asignar or AccionMasivaTipo.Clasificar))
        {
            throw new ErrorNegocioException(
                "ACCION_INVALIDA",
                "La acción debe ser 'estado', 'asignar' o 'clasificar'.");
        }

        if (request.IdsPropuesta is null || request.IdsPropuesta.Count == 0)
        {
            throw new ErrorNegocioException("VALIDATION_ERROR", "Seleccione al menos una propuesta.");
        }

        var resultados = new List<ResultadoAccionMasiva>();

        foreach (var id in request.IdsPropuesta.Distinct())
        {
            try
            {
                switch (accion)
                {
                    case AccionMasivaTipo.Estado:
                        await CambiarEstadoAsync(id, new CambiarEstadoPropuestaRequest
                        {
                            Estado = request.Estado ?? string.Empty,
                            Motivo = request.Motivo
                        }, cancellationToken);
                        break;

                    case AccionMasivaTipo.Asignar:
                        await AsignarResponsableAsync(id, request.ResponsableId, cancellationToken);
                        break;

                    default:
                        await ClasificarAsync(id, request.Clasificacion ?? new ClasificarPropuestaRequest(), cancellationToken);
                        break;
                }

                resultados.Add(new ResultadoAccionMasiva { IdPropuesta = id, Exitosa = true });
            }
            catch (ErrorNegocioException error)
            {
                resultados.Add(new ResultadoAccionMasiva
                {
                    IdPropuesta = id,
                    Exitosa = false,
                    Mensaje = error.Message
                });
            }
        }

        return resultados;
    }

    // ---------------------------------------------------------------- Duplicados

    /// <summary>
    /// Asigna un grupo de duplicados a una propuesta (US-CM-06). Si el grupo ya tiene propuestas
    /// de otros autores, exige <c>confirmarAutoresDistintos = true</c>.
    /// </summary>
    public async Task AsignarDuplicadoAsync(long id, AsignarDuplicadoRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var grupo = await _db.GrupoDuplicado
            .FirstOrDefaultAsync(g => g.GruIdGrupoDuplicado == request.GrupoDuplicadoId, cancellationToken);

        if (grupo is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "El grupo de duplicados no existe.", 404);
        }

        if (!request.ConfirmarAutoresDistintos)
        {
            var otrosAutores = await _db.Propuesta
                .Where(p => p.PreEstado
                            && p.PreGruIdGrupoDuplicado == request.GrupoDuplicadoId
                            && p.PreIdPropuesta != id
                            && p.PreIdDocumentoCreador != propuesta.PreIdDocumentoCreador)
                .AnyAsync(cancellationToken);

            if (otrosAutores)
            {
                throw new ErrorNegocioException(
                    "AUTORES_DISTINTOS",
                    "El grupo de duplicados ya contiene propuestas de otros autores. Confirme explícitamente para continuar.",
                    409);
            }
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        propuesta.PreGruIdGrupoDuplicado = grupo.GruIdGrupoDuplicado;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTieIdTipoEvento = await ResolverTipoEventoIdAsync(TipoEventoPropuesta.Clasificacion, cancellationToken),
            EvtDescripcion = $"El Comité asignó la propuesta al grupo de duplicados \"{grupo.GruGrupoDuplicado}\".",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Grupos de duplicados con su tamaño y las horas reportadas vs. sin duplicar (R-DUP):
    /// dentro de un grupo solo la primera propuesta acumula horas.
    /// </summary>
    public async Task<List<GrupoDuplicadoResumen>> ObtenerDuplicadosAsync(
        CancellationToken cancellationToken = default)
    {
        var propuestas = await _db.Propuesta
            .Where(p => p.PreEstado && p.PreGruIdGrupoDuplicado.HasValue)
            .OrderBy(p => p.PreIdPropuesta)
            .Select(p => new
            {
                p.PreIdPropuesta,
                p.PreGruIdGrupoDuplicado,
                p.PreValorHorasMesTotal,
                p.PreValorHorasAnoTotal
            })
            .ToListAsync(cancellationToken);

        var grupos = await _db.GrupoDuplicado
            .Where(g => g.GruEstado)
            .OrderBy(g => g.GruGrupoDuplicado)
            .Select(g => new { g.GruIdGrupoDuplicado, g.GruGrupoDuplicado, g.GruLabel, g.GruDescripcionGrupoDuplicado })
            .ToListAsync(cancellationToken);

        var resumen = grupos
            .Select(grupo =>
            {
                var delGrupo = propuestas
                    .Where(p => p.PreGruIdGrupoDuplicado == grupo.GruIdGrupoDuplicado)
                    .ToList();

                var sinDuplicar = delGrupo.Count == 0 ? 0 : delGrupo[0].PreValorHorasMesTotal;

                return new GrupoDuplicadoResumen
                {
                    IdGrupoDuplicado = grupo.GruIdGrupoDuplicado,
                    Nombre = string.IsNullOrWhiteSpace(grupo.GruLabel) ? grupo.GruGrupoDuplicado : grupo.GruLabel,
                    Descripcion = grupo.GruDescripcionGrupoDuplicado,
                    CantidadPropuestas = delGrupo.Count,
                    HorasMesReportadas = delGrupo.Sum(p => p.PreValorHorasMesTotal),
                    HorasMesSinDuplicar = sinDuplicar,
                    HorasAnoReportadas = delGrupo.Sum(p => p.PreValorHorasAnoTotal),
                    IdsPropuesta = delGrupo.Select(p => p.PreIdPropuesta).ToList()
                };
            })
            .Where(r => r.CantidadPropuestas > 0)
            .ToList();

        return resumen;
    }

    // ---------------------------------------------------------------- CRUD de grupos de duplicados

    /// <summary>
    /// Lista los grupos de duplicados con la cantidad de propuestas agrupadas.
    /// Los grupos se crean desde la aplicación: no hay siembra previa.
    /// </summary>
    public async Task<List<GrupoDuplicadoResponse>> ObtenerGruposDuplicadoAsync(
        CancellationToken cancellationToken = default)
    {
        var grupos = await _db.GrupoDuplicado
            .Where(g => g.GruEstado)
            .OrderBy(g => g.GruGrupoDuplicado)
            .ToListAsync(cancellationToken);

        var conteo = await _db.Propuesta
            .Where(p => p.PreEstado && p.PreGruIdGrupoDuplicado.HasValue)
            .GroupBy(p => p.PreGruIdGrupoDuplicado!.Value)
            .Select(g => new { Id = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(g => g.Id, g => g.Cantidad, cancellationToken);

        return grupos.Select(grupo => new GrupoDuplicadoResponse
        {
            IdGrupoDuplicado = grupo.GruIdGrupoDuplicado,
            Codigo = grupo.GruGrupoDuplicado,
            Nombre = string.IsNullOrWhiteSpace(grupo.GruLabel) ? grupo.GruGrupoDuplicado : grupo.GruLabel,
            Descripcion = grupo.GruDescripcionGrupoDuplicado,
            CantidadPropuestas = conteo.TryGetValue(grupo.GruIdGrupoDuplicado, out var cantidad) ? cantidad : 0,
            FechaCreacion = grupo.GruFechaCreacion
        }).ToList();
    }

    /// <summary>Crea un grupo de duplicados (US-CM-06).</summary>
    public async Task<GrupoDuplicadoResponse> CrearGrupoDuplicadoAsync(
        GrupoDuplicadoRequest request,
        CancellationToken cancellationToken = default)
    {
        var documento = _currentUser.Documento;
        var ahora = DateTime.UtcNow;

        var codigo = await GenerarCodigoGrupoDuplicadoAsync(request.Codigo, cancellationToken);

        var grupo = new GrupoDuplicado
        {
            GruGrupoDuplicado = codigo,
            GruLabel = request.Nombre.Trim(),
            GruDescripcionGrupoDuplicado = request.Descripcion?.Trim(),
            GruUsuarioCreacion = documento,
            GruFechaCreacion = ahora,
            GruFechaInsercion = ahora
        };

        _db.GrupoDuplicado.Add(grupo);
        await _db.SaveChangesAsync(cancellationToken);

        return new GrupoDuplicadoResponse
        {
            IdGrupoDuplicado = grupo.GruIdGrupoDuplicado,
            Codigo = grupo.GruGrupoDuplicado,
            Nombre = grupo.GruLabel,
            Descripcion = grupo.GruDescripcionGrupoDuplicado,
            CantidadPropuestas = 0,
            FechaCreacion = grupo.GruFechaCreacion
        };
    }

    /// <summary>Edita el nombre o la descripción de un grupo de duplicados.</summary>
    public async Task<GrupoDuplicadoResponse> ActualizarGrupoDuplicadoAsync(
        long id,
        GrupoDuplicadoRequest request,
        CancellationToken cancellationToken = default)
    {
        var grupo = await _db.GrupoDuplicado.FirstOrDefaultAsync(g => g.GruIdGrupoDuplicado == id, cancellationToken);

        if (grupo is null || !grupo.GruEstado)
        {
            throw new ErrorNegocioException("NOT_FOUND", "El grupo de duplicados no existe.", 404);
        }

        var documento = _currentUser.Documento;
        var ahora = DateTime.UtcNow;

        grupo.GruLabel = request.Nombre.Trim();
        grupo.GruDescripcionGrupoDuplicado = request.Descripcion?.Trim();
        grupo.GruUsuarioModificacion = documento;
        grupo.GruFechaModificacion = ahora;

        await _db.SaveChangesAsync(cancellationToken);

        var cantidad = await _db.Propuesta.CountAsync(
            p => p.PreEstado && p.PreGruIdGrupoDuplicado == id,
            cancellationToken);

        return new GrupoDuplicadoResponse
        {
            IdGrupoDuplicado = grupo.GruIdGrupoDuplicado,
            Codigo = grupo.GruGrupoDuplicado,
            Nombre = grupo.GruLabel,
            Descripcion = grupo.GruDescripcionGrupoDuplicado,
            CantidadPropuestas = cantidad,
            FechaCreacion = grupo.GruFechaCreacion
        };
    }

    /// <summary>
    /// Da de baja un grupo de duplicados (borrado lógico: nunca se borra físicamente) y
    /// desasocia las propuestas que tenía agrupadas.
    /// </summary>
    public async Task EliminarGrupoDuplicadoAsync(long id, CancellationToken cancellationToken = default)
    {
        var grupo = await _db.GrupoDuplicado.FirstOrDefaultAsync(g => g.GruIdGrupoDuplicado == id, cancellationToken);

        if (grupo is null || !grupo.GruEstado)
        {
            throw new ErrorNegocioException("NOT_FOUND", "El grupo de duplicados no existe.", 404);
        }

        var documento = _currentUser.Documento;
        var ahora = DateTime.UtcNow;

        var propuestas = await _db.Propuesta
            .Where(p => p.PreEstado && p.PreGruIdGrupoDuplicado == id)
            .ToListAsync(cancellationToken);

        foreach (var propuesta in propuestas)
        {
            propuesta.PreGruIdGrupoDuplicado = null;
            propuesta.PreUsuarioModificacion = documento;
            propuesta.PreFechaModificacion = ahora;
        }

        grupo.GruEstado = false;
        grupo.GruUsuarioModificacion = documento;
        grupo.GruFechaModificacion = ahora;

        await _db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Devuelve el código del grupo: el indicado por el usuario o el siguiente correlativo
    /// (D01, D02, ...). Valida que el código no esté repetido.
    /// </summary>
    private async Task<string> GenerarCodigoGrupoDuplicadoAsync(string? codigo, CancellationToken cancellationToken)
    {
        var existente = await _db.GrupoDuplicado
            .Where(g => g.GruGrupoDuplicado == codigo)
            .Select(g => g.GruIdGrupoDuplicado)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(codigo))
        {
            if (existente != 0)
            {
                throw new ErrorNegocioException("GRUPO_DUPLICADO_EXISTE", "Ya existe un grupo con ese código.", 409);
            }

            return codigo.Trim().ToUpperInvariant();
        }

        var ultimo = await _db.GrupoDuplicado
            .OrderByDescending(g => g.GruGrupoDuplicado)
            .Select(g => g.GruGrupoDuplicado)
            .FirstOrDefaultAsync(cancellationToken);

        var correlativo = 1;
        if (!string.IsNullOrWhiteSpace(ultimo))
        {
            var partes = ultimo.Split('D', StringSplitOptions.RemoveEmptyEntries);
            if (partes.Length > 0 && int.TryParse(partes[^1], out var numero))
            {
                correlativo = numero + 1;
            }
        }

        return $"D{correlativo:00}";
    }

    // ---------------------------------------------------------------- Exportacion

    /// <summary>
    /// Exporta el backlog en CSV con el mismo corte de filtros del listado (US-CM-01).
    /// Limita a 10 000 filas para no agotar la memoria del servidor.
    /// </summary>
    public async Task<byte[]> ExportarXlsxAsync(
        FiltroPropuestas filtro,
        CancellationToken cancellationToken = default)
    {
        const int maximoFilas = 10_000;

        var query = await AplicarFiltrosAsync(
            _db.Propuesta.Where(p => p.PreEstado).AsNoTracking(),
            filtro,
            cancellationToken);

        var propuestas = await query
            .Include(p => p.PreCamCaminoSugerido)
            .Include(p => p.PreCamCaminoDecidido)
            .Include(p => p.PreSitTipoSituacion)
            .Include(p => p.PreFreFrecuencia)
            .Include(p => p.PreCriCriticidad)
            .Include(p => p.PreGruGrupoDuplicado)
            .Include(p => p.PreProProceso)
            .Include(p => p.PreOla)
            .Include(p => p.PrePerPersonaRol)
            .Include(p => p.PrePropuestaCategorias).ThenInclude(c => c.PreCatCategoria)
            .OrderByDescending(p => p.PreFechaCreacion)
            .Take(maximoFilas)
            .ToListAsync(cancellationToken);

        var filas = propuestas.Select(p => (IReadOnlyList<object?>)new object?[]
        {
            p.PreIdPropuesta,
            p.PreActividadProceso,
            p.PreNombreCreador,
            p.PreIdDocumentoCreador,
            p.PreSitTipoSituacion?.SitLabel,
            p.PreFreFrecuencia?.FreLabel,
            p.PreCantidadVeces,
            p.PreValorMinutosPorVez,
            p.PreCantidadPersonas,
            p.PreValorHorasMesTotal,
            p.PreValorHorasAnoTotal,
            p.PreCamCaminoSugerido?.CamLabel,
            p.PreCamCaminoDecidido?.CamLabel,
            p.PreProProceso?.ProLabel,
            p.PreCriCriticidad?.CriLabel,
            p.PreValorPuntajeCriticidad,
            p.PreGruGrupoDuplicado?.GruLabel,
            string.Join(" / ", p.PrePropuestaCategorias
                .Where(c => c.PreEstado && c.PreCatCategoria is not null)
                .Select(c => c.PreCatCategoria!.CatLabel)),
            Etiquetas.De(Etiquetas.EstadoPropuesta, p.PreEstadoPropuesta),
            p.PreRequiereAprobacion ? "Sí" : "No",
            p.PrePerPersonaRol?.PerNombrePersona,
            p.PreOla?.OlaOla,
            p.PreFechaCreacion
        });

        return ExportadorXlsx.Construir("Backlog", filas);
    }

    // ---------------------------------------------------------------- Analítica

    /// <summary>
    /// Analítica consolidada del alcance pedido: series para las gráficas de la analítica.
    /// Respeta los mismos filtros combinables del listado.
    /// </summary>
    public async Task<AnaliticaPropuestas> ObtenerAnaliticaAsync(
        FiltroPropuestas filtro,
        CancellationToken cancellationToken = default)
    {
        var query = await AplicarFiltrosAsync(
            _db.Propuesta.Where(p => p.PreEstado).AsNoTracking(),
            filtro,
            cancellationToken);

        var propuestas = await query
            .Select(p => new
            {
                p.PreIdPropuesta,
                p.PreEstadoPropuesta,
                p.PreActividadProceso,
                p.PreValorHorasMesTotal,
                p.PreValorHorasAnoTotal,
                p.PreCamIdCaminoSugerido,
                p.PreCamIdCaminoDecidido,
                p.PreCriIdCriticidad,
                p.PreProIdProceso,
                p.PreOlaIdOla,
                p.PreRequiereAprobacion,
                p.PreGruIdGrupoDuplicado,
                p.PrePerIdPersonaRol,
                p.PreIdDocumentoCreador,
                p.PreFechaCreacion
            })
            .ToListAsync(cancellationToken);

        // Etiquetas legibles de los catálogos: se resuelven en una sola consulta cada uno.
        var caminos = await _db.Camino
            .Where(c => c.CamEstado)
            .ToDictionaryAsync(c => c.CamIdCamino, c => EtiquetaDeCamino(c), cancellationToken);

        var criticidades = await _db.Criticidad
            .Where(c => c.CriEstado)
            .ToDictionaryAsync(c => c.CriIdCriticidad, c => EtiquetaDeCriticidad(c), cancellationToken);

        var procesos = await _db.Proceso
            .Where(p => p.ProEstado)
            .ToDictionaryAsync(p => p.ProIdProceso, p => EtiquetaDeProceso(p), cancellationToken);

        var olas = await _db.Ola
            .Where(o => o.OlaEstado)
            .ToDictionaryAsync(o => o.OlaIdOla, o => o.OlaOla, cancellationToken);

        // El área del autor vive en la fuente organizacional externa: se resuelve por documento.
        var areasPorDocumento = await ResolverAreasAsync(
            propuestas.Select(p => p.PreIdDocumentoCreador).Distinct().ToList(),
            cancellationToken);

        var porEstado = Agrupar(propuestas, p => p.PreEstadoPropuesta, p => 1m);
        var porCaminoSugerido = Agrupar(propuestas, p => EtiquetaDe(caminos, p.PreCamIdCaminoSugerido), p => 1m);
        var porCaminoDecidido = Agrupar(propuestas, p => EtiquetaDe(caminos, p.PreCamIdCaminoDecidido), p => 1m);
        var porProceso = Agrupar(propuestas, p => EtiquetaDe(procesos, p.PreProIdProceso), p => 1m);
        var porCriticidad = Agrupar(propuestas, p => EtiquetaDe(criticidades, p.PreCriIdCriticidad), p => 1m);
        var porOla = Agrupar(propuestas, p => EtiquetaDe(olas, p.PreOlaIdOla), p => 1m);
        var porArea = Agrupar(
            propuestas,
            p => areasPorDocumento.TryGetValue(p.PreIdDocumentoCreador, out var area) && !string.IsNullOrWhiteSpace(area)
                ? area
                : null,
            p => 1m);

        var horasPorProceso = Agrupar(propuestas, p => EtiquetaDe(procesos, p.PreProIdProceso), p => p.PreValorHorasMesTotal);
        var horasPorCamino = Agrupar(propuestas, p => EtiquetaDe(caminos, p.PreCamIdCaminoDecidido), p => p.PreValorHorasMesTotal);

        var topActividades = propuestas
            .GroupBy(p => p.PreActividadProceso)
            .Select(g => new SerieAnalitica { Etiqueta = g.Key, Valor = g.Count() })
            .OrderByDescending(item => item.Valor)
            .ThenBy(item => item.Etiqueta)
            .Take(10)
            .ToArray();

        var tendencia = propuestas
            .GroupBy(p => p.PreFechaCreacion.ToString("yyyy-MM"))
            .OrderBy(g => g.Key)
            .Select(g => new PuntoTendencia
            {
                Periodo = g.Key,
                Propuestas = g.Count(),
                HorasMes = g.Sum(p => p.PreValorHorasMesTotal)
            })
            .ToArray();

        var miembros = await _db.PersonaRol
            .Where(p => p.PerEstado && p.PerRol!.RolEstado && p.PerRol.RolRol == RolComite.MiembroComite)
            .OrderBy(p => p.PerNombrePersona)
            .Select(p => new { p.PerIdPersonaRol, p.PerNombrePersona })
            .ToListAsync(cancellationToken);

        var cargaPorResponsable = miembros
            .Select(miembro => new CargaResponsable
            {
                ResponsableId = miembro.PerIdPersonaRol,
                Responsable = miembro.PerNombrePersona,
                Propuestas = propuestas.Count(x => x.PrePerIdPersonaRol == miembro.PerIdPersonaRol),
                HorasMes = propuestas
                    .Where(x => x.PrePerIdPersonaRol == miembro.PerIdPersonaRol)
                    .Sum(x => x.PreValorHorasMesTotal)
            })
            .OrderByDescending(c => c.Propuestas)
            .ThenBy(c => c.Responsable)
            .ToList();

        // Ahorro estimado: las horas de las propuestas que están dentro de un grupo de duplicados
        // (solo la primera del grupo acumula horas, segun la regla R-DUP).
        var gruposDuplicado = await _db.GrupoDuplicado
            .Where(g => g.GruEstado && g.GruGrupoDuplicado != "Sin duplicado")
            .Select(g => g.GruIdGrupoDuplicado)
            .ToListAsync(cancellationToken);

        var duplicadas = propuestas
            .Where(p => p.PreGruIdGrupoDuplicado.HasValue && gruposDuplicado.Contains(p.PreGruIdGrupoDuplicado.Value))
            .ToList();

        var total = propuestas.Count;
        var horasMesTotal = propuestas.Sum(p => p.PreValorHorasMesTotal);

        return new AnaliticaPropuestas
        {
            Total = total,
            HorasMesTotal = horasMesTotal,
            HorasAnoTotal = propuestas.Sum(p => p.PreValorHorasAnoTotal),
            SinClasificar = propuestas.Count(p => p.PreCamIdCaminoDecidido == null),
            RequierenAprobacion = propuestas.Count(p => p.PreRequiereAprobacion),
            SinDuplicar = total - duplicadas.Count,
            ConDuplicado = duplicadas.Count,
            HorasMesSinDuplicar = horasMesTotal - duplicadas.Sum(p => p.PreValorHorasMesTotal),
            HorasMesAhorro = duplicadas.Sum(p => p.PreValorHorasMesTotal),
            PromedioHorasPropuesta = total == 0 ? 0 : Math.Round(horasMesTotal / total, 2),
            PorEstado = porEstado,
            PorCaminoSugerido = porCaminoSugerido,
            PorCaminoDecidido = porCaminoDecidido,
            PorProceso = porProceso,
            PorCriticidad = porCriticidad,
            PorOla = porOla,
            PorArea = porArea,
            HorasPorProceso = horasPorProceso,
            HorasPorCamino = horasPorCamino,
            TopActividades = topActividades,
            Tendencia = tendencia,
            CargaPorResponsable = cargaPorResponsable
        };
    }

    /// <summary>
    /// Arma una serie de la analítica: agrupa por una clave y suma un valor.
    /// Las claves vacías se descartan (no hay categoria que graficar).
    /// </summary>
    private static SerieAnalitica[] Agrupar<T>(
        IReadOnlyCollection<T> items,
        Func<T, string?> clave,
        Func<T, decimal> valor)
    {
        return items
            .GroupBy(item => clave(item) ?? string.Empty)
            .Where(grupo => !string.IsNullOrWhiteSpace(grupo.Key))
            .Select(grupo => new SerieAnalitica { Etiqueta = grupo.Key, Valor = grupo.Sum(valor) })
            .OrderByDescending(item => item.Valor)
            .ThenBy(item => item.Etiqueta)
            .ToArray();
    }

    /// <summary>Etiqueta legible de un catálogo por identificador (o null si no está). </summary>
    private static string? EtiquetaDe(IReadOnlyDictionary<long, string?> catalogo, long? id)
    {
        if (id is null || !catalogo.TryGetValue(id.Value, out var valor))
        {
            return null;
        }

        return valor;
    }

    private static string EtiquetaDeCamino(Camino camino) => camino.CamLabel ?? camino.CamCamino;

    private static string EtiquetaDeCriticidad(Criticidad criticidad) => criticidad.CriLabel ?? criticidad.CriCriticidad;

    private static string EtiquetaDeProceso(Proceso proceso) => proceso.ProLabel ?? proceso.ProProceso;

    /// <summary>
    /// Resuelve el área de cada documento contra la fuente organizacional externa.
    /// Devuelve un diccionario documento -> área (vacío si no se puede resolver).
    /// </summary>
    private async Task<Dictionary<string, string>> ResolverAreasAsync(
        IReadOnlyCollection<string> documentos,
        CancellationToken cancellationToken)
    {
        var resultado = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        if (documentos.Count == 0)
        {
            return resultado;
        }

        var identidades = await _identityService.ObtenerPersonasAsync(documentos.ToList(), cancellationToken);

        foreach (var identidad in identidades)
        {
            resultado[identidad.Documento] = identidad.Area ?? string.Empty;
        }

        return resultado;
    }

    // ---------------------------------------------------------------- Resumen
    /// <summary>
    /// Resumen estadístico del alcance pedido (tarjetas del backlog y de la analítica).
    /// Aplica los mismos filtros combinables del listado.
    /// </summary>
    public async Task<ResumenPropuestas> ObtenerResumenAsync(
        FiltroPropuestas filtro,
        CancellationToken cancellationToken = default)
    {
        var query = await AplicarFiltrosAsync(
            _db.Propuesta.Where(p => p.PreEstado).AsNoTracking(),
            filtro,
            cancellationToken);

        var proyectos = await query
            .Select(p => new
            {
                p.PreIdPropuesta,
                p.PreEstadoPropuesta,
                p.PreValorHorasMesTotal,
                p.PreValorHorasAnoTotal,
                p.PreRequiereAprobacion,
                p.PreCamIdCaminoDecidido,
                p.PreProIdProceso,
                p.PreGruIdGrupoDuplicado,
                p.PrePropuestaCategorias
            })
            .ToListAsync(cancellationToken);

        var porEstado = proyectos
            .GroupBy(p => p.PreEstadoPropuesta)
            .ToDictionary(g => g.Key, g => g.Count());

        var conMacroproyecto = proyectos.Count(p => p.PrePropuestaCategorias.Any(c => c.PreEstado
            && c.PreCatCategoria != null
            && c.PreCatCategoria.CatTicTipoCategoria!.TicTipoCategoria == "macroproyecto"));

        var gruposDuplicado = await _db.GrupoDuplicado
            .Where(g => g.GruEstado && g.GruGrupoDuplicado != "Sin duplicado")
            .Select(g => g.GruIdGrupoDuplicado)
            .ToListAsync(cancellationToken);

        var conDuplicado = proyectos.Count(p => p.PreGruIdGrupoDuplicado.HasValue
            && gruposDuplicado.Contains(p.PreGruIdGrupoDuplicado.Value));

        return new ResumenPropuestas
        {
            Total = proyectos.Count,
            PorEstado = porEstado,
            EtiquetasEstado = porEstado.Keys.ToDictionary(
                estado => estado,
                estado => Etiquetas.De(Etiquetas.EstadoPropuesta, estado)),
            HorasMesTotal = proyectos.Sum(p => p.PreValorHorasMesTotal),
            HorasAnoTotal = proyectos.Sum(p => p.PreValorHorasAnoTotal),
            RequierenAprobacion = proyectos.Count(p => p.PreRequiereAprobacion),
            SinClasificar = proyectos.Count(p => !p.PreCamIdCaminoDecidido.HasValue),
            ConProceso = proyectos.Count(p => p.PreProIdProceso.HasValue),
            ConDuplicado = conDuplicado,
            ConMacroproyecto = conMacroproyecto,
            PorcentajeMacroproyecto = proyectos.Count == 0
                ? 0
                : Math.Round(conMacroproyecto * 100m / proyectos.Count, 2)
        };
    }
}
