using BrigadaDePoda.Api.Dtos.Olas;
using BrigadaDePoda.Api.Funcionalidades;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[RequiereFuncionalidad(Funcionalidad.Olas)]
public class OlasController : ControllerBase
{
    private readonly OlaService _olaService;
    private readonly ICurrentUser _currentUser;

    public OlasController(OlaService olaService, ICurrentUser currentUser)
    {
        _olaService = olaService;
        _currentUser = currentUser;
    }

    /// <summary>Listado de olas.</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IEnumerable<OlaResponse>>> Listar(CancellationToken cancellationToken = default)
        => Ok(await _olaService.ListarAsync(cancellationToken));

    /// <summary>Olas vigentes (dentro de su ventana de tiempo).</summary>
    [HttpGet("activas")]
    [Authorize]
    public async Task<ActionResult<IEnumerable<OlaResponse>>> Activas(CancellationToken cancellationToken = default)
        => Ok(await _olaService.ListarActivasAsync(cancellationToken));

    /// <summary>Detalle de una ola.</summary>
    [HttpGet("{id}")]
    [Authorize]
    public async Task<ActionResult<OlaResponse>> Obtener(long id, CancellationToken cancellationToken = default)
    {
        var ola = await _olaService.ObtenerAsync(id, cancellationToken);
        if (ola is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "La ola no existe.", 404);
        }

        return Ok(ola);
    }

    /// <summary>Crea una ola. Si hay una ola en curso, exige confirmarCierre.</summary>
    [HttpPost]
    [Authorize(Policy = Permisos.OlaGestionar)]
    public async Task<ActionResult<OlaResponse>> Crear([FromBody] CrearOlaRequest request, CancellationToken cancellationToken = default)
    {
        var ola = await _olaService.CrearAsync(request, _currentUser.Documento, cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = ola.IdOla }, ola);
    }

    /// <summary>Edita una ola.</summary>
    [HttpPatch("{id}")]
    [Authorize(Policy = Permisos.OlaGestionar)]
    public async Task<ActionResult<OlaResponse>> Editar(long id, [FromBody] EditarOlaRequest request, CancellationToken cancellationToken = default)
        => Ok(await _olaService.EditarAsync(id, request, _currentUser.Documento, cancellationToken));

    /// <summary>Cierra una ola de forma abrupta.</summary>
    [HttpPatch("{id}/cerrar")]
    [Authorize(Policy = Permisos.OlaGestionar)]
    public async Task<ActionResult<OlaResponse>> Cerrar(long id, CancellationToken cancellationToken = default)
        => Ok(await _olaService.CerrarAsync(id, _currentUser.Documento, cancellationToken));
}
