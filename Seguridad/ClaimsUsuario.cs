using System.Security.Claims;

namespace BrigadaDePoda.Api.Seguridad;

/// <summary>Lectura de los claims de SuperIdentity: <c>permisos</c> (códigos) y <c>rol</c> (nombres).</summary>
public static class ClaimsUsuario
{
    private static readonly char[] Separadores = { ',', ';' };

    /// <summary>Permisos del token. Los códigos de SuperIdentity no tienen espacios; se admite coma, punto y coma o espacio.</summary>
    public static IReadOnlyCollection<string> Permisos(ClaimsPrincipal? usuario)
        => Valores(usuario, new[] { "permisos" }, separarPorEspacio: true);

    /// <summary>Nombres de rol del token (pueden tener espacios: «Miembro de brigada»), uno por claim o separados por coma.</summary>
    public static IReadOnlyCollection<string> Roles(ClaimsPrincipal? usuario)
        => Valores(usuario, new[] { "rol", ClaimTypes.Role }, separarPorEspacio: false);

    private static IReadOnlyCollection<string> Valores(ClaimsPrincipal? usuario, string[] tipos, bool separarPorEspacio)
    {
        if (usuario is null)
        {
            return Array.Empty<string>();
        }

        var separadores = separarPorEspacio ? Separadores.Append(' ').ToArray() : Separadores;
        return usuario.Claims
            .Where(c => tipos.Contains(c.Type))
            .SelectMany(c => c.Value.Split(separadores, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
