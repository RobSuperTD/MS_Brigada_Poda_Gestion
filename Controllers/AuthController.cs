using System.Text.RegularExpressions;
using BrigadaDePoda.Api.Authentication;
using BrigadaDePoda.Api.Authentication.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrigadaDePoda.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ISuperIdentityClient _identity;

    public AuthController(ISuperIdentityClient identity)
    {
        _identity = identity;
    }

    [HttpPost("validar-usuario")]
    public async Task<IActionResult> ValidarUsuario([FromBody] ValidarUsuarioRequest request)
    {
        var response = await _identity.ValidarUsuario(request.Documento);
        return await ProxyResponse(response);
    }

    [HttpPost("enviar-token")]
    public async Task<IActionResult> EnviarToken([FromBody] EnviarTokenRequest request)
    {
        var response = await _identity.EnviarToken(request.Documento, request.IdMetodo);
        return await ProxyResponse(response);
    }

    [HttpPost("verificar-token")]
    public async Task<IActionResult> VerificarToken([FromBody] VerificarTokenRequest request)
    {
        var response = await _identity.VerificarToken(request.Documento, request.Token, request.IdSesion);
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("login-directo")]
    public async Task<IActionResult> LoginDirecto([FromBody] LoginDirectoRequest request)
    {
        var response = await _identity.LoginDirecto(request.Documento);
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh()
    {
        var response = await _identity.RefreshToken(Request.Headers.Cookie.ToString());
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("silent")]
    public async Task<IActionResult> Silent()
    {
        var response = await _identity.SilentLogin(Request.Headers.Cookie.ToString());
        return await ProxyResponseWithCookies(response);
    }

    [HttpPost("cerrar-sesion")]
    public async Task<IActionResult> CerrarSesion([FromQuery] bool global = false)
    {
        var response = await _identity.CerrarSesion(Request.Headers.Cookie.ToString(), global);
        return await ProxyResponse(response);
    }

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
