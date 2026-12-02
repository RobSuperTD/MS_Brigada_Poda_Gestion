using System.Security.Claims;

namespace BrigadaDePoda.Api.Seguridad;

/// <summary>Usuario autenticado actual (resuelto desde el JWT de SuperIdentity).</summary>
public interface ICurrentUser
{
    /// <summary>Número de documento del usuario (claim `sub`).</summary>
    string Documento { get; }

    string Nombre { get; }

    /// <summary>Rol de SuperIdentity (claim `rol`).</summary>
    string? Rol { get; }

    bool EsAutenticado { get; }

    /// <summary>Permisos declarados en el token (claim `permisos`).</summary>
    IReadOnlyCollection<string> Permisos { get; }
}

public class CurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUser(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    private ClaimsPrincipal? Principal => _httpContextAccessor.HttpContext?.User;

    public string Documento =>
        Principal?.FindFirst("sub")?.Value
        ?? Principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value
        ?? string.Empty;

    public string Nombre =>
        Principal?.FindFirst("nombre")?.Value
        ?? Principal?.FindFirst(ClaimTypes.Name)?.Value
        ?? Documento;

    public string? Rol =>
        Principal?.FindFirst("rol")?.Value
        ?? Principal?.FindFirst(ClaimTypes.Role)?.Value;

    public bool EsAutenticado => Principal?.Identity?.IsAuthenticated == true;

    public IReadOnlyCollection<string> Permisos
    {
        get
        {
            var claim = Principal?.FindFirst("permisos")?.Value;
            if (string.IsNullOrWhiteSpace(claim))
            {
                return Array.Empty<string>();
            }

            return claim
                .Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(p => p.Trim())
                .Where(p => p.Length > 0)
                .ToArray();
        }
    }
}
