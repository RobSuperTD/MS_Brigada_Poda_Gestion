using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Gestion;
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
    private readonly ILideresService _lideres;

    public PersonasController(IPersonaActivaService personas, IMiembrosBrigadaService miembros, ILideresService lideres)
    {
        _personas = personas;
        _miembros = miembros;
        _lideres = lideres;
    }

    /// <summary>
    /// Lista de líderes disponibles (tanda 4, R-LID-03): los jefes de la estructura organizacional que son personal
    /// activo, completa y ordenada por nombre. Alimenta todos los selectores de líder. Nunca incluye el correo.
    /// Abierta a quien tiene el permiso de líder (924, que el 923 también cumple) para que un líder pueda proponer
    /// a quién reasignar una propuesta.
    /// </summary>
    [HttpGet("lideres")]
    [Authorize(Policy = Permisos.PropuestaGestionarLider)]
    public async Task<ActionResult<object>> Lideres(CancellationToken cancellationToken = default)
    {
        var items = await _lideres.ListarAsync(cancellationToken);
        return Ok(new { items, total = items.Count });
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
