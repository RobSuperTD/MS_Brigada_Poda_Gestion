using ClosedXML.Excel;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>
/// Genera la exportacion del backlog en un libro de Excel (.xlsx).
/// El libro lleva una hoja por cada alcance y respeta el mismo corte de filtros del listado.
/// </summary>
public class ExportadorXlsx
{
    /// <summary>Columnas de la exportacion, en el mismo orden que la tabla del backlog.</summary>
    public static readonly string[] Columnas =
    {
        "Id",
        "Actividad o proceso",
        "Autor",
        "Documento",
        "Tipo de situación",
        "Frecuencia",
        "Veces",
        "Minutos por vez",
        "Personas",
        "Horas al mes",
        "Horas al año",
        "Camino sugerido",
        "Camino decidido",
        "Proceso",
        "Criticidad",
        "Puntaje",
        "Grupo de duplicados",
        "Macroproyecto / proyecto",
        "Estado",
        "Requiere aprobación",
        "Acción a tomar",
        "Responsable",
        "Ola",
        "Fecha de radicado"
    };

    /// <summary>Fila de la exportacion: celdas en el orden de <see cref="Columnas"/>.</summary>
    /// <param name="Valores">Valores ya formateados (texto o numero).</param>
    public static byte[] Construir(string nombreHoja, IEnumerable<IReadOnlyList<object?>> filas)
    {
        using var libro = new XLWorkbook();
        var hoja = libro.Worksheets.Add(nombreHoja);

        var cabecera = hoja.Row(1);
        for (var columna = 0; columna < Columnas.Length; columna++)
        {
            cabecera.Cell(columna + 1).Value = Columnas[columna];
        }

        cabecera.Style.Font.Bold = true;
        cabecera.Style.Fill.BackgroundColor = XLColor.FromHtml("#0B2545");
        cabecera.Style.Font.FontColor = XLColor.White;
        cabecera.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

        var fila = 2;
        foreach (var valores in filas)
        {
            for (var columna = 0; columna < Columnas.Length && columna < valores.Count; columna++)
            {
                var valor = valores[columna];

                if (valor is null)
                {
                    continue;
                }

                hoja.Cell(fila, columna + 1).Value = XLCellValue.FromObject(valor);
            }

            fila++;
        }

        hoja.Row(1).Height = 22;
        hoja.SheetView.FreezeRows(1);

        for (var columna = 1; columna <= Columnas.Length; columna++)
        {
            hoja.Column(columna).AdjustToContents(10, 40);
        }

        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);

        return memoria.ToArray();
    }
}
