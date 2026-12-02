using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using BrigadaDePoda.Api.Servicios.Externos;

namespace BrigadaDePoda.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly IOptions<OpcionesServiciosExternos> _opciones;

    public HealthController(IOptions<OpcionesServiciosExternos> opciones)
    {
        _opciones = opciones;
    }

    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            externalServices = new
            {
                identity = _opciones.Value.Identity,
                organizacion = _opciones.Value.Organizacion
            }
        });
    }
}
