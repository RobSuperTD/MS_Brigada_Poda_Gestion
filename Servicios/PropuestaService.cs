using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Dtos.Propuestas;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>Excepción de negocio con código de error de la API.</summary>
public class ErrorNegocioException : Exception
{
    public ErrorNegocioException(string codigo, string mensaje, int statusCode = 400)
        : base(mensaje)
    {
        Codigo = codigo;
        StatusCode = statusCode;
    }

    public string Codigo { get; }
    public int StatusCode { get; }
}

/// <summary>Parámetros de consulta del listado de propuestas.</summary>
public class FiltroPropuestas
{
    public string Alcance { get; init; } = AlcancePropuesta.Mio;
    public string? Estado { get; init; }
    public string? CaminoDecidido { get; init; }
    public string? Criticidad { get; init; }
    public string? Area { get; init; }
    public bool? RequiereAprobacion { get; init; }
    public DateTime? Desde { get; init; }
    public DateTime? Hasta { get; init; }
    public string? Busqueda { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
}

/// <summary>
/// Casos de uso del flujo principal de propuestas: postular, listar, ver detalle con línea de
/// tiempo, clasificar, asignar acción, cambiar estado, solicitar aprobación y decidir.
/// </summary>
public class PropuestaService
{
    private readonly AppDbContext _db;
    private readonly CalculadoraHoras _calculadoraHoras;
    private readonly ResolutorOla _resolutorOla;
    private readonly IIdentityService _identityService;
    private readonly IOrganizacionService _organizacionService;
    private readonly ICurrentUser _currentUser;

    public PropuestaService(
        AppDbContext db,
        CalculadoraHoras calculadoraHoras,
        ResolutorOla resolutorOla,
        IIdentityService identityService,
        IOrganizacionService organizacionService,
        ICurrentUser currentUser)
    {
        _db = db;
        _calculadoraHoras = calculadoraHoras;
        _resolutorOla = resolutorOla;
        _identityService = identityService;
        _organizacionService = organizacionService;
        _currentUser = currentUser;
    }

    // ---------------------------------------------------------------- Crear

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
            PreEstadoPropuesta = request.Borrador ? EstadoPropuesta.Nueva : EstadoPropuesta.Nueva,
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
            EvtTipoEvento = TipoEventoPropuesta.Creacion,
            EvtDescripcion = request.Borrador
                ? "Borrador creado desde el formulario de poda."
                : "Propuesta creada desde el formulario de poda.",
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
            .Include(p => p.PreOla)
            .Include(p => p.PrePropuestaHerramientas).ThenInclude(h => h.PreHerHerramienta)
            .Include(p => p.PrePropuestaAfectaciones).ThenInclude(a => a.PreAfeAfectacion)
            .Include(p => p.PrePropuestaCategorias).ThenInclude(c => c.PreCatCategoria)
            .AsNoTracking();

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
                    return (Array.Empty<Propuesta>(), 0);
                }

                query = query.Where(p => documentos.Contains(p.PreIdDocumentoCreador));
                break;
            default:
                query = query.Where(p => p.PreIdDocumentoCreador == _currentUser.Documento);
                break;
        }

        if (!string.IsNullOrWhiteSpace(filtro.Estado))
        {
            query = query.Where(p => p.PreEstadoPropuesta == filtro.Estado);
        }

        if (!string.IsNullOrWhiteSpace(filtro.Busqueda))
        {
            var busqueda = filtro.Busqueda.Trim();
            query = query.Where(p => p.PreActividadProceso.Contains(busqueda)
                                     || p.PreQuePasa.Contains(busqueda));
        }

        if (filtro.RequiereAprobacion.HasValue)
        {
            query = query.Where(p => p.PreRequiereAprobacion == filtro.RequiereAprobacion);
        }

        if (filtro.Desde.HasValue)
        {
            query = query.Where(p => p.PreFechaCreacion >= filtro.Desde.Value);
        }

        if (filtro.Hasta.HasValue)
        {
            query = query.Where(p => p.PreFechaCreacion <= filtro.Hasta.Value);
        }

        var total = await query.CountAsync(cancellationToken);
        var page = filtro.Page <= 0 ? 1 : filtro.Page;
        var pageSize = filtro.PageSize is <= 0 or > 200 ? 25 : filtro.PageSize;

        var items = await query
            .OrderByDescending(p => p.PreFechaCreacion)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, total);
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
            .Include(p => p.PrePropuestaHerramientas).ThenInclude(h => h.PreHerHerramienta)
            .Include(p => p.PrePropuestaAfectaciones).ThenInclude(a => a.PreAfeAfectacion)
            .Include(p => p.PrePropuestaCategorias).ThenInclude(c => c.PreCatCategoria)
            .FirstOrDefaultAsync(p => p.PreIdPropuesta == id && p.PreEstado, cancellationToken);
    }

    public async Task<List<EventoPropuesta>> ObtenerEventosAsync(long id, bool incluirPrivados, CancellationToken cancellationToken = default)
    {
        var query = _db.EventoPropuesta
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
            EvtTipoEvento = TipoEventoPropuesta.EdicionColaborador,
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
        }

        if (request.PuntajeCriticidad.HasValue)
        {
            propuesta.PreValorPuntajeCriticidad = request.PuntajeCriticidad;
        }

        if (request.GrupoDuplicadoId.HasValue)
        {
            var grupo = await _db.GrupoDuplicado.FirstOrDefaultAsync(g => g.GruIdGrupoDuplicado == request.GrupoDuplicadoId, cancellationToken);
            propuesta.PreGruIdGrupoDuplicado = grupo?.GruIdGrupoDuplicado;
        }

        if (request.Responsable is not null)
        {
            propuesta.PreResponsable = request.Responsable;
        }

        if (request.AnalisisInformacion is not null)
        {
            propuesta.PreAnalisisInformacion = request.AnalisisInformacion;
        }

        if (request.MacroproyectoId.HasValue || request.ProyectoOrganizacionalId.HasValue)
        {
            var actuales = await _db.PropuestaCategoria
                .Where(c => c.PrePreIdPropuesta == propuesta.PreIdPropuesta && c.PreEstado)
                .ToListAsync(cancellationToken);

            foreach (var actual in actuales)
            {
                var tipo = await _db.Categoria
                    .Where(c => c.CatIdCategoria == actual.PreCatIdCategoria)
                    .Select(c => c.CatTipoCategoria)
                    .FirstOrDefaultAsync(cancellationToken);

                if ((tipo == "macroproyecto" && request.MacroproyectoId.HasValue)
                    || (tipo == "proyecto_organizacional" && request.ProyectoOrganizacionalId.HasValue))
                {
                    actual.PreEstado = false;
                }
            }

            if (request.MacroproyectoId.HasValue)
            {
                await AgregarCategoriaAsync(propuesta.PreIdPropuesta, request.MacroproyectoId.Value, documento, ahora, cancellationToken);
            }

            if (request.ProyectoOrganizacionalId.HasValue)
            {
                await AgregarCategoriaAsync(propuesta.PreIdPropuesta, request.ProyectoOrganizacionalId.Value, documento, ahora, cancellationToken);
            }
        }

        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTipoEvento = TipoEventoPropuesta.Clasificacion,
            EvtDescripcion = "El Comité clasificó la propuesta.",
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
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

    public async Task AsignarAccionAsync(long id, AccionPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        propuesta.PreAccionATomar = request.Accion.Trim();
        if (!string.IsNullOrWhiteSpace(request.Responsable))
        {
            propuesta.PreResponsable = request.Responsable;
        }

        if (!string.IsNullOrWhiteSpace(propuesta.PreAccionATomar))
        {
            propuesta.PreEstadoPropuesta = EstadoPropuesta.EnProgreso;
        }

        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTipoEvento = TipoEventoPropuesta.AccionAsignada,
            EvtDescripcion = "El Comité asignó una acción a tomar.",
            EvtAccionATomar = propuesta.PreAccionATomar,
            EvtEstadoResultante = propuesta.PreEstadoPropuesta,
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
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
            EvtTipoEvento = estado == EstadoPropuesta.Ejecutada
                ? TipoEventoPropuesta.Ejecucion
                : TipoEventoPropuesta.CambioEstado,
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
            EvtTipoEvento = TipoEventoPropuesta.Comentario,
            EvtDescripcion = request.Comentario.Trim(),
            EvtIdDocumentoActor = documento,
            EvtUsuarioCreacion = documento,
            EvtFechaCreacion = ahora,
            EvtFechaInsercion = ahora
        });

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task SolicitarAprobacionAsync(long id, SolicitarAprobacionRequest request, CancellationToken cancellationToken = default)
    {
        var propuesta = await ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var ahora = DateTime.UtcNow;
        var documento = _currentUser.Documento;

        var jefe = await _organizacionService.ResolverJefeInmediatoAsync(propuesta.PreIdDocumentoCreador, cancellationToken);
        if (string.IsNullOrWhiteSpace(jefe))
        {
            throw new ErrorNegocioException(
                "JEFE_NO_ENCONTRADO",
                "El autor de la propuesta no tiene jefe inmediato registrado en la fuente organizacional.",
                409);
        }

        var solicitud = new SolicitudAprobacion
        {
            SolPreIdPropuesta = propuesta.PreIdPropuesta,
            SolIdDocumentoSolicitante = documento,
            SolIdDocumentoDestinatario = jefe,
            SolComentario = request.Comentario,
            SolFechaSolicitud = ahora,
            SolEstadoSolicitud = EstadoSolicitudAprobacion.Pendiente,
            SolUsuarioCreacion = documento,
            SolFechaCreacion = ahora,
            SolFechaInsercion = ahora
        };

        _db.SolicitudAprobacion.Add(solicitud);

        propuesta.PreRequiereAprobacion = true;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTipoEvento = TipoEventoPropuesta.SolicitudAprobacion,
            EvtDescripcion = "El Comité solicitó la aprobación del jefe inmediato.",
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

        var solicitud = await _db.SolicitudAprobacion
            .Where(s => s.SolPreIdPropuesta == id
                        && s.SolEstadoSolicitud == EstadoSolicitudAprobacion.Pendiente
                        && s.SolEstado)
            .OrderByDescending(s => s.SolFechaSolicitud)
            .FirstOrDefaultAsync(cancellationToken);

        if (solicitud is null)
        {
            throw new ErrorNegocioException(
                "SOLICITUD_NO_ENCONTRADA",
                "No hay una solicitud de aprobación pendiente para esta propuesta.",
                409);
        }

        var ahora = DateTime.UtcNow;

        _db.DecisionJefe.Add(new DecisionJefe
        {
            DecSolIdSolicitudAprobacion = solicitud.SolIdSolicitudAprobacion,
            DecPreIdPropuesta = propuesta.PreIdPropuesta,
            DecIdDocumentoJefe = documento,
            DecDecision = decision,
            DecJustificacion = request.Justificacion.Trim(),
            DecFechaDecision = ahora,
            DecUsuarioCreacion = documento,
            DecFechaCreacion = ahora,
            DecFechaInsercion = ahora
        });

        solicitud.SolEstadoSolicitud = decision == DecisionJefeTipo.Aprobada
            ? EstadoSolicitudAprobacion.Aprobada
            : EstadoSolicitudAprobacion.Rechazada;
        solicitud.SolUsuarioModificacion = documento;
        solicitud.SolFechaModificacion = ahora;

        propuesta.PreRequiereAprobacion = false;
        propuesta.PreUsuarioModificacion = documento;
        propuesta.PreFechaModificacion = ahora;

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPreIdPropuesta = propuesta.PreIdPropuesta,
            EvtTipoEvento = decision == DecisionJefeTipo.Aprobada
                ? TipoEventoPropuesta.Aprobacion
                : TipoEventoPropuesta.Rechazo,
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
}
