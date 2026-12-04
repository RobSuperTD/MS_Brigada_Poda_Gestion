using System.Text.RegularExpressions;
using BrigadaDePoda.Api.Authentication;
using BrigadaDePoda.Api.Authentication.DTOs;
using BrigadaDePoda.Api.Seguridad.Proveedores;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private const string MensajeCedulaNoRegistrada =
        "El documento no corresponde a un usuario habilitado.";

    private readonly ISuperIdentityClient _identity;
    private readonly IProveedorAutenticacion _proveedor;
    private readonly OpcionesAutenticacionFake _fake;
    private readonly EmisorTokenFake _emisor;

    public AuthController(
        ISuperIdentityClient identity,
        IProveedorAutenticacion proveedor,
        IOptions<OpcionesAutenticacionFake> fake,
        EmisorTokenFake emisor)
    {
        _identity = identity;
        _proveedor = proveedor;
        _fake = fake.Value;
        _emisor = emisor;
    }

    [HttpPost("validar-usuario")]
    public async Task<IActionResult> ValidarUsuario([FromBody] ValidarUsuarioRequest request)
    {
        if (EsFake)
        {
            return FlujoNoDisponibleEnFake();
        }

        var response = await _identity.ValidarUsuario(request.Documento);
        return await ProxyResponse(response);
    }

    [HttpPost("enviar-token")]
    public async Task<IActionResult> EnviarToken([FromBody] EnviarTokenRequest request)
    {
        if (EsFake)
        {
            return FlujoNoDisponibleEnFake();
        }

        var response = await _identity.EnviarToken(request.Documento, request.IdMetodo);
        return await ProxyResponse(response);
    }

    [HttpPost("verificar-token")]
    public async Task<IActionResult> VerificarToken([FromBody] VerificarTokenRequest request)
    {
        if (EsFake)
        {
            return FlujoNoDisponibleEnFake();
        }

        var response = await _identity.VerificarToken(request.Documento, request.Token, request.IdSesion);
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("login-directo")]
    public async Task<IActionResult> LoginDirecto([FromBody] LoginDirectoRequest request)
    {
        if (EsFake)
        {
            return LoginFake(request.Documento);
        }

        var response = await _identity.LoginDirecto(request.Documento);
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        if (EsFake)
        {
            return RenovarTokenFake();
        }

        var response = await _identity.RefreshToken(Request.Headers.Cookie.ToString());
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("silent")]
    public async Task<IActionResult> Silent()
    {
        if (EsFake)
        {
            return RenovarTokenFake();
        }

        var response = await _identity.SilentLogin(Request.Headers.Cookie.ToString());
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("cerrar-sesion")]
    public async Task<IActionResult> CerrarSesion([FromQuery] bool global = false)
    {
        if (EsFake)
        {
            // La sesion fake vive en el token del navegador: no hay nada que revocar.
            return Ok(new { mensaje = "Sesion cerrada." });
        }

        var response = await _identity.CerrarSesion(Request.Headers.Cookie.ToString(), global);
        return await ProxyResponse(response);
    }

    /// <summary>Indica si el proveedor de autenticación activo es el fake (desarrollo).</summary>
    private bool EsFake => _proveedor.Nombre == SeleccionProveedorAutenticacion.ProveedorFake;

    /// <summary>
    /// Login del proveedor fake: se entra solo con la cédula de un usuario simulado, sin
    /// contraseña ni código de doble factor, y se devuelve el token de sesión.
    /// </summary>
    private IActionResult LoginFake(string documento)
    {
        var usuario = _fake.Buscar(documento);
        if (usuario is null)
        {
            return Unauthorized(new { mensaje = MensajeCedulaNoRegistrada });
        }

        return Ok(new { data = new { accessToken = _emisor.Emitir(usuario) } });
    }

    /// <summary>Renueva el token de sesión fake a partir del token vigente de la petición.</summary>
    private IActionResult RenovarTokenFake()
    {
        var autorizacion = Request.Headers.Authorization.ToString();
        if (!autorizacion.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)
            || !_emisor.IntentarObtenerDocumento(autorizacion["Bearer ".Length..].Trim(), out var documento))
        {
            return Unauthorized(new { mensaje = "La sesion no es valida o ya expiro." });
        }

        var usuario = _fake.Buscar(documento);
        if (usuario is null)
        {
            return Unauthorized(new { mensaje = MensajeCedulaNoRegistrada });
        }

        return Ok(new { data = new { accessToken = _emisor.Emitir(usuario) } });
    }

    /// <summary>El proveedor fake no tiene flujo de contacto ni de doble factor.</summary>
    private IActionResult FlujoNoDisponibleEnFake()
        => Unauthorized(new
        {
            mensaje = "El proveedor de autenticacion fake ingresa solo con el documento, sin codigo de verificacion."
        });

    private static async Task<IActionResult> ProxyResponse(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();
        var contentType = response.Content.Headers.ContentType?.ToString() ?? "application/json";
        return new ContentResult
        {
            StatusCode = (int)response.StatusCode,
            Content = body,
            ContentType = contentType
        };
    }

    private async Task<IActionResult> ProxyResponseWithCookies(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            foreach (var cookie in cookies)
            {
                Response.Headers.Append("Set-Cookie", NormalizeCookiePath(cookie));
            }
        }

        return await ProxyResponse(response);
    }

    private static string NormalizeCookiePath(string setCookieHeader)
    {
        var cookie = Regex.Replace(
            setCookieHeader,
            @"Path=[^;,\s]+",
            "Path=/",
            RegexOptions.IgnoreCase);

        return Regex.Replace(
            cookie,
            @"Domain=[^;,\s]+;?",
            string.Empty,
            RegexOptions.IgnoreCase);
    }
}
