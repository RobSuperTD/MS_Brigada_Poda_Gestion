using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Dtos.Comunes;
using BrigadaDePoda.Api.Dtos.Propuestas;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PropuestasController : ControllerBase
{
    private readonly PropuestaService _propuestaService;
    private readonly ICurrentUser _currentUser;
    private readonly IIdentityService _identityService;
    private readonly IOrganizacionService _organizacionService;

    public PropuestasController(
        PropuestaService propuestaService,
        ICurrentUser currentUser,
        IIdentityService identityService,
        IOrganizacionService organizacionService)
    {
        _propuestaService = propuestaService;
        _currentUser = currentUser;
        _identityService = identityService;
        _organizacionService = organizacionService;
    }

    /// <summary>Lista propuestas según el alcance del usuario: mio, equipo (anónimo) o backlog.</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<RespuestaPaginada<object>>> Listar(
        [FromQuery] string alcance = AlcancePropuesta.Mio,
        [FromQuery] string? estado = null,
        [FromQuery] string? busqueda = null,
        [FromQuery] bool? requiereAprobacion = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 25,
        CancellationToken cancellationToken = default)
    {
        var filtro = new FiltroPropuestas
        {
            Alcance = alcance?.Trim().ToLowerInvariant() ?? AlcancePropuesta.Mio,
            Estado = estado,
            Busqueda = busqueda,
            RequiereAprobacion = requiereAprobacion,
            Desde = desde,
            Hasta = hasta,
            Page = page,
            PageSize = pageSize
        };

        if (filtro.Alcance is not (AlcancePropuesta.Mio or AlcancePropuesta.Equipo or AlcancePropuesta.Backlog))
        {
            throw new ErrorNegocioException("ALCANCE_INVALIDO", "El alcance debe ser 'mio', 'equipo' o 'backlog'.");
        }

        var (items, total) = await _propuestaService.ListarAsync(filtro, cancellationToken);

        var pageNormalizada = page <= 0 ? 1 : page;
        var pageSizeNormalizado = pageSize is <= 0 or > 200 ? 25 : pageSize;

        var respuesta = new RespuestaPaginada<object>
        {
            Total = total,
            Page = pageNormalizada,
            PageSize = pageSizeNormalizado,
            Items = items.Select(p => filtro.Alcance == AlcancePropuesta.Equipo
                    ? (object)MapearParaJefe(p)
                    : Mapear(p)).ToList()
        };

        return Ok(respuesta);
    }

    /// <summary>Detalle de una propuesta con su línea de tiempo y decisiones del jefe.</summary>
    [HttpGet("{id}")]
    [Authorize]
    public async Task<ActionResult<object>> Obtener(long id, CancellationToken cancellationToken = default)
    {
        var propuesta = await _propuestaService.ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var esAutor = propuesta.PreIdDocumentoCreador == _currentUser.Documento;
        var alcance = await DeterminarAlcanceAsync(propuesta.PreIdDocumentoCreador, cancellationToken);

        if (!esAutor && alcance == AlcancePropuesta.Mio)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var incluirPrivados = alcance != AlcancePropuesta.Equipo;
        var eventos = await _propuestaService.ObtenerEventosAsync(id, incluirPrivados, cancellationToken);
        var decisiones = await _propuestaService.ObtenerDecisionesAsync(id, cancellationToken);

        if (alcance == AlcancePropuesta.Equipo)
        {
            return Ok(new
            {
                propuesta = MapearParaJefe(propuesta),
                lineaTiempo = eventos.Select(MapearEvento),
                decisiones = decisiones.Select(d => new
                {
                    idDecision = d.DecIdDecisionJefe,
                    decision = d.DecDecision,
                    justificacion = d.DecJustificacion,
                    fechaDecision = d.DecFechaDecision
                })
            });
        }

        return Ok(new
        {
            propuesta = Mapear(propuesta),
            lineaTiempo = eventos.Select(MapearEvento),
            decisiones = decisiones.Select(d => new
            {
                idDecision = d.DecIdDecisionJefe,
                decision = d.DecDecision,
                justificacion = d.DecJustificacion,
                fechaDecision = d.DecFechaDecision
            })
        });
    }

    /// <summary>Crea una propuesta desde el formulario de poda.</summary>
    [HttpPost]
    [Authorize(Policy = Seguridad.Permisos.PropuestaCrear)]
    public async Task<ActionResult<object>> Crear(
        [FromBody] CrearPropuestaRequest request,
        CancellationToken cancellationToken = default)
    {
        var (id, olaId) = await _propuestaService.CrearAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id }, new { idPropuesta = id, olaId });
    }

    /// <summary>Complementa la propuesta (autor) o la edita (Comité).</summary>
    [HttpPatch("{id}")]
    [Authorize]
    public async Task<IActionResult> Editar(long id, [FromBody] EditarPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.EditarAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Línea de tiempo de la propuesta.</summary>
    [HttpGet("{id}/eventos")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<EventoPropuestaResponse>>> Eventos(long id, CancellationToken cancellationToken = default)
    {
        var propuesta = await _propuestaService.ObtenerAsync(id, cancellationToken);
        if (propuesta is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var alcance = await DeterminarAlcanceAsync(propuesta.PreIdDocumentoCreador, cancellationToken);
        var esAutor = propuesta.PreIdDocumentoCreador == _currentUser.Documento;
        if (!esAutor && alcance == AlcancePropuesta.Mio)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        }

        var eventos = await _propuestaService.ObtenerEventosAsync(id, alcance != AlcancePropuesta.Equipo, cancellationToken);
        return Ok(eventos.Select(MapearEvento));
    }

    /// <summary>Agrega un comentario a la propuesta.</summary>
    [HttpPost("{id}/comentarios")]
    [Authorize]
    public async Task<IActionResult> Comentar(long id, [FromBody] ComentarioPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.ComentarAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Clasificación del Comité (proceso, camino, criticidad, categorías).</summary>
    [HttpPatch("{id}/clasificacion")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> Clasificar(long id, [FromBody] ClasificarPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.ClasificarAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Asigna la acción a tomar (la propuesta queda en progreso).</summary>
    [HttpPost("{id}/acciones")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> AsignarAccion(long id, [FromBody] AccionPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.AsignarAccionAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Cambia el estado de la propuesta.</summary>
    [HttpPatch("{id}/estado")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> CambiarEstado(long id, [FromBody] CambiarEstadoPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.CambiarEstadoAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Solicita la aprobación del jefe inmediato del autor.</summary>
    [HttpPost("{id}/solicitud-aprobacion")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> SolicitarAprobacion(long id, [FromBody] SolicitarAprobacionRequest? request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.SolicitarAprobacionAsync(id, request ?? new SolicitarAprobacionRequest(), cancellationToken);
        return NoContent();
    }

    /// <summary>Decisión del jefe inmediato: aprobar o rechazar con justificación obligatoria.</summary>
    [HttpPost("{id}/decision")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaAprobar)]
    public async Task<IActionResult> Decidir(long id, [FromBody] DecisionJefeRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.DecidirAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Borrado lógico de la propuesta (el Gobierno de Datos prohíbe el borrado físico).</summary>
    [HttpDelete("{id}")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> Eliminar(long id, CancellationToken cancellationToken = default)
    {
        await _propuestaService.EliminarAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Determina el alcance con el que el usuario puede ver la propuesta:
    /// mio (autor), backlog (Comité) o equipo (jefe inmediato, respuesta anonimizada).
    /// </summary>
    private async Task<string> DeterminarAlcanceAsync(string documentoCreador, CancellationToken cancellationToken)
    {
        if (documentoCreador == _currentUser.Documento)
        {
            return AlcancePropuesta.Mio;
        }

        var esComite = await _identityService.EsMiembroComiteAsync(_currentUser.Documento);
        if (esComite)
        {
            return AlcancePropuesta.Backlog;
        }

        var colaboradores = await _organizacionService.ObtenerDocumentosColaboradoresAsync(_currentUser.Documento, cancellationToken);
        return colaboradores.Contains(documentoCreador, StringComparer.OrdinalIgnoreCase)
            ? AlcancePropuesta.Equipo
            : AlcancePropuesta.Mio;
    }

    public static PropuestaResponse Mapear(Domain.Entidades.Propuesta p) => new()
    {
        IdPropuesta = p.PreIdPropuesta,
        IdDocumentoCreador = p.PreIdDocumentoCreador,
        NombreCreador = p.PreNombreCreador,
        ActividadProceso = p.PreActividadProceso,
        TipoSituacion = p.PreSitTipoSituacion?.SitTipoSituacion,
        QuePasa = p.PreQuePasa,
        Frecuencia = p.PreFreFrecuencia?.FreFrecuencia,
        Veces = p.PreCantidadVeces,
        MinutosPorVez = p.PreValorMinutosPorVez,
        EventosAlMes = p.PreCantidadEventosAlMes,
        Personas = p.PreCantidadPersonas,
        FactorMensual = p.PreValorFactorMensual,
        HorasMesTotal = p.PreValorHorasMesTotal,
        HorasAnoTotal = p.PreValorHorasAnoTotal,
        Control = p.PreConControl?.ConControl,
        OtrasAreasInvolucradas = p.PreOtrasAreasInvolucradas,
        CaminoSugerido = p.PreCamCaminoSugerido?.CamCamino,
        CaminoDecidido = p.PreCamCaminoDecidido?.CamCamino,
        Proceso = p.PreProProceso?.ProProceso,
        TipoProceso = p.PreTipoProceso,
        Criticidad = p.PreCriCriticidad?.CriCriticidad,
        PuntajeCriticidad = p.PreValorPuntajeCriticidad,
        GrupoDuplicado = p.PreGruGrupoDuplicado?.GruGrupoDuplicado,
        IdeaMejora = p.PreIdeaMejora,
        AnalisisInformacion = p.PreAnalisisInformacion,
        Responsable = p.PreResponsable,
        AccionATomar = p.PreAccionATomar,
        EstadoPropuesta = p.PreEstadoPropuesta,
        OlaId = p.PreOlaIdOla,
        OlaNombre = p.PreOla?.OlaOla,
        RequiereAprobacion = p.PreRequiereAprobacion,
        DatosIncompletos = p.PreDatosIncompletos,
        FechaCreacion = p.PreFechaCreacion,
        FechaModificacion = p.PreFechaModificacion,
        Herramientas = p.PrePropuestaHerramientas.Where(h => h.PreEstado && h.PreHerHerramienta is not null)
            .Select(h => h.PreHerHerramienta!.HerHerramienta).ToList(),
        Afectaciones = p.PrePropuestaAfectaciones.Where(a => a.PreEstado && a.PreAfeAfectacion is not null)
            .Select(a => a.PreAfeAfectacion!.AfeAfectacion).ToList(),
        Categorias = p.PrePropuestaCategorias.Where(c => c.PreEstado && c.PreCatCategoria is not null)
            .Select(c => c.PreCatCategoria!.CatCategoria).ToList()
    };

    public static PropuestaJefeResponse MapearParaJefe(Domain.Entidades.Propuesta p) => new()
    {
        IdPropuesta = p.PreIdPropuesta,
        ActividadProceso = p.PreActividadProceso,
        TipoSituacion = p.PreSitTipoSituacion?.SitTipoSituacion,
        QuePasa = p.PreQuePasa,
        Frecuencia = p.PreFreFrecuencia?.FreFrecuencia,
        Veces = p.PreCantidadVeces,
        MinutosPorVez = p.PreValorMinutosPorVez,
        Personas = p.PreCantidadPersonas,
        HorasMesTotal = p.PreValorHorasMesTotal,
        HorasAnoTotal = p.PreValorHorasAnoTotal,
        Control = p.PreConControl?.ConControl,
        CaminoSugerido = p.PreCamCaminoSugerido?.CamCamino,
        CaminoDecidido = p.PreCamCaminoDecidido?.CamCamino,
        Proceso = p.PreProProceso?.ProProceso,
        Criticidad = p.PreCriCriticidad?.CriCriticidad,
        IdeaMejora = p.PreIdeaMejora,
        AccionATomar = p.PreAccionATomar,
        EstadoPropuesta = p.PreEstadoPropuesta,
        RequiereAprobacion = p.PreRequiereAprobacion,
        FechaCreacion = p.PreFechaCreacion,
        Herramientas = p.PrePropuestaHerramientas.Where(h => h.PreEstado && h.PreHerHerramienta is not null)
            .Select(h => h.PreHerHerramienta!.HerHerramienta).ToList(),
        Afectaciones = p.PrePropuestaAfectaciones.Where(a => a.PreEstado && a.PreAfeAfectacion is not null)
            .Select(a => a.PreAfeAfectacion!.AfeAfectacion).ToList()
    };

    private static EventoPropuestaResponse MapearEvento(Domain.Entidades.EventoPropuesta e) => new()
    {
        IdEvento = e.EvtIdEvento,
        TipoEvento = e.EvtTipoEvento,
        Descripcion = e.EvtDescripcion,
        AccionATomar = e.EvtAccionATomar,
        EstadoResultante = e.EvtEstadoResultante,
        Actor = e.EvtIdDocumentoActor,
        Fecha = e.EvtFechaCreacion
    };
}
