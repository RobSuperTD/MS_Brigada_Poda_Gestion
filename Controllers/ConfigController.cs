using System.Text.Json;
using BrigadaDePoda.Api.Funcionalidades;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

/// <summary>Configuración que necesita el frontend para ocultar menús, rutas y acciones.</summary>
[ApiController]
[Route("api/config")]
public class ConfigController : ControllerBase
{
    private readonly IFuncionalidades _funcionalidades;

    public ConfigController(IFuncionalidades funcionalidades)
    {
        _funcionalidades = funcionalidades;
    }

    /// <summary>
    /// Funcionalidades habilitadas (tanda 3 §1.1): <c>{ "funcionalidades": { "olas": false, ... } }</c>.
    /// Las claves van en camelCase.
    /// </summary>
    [HttpGet("funcionalidades")]
    [Authorize]
    public ActionResult<object> Funcionalidades()
    {
        var mapa = _funcionalidades.Todas()
            .ToDictionary(par => JsonNamingPolicy.CamelCase.ConvertName(par.Key), par => par.Value);

        return Ok(new { funcionalidades = mapa });
    }
}
