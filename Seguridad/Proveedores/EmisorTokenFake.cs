using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BrigadaDePoda.Api.Seguridad.Proveedores;

/// <summary>
/// Emite y valida el token de sesión del proveedor fake: un JWT firmado con una clave local
/// (solo desarrollo) que representa la sesión de un usuario simulado.
/// <para>
/// El frontend lo guarda y lo envía como <c>Authorization: Bearer</c>, igual que haría con
/// el token de SuperIdentity; el proveedor fake no depende de SuperIdentity para nada.
/// </para>
/// </summary>
public class EmisorTokenFake
{
    private readonly OpcionesAutenticacionFake _opciones;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly JwtSecurityTokenHandler _manejador = new();

    public EmisorTokenFake(IOptions<OpcionesAutenticacionFake> opciones, IConfiguration configuracion)
    {
        _opciones = opciones.Value;
        _issuer = configuracion["Auth:Issuer"] ?? "superidentity";
        _audience = configuracion["Auth:Audience"] ?? "Brigada_Poda_Gestion";
    }

    /// <summary>Emite el token de sesión del usuario simulado.</summary>
    public string Emitir(UsuarioSimulado usuario)
    {
        var claims = new List<Claim>
        {
            new("sub", usuario.Documento),
            new("nombre", usuario.Nombre),
            new("rol", usuario.Rol),
            new("permisos", string.Join(",", _opciones.PermisosDe(usuario)))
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

        var token = new JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddHours(_opciones.HorasVigencia),
            signingCredentials: new SigningCredentials(Clave(), SecurityAlgorithms.HmacSha256));

        return _manejador.WriteToken(token);
    }

    /// <summary>
    /// Valida el token de sesión y devuelve el documento del usuario. Devuelve <c>false</c>
    /// si el token no es del proveedor fake, está vencido o la firma no corresponde.
    /// </summary>
    public bool IntentarObtenerDocumento(string token, out string documento)
    {
        documento = string.Empty;

        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(_opciones.ClaveFirma))
        {
            return false;
        }

        try
        {
            var principal = _manejador.ValidateToken(token, ParametrosValidacion(), out _);

            documento = principal.FindFirst("sub")?.Value
                        ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                        ?? string.Empty;

            return !string.IsNullOrWhiteSpace(documento);
        }
        catch
        {
            return false;
        }
    }

    private SymmetricSecurityKey Clave()
    {
        if (string.IsNullOrWhiteSpace(_opciones.ClaveFirma))
        {
            throw new InvalidOperationException(
                "El proveedor fake necesita `Auth:Fake:ClaveFirma` para firmar el token de sesión.");
        }

        return new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.ClaveFirma));
    }

    private TokenValidationParameters ParametrosValidacion() => new()
    {
        ValidateIssuer = true,
        ValidIssuer = _issuer,
        ValidateAudience = true,
        ValidAudience = _audience,
        ValidateLifetime = true,
        ClockSkew = TimeSpan.Zero,
        ValidateIssuerSigningKey = true,
        IssuerSigningKey = Clave()
    };
}
