using BrigadaDePoda.Api.Servicios.Externos;
using Microsoft.AspNetCore.Authorization;

namespace BrigadaDePoda.Api.Seguridad;

/// <summary>Requiere que el usuario pertenezca al Comite de Poda.</summary>
public class EsMiembroComiteRequirement : IAuthorizationRequirement
{
}

/// <summary>
/// Requiere alguno de los permisos indicados en el claim <c>permisos</c>: el nombre interno
/// (<c>propuesta.gestionar</c>) o el código de SuperIdentity (<c>GESTIONAR_PROPUESTAS_PODA</c>).
/// </summary>
public class PermisoRequirement : IAuthorizationRequirement
{
    public PermisoRequirement(params string[] aceptados)
    {
        Aceptados = aceptados;
    }

    public IReadOnlyCollection<string> Aceptados { get; }
}

public class PermisoHandler : AuthorizationHandler<PermisoRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext contexto, PermisoRequirement requisito)
    {
        var permisos = ClaimsUsuario.Permisos(contexto.User);
        if (contexto.User.Identity?.IsAuthenticated == true
            && requisito.Aceptados.Any(a => permisos.Contains(a, StringComparer.OrdinalIgnoreCase)))
        {
            contexto.Succeed(requisito);
        }

        return Task.CompletedTask;
    }
}

/// <summary>Requiere que el usuario tenga personas a su cargo (jefe inmediato).</summary>
public class EsJefeInmediatoRequirement : IAuthorizationRequirement
{
}

/// <summary>
/// Evaluacion de las policies de autorizacion.
/// Los atributos de rol (miembro del Comite / jefe inmediato) NO se persisten en este dominio:
/// se resuelven contra las fuentes externas (mock en v1) a traves de las interfaces.
/// </summary>
public class PoliticasAutorizacionHandler : AuthorizationHandler<IAuthorizationRequirement>
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public PoliticasAutorizacionHandler(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext contexto,
        IAuthorizationRequirement requisito)
    {
        var currentUser = ObtenerCurrentUser();
        if (currentUser is null || !currentUser.EsAutenticado)
        {
            return;
        }

        if (requisito is EsMiembroComiteRequirement)
        {
            var identityService = ObtenerServicios().GetRequiredService<IIdentityService>();
            if (await identityService.EsMiembroComiteAsync(currentUser.Documento))
            {
                contexto.Succeed(requisito);
            }

            return;
        }

        if (requisito is EsJefeInmediatoRequirement)
        {
            var organizacionService = ObtenerServicios().GetRequiredService<IOrganizacionService>();
            if (await organizacionService.EsJefeInmediatoAsync(currentUser.Documento))
            {
                contexto.Succeed(requisito);
            }
        }
    }

    private IServiceProvider ObtenerServicios()
        => _httpContextAccessor.HttpContext?.RequestServices
           ?? throw new InvalidOperationException("No hay contexto HTTP para evaluar la policy.");

    private ICurrentUser? ObtenerCurrentUser()
        => ObtenerServicios().GetService<ICurrentUser>();
}
