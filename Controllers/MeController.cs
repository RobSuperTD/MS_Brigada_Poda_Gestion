using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

[ApiController]
[Route("api/me")]
public class MeController : ControllerBase
{
    private readonly ICurrentUser _currentUser;
    private readonly IIdentityService _identityService;
    private readonly IOrganizacionService _organizacionService;

    public MeController(
        ICurrentUser currentUser,
        IIdentityService identityService,
        IOrganizacionService organizacionService)
    {
        _currentUser = currentUser;
        _identityService = identityService;
        _organizacionService = organizacionService;
    }

    /// <summary>Perfil del usuario autenticado, sus atributos y permisos efectivos.</summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<object>> Obtener(CancellationToken cancellationToken = default)
    {
        var documento = _currentUser.Documento;
        var identidad = await _identityService.ObtenerPersonaAsync(documento, cancellationToken);
        var esJefe = await _organizacionService.EsJefeInmediatoAsync(documento, cancellationToken);
        var colaboradores = await _organizacionService.ObtenerDocumentosColaboradoresAsync(documento, cancellationToken);

        var esMiembroComite = identidad?.EsMiembroComite == true;

        var permisos = new List<string> { Permisos.PropuestaCrear, Permisos.PropuestaLeerPropia, Permisos.CatalogoLeer };
        if (esMiembroComite)
        {
            permisos.AddRange(new[]
            {
                Permisos.PropuestaLeerTodas,
                Permisos.PropuestaGestionar,
                Permisos.OlaGestionar,
                Permisos.CatalogoGestionar
            });
        }

        if (esJefe)
        {
            permisos.Add(Permisos.PropuestaLeerEquipo);
            permisos.Add(Permisos.PropuestaAprobar);
        }

        return Ok(new
        {
            documento,
            nombre = identidad?.Nombre ?? _currentUser.Nombre,
            correo = identidad?.Correo,
            cargo = identidad?.Cargo,
            nivel = identidad?.Nivel,
            area = identidad?.Area,
            subarea = identidad?.Subarea,
            rol = _currentUser.Rol,
            esMiembroComite,
            esJefeInmediato = esJefe,
            cantidadColaboradores = colaboradores.Count,
            permisos
        });
    }
}
