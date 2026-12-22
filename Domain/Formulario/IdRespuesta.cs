using System.Globalization;

namespace BrigadaDePoda.Api.Domain.Formulario;

/// <summary>
/// El ID de respuesta (<c>RES_ID_RESPUESTA</c>) es <b>texto</b>: el ID numérico de Forms como texto («13») o, en el histórico,
/// un código con prefijo («EI-114», «NO-246»). Es la llave de la ficha de gestión y de las rutas de la API.
/// </summary>
public static class IdRespuesta
{
    /// <summary>Longitud máxima admitida (la de la columna <c>pre_id_respuesta_formulario</c>).</summary>
    public const int LongitudMaxima = 50;

    /// <summary>Los IDs se comparan tal cual (con mayúsculas), igual que el índice único de PostgreSQL.</summary>
    public static readonly StringComparer Comparador = StringComparer.Ordinal;

    /// <summary>
    /// Orden «natural»: los IDs numéricos primero y por valor (13 &lt; 100, no «100» &lt; «13»); después los que traen
    /// prefijo, por prefijo y luego por el número que lo sigue (EI-9 &lt; EI-114).
    /// </summary>
    public static readonly IComparer<string> OrdenNatural = Comparer<string>.Create(CompararNatural);

    /// <summary>Quita los espacios de los extremos; <c>null</c> si queda vacío.</summary>
    public static string? Normalizar(string? valor)
    {
        var limpio = valor?.Trim();
        return string.IsNullOrEmpty(limpio) ? null : limpio;
    }

    private static int CompararNatural(string? a, string? b)
    {
        if (ReferenceEquals(a, b))
        {
            return 0;
        }

        if (a is null)
        {
            return -1;
        }

        if (b is null)
        {
            return 1;
        }

        var (prefijoA, numeroA) = Partir(a);
        var (prefijoB, numeroB) = Partir(b);

        // Sin prefijo (numéricos puros) antes que con prefijo.
        if (prefijoA.Length == 0 != (prefijoB.Length == 0))
        {
            return prefijoA.Length == 0 ? -1 : 1;
        }

        var porPrefijo = string.Compare(prefijoA, prefijoB, StringComparison.OrdinalIgnoreCase);
        if (porPrefijo != 0)
        {
            return porPrefijo;
        }

        if (numeroA is not null && numeroB is not null)
        {
            var porNumero = numeroA.Value.CompareTo(numeroB.Value);
            if (porNumero != 0)
            {
                return porNumero;
            }
        }
        else if (numeroA is null != (numeroB is null))
        {
            return numeroA is null ? 1 : -1;
        }

        return string.CompareOrdinal(a, b);
    }

    /// <summary>Separa el prefijo no numérico del número final («EI-114» → «EI-», 114).</summary>
    private static (string Prefijo, decimal? Numero) Partir(string id)
    {
        var inicio = id.Length;
        while (inicio > 0 && char.IsAsciiDigit(id[inicio - 1]))
        {
            inicio--;
        }

        var prefijo = id[..inicio];
        decimal? numero = inicio < id.Length && decimal.TryParse(
            id.AsSpan(inicio), NumberStyles.None, CultureInfo.InvariantCulture, out var n)
            ? n
            : null;
        return (prefijo, numero);
    }
}
