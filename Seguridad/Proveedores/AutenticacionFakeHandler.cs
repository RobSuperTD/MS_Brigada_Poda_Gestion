using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Seguridad.Proveedores;

/// <summary>
/// Esquema de autenticación del proveedor fake: resuelve el usuario simulado a partir de la
/// cabecera <c>X-Usuario-Fake</c> (o del usuario por defecto) y construye sus claims.
/// </summary>
public class AutenticacionFakeHandler : AuthenticationHandler<OpcionesAutenticacionFake>
{
    /// <summary>Cabecera que permite cambiar de usuario simulado.</summary>
    public const string CabeceraUsuario = "X-Usuario-Fake";

    public AutenticacionFakeHandler(
        IOptionsMonitor<OpcionesAutenticacionFake> options,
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
            : Options.UsuarioPorDefecto;

        if (string.IsNullOrWhiteSpace(documento))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        // Un documento que no está en la lista de usuarios simulados entra igual, pero como
        // colaborador sin datos: sirve para probar el caso "actor desconocido".
        var usuario = Options.Buscar(documento) ?? new UsuarioSimulado
        {
            Documento = documento.Trim(),
            Nombre = $"Usuario simulado {documento.Trim()}",
            Rol = RolUsuarioSimulado.Colaborador
        };

        var claims = new List<Claim>
        {
            new("sub", usuario.Documento),
            new(ClaimTypes.NameIdentifier, usuario.Documento),
            new("nombre", usuario.Nombre),
            new(ClaimTypes.Name, usuario.Nombre),
            new("rol", usuario.Rol),
            new(ClaimTypes.Role, usuario.Rol),
            new("permisos", string.Join(",", Options.PermisosDe(usuario)))
        };

        if (!string.IsNullOrWhiteSpace(usuario.Correo))
        {
            claims.Add(new Claim("correo", usuario.Correo));
        }

        if (!string.IsNullOrWhiteSpace(usuario.Cargo))
        {
            claims.Add(new Claim("cargo", usuario.Cargo));
        }

        if (!string.IsNullOrWhiteSpace(usuario.Nivel))
        {
            claims.Add(new Claim("nivel", usuario.Nivel));
        }

        if (!string.IsNullOrWhiteSpace(usuario.Area))
        {
            claims.Add(new Claim("area", usuario.Area));
        }

        if (!string.IsNullOrWhiteSpace(usuario.Subarea))
        {
            claims.Add(new Claim("subarea", usuario.Subarea));
        }

        var identidad = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identidad);

        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }
}
