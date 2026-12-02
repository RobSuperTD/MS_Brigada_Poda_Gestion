using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrganizacionController : ControllerBase
{
    private readonly IOrganizacionService _organizacionService;
    private readonly IIdentityService _identityService;

    public OrganizacionController(IOrganizacionService organizacionService, IIdentityService identityService)
    {
        _organizacionService = organizacionService;
        _identityService = identityService;
    }

    /// <summary>
    /// Estructura organizacional (mock en v1). La fuente real se define en la sección 13 de la
    /// especificación (D-02).
    /// </summary>
    [HttpGet("estructura")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<object>>> Estructura(CancellationToken cancellationToken = default)
    {
        var vinculos = await _organizacionService.ObtenerEstructuraAsync(cancellationToken);
        return Ok(vinculos.Select(v => new
        {
            documento = v.Documento,
            documentoJefeInmediato = v.DocumentoJefeInmediato,
            esJefe = v.EsJefe
        }));
    }

    /// <summary>Jefe inmediato de un documento (mock en v1).</summary>
    [HttpGet("jefe/{documento}")]
    [Authorize]
    public async Task<ActionResult<object>> Jefe(string documento, CancellationToken cancellationToken = default)
    {
        var jefe = await _organizacionService.ResolverJefeInmediatoAsync(documento, cancellationToken);
        return Ok(new { documento, documentoJefeInmediato = jefe });
    }

    /// <summary>Identidad de un documento (mock en v1).</summary>
    [HttpGet("persona/{documento}")]
    [Authorize]
    public async Task<ActionResult<object>> Persona(string documento, CancellationToken cancellationToken = default)
    {
        var persona = await _identityService.ObtenerPersonaAsync(documento, cancellationToken);
        if (persona is null)
        {
            throw new Servicios.ErrorNegocioException("NOT_FOUND", "La persona no existe.", 404);
        }

        return Ok(new
        {
            documento = persona.Documento,
            nombre = persona.Nombre,
            correo = persona.Correo,
            cargo = persona.Cargo,
            nivel = persona.Nivel,
            area = persona.Area,
            subarea = persona.Subarea,
            esMiembroComite = persona.EsMiembroComite
        });
    }
}
