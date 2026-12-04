using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Seguridad.Proveedores;

/// <summary>
/// Esquema de autenticación del proveedor fake: resuelve el usuario simulado a partir del
/// token de sesión (<c>Authorization: Bearer</c>), de la cabecera <c>X-Usuario-Fake</c>
/// (para pruebas y curl) o del usuario por defecto configurado, y construye sus claims.
/// </summary>
public class AutenticacionFakeHandler : AuthenticationHandler<OpcionesAutenticacionFake>
{
    /// <summary>Cabecera que permite cambiar de usuario simulado sin iniciar sesión.</summary>
    public const string CabeceraUsuario = "X-Usuario-Fake";

    private const string PrefijoBearer = "Bearer ";

    private readonly EmisorTokenFake _emisor;

    public AutenticacionFakeHandler(
        IOptionsMonitor<OpcionesAutenticacionFake> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        EmisorTokenFake emisor)
        : base(options, logger, encoder)
    {
        _emisor = emisor;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var documento = ResolverDocumento();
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

    /// <summary>
    /// Documento del usuario simulado de la petición. Primero se mira el token de sesión
    /// (el camino del login); si no viene, la cabecera de desarrollo y, por último, el
    /// usuario por defecto. Un token presente pero inválido no autentica.
    /// </summary>
    private string? ResolverDocumento()
    {
        var autorizacion = Request.Headers.Authorization.ToString();

        if (autorizacion.StartsWith(PrefijoBearer, StringComparison.OrdinalIgnoreCase))
        {
            var token = autorizacion[PrefijoBearer.Length..].Trim();
            return _emisor.IntentarObtenerDocumento(token, out var documento) ? documento : null;
        }

        if (Options.PermitirCambioPorCabecera
            && Request.Headers.TryGetValue(CabeceraUsuario, out var cabecera))
        {
            return cabecera.ToString();
        }

        return Options.UsuarioPorDefecto;
    }
}
