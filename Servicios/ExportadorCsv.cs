using System.Globalization;
using System.Text;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>
/// Genera la exportacion del backlog en CSV.
/// El separador es `;` (convencion local) y el archivo lleva BOM UTF-8 para que Excel lo abra
/// con los acentos correctos.
/// </summary>
public class ExportadorCsv
{
    /// <summary>Columnas de la exportacion, en el mismo orden que la tabla del backlog.</summary>
    public static readonly string[] Columnas =
    {
        "Id",
        "Actividad o proceso",
        "Autor",
        "Documento",
        "Tipo de situacion",
        "Frecuencia",
        "Veces",
        "Minutos por vez",
        "Personas",
        "Horas al mes",
        "Horas al ano",
        "Camino sugerido",
        "Camino decidido",
        "Proceso",
        "Criticidad",
        "Puntaje",
        "Grupo de duplicados",
        "Macroproyecto / proyecto",
        "Estado",
        "Requiere aprobacion",
        "Accion a tomar",
        "Responsable",
        "Ola",
        "Fecha de radicado"
    };

    /// <summary>
    /// Construye el CSV a partir de las filas ya proyectadas.
    /// </summary>
    public static string Construir(IEnumerable<IReadOnlyList<string?>> filas)
    {
        var constructor = new StringBuilder();
        constructor.AppendLine(string.Join(';', Columnas));

        foreach (var fila in filas)
        {
            constructor.AppendLine(string.Join(';', fila.Select(Escapar)));
        }

        return constructor.ToString();
    }

    /// <summary>
    /// Escapa un valor: entre comillas si contiene el separador, comillas o salto de linea,
    /// duplicando las comillas internas (formato RFC 4180).
    /// </summary>
    private static string Escapar(string? valor)
    {
        if (string.IsNullOrEmpty(valor))
        {
            return string.Empty;
        }

        var requiereComillas = valor.Contains(';') || valor.Contains('"') || valor.Contains('\n') || valor.Contains('\r');

        if (!requiereComillas)
        {
            return valor;
        }

        return $"\"{valor.Replace("\"", "\"\"")}\"";
    }

    /// <summary>Formato numérico invariante (punto decimal) para las columnas calculadas.</summary>
    public static string Numero(decimal? valor)
        => valor?.ToString("0.##", CultureInfo.InvariantCulture) ?? string.Empty;
}
