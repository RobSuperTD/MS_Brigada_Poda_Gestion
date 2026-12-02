using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Seguridad;

public class OpcionesAutenticacionSimulada : AuthenticationSchemeOptions
{
    /// <summary>Documento del usuario simulado por defecto.</summary>
    public string Documento { get; set; } = "1000000301";

    /// <summary>Nombre del usuario simulado.</summary>
    public string Nombre { get; set; } = "Usuario Simulado";

    /// <summary>Rol simulado (COMITE, JEFE o vacio).</summary>
    public string? Rol { get; set; }

    /// <summary>Permisos simulados.</summary>
    public string Permisos { get; set; } = string.Empty;

    /// <summary>
    /// Permite cambiar el usuario simulado por peticion con la cabecera X-Usuario-Simulado
    /// (solo disponible en ambientes de desarrollo).
    /// </summary>
    public bool PermitirCambioPorCabecera { get; set; } = true;
}

/// <summary>
/// Autenticacion simulada para desarrollo local: permite ejercitar el flujo completo
/// (colaborador / comite / jefe) sin depender de SuperIdentity.
/// Solo se registra cuando Auth:Simular = true y unicamente en Development.
/// </summary>
public class AutenticacionSimuladaHandler : AuthenticationHandler<OpcionesAutenticacionSimulada>
{
    public const string Esquema = "Simulada";
    public const string CabeceraUsuario = "X-Usuario-Simulado";

    public AutenticacionSimuladaHandler(
        IOptionsMonitor<OpcionesAutenticacionSimulada> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var documento = Options.PermitirCambioPorCabecera
                       && Request.Headers.TryGetValue(CabeceraUsuario, out var cabecera)
            ? cabecera.ToString()
            : Options.Documento;

        if (string.IsNullOrWhiteSpace(documento))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new List<Claim>
        {
            new("sub", documento),
            new("nombre", Options.Nombre),
            new(ClaimTypes.NameIdentifier, documento),
            new(ClaimTypes.Name, Options.Nombre)
        };

        if (!string.IsNullOrWhiteSpace(Options.Rol))
        {
            claims.Add(new Claim("rol", Options.Rol));
            claims.Add(new Claim(ClaimTypes.Role, Options.Rol));
        }

        if (!string.IsNullOrWhiteSpace(Options.Permisos))
        {
            claims.Add(new Claim("permisos", Options.Permisos));
        }

        var identidad = new ClaimsIdentity(claims, Esquema);
        var principal = new ClaimsPrincipal(identidad);

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Esquema)));
    }
}
