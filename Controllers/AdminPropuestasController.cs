using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Funcionalidades;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Controllers;

/// <summary>Operaciones de la brigada sobre la fuente de propuestas (tanda 3 §3.3).</summary>
[ApiController]
[Route("api/admin/propuestas")]
[Authorize(Policy = Permisos.PropuestaGestionar)]
public class AdminPropuestasController : ControllerBase
{
    private readonly IRespuestaFormularioRepository _formulario;
    private readonly AppDbContext _db;

    public AdminPropuestasController(IRespuestaFormularioRepository formulario, AppDbContext db)
    {
        _formulario = formulario;
        _db = db;
    }

    /// <summary>
    /// Invalida el caché de Snowflake y vuelve a leer. Informa las fichas huérfanas: gestionadas cuya respuesta ya no
    /// aparece en la fuente (el ETL externo pudo haberla retirado). Se conservan; nunca se borran.
    /// </summary>
    [HttpPost("refrescar")]
    [SoloSiFuncionalidad(Funcionalidad.FormularioPoda, habilitada: false)]
    public async Task<ActionResult<object>> Refrescar(CancellationToken ct = default)
    {
        _formulario.Invalidar();
        var lectura = await _formulario.ObtenerTodasAsync(ct);

        var ids = await _db.Propuesta.AsNoTracking()
            .Where(p => p.PreEstado && p.PreIdRespuestaFormulario != null)
            .Select(p => p.PreIdRespuestaFormulario!)
            .ToListAsync(ct);
        var huerfanas = ids.Where(id => !lectura.PorId.ContainsKey(id)).OrderBy(id => id, IdRespuesta.OrdenNatural).ToList();

        return Ok(new
        {
            filas = lectura.Respuestas.Count,
            actualizadoEnUtc = lectura.ActualizadoEnUtc,
            desactualizada = lectura.Desactualizada,
            fichasHuerfanas = huerfanas.Count,
            idsHuerfanos = huerfanas
        });
    }
}
