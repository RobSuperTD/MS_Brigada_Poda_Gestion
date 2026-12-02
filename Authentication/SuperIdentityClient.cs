using System.Text;
using System.Text.Json;
using BrigadaDePoda.Api.Authentication;

namespace BrigadaDePoda.Api.Authentication;

public class SuperIdentityClient : ISuperIdentityClient
{
    private readonly HttpClient _http;
    private readonly Lazy<string> _appToken;
    private readonly Lazy<string> _baseUrl;

    public SuperIdentityClient(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        _appToken = new Lazy<string>(() => configuration["SuperIdentity:AppToken"]
            ?? throw new InvalidOperationException("SuperIdentity:AppToken is not configured."));
        _baseUrl = new Lazy<string>(() => (configuration["SuperIdentity:Url"]
            ?? throw new InvalidOperationException("SuperIdentity:Url is not configured.")).TrimEnd('/'));
    }

    public Task<HttpResponseMessage> ValidarUsuario(string documento) =>
        _http.SendAsync(CreateRequest(HttpMethod.Post, "Api/Auth/ValidarUsuario", new { documento }));

    public Task<HttpResponseMessage> EnviarToken(string documento, int idMetodo) =>
        _http.SendAsync(CreateRequest(HttpMethod.Post, "Api/Auth/EnviarToken", new { documento, idMetodo }));

    public Task<HttpResponseMessage> VerificarToken(string documento, string token, string idSesion) =>
        _http.SendAsync(CreateRequest(HttpMethod.Post, "Api/Auth/VerificarToken", new { documento, token, idSesion }));

    public Task<HttpResponseMessage> LoginDirecto(string documento) =>
        _http.SendAsync(CreateRequest(HttpMethod.Post, "Api/Auth/LoginDirecto", new { documento }));

    public Task<HttpResponseMessage> RefreshToken(string? cookieHeader)
    {
        var request = CreateRequest(HttpMethod.Post, "Api/Auth/RefreshToken");
        AddCookieHeader(request, cookieHeader);
        return _http.SendAsync(request);
    }

    public Task<HttpResponseMessage> SilentLogin(string? cookieHeader)
    {
        var request = CreateRequest(HttpMethod.Post, "Api/Auth/SilentLogin");
        AddCookieHeader(request, cookieHeader);
        return _http.SendAsync(request);
    }

    public Task<HttpResponseMessage> CerrarSesion(string? cookieHeader, bool global = false)
    {
        var path = $"Api/Auth/CerrarSesion{(global ? "?global=true" : string.Empty)}";
        var request = CreateRequest(HttpMethod.Post, path);
        AddCookieHeader(request, cookieHeader);
        return _http.SendAsync(request);
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, object? body = null)
    {
        var request = new HttpRequestMessage(method, $"{_baseUrl.Value}/{path}");
        request.Headers.Add("App-Token", _appToken.Value);

        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        }

        return request;
    }

    private static void AddCookieHeader(HttpRequestMessage request, string? cookieHeader)
    {
        if (!string.IsNullOrWhiteSpace(cookieHeader))
        {
            request.Headers.Add("Cookie", cookieHeader);
        }
    }
}
