using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Seguridad.Proveedores;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly IOptions<OpcionesServiciosExternos> _opciones;
    private readonly IConfiguration _configuracion;
    private readonly IRespuestaFormularioRepository _formulario;
    private readonly ISlackNotifier _slack;
    private readonly AppDbContext _db;
    private readonly IOptions<OpcionesSlack> _opcionesSlack;

    public HealthController(
        IOptions<OpcionesServiciosExternos> opciones,
        IConfiguration configuracion,
        IRespuestaFormularioRepository formulario,
        ISlackNotifier slack,
        AppDbContext db,
        IOptions<OpcionesSlack> opcionesSlack)
    {
        _opciones = opciones;
        _configuracion = configuracion;
        _formulario = formulario;
        _slack = slack;
        _db = db;
        _opcionesSlack = opcionesSlack;
    }

    /// <summary>
    /// Estado de la app y de sus fuentes. Es anónimo y <b>no consulta</b> las fuentes externas: solo informa cuáles
    /// son reales o simuladas y lo que ya está en el caché de Snowflake. Nunca expone correos ni cédulas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var lectura = _formulario.UltimaLectura;
        object fuente = lectura is null
            ? new { filas = (int?)null, actualizadoEnUtc = (DateTime?)null, desactualizada = (bool?)null, fichasHuerfanas = (int?)null }
            : new
            {
                filas = (int?)lectura.Respuestas.Count,
                actualizadoEnUtc = (DateTime?)lectura.ActualizadoEnUtc,
                desactualizada = (bool?)lectura.Desactualizada,
                fichasHuerfanas = await ContarHuerfanasAsync(lectura, ct)
            };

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
            },
            snowflake = Modo("RespuestasFormulario", "snowflake"),
            sqlserver = Modo("Organizacion", "sqlserver") == "real" || Modo("MiembrosBrigada", "sqlserver") == "real" ? "real" : "mock",
            personasActivas = Modo("PersonasActivas", "postgres"),
            slack = _slack.EsReal ? "real" : "mock",
            slackModoPruebas = !string.IsNullOrWhiteSpace(_opcionesSlack.Value.CorreoPruebas),
            respuestasFormulario = fuente
        });
    }

    private string Modo(string clave, string valorReal)
        => string.Equals(_configuracion[$"ExternalServices:{clave}"], valorReal, StringComparison.OrdinalIgnoreCase) ? "real" : "mock";

    /// <summary>Fichas de gestión cuya respuesta ya no está en la fuente (se conservan: nada se borra).</summary>
    private async Task<int?> ContarHuerfanasAsync(InstantaneaRespuestas lectura, CancellationToken ct)
    {
        try
        {
            var ids = await _db.Propuesta.AsNoTracking()
                .Where(p => p.PreEstado && p.PreIdRespuestaFormulario != null)
                .Select(p => p.PreIdRespuestaFormulario!.Value)
                .ToListAsync(ct);
            return ids.Count(id => !lectura.PorId.ContainsKey(id));
        }
        catch (Exception)
        {
            return null;
        }
    }
}
