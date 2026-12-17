using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Gestion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

/// <summary>Tipos de proyecto y proyectos (tanda 3 §2.6). <c>DELETE</c> inactiva: nada se borra.</summary>
[ApiController]
[Authorize]
public class ProyectosController : ControllerBase
{
    private readonly ProyectoService _proyectos;

    public ProyectosController(ProyectoService proyectos)
    {
        _proyectos = proyectos;
    }

    // ---------------------------------------------------------------- tipos de proyecto

    [HttpGet("api/tipos-proyecto")]
    public async Task<ActionResult<object>> ListarTipos([FromQuery] bool incluirInactivos = false, CancellationToken ct = default)
    {
        var items = await _proyectos.ListarTiposAsync(incluirInactivos, ct);
        return Ok(new { items, total = items.Count });
    }

    [HttpPost("api/tipos-proyecto")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<TipoProyectoResponse>> CrearTipo([FromBody] TipoProyectoRequest solicitud, CancellationToken ct = default)
    {
        var tipo = await _proyectos.CrearTipoAsync(solicitud.Label, ct);
        return StatusCode(StatusCodes.Status201Created, tipo);
    }

    [HttpPut("api/tipos-proyecto/{id:long}")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<TipoProyectoResponse>> RenombrarTipo(long id, [FromBody] TipoProyectoRequest solicitud, CancellationToken ct = default)
        => Ok(await _proyectos.RenombrarTipoAsync(id, solicitud.Label, ct));

    [HttpDelete("api/tipos-proyecto/{id:long}")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<IActionResult> InactivarTipo(long id, CancellationToken ct = default)
    {
        await _proyectos.InactivarTipoAsync(id, ct);
        return NoContent();
    }

    // ---------------------------------------------------------------- proyectos

    /// <summary>Todos los usuarios autenticados pueden leer el catálogo (el líder lo necesita para el calendario).</summary>
    [HttpGet("api/proyectos")]
    public async Task<ActionResult<object>> Listar([FromQuery] bool incluirInactivos = false, CancellationToken ct = default)
    {
        var items = await _proyectos.ListarAsync(incluirInactivos, ct);
        return Ok(new { items, total = items.Count });
    }

    [HttpPost("api/proyectos")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<ProyectoDetalleResponse>> Crear([FromBody] ProyectoRequest solicitud, CancellationToken ct = default)
    {
        var proyecto = await _proyectos.CrearAsync(solicitud, ct);
        return StatusCode(StatusCodes.Status201Created, proyecto);
    }

    [HttpPut("api/proyectos/{id:long}")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<ProyectoDetalleResponse>> Actualizar(long id, [FromBody] ProyectoRequest solicitud, CancellationToken ct = default)
        => Ok(await _proyectos.ActualizarAsync(id, solicitud, ct));

    /// <summary>
    /// Mueve proyectos a otro tipo, de uno en uno o en bloque (tanda 4, R-PRY-06). No toca el líder ni las propuestas ya asociadas. Cada
    /// proyecto se resuelve por separado: <c>ok</c> o un <c>codigo</c> (<c>NOT_FOUND</c>, <c>PROYECTO_INACTIVO</c>, <c>MISMO_TIPO</c>).
    /// </summary>
    [HttpPost("api/proyectos/mover-tipo")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<object>> MoverTipo([FromBody] MoverTipoRequest solicitud, CancellationToken ct = default)
        => Ok(new { resultados = await _proyectos.MoverTipoAsync(solicitud.Ids, solicitud.IdTipoProyecto, ct) });

    [HttpDelete("api/proyectos/{id:long}")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<IActionResult> Inactivar(long id, CancellationToken ct = default)
    {
        await _proyectos.InactivarAsync(id, ct);
        return NoContent();
    }
}
