using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Gestion;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

/// <summary>
/// Seguimientos y calendario (tanda 3 §2.7). La brigada ve y programa todos; el líder de un proyecto de tipo
/// brigada ve y programa los de su proyecto (el servicio aplica la regla).
/// </summary>
[ApiController]
[Route("api/seguimientos")]
[Authorize]
public class SeguimientosController : ControllerBase
{
    private readonly SeguimientoService _seguimientos;
    private readonly IAuthorizationService _autorizacion;

    public SeguimientosController(SeguimientoService seguimientos, IAuthorizationService autorizacion)
    {
        _seguimientos = seguimientos;
        _autorizacion = autorizacion;
    }

    private async Task<bool> EsBrigadaAsync()
        => (await _autorizacion.AuthorizeAsync(User, Permisos.PropuestaGestionar)).Succeeded;

    /// <summary>La brigada, o quien tiene el permiso de líder (924): el servicio limita a sus proyectos de brigada.</summary>
    private async Task<bool> PuedeAsync(bool esBrigada)
        => esBrigada || (await _autorizacion.AuthorizeAsync(User, Permisos.PropuestaGestionarLider)).Succeeded;

    [HttpGet]
    public async Task<ActionResult<object>> Listar(
        [FromQuery] DateTime? desde = null,
        [FromQuery] DateTime? hasta = null,
        [FromQuery] string? propuesta = null,
        [FromQuery] long? proyecto = null,
        CancellationToken ct = default)
    {
        var esBrigada = await EsBrigadaAsync();
        if (!await PuedeAsync(esBrigada))
        {
            return Forbid();
        }

        var items = await _seguimientos.ListarAsync(desde, hasta, propuesta, proyecto, esBrigada, ct);
        return Ok(new { items, total = items.Count });
    }

    [HttpPost]
    public async Task<ActionResult<SeguimientoResponse>> Crear([FromBody] SeguimientoRequest solicitud, CancellationToken ct = default)
    {
        var esBrigada = await EsBrigadaAsync();
        if (!await PuedeAsync(esBrigada))
        {
            return Forbid();
        }

        var creado = await _seguimientos.CrearAsync(solicitud, esBrigada, ct);
        return StatusCode(StatusCodes.Status201Created, creado);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<SeguimientoResponse>> Actualizar(long id, [FromBody] SeguimientoRequest solicitud, CancellationToken ct = default)
    {
        var esBrigada = await EsBrigadaAsync();
        return await PuedeAsync(esBrigada) ? Ok(await _seguimientos.ActualizarAsync(id, solicitud, esBrigada, ct)) : Forbid();
    }

    [HttpPatch("{id:long}/estado")]
    public async Task<ActionResult<SeguimientoResponse>> CambiarEstado(long id, [FromBody] SeguimientoEstadoRequest solicitud, CancellationToken ct = default)
    {
        var esBrigada = await EsBrigadaAsync();
        return await PuedeAsync(esBrigada) ? Ok(await _seguimientos.CambiarEstadoAsync(id, solicitud, esBrigada, ct)) : Forbid();
    }
}
