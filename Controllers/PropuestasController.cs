using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Funcionalidades;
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
    private readonly IFuncionalidades _funcionalidades;

    public PropuestasController(
        PropuestaService propuestaService,
        ICurrentUser currentUser,
        IIdentityService identityService,
        IOrganizacionService organizacionService,
        IFuncionalidades funcionalidades)
    {
        _funcionalidades = funcionalidades;
        _propuestaService = propuestaService;
        _currentUser = currentUser;
        _identityService = identityService;
        _organizacionService = organizacionService;
    }

    /// <summary>Lista propuestas según el alcance del usuario: mio, equipo (anónimo) o backlog.</summary>
    [HttpGet]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda)]
    [Authorize]
    public async Task<ActionResult<RespuestaPaginada<object>>> Listar(
        [FromQuery] string alcance = AlcancePropuesta.Mio,
        [FromQuery] string[]? estado = null,
        [FromQuery] string? busqueda = null,
        [FromQuery] string[]? caminoDecidido = null,
        [FromQuery] string[]? caminoSugerido = null,
        [FromQuery] string? criticidad = null,
        [FromQuery] string[]? proceso = null,
        [FromQuery] string? area = null,
        [FromQuery] string? subarea = null,
        [FromQuery] long[]? grupoDuplicadoId = null,
        [FromQuery] string[]? responsable = null,
        [FromQuery] bool? soloMiResponsable = null,
        [FromQuery] long[]? olaId = null,
        [FromQuery] bool? requiereAprobacion = null,
        [FromQuery] decimal? horasMesMin = null,
        [FromQuery] decimal? horasMesMax = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        [FromQuery] string? orden = null,
        [FromQuery] string? direccion = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 15,
        CancellationToken cancellationToken = default)
    {
        // Los alcances heredados dependen de su funcionalidad (R-DESH).
        if (string.Equals(alcance, AlcancePropuesta.Equipo, StringComparison.OrdinalIgnoreCase))
        {
            _funcionalidades.Exigir(Funcionalidad.AprobacionJefe);
        }
        else if (string.Equals(alcance, AlcancePropuesta.Mio, StringComparison.OrdinalIgnoreCase))
        {
            _funcionalidades.Exigir(Funcionalidad.MisPropuestas);
        }

        var filtro = ConstruirFiltro(
            alcance,
            estado,
            busqueda,
            caminoDecidido,
            caminoSugerido,
            criticidad,
            proceso,
            area,
            subarea,
            grupoDuplicadoId,
            responsable,
            soloMiResponsable,
            olaId,
            requiereAprobacion,
            horasMesMin,
            horasMesMax,
            desde,
            hasta,
            orden,
            direccion,
            page,
            pageSize);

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

    /// <summary>
    /// Resumen estadístico del alcance: alimenta las tarjetas de los backlogs y la analítica.
    /// Respeta los mismos filtros combinables del listado.
    /// </summary>
    [HttpGet("resumen")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda)]
    [Authorize]
    public async Task<ActionResult<ResumenPropuestas>> Resumen(
        [FromQuery] string alcance = AlcancePropuesta.Mio,
        [FromQuery] string[]? estado = null,
        [FromQuery] string? busqueda = null,
        [FromQuery] string[]? caminoDecidido = null,
        [FromQuery] string[]? caminoSugerido = null,
        [FromQuery] string? criticidad = null,
        [FromQuery] string[]? proceso = null,
        [FromQuery] string? area = null,
        [FromQuery] string? subarea = null,
        [FromQuery] long[]? grupoDuplicadoId = null,
        [FromQuery] string[]? responsable = null,
        [FromQuery] bool? soloMiResponsable = null,
        [FromQuery] long[]? olaId = null,
        [FromQuery] bool? requiereAprobacion = null,
        [FromQuery] decimal? horasMesMin = null,
        [FromQuery] decimal? horasMesMax = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        CancellationToken cancellationToken = default)
    {
        var filtro = ConstruirFiltro(
            alcance,
            estado,
            busqueda,
            caminoDecidido,
            caminoSugerido,
            criticidad,
            proceso,
            area,
            subarea,
            grupoDuplicadoId,
            responsable,
            soloMiResponsable,
            olaId,
            requiereAprobacion,
            horasMesMin,
            horasMesMax,
            desde,
            hasta,
            null,
            null,
            1,
            1);

        return Ok(await _propuestaService.ObtenerResumenAsync(filtro, cancellationToken));
    }

    /// <summary>
    /// Analítica consolidada del alcance: series para las gráficas de la página de analítica.
    /// Respeta los mismos filtros combinables del listado.
    /// </summary>
    [HttpGet("analitica")]
    [Authorize]
    public async Task<ActionResult<AnaliticaPropuestas>> Analitica(
        [FromQuery] string alcance = AlcancePropuesta.Mio,
        [FromQuery] string[]? estado = null,
        [FromQuery] string? busqueda = null,
        [FromQuery] string[]? caminoDecidido = null,
        [FromQuery] string[]? caminoSugerido = null,
        [FromQuery] string? criticidad = null,
        [FromQuery] string[]? proceso = null,
        [FromQuery] string? area = null,
        [FromQuery] string? subarea = null,
        [FromQuery] long[]? grupoDuplicadoId = null,
        [FromQuery] string[]? responsable = null,
        [FromQuery] bool? soloMiResponsable = null,
        [FromQuery] long[]? olaId = null,
        [FromQuery] bool? requiereAprobacion = null,
        [FromQuery] decimal? horasMesMin = null,
        [FromQuery] decimal? horasMesMax = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        CancellationToken cancellationToken = default)
    {
        var filtro = ConstruirFiltro(
            alcance,
            estado,
            busqueda,
            caminoDecidido,
            caminoSugerido,
            criticidad,
            proceso,
            area,
            subarea,
            grupoDuplicadoId,
            responsable,
            soloMiResponsable,
            olaId,
            requiereAprobacion,
            horasMesMin,
            horasMesMax,
            desde,
            hasta,
            null,
            null,
            1,
            1);

        return Ok(await _propuestaService.ObtenerAnaliticaAsync(filtro, cancellationToken));
    }

    /// <summary>
    /// Exporta el backlog en un libro de Excel (.xlsx) con el mismo corte de filtros del
    /// listado (US-CM-01).
    /// </summary>
    [HttpGet("exportar")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> Exportar(
        [FromQuery] string alcance = AlcancePropuesta.Backlog,
        [FromQuery] string[]? estado = null,
        [FromQuery] string? busqueda = null,
        [FromQuery] string[]? caminoDecidido = null,
        [FromQuery] string[]? caminoSugerido = null,
        [FromQuery] string? criticidad = null,
        [FromQuery] string[]? proceso = null,
        [FromQuery] string? area = null,
        [FromQuery] string? subarea = null,
        [FromQuery] long[]? grupoDuplicadoId = null,
        [FromQuery] string[]? responsable = null,
        [FromQuery] bool? soloMiResponsable = null,
        [FromQuery] long[]? olaId = null,
        [FromQuery] bool? requiereAprobacion = null,
        [FromQuery] decimal? horasMesMin = null,
        [FromQuery] decimal? horasMesMax = null,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        CancellationToken cancellationToken = default)
    {
        var filtro = ConstruirFiltro(
            alcance,
            estado,
            busqueda,
            caminoDecidido,
            caminoSugerido,
            criticidad,
            proceso,
            area,
            subarea,
            grupoDuplicadoId,
            responsable,
            soloMiResponsable,
            olaId,
            requiereAprobacion,
            horasMesMin,
            horasMesMax,
            desde,
            hasta,
            null,
            null,
            1,
            1);

        var libro = await _propuestaService.ExportarXlsxAsync(filtro, cancellationToken);

        return File(libro, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"backlog-propuestas-{DateTime.UtcNow:yyyyMMdd}.xlsx");
    }

    /// <summary>
    /// Grupos de duplicados con su tamaño y las horas reportadas vs. sin duplicar (US-CM-06).
    /// </summary>
    [HttpGet("duplicados")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<ActionResult<IEnumerable<GrupoDuplicadoResumen>>> Duplicados(
        CancellationToken cancellationToken = default)
        => Ok(await _propuestaService.ObtenerDuplicadosAsync(cancellationToken));

    /// <summary>Asigna una propuesta a un grupo de duplicados.</summary>
    [HttpPatch("{id}/duplicado")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> AsignarDuplicado(
        long id,
        [FromBody] AsignarDuplicadoRequest request,
        CancellationToken cancellationToken = default)
    {
        await _propuestaService.AsignarDuplicadoAsync(id, request, cancellationToken);
        return NoContent();
    }

    // ---------------------------------------------------------------- Grupos de duplicados (CRUD)

    /// <summary>Lista los grupos de duplicados con la cantidad de propuestas agrupadas.</summary>
    [HttpGet("grupos-duplicados")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<ActionResult<IEnumerable<GrupoDuplicadoResponse>>> GruposDuplicados(
        CancellationToken cancellationToken = default)
        => Ok(await _propuestaService.ObtenerGruposDuplicadoAsync(cancellationToken));

    /// <summary>Crea un grupo de duplicados.</summary>
    [HttpPost("grupos-duplicados")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<ActionResult<GrupoDuplicadoResponse>> CrearGrupoDuplicado(
        [FromBody] GrupoDuplicadoRequest request,
        CancellationToken cancellationToken = default)
    {
        var grupo = await _propuestaService.CrearGrupoDuplicadoAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GruposDuplicados), new { id = grupo.IdGrupoDuplicado }, grupo);
    }

    /// <summary>Edita un grupo de duplicados.</summary>
    [HttpPatch("grupos-duplicados/{id}")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<ActionResult<GrupoDuplicadoResponse>> ActualizarGrupoDuplicado(
        long id,
        [FromBody] GrupoDuplicadoRequest request,
        CancellationToken cancellationToken = default)
        => Ok(await _propuestaService.ActualizarGrupoDuplicadoAsync(id, request, cancellationToken));

    /// <summary>Da de baja un grupo de duplicados (borrado lógico).</summary>
    [HttpDelete("grupos-duplicados/{id}")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> EliminarGrupoDuplicado(long id, CancellationToken cancellationToken = default)
    {
        await _propuestaService.EliminarGrupoDuplicadoAsync(id, cancellationToken);
        return NoContent();
    }

    /// <summary>Aplica una acción en bloque a varias propuestas del backlog.</summary>
    [HttpPost("acciones-masivas")]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<ActionResult<IEnumerable<ResultadoAccionMasiva>>> AccionesMasivas(
        [FromBody] AccionMasivaRequest request,
        CancellationToken cancellationToken = default)
    {
        // Cambiar el estado en bloque y fijar el camino decidido en bloque son funcionalidades apagables.
        if (string.Equals(request.Accion, AccionMasivaTipo.Estado, StringComparison.OrdinalIgnoreCase))
        {
            _funcionalidades.Exigir(Funcionalidad.CambioEstadoManual);
        }

        if (request.Clasificacion?.CaminoDecididoId.HasValue == true)
        {
            _funcionalidades.Exigir(Funcionalidad.CaminoDecidido);
        }

        return Ok(await _propuestaService.AccionMasivaAsync(request, cancellationToken));
    }

    private static FiltroPropuestas ConstruirFiltro(
        string? alcance,
        string[]? estado,
        string? busqueda,
        string[]? caminoDecidido,
        string[]? caminoSugerido,
        string? criticidad,
        string[]? proceso,
        string? area,
        string? subarea,
        long[]? grupoDuplicadoId,
        string[]? responsable,
        bool? soloMiResponsable,
        long[]? olaId,
        bool? requiereAprobacion,
        decimal? horasMesMin,
        decimal? horasMesMax,
        DateTime? desde,
        DateTime? hasta,
        string? orden,
        string? direccion,
        int page,
        int pageSize)
    {
        var alcanceNormalizado = alcance?.Trim().ToLowerInvariant() ?? AlcancePropuesta.Mio;

        if (alcanceNormalizado is not (AlcancePropuesta.Mio or AlcancePropuesta.Equipo or AlcancePropuesta.Backlog))
        {
            throw new ErrorNegocioException("ALCANCE_INVALIDO", "El alcance debe ser 'mio', 'equipo' o 'backlog'.");
        }

        var ordenNormalizado = orden?.Trim().ToLowerInvariant() ?? OrdenPropuesta.Fecha;
        if (!OrdenPropuesta.Columnas.Contains(ordenNormalizado))
        {
            throw new ErrorNegocioException(
                "ORDEN_INVALIDO",
                $"El orden debe ser uno de: {string.Join(", ", OrdenPropuesta.Columnas)}.");
        }

        var direccionNormalizada = direccion?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(direccionNormalizada)
            && direccionNormalizada is not (DireccionOrden.Asc or DireccionOrden.Desc))
        {
            throw new ErrorNegocioException("ORDEN_INVALIDO", "La dirección debe ser 'asc' o 'desc'.");
        }

        return new FiltroPropuestas
        {
            Alcance = alcanceNormalizado,
            Estados = Normalizar(estado),
            Busqueda = busqueda,
            CaminosDecididos = Normalizar(caminoDecidido),
            CaminosSugeridos = Normalizar(caminoSugerido),
            Criticidad = criticidad,
            Procesos = Normalizar(proceso),
            Area = area,
            Subarea = subarea,
            GrupoDuplicadoIds = grupoDuplicadoId?.Where(id => id > 0).ToList(),
            ResponsableDocumentos = responsable?.Where(d => !string.IsNullOrWhiteSpace(d)).Select(d => d.Trim()).ToList(),
            SoloMiResponsable = soloMiResponsable == true,
            OlaIds = olaId?.Where(id => id > 0).ToList(),
            RequiereAprobacion = requiereAprobacion,
            HorasMesMin = horasMesMin,
            HorasMesMax = horasMesMax,
            Desde = desde,
            Hasta = hasta,
            Orden = ordenNormalizado,
            Direccion = direccionNormalizada,
            Page = page,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// Normaliza un filtro de catálogo múltiple: descarta vacíos y valores repetidos.
    /// </summary>
    private static IReadOnlyList<string>? Normalizar(string[]? valores)
    {
        if (valores is null || valores.Length == 0)
        {
            return null;
        }

        var resultado = valores
            .Where(valor => !string.IsNullOrWhiteSpace(valor))
            .Select(valor => valor.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return resultado.Count == 0 ? null : resultado;
    }

    /// <summary>Detalle de una propuesta con su línea de tiempo y decisiones del jefe.</summary>
    [HttpGet("{id}")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda)]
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
                    decisionLabel = Etiquetas.De(Etiquetas.DecisionJefe, d.DecDecision),
                    justificacion = d.DecJustificacion,
                    fechaDecision = d.DecFechaDecision
                })
            });
        }

        // El autor y el Comité ven el nombre del jefe que decidio (feedback US-JE-04).
        var decisionesConJefe = new List<object>();
        foreach (var decision in decisiones)
        {
            var nombreJefe = await _propuestaService.ResolverNombreJefeAsync(
                decision.DecIdDocumentoJefe,
                cancellationToken);

            decisionesConJefe.Add(new
            {
                idDecision = decision.DecIdDecisionJefe,
                decision = decision.DecDecision,
                decisionLabel = Etiquetas.De(Etiquetas.DecisionJefe, decision.DecDecision),
                justificacion = decision.DecJustificacion,
                fechaDecision = decision.DecFechaDecision,
                nombreJefe
            });
        }

        return Ok(new
        {
            propuesta = Mapear(propuesta),
            lineaTiempo = eventos.Select(MapearEvento),
            decisiones = decisionesConJefe
        });
    }

    /// <summary>Crea una propuesta desde el formulario de poda.</summary>
    [HttpPost]
    [RequiereFuncionalidad(Funcionalidad.FormularioPoda)]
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
    [RequiereFuncionalidad(Funcionalidad.EdicionAutor)]
    [Authorize]
    public async Task<IActionResult> Editar(long id, [FromBody] EditarPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.EditarAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Línea de tiempo de la propuesta.</summary>
    [HttpGet("{id}/eventos")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda)]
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
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda)]
    [Authorize]
    public async Task<IActionResult> Comentar(long id, [FromBody] ComentarioPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.ComentarAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Clasificación del Comité (proceso, camino, criticidad, categorías).</summary>
    [HttpPatch("{id}/clasificacion")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda)]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> Clasificar(long id, [FromBody] ClasificarPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        // El resto de la clasificación sigue habilitada; solo el camino decidido depende del flag.
        if (request.CaminoDecididoId.HasValue)
        {
            _funcionalidades.Exigir(Funcionalidad.CaminoDecidido);
        }

        await _propuestaService.ClasificarAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Cambia el estado de la propuesta.</summary>
    [HttpPatch("{id}/estado")]
    [RequiereFuncionalidad(Funcionalidad.CambioEstadoManual)]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> CambiarEstado(long id, [FromBody] CambiarEstadoPropuestaRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.CambiarEstadoAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>Asigna un miembro del Comité como responsable de la propuesta.</summary>
    [HttpPatch("{id}/responsable")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda)]
    [Authorize(Policy = Seguridad.Permisos.PropuestaGestionar)]
    public async Task<IActionResult> AsignarResponsable(long id, [FromBody] AsignarResponsableRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.AsignarResponsableAsync(id, request.ResponsableDocumento, cancellationToken);
        return NoContent();
    }

    /// <summary>Decisión del jefe inmediato: aprobar o rechazar con justificación obligatoria.</summary>
    [HttpPost("{id}/decision")]
    [RequiereFuncionalidad(Funcionalidad.AprobacionJefe)]
    [Authorize(Policy = Seguridad.Permisos.PropuestaAprobar)]
    public async Task<IActionResult> Decidir(long id, [FromBody] DecisionJefeRequest request, CancellationToken cancellationToken = default)
    {
        await _propuestaService.DecidirAsync(id, request, cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Solicitudes de aprobación pendientes dirigidas a este jefe, con la propuesta asociada
    /// en su versión anónima (US-JE-01).
    /// </summary>
    [HttpGet("aprobaciones/pendientes")]
    [RequiereFuncionalidad(Funcionalidad.AprobacionJefe)]
    [Authorize(Policy = Seguridad.Permisos.PropuestaAprobar)]
    public async Task<ActionResult<IEnumerable<object>>> AprobacionesPendientes(
        CancellationToken cancellationToken = default)
    {
        var pendientes = await _propuestaService.ObtenerSolicitudesPendientesAsync(cancellationToken);

        return Ok(pendientes.Select(s => new
        {
            idSolicitud = s.IdSolicitud,
            idPropuesta = s.IdPropuesta,
            comentario = s.Comentario,
            fechaSolicitud = s.FechaSolicitud,
            propuesta = MapearParaJefe(s.Propuesta)
        }));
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
    private async Task<string> DeterminarAlcanceAsync(string? documentoCreador, CancellationToken cancellationToken)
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
        return colaboradores.Contains(documentoCreador ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            ? AlcancePropuesta.Equipo
            : AlcancePropuesta.Mio;
    }

    public static PropuestaResponse Mapear(Domain.Entidades.Propuesta p) => new()
    {
        IdPropuesta = p.PreIdPropuesta,
        IdDocumentoCreador = p.PreIdDocumentoCreador ?? string.Empty,
        NombreCreador = p.PreNombreCreador,
        ActividadProceso = p.PreActividadProceso ?? string.Empty,
        TipoSituacion = p.PreSitTipoSituacion?.SitTipoSituacion,
        TipoSituacionLabel = p.PreSitTipoSituacion?.SitLabel,
        QuePasa = p.PreQuePasa ?? string.Empty,
        Frecuencia = p.PreFreFrecuencia?.FreFrecuencia,
        FrecuenciaLabel = p.PreFreFrecuencia?.FreLabel,
        Veces = p.PreCantidadVeces,
        MinutosPorVez = p.PreValorMinutosPorVez,
        EventosAlMes = p.PreCantidadEventosAlMes,
        Personas = p.PreCantidadPersonas,
        FactorMensual = p.PreValorFactorMensual,
        HorasMesTotal = p.PreValorHorasMesTotal,
        HorasAnoTotal = p.PreValorHorasAnoTotal,
        Control = p.PreConControl?.ConControl,
        ControlLabel = p.PreConControl?.ConLabel,
        OtrasAreasInvolucradas = p.PreOtrasAreasInvolucradas,
        CaminoSugerido = p.PreCamCaminoSugerido?.CamCamino,
        CaminoSugeridoLabel = p.PreCamCaminoSugerido?.CamLabel,
        CaminoDecidido = p.PreCamCaminoDecidido?.CamCamino,
        CaminoDecididoLabel = p.PreCamCaminoDecidido?.CamLabel,
        Proceso = p.PreProProceso?.ProProceso,
        ProcesoLabel = p.PreProProceso?.ProLabel,
        TipoProceso = p.PreTipoProceso,
        TipoProcesoLabel = Etiquetas.De(Etiquetas.TipoProceso, p.PreTipoProceso),
        Criticidad = p.PreCriCriticidad?.CriCriticidad,
        CriticidadLabel = p.PreCriCriticidad?.CriLabel,
        PuntajeCriticidad = p.PreValorPuntajeCriticidad,
        GrupoDuplicado = p.PreGruGrupoDuplicado?.GruGrupoDuplicado,
        GrupoDuplicadoLabel = p.PreGruGrupoDuplicado?.GruLabel,
        IdeaMejora = p.PreIdeaMejora,
        AnalisisInformacion = p.PreAnalisisInformacion,
        ResponsableDocumento = p.PreDocumentoResponsable,
        Responsable = p.PreResponsable,
        EstadoPropuesta = p.PreEstadoPropuesta,
        EstadoPropuestaLabel = Etiquetas.De(Etiquetas.EstadoPropuesta, p.PreEstadoPropuesta),
        OlaId = p.PreOlaIdOla,
        OlaNombre = p.PreOla?.OlaOla,
        OlaEstado = p.PreOla?.OlaEstadoOla,
        OlaEstadoLabel = Etiquetas.De(Etiquetas.EstadoOla, p.PreOla?.OlaEstadoOla),
        OlaFechaInicio = p.PreOla?.OlaFechaInicio.ToDateTime(TimeOnly.MinValue),
        OlaFechaFin = p.PreOla?.OlaFechaFin.ToDateTime(TimeOnly.MinValue),
        RequiereAprobacion = p.PreRequiereAprobacion,
        DatosIncompletos = p.PreDatosIncompletos,
        FechaCreacion = p.PreFechaCreacion,
        FechaModificacion = p.PreFechaModificacion,
        Herramientas = p.PrePropuestaHerramientas.Where(h => h.PheEstado && h.PheHerHerramienta is not null)
            .Select(h => h.PheHerHerramienta!.HerHerramienta).ToList(),
        HerramientasLabel = p.PrePropuestaHerramientas.Where(h => h.PheEstado && h.PheHerHerramienta is not null)
            .Select(h => h.PheHerHerramienta!.HerLabel).ToList(),
        Afectaciones = p.PrePropuestaAfectaciones.Where(a => a.PafEstado && a.PafAfeAfectacion is not null)
            .Select(a => a.PafAfeAfectacion!.AfeAfectacion).ToList(),
        AfectacionesLabel = p.PrePropuestaAfectaciones.Where(a => a.PafEstado && a.PafAfeAfectacion is not null)
            .Select(a => a.PafAfeAfectacion!.AfeLabel).ToList(),
        Categorias = p.PrePropuestaCategorias.Where(c => c.PcaEstado && c.PcaCatCategoria is not null)
            .Select(c => c.PcaCatCategoria!.CatCategoria).ToList(),
        CategoriasLabel = p.PrePropuestaCategorias.Where(c => c.PcaEstado && c.PcaCatCategoria is not null)
            .Select(c => c.PcaCatCategoria!.CatLabel).ToList()
    };

    public static PropuestaJefeResponse MapearParaJefe(Domain.Entidades.Propuesta p) => new()
    {
        IdPropuesta = p.PreIdPropuesta,
        ActividadProceso = p.PreActividadProceso ?? string.Empty,
        TipoSituacion = p.PreSitTipoSituacion?.SitTipoSituacion,
        TipoSituacionLabel = p.PreSitTipoSituacion?.SitLabel,
        QuePasa = p.PreQuePasa ?? string.Empty,
        Frecuencia = p.PreFreFrecuencia?.FreFrecuencia,
        FrecuenciaLabel = p.PreFreFrecuencia?.FreLabel,
        Veces = p.PreCantidadVeces,
        MinutosPorVez = p.PreValorMinutosPorVez,
        Personas = p.PreCantidadPersonas,
        HorasMesTotal = p.PreValorHorasMesTotal,
        HorasAnoTotal = p.PreValorHorasAnoTotal,
        Control = p.PreConControl?.ConControl,
        ControlLabel = p.PreConControl?.ConLabel,
        CaminoSugerido = p.PreCamCaminoSugerido?.CamCamino,
        CaminoSugeridoLabel = p.PreCamCaminoSugerido?.CamLabel,
        CaminoDecidido = p.PreCamCaminoDecidido?.CamCamino,
        CaminoDecididoLabel = p.PreCamCaminoDecidido?.CamLabel,
        Proceso = p.PreProProceso?.ProProceso,
        ProcesoLabel = p.PreProProceso?.ProLabel,
        Criticidad = p.PreCriCriticidad?.CriCriticidad,
        CriticidadLabel = p.PreCriCriticidad?.CriLabel,
        IdeaMejora = p.PreIdeaMejora,
        ResponsableDocumento = p.PreDocumentoResponsable,
        Responsable = p.PreResponsable,
        EstadoPropuesta = p.PreEstadoPropuesta,
        EstadoPropuestaLabel = Etiquetas.De(Etiquetas.EstadoPropuesta, p.PreEstadoPropuesta),
        OlaId = p.PreOlaIdOla,
        OlaNombre = p.PreOla?.OlaOla,
        OlaEstado = p.PreOla?.OlaEstadoOla,
        OlaEstadoLabel = Etiquetas.De(Etiquetas.EstadoOla, p.PreOla?.OlaEstadoOla),
        RequiereAprobacion = p.PreRequiereAprobacion,
        FechaCreacion = p.PreFechaCreacion,
        Herramientas = p.PrePropuestaHerramientas.Where(h => h.PheEstado && h.PheHerHerramienta is not null)
            .Select(h => h.PheHerHerramienta!.HerHerramienta).ToList(),
        HerramientasLabel = p.PrePropuestaHerramientas.Where(h => h.PheEstado && h.PheHerHerramienta is not null)
            .Select(h => h.PheHerHerramienta!.HerLabel).ToList(),
        Afectaciones = p.PrePropuestaAfectaciones.Where(a => a.PafEstado && a.PafAfeAfectacion is not null)
            .Select(a => a.PafAfeAfectacion!.AfeAfectacion).ToList(),
        AfectacionesLabel = p.PrePropuestaAfectaciones.Where(a => a.PafEstado && a.PafAfeAfectacion is not null)
            .Select(a => a.PafAfeAfectacion!.AfeLabel).ToList()
    };

    private static EventoPropuestaResponse MapearEvento(Domain.Entidades.EventoPropuesta e) => new()
    {
        IdEvento = e.EvtIdEvento,
        TipoEvento = e.EvtTieTipoEvento?.TieTipoEvento ?? string.Empty,
        TipoEventoLabel = e.EvtTieTipoEvento?.TieLabel ?? string.Empty,
        Descripcion = e.EvtDescripcion,
        EstadoResultante = e.EvtEstadoResultante,
        EstadoResultanteLabel = Etiquetas.De(Etiquetas.EstadoPropuesta, e.EvtEstadoResultante),
        Actor = e.EvtIdDocumentoActor,
        Fecha = e.EvtFechaCreacion
    };
}
