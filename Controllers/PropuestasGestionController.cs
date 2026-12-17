using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Funcionalidades;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Gestion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

/// <summary>
/// Gestión de propuestas leídas de Snowflake (tanda 3 §3.6). Comparte las rutas de <c>PropuestasController</c>
/// (modo «formulario dentro de la app»): según el flag <c>FormularioPoda</c> responde una u otra. El <c>id</c>
/// de una propuesta es el <b>ID de respuesta de Forms</b>.
/// </summary>
[ApiController]
[Route("api/propuestas")]
public class PropuestasGestionController : ControllerBase
{
    private readonly GestionPropuestaService _gestion;
    private readonly ConsultaPropuestasService _consulta;
    private readonly IAuthorizationService _autorizacion;
    private readonly IFuncionalidades _funcionalidades;
    private readonly AsociacionProyectosService _asociacion;

    public PropuestasGestionController(
        GestionPropuestaService gestion,
        ConsultaPropuestasService consulta,
        AsociacionProyectosService asociacion,
        IAuthorizationService autorizacion,
        IFuncionalidades funcionalidades)
    {
        _asociacion = asociacion;
        _funcionalidades = funcionalidades;
        _gestion = gestion;
        _consulta = consulta;
        _autorizacion = autorizacion;
    }

    private async Task<bool> EsBrigadaAsync()
        => (await _autorizacion.AuthorizeAsync(User, Permisos.PropuestaGestionar)).Succeeded;

    /// <summary>Quien no es brigada necesita el permiso de líder (924) para ver o decidir propuestas como líder.</summary>
    private async Task<bool> PuedeVerComoLiderAsync()
        => (await _autorizacion.AuthorizeAsync(User, Permisos.PropuestaGestionarLider)).Succeeded;

    private static ErrorNegocioException NoEncontrada()
        => new("NOT_FOUND", "La propuesta no existe o no es visible para usted.", 404);

    private static ErrorNegocioException AlcanceNoSoportado(string alcance)
        => new("ALCANCE_NO_SOPORTADO",
            $"El alcance «{alcance}» solo existe en el modo «formulario dentro de la app». Use backlog o lider.", 400);

    /// <summary>Detalle refrescado después de una operación, con la vista que le corresponde al usuario.</summary>
    private async Task<ActionResult> DetalleAsync(long id, CancellationToken ct)
    {
        var esBrigada = await EsBrigadaAsync();
        if (!esBrigada && !await PuedeVerComoLiderAsync())
        {
            return Forbid();
        }

        var detalle = await _consulta.ObtenerAsync(id, paraLider: !esBrigada, ct) ?? throw NoEncontrada();
        return Ok(detalle);
    }

    // ---------------------------------------------------------------- lectura

    /// <summary>
    /// Lista las propuestas: <c>alcance=backlog</c> (brigada) o <c>alcance=lider</c> (las del usuario como líder,
    /// guardado o derivado por jerarquía, sin autor ni responsable).
    /// </summary>
    [HttpGet]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize]
    public async Task<ActionResult<ListaGestionResponse>> Listar([FromQuery] FiltroGestion filtro, CancellationToken ct = default)
    {
        // Los alcances heredados solo existen en el modo «formulario dentro de la app».
        if (string.Equals(filtro.Alcance, AlcancePropuesta.Equipo, StringComparison.OrdinalIgnoreCase))
        {
            _funcionalidades.Exigir(Funcionalidad.AprobacionJefe);
            throw AlcanceNoSoportado(filtro.Alcance);
        }

        if (string.Equals(filtro.Alcance, AlcancePropuesta.Mio, StringComparison.OrdinalIgnoreCase))
        {
            _funcionalidades.Exigir(Funcionalidad.MisPropuestas);
            throw AlcanceNoSoportado(filtro.Alcance);
        }

        var paraLider = string.Equals(filtro.Alcance, AlcancePropuesta.Lider, StringComparison.OrdinalIgnoreCase);
        if (paraLider ? !await PuedeVerComoLiderAsync() : !await EsBrigadaAsync())
        {
            return Forbid();
        }

        return Ok(await _consulta.ListarAsync(filtro, paraLider, ct));
    }

    /// <summary>
    /// Resumen de las tarjetas de estadísticas, con los mismos filtros y el mismo alcance que el listado
    /// (<c>backlog</c> para la brigada, <c>lider</c> para quien lidera).
    /// </summary>
    [HttpGet("resumen")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize]
    public async Task<ActionResult<ResumenGestionResponse>> Resumen([FromQuery] FiltroGestion filtro, CancellationToken ct = default)
    {
        var paraLider = string.Equals(filtro.Alcance, AlcancePropuesta.Lider, StringComparison.OrdinalIgnoreCase);
        if (paraLider ? !await PuedeVerComoLiderAsync() : !await EsBrigadaAsync())
        {
            return Forbid();
        }

        return Ok(await _consulta.ResumenAsync(filtro, paraLider, ct));
    }

    /// <summary>Opciones de los filtros de columna que dependen de los datos (líderes). Solo la brigada.</summary>
    [HttpGet("opciones-filtro")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<OpcionesFiltroGestionResponse>> OpcionesFiltro(CancellationToken ct = default)
        => Ok(await _consulta.OpcionesFiltroAsync(ct));

    [HttpGet("{id:long}")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize]
    public Task<ActionResult> Obtener(long id, CancellationToken ct = default) => DetalleAsync(id, ct);

    /// <summary>Línea de tiempo de la propuesta (R-EVT), filtrada por rol en el backend.</summary>
    [HttpGet("{id:long}/eventos")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize]
    public async Task<ActionResult<object>> Eventos(
        long id,
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        [FromQuery] string[]? tipos = null,
        CancellationToken ct = default)
    {
        var esBrigada = await EsBrigadaAsync();
        if (!esBrigada && !await PuedeVerComoLiderAsync())
        {
            return Forbid();
        }

        var eventos = await _consulta.ObtenerEventosAsync(id, !esBrigada, desde, hasta, tipos, ct) ?? throw NoEncontrada();
        return Ok(new { items = eventos, total = eventos.Count });
    }

    // ---------------------------------------------------------------- decisiones

    [HttpPatch("{id:long}/decision-brigada")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> DecisionBrigada(long id, [FromBody] DecisionGestionRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.RegistrarDecisionBrigadaAsync(id, solicitud.Camino, ct);
        return await DetalleAsync(id, ct);
    }

    /// <summary>Decisión del líder: solo quien es líder de la propuesta (guardado o derivado); si no, <c>403</c>.</summary>
    [HttpPatch("{id:long}/decision-lider")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionarLider)]
    public async Task<ActionResult> DecisionLider(long id, [FromBody] DecisionLiderRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.RegistrarDecisionLiderAsync(id, solicitud.Camino, solicitud.Justificacion, solicitud.CantidadPersonas, solicitud.HorasMes, ct);
        return await DetalleAsync(id, ct);
    }

    /// <summary>
    /// El líder rechaza la asignación (tanda 4, R-DEC-13 y R-DEC-14). Responde <c>{ rechazada: true }</c> y no el detalle: quien rechazó
    /// deja de ser el líder y ya no ve la propuesta.
    /// </summary>
    [HttpPost("{id:long}/rechazar-asignacion")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionarLider)]
    public async Task<ActionResult> RechazarAsignacion(long id, [FromBody] RechazarAsignacionRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.RechazarAsignacionAsync(id, solicitud.Justificacion, solicitud.DocumentoNuevoLider, ct);
        return Ok(new { rechazada = true });
    }

    [HttpPost("{id:long}/confirmacion")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Confirmacion(long id, [FromBody] DecisionGestionRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.ConfirmarAsync(id, solicitud.Camino, ct);
        return await DetalleAsync(id, ct);
    }

    /// <summary>
    /// «Pasar a seguimiento» (tanda 4 §5.2): de <c>en_proceso</c> con decisión final a <c>en_seguimiento</c>, programando el seguimiento
    /// (la fecha del cuerpo es opcional y editable; si falta, la calcula el backend).
    /// </summary>
    [HttpPost("{id:long}/pasar-seguimiento")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> PasarSeguimiento(long id, [FromBody] PasarSeguimientoRequest? solicitud, CancellationToken ct = default)
    {
        await _gestion.PasarASeguimientoAsync(id, solicitud?.FechaSeguimiento, ct);
        return await DetalleAsync(id, ct);
    }

    [HttpPatch("{id:long}/impacto")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Impacto(long id, [FromBody] ImpactoGestionRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.RegistrarImpactoAsync(id, solicitud.CantidadPersonas, solicitud.HorasMes, ct);
        return await DetalleAsync(id, ct);
    }

    [HttpPost("{id:long}/cerrar")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Cerrar(long id, CancellationToken ct = default)
    {
        await _gestion.CerrarAsync(id, ct);
        return await DetalleAsync(id, ct);
    }

    // ---------------------------------------------------------------- responsable, líder, clasificación

    [HttpPatch("{id:long}/responsable")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Responsable(long id, [FromBody] PersonaGestionRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.AsignarResponsableAsync(id, solicitud.Documento, ct);
        return await DetalleAsync(id, ct);
    }

    [HttpPatch("{id:long}/lider")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Lider(long id, [FromBody] PersonaGestionRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.AsignarLiderAsync(id, solicitud.Documento, ct);
        return await DetalleAsync(id, ct);
    }

    [HttpPatch("{id:long}/clasificacion")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Clasificacion(long id, [FromBody] ClasificacionGestionRequest solicitud, CancellationToken ct = default)
    {
        // El camino decidido depende de su flag; el resto de la clasificación sigue habilitada.
        if (solicitud.CaminoDecididoId.HasValue)
        {
            _funcionalidades.Exigir(Funcionalidad.CaminoDecidido);
        }

        await _gestion.ClasificarAsync(id, solicitud, ct);
        return await DetalleAsync(id, ct);
    }

    /// <summary>
    /// Asigna el proyecto de la propuesta (uno solo; <c>null</c> lo quita). Un proyecto organizacional con líder
    /// cambia el líder (R-PRY-02).
    /// </summary>
    [HttpPut("{id:long}/proyecto")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Proyecto(long id, [FromBody] ProyectoGestionRequest solicitud, CancellationToken ct = default)
    {
        await _asociacion.AsignarAsync(id, solicitud.IdProyecto, ct);
        return await DetalleAsync(id, ct);
    }

    [HttpPost("{id:long}/comentarios")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult> Comentar(long id, [FromBody] ComentarioGestionRequest solicitud, CancellationToken ct = default)
    {
        await _gestion.ComentarAsync(id, solicitud.Comentario, ct);
        return await DetalleAsync(id, ct);
    }

    // ---------------------------------------------------------------- acciones en bloque

    /// <summary>
    /// Acción en bloque: <c>responsable</c> (<c>documento</c>), <c>decision-brigada</c> (<c>camino</c>) o
    /// <c>proyecto</c> (<c>idProyecto</c>, reemplaza el que cada propuesta tuviera). Cada propuesta va en su propia transacción.
    /// </summary>
    [HttpPost("bulk/{accion}")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<object>> EnBloque(string accion, [FromBody] AccionEnBloqueRequest solicitud, CancellationToken ct = default)
    {
        Func<long, Task> operacion = accion.ToLowerInvariant() switch
        {
            "responsable" => id => _gestion.AsignarResponsableAsync(id, solicitud.Documento ?? string.Empty, ct),
            "decision-brigada" => id => _gestion.RegistrarDecisionBrigadaAsync(id, solicitud.Camino ?? string.Empty, ct),
            // En bloque se asigna el mismo proyecto a todas (reemplaza el que cada una tuviera).
            "proyecto" => id => _asociacion.AsignarAsync(id, solicitud.IdProyecto, ct),
            _ => throw new ErrorNegocioException("ACCION_INVALIDA", "La acción en bloque debe ser responsable, proyecto o decision-brigada.", 409)
        };

        var resultados = await _gestion.EnBloqueAsync(solicitud.Ids, operacion, ct);
        return Ok(new { resultados });
    }
}
