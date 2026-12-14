using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

/// <summary>Búsqueda de personal activo y catálogo de miembros de la brigada (tanda 3 §3.4 y §3.8).</summary>
[ApiController]
[Route("api")]
public class PersonasController : ControllerBase
{
    private readonly IPersonaActivaService _personas;
    private readonly IMiembrosBrigadaService _miembros;

    public PersonasController(IPersonaActivaService personas, IMiembrosBrigadaService miembros)
    {
        _personas = personas;
        _miembros = miembros;
    }

    /// <summary>
    /// Búsqueda en todo el personal activo por nombre o cédula. Alimenta el selector de líder y de líder de
    /// proyecto: devuelve nombre y cargo, y si tiene correo (<c>tieneCorreo</c>), pero <b>nunca el correo</b>.
    /// </summary>
    [HttpGet("personas")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<object>> Buscar(
        [FromQuery] string? q = null,
        [FromQuery] int limite = 20,
        CancellationToken cancellationToken = default)
    {
        var items = await _personas.BuscarAsync(q, limite, cancellationToken);
        return Ok(new { items, total = items.Count });
    }

    /// <summary>
    /// Catálogo de miembros de la brigada (rol «Miembro de brigada» de SuperIdentity).
    /// </summary>
    [HttpGet("miembros-brigada")]
    [Authorize(Policy = Permisos.PropuestaGestionar)]
    public async Task<ActionResult<object>> MiembrosBrigada(CancellationToken cancellationToken = default)
    {
        var miembros = await _miembros.ObtenerAsync(cancellationToken);

        return Ok(new
        {
            items = miembros.Select(m => new
            {
                documento = m.Documento,
                nombre = m.Nombre,
                cargo = m.Cargo,
                area = m.Area,
                subarea = m.Subarea
            }),
            total = miembros.Count
        });
    }
}
