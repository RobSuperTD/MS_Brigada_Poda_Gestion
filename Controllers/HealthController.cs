using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using BrigadaDePoda.Api.Seguridad.Proveedores;
using BrigadaDePoda.Api.Servicios.Externos;

namespace BrigadaDePoda.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly IOptions<OpcionesServiciosExternos> _opciones;
    private readonly IConfiguration _configuracion;

    public HealthController(IOptions<OpcionesServiciosExternos> opciones, IConfiguration configuracion)
    {
        _opciones = opciones;
        _configuracion = configuracion;
    }

    [HttpGet]
    public IActionResult Get()
    {
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            autenticacion = new
            {
                proveedor = _configuracion[$"{SeleccionProveedorAutenticacion.ClaveProveedor}"]
                            ?? SeleccionProveedorAutenticacion.ProveedorSuperIdentity
            },
            externalServices = new
            {
                identity = _opciones.Value.Identity,
                organizacion = _opciones.Value.Organizacion
            }
        });
    }
}
