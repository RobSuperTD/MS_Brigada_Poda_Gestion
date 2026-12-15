using ClosedXML.Excel;
using BrigadaDePoda.Api.Servicios;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>Exportación del backlog en Excel (US-CM-01).</summary>
public class ExportadorXlsxTests
{
    [Fact]
    public void Construir_EscribeLaCabeceraConLasColumnasDefinidas()
    {
        var archivo = ExportadorXlsx.Construir("Backlog", Array.Empty<IReadOnlyList<object?>>());

        using var libro = new XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet("Backlog");

        hoja.Cell(1, 1).GetString().Should().Be("Id");
        hoja.Cell(1, ExportadorXlsx.Columnas.Length).GetString()
            .Should().Be("Fecha de radicado");
        hoja.LastRowUsed()!.RowNumber().Should().Be(1);
    }

    [Fact]
    public void Construir_EscribeUnaFilaPorPropuesta()
    {
        var filas = new List<IReadOnlyList<object?>>
        {
            new object?[] { 1, "Consolidar ventas", "Autor", "123", null, null, 2, 90, 3, 38.97m, 467.64m },
            new object?[] { 2, "Actas de salida", "Otro", "456", null, null, 5, 10, 1, 3.61m, 43.32m }
        };

        var archivo = ExportadorXlsx.Construir("Backlog", filas);

        using var libro = new XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet("Backlog");

        hoja.LastRowUsed()!.RowNumber().Should().Be(3);
        hoja.Cell(2, 2).GetString().Should().Be("Consolidar ventas");
        hoja.Cell(3, 2).GetString().Should().Be("Actas de salida");
    }

    [Fact]
    public void Construir_MantieneLosNumerosComoNumeros()
    {
        var filas = new List<IReadOnlyList<object?>>
        {
            new object?[] { 1, "Consolidar ventas", "Autor", "123", null, null, 2, 90, 3, 38.97m, 467.64m }
        };

        var archivo = ExportadorXlsx.Construir("Backlog", filas);

        using var libro = new XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet("Backlog");

        hoja.Cell(2, 10).GetDouble().Should().Be(38.97);
    }

    [Fact]
    public void Construir_LasCeldasVaciasQuedanEnBlanco()
    {
        var filas = new List<IReadOnlyList<object?>>
        {
            new object?[] { 1, "Consolidar ventas", null, "123" }
        };

        var archivo = ExportadorXlsx.Construir("Backlog", filas);

        using var libro = new XLWorkbook(new MemoryStream(archivo));
        var hoja = libro.Worksheet("Backlog");

        hoja.Cell(2, 3).IsEmpty().Should().BeTrue();
    }

    [Fact]
    public void Construir_ElArchivoEsUnXlsxValido()
    {
        var archivo = ExportadorXlsx.Construir("Backlog", Array.Empty<IReadOnlyList<object?>>());

        // Firma de un archivo ZIP (los .xlsx son paquetes Open Packaging Conventions).
        archivo.Take(2).Should().Equal((byte)'P', (byte)'K');
        archivo.Length.Should().BeGreaterThan(1000);
    }
}
