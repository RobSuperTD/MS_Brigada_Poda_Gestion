using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>
/// Normaliza texto para compararlo con los catálogos: sin mayúsculas, sin tildes y sin espacios
/// sobrantes (tanda 3 §3.3).
/// </summary>
public static partial class NormalizadorTexto
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        var descompuesto = texto.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(descompuesto.Length);
        foreach (var c in descompuesto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(c);
            }
        }

        var sinTildes = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        return Espacios().Replace(sinTildes, " ").Trim();
    }

    /// <summary>Quita las aclaraciones entre paréntesis: «Un problema (algo falla…)» → «Un problema».</summary>
    public static string SinParentesis(string? texto)
        => string.IsNullOrWhiteSpace(texto) ? string.Empty : Parentesis().Replace(texto, " ").Trim();

    /// <summary>Separa una selección múltiple por <c>;</c>, sin vacíos ni repetidos.</summary>
    public static IReadOnlyList<string> SepararSeleccion(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return Array.Empty<string>();
        }

        var vistos = new HashSet<string>();
        var resultado = new List<string>();
        foreach (var parte in texto.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (vistos.Add(Normalizar(parte)))
            {
                resultado.Add(parte);
            }
        }

        return resultado;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex Espacios();

    [GeneratedRegex(@"\([^)]*\)")]
    private static partial Regex Parentesis();
}
