using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Seguridad.Proveedores;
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
    private readonly IAuthorizationService _autorizacion;

    public MeController(
        ICurrentUser currentUser,
        IIdentityService identityService,
        IOrganizacionService organizacionService,
        IAuthorizationService autorizacion)
    {
        _autorizacion = autorizacion;
        _currentUser = currentUser;
        _identityService = identityService;
        _organizacionService = organizacionService;
    }

    /// <summary>
    /// Perfil del usuario autenticado. <c>permisos</c> incluye los <b>códigos</b> de SuperIdentity
    /// (<c>GESTIONAR_PROPUESTAS_PODA</c>, <c>GESTIONAR_PROPUESTAS_PODA_LIDER</c>) con los que el frontend decide qué
    /// mostrar; <c>roles</c> son los nombres de rol (informativos: el backend autoriza solo por permisos).
    /// </summary>
    [HttpGet]
    [Authorize]
    public async Task<ActionResult<object>> Obtener(CancellationToken cancellationToken = default)
    {
        var documento = _currentUser.Documento;
        var identidad = await _identityService.ObtenerPersonaAsync(documento, cancellationToken);
        var esJefe = await _organizacionService.EsJefeInmediatoAsync(documento, cancellationToken);
        var colaboradores = await _organizacionService.ObtenerDocumentosColaboradoresAsync(documento, cancellationToken);

        // La brigada se reconoce por el permiso (923), igual que en las políticas; la identidad solo suma.
        var gestionar = (await _autorizacion.AuthorizeAsync(User, Permisos.PropuestaGestionar)).Succeeded;
        var lider = (await _autorizacion.AuthorizeAsync(User, Permisos.PropuestaGestionarLider)).Succeeded;
        var esMiembroComite = identidad?.EsMiembroComite == true || gestionar;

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

        if (gestionar)
        {
            permisos.Add(CodigosPermiso.GestionarPropuestasPoda);
        }

        if (lider)
        {
            permisos.Add(CodigosPermiso.GestionarPropuestasPodaLider);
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
            permisos = permisos.Distinct().ToList(),
            roles = NombresDeRol()
        });
    }

    /// <summary>Nombres de rol del token; los del proveedor fake (<c>COMITE</c>…) se muestran con el nombre de SuperIdentity.</summary>
    private List<string> NombresDeRol()
        => ClaimsUsuario.Roles(User)
            .Select(r => r.ToUpperInvariant() switch
            {
                RolUsuarioSimulado.Comite or RolUsuarioSimulado.JefeYComite => NombresRol.MiembroBrigada,
                RolUsuarioSimulado.Colaborador or RolUsuarioSimulado.Jefe => NombresRol.Colaborador,
                _ => r
            })
            .Distinct()
            .ToList();
}
