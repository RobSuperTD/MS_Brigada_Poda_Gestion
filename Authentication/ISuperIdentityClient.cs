namespace BrigadaDePoda.Api.Authentication;

public interface ISuperIdentityClient
{
    Task<HttpResponseMessage> ValidarUsuario(string documento);
    Task<HttpResponseMessage> EnviarToken(string documento, int idMetodo);
    Task<HttpResponseMessage> VerificarToken(string documento, string token, string idSesion);
    Task<HttpResponseMessage> LoginDirecto(string documento);
    Task<HttpResponseMessage> RefreshToken(string? cookieHeader);
    Task<HttpResponseMessage> SilentLogin(string? cookieHeader);
    Task<HttpResponseMessage> CerrarSesion(string? cookieHeader, bool global = false);
}
