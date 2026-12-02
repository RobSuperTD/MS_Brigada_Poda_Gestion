using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Servicios;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParametrosController : ControllerBase
{
    private readonly AppDbContext _db;

    public ParametrosController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Parámetros de cálculo (días hábiles, semanas por mes, horas por jornada).</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<IEnumerable<object>>> Listar(CancellationToken cancellationToken = default)
    {
        var parametros = await _db.Parametro
            .Where(p => p.ParEstado)
            .OrderBy(p => p.ParParametro)
            .Select(p => new
            {
                id = p.ParIdParametro,
                parametro = p.ParParametro,
                valor = p.ParValorParametro,
                descripcion = p.ParDescripcionParametro
            })
            .ToListAsync(cancellationToken);

        return Ok(parametros);
    }

    /// <summary>Actualiza el valor de un parámetro de cálculo.</summary>
    [HttpPatch("{id}")]
    [Authorize]
    public async Task<IActionResult> Actualizar(long id, [FromBody] ActualizarParametroRequest request, CancellationToken cancellationToken = default)
    {
        var parametro = await _db.Parametro.FirstOrDefaultAsync(p => p.ParIdParametro == id && p.ParEstado, cancellationToken);
        if (parametro is null)
        {
            throw new ErrorNegocioException("NOT_FOUND", "El parametro no existe.", 404);
        }

        parametro.ParValorParametro = request.Valor;
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    public class ActualizarParametroRequest
    {
        public decimal Valor { get; set; }
    }
}
