using BrigadaDePoda.Api.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CatalogosController : ControllerBase
{
    private readonly CatalogoService _catalogoService;

    public CatalogosController(CatalogoService catalogoService)
    {
        _catalogoService = catalogoService;
    }

    /// <summary>Todos los catálogos maestros.</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IEnumerable<object>>> Todos(CancellationToken cancellationToken = default)
        => Ok(await _catalogoService.ObtenerTodosAsync(cancellationToken));

    /// <summary>Un catálogo por tipo (area, subarea, proceso, camino, ...).</summary>
    [HttpGet("{tipo}")]
    [Authorize]
    public async Task<ActionResult<object>> Obtener(string tipo, CancellationToken cancellationToken = default)
        => Ok(await _catalogoService.ObtenerAsync(tipo, cancellationToken));
}
