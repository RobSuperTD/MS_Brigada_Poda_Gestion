using BrigadaDePoda.Api.Servicios;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_De_Poda.Tests.Servicios;

/// <summary>Exportación del backlog en CSV (US-CM-01).</summary>
public class ExportadorCsvTests
{
    [Fact]
    public void Construir_EscribeLaCabeceraConLasColumnasDefinidas()
    {
        var csv = ExportadorCsv.Construir(Array.Empty<IReadOnlyList<string?>>());

        var lineas = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lineas.Should().HaveCount(1);
        lineas[0].Should().Be(string.Join(';', ExportadorCsv.Columnas));
    }

    [Fact]
    public void Construir_EscribeUnaFilaPorPropuesta()
    {
        var filas = new List<IReadOnlyList<string?>>
        {
            new string?[] { "1", "Consolidar ventas", "Autor" },
            new string?[] { "2", "Actas de salida", "Otro" }
        };

        var csv = ExportadorCsv.Construir(filas);

        var lineas = csv.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        lineas.Should().HaveCount(3);
        lineas[1].Should().Be("1;Consolidar ventas;Autor");
        lineas[2].Should().Be("2;Actas de salida;Otro");
    }

    [Fact]
    public void Construir_EnvuelveEnComillasLosValoresConSeparador()
    {
        var filas = new List<IReadOnlyList<string?>>
        {
            new string?[] { "1", "Ventas; Consolidado", "Autor" }
        };

        var csv = ExportadorCsv.Construir(filas);

        csv.Should().Contain("\"Ventas; Consolidado\"");
    }

    [Fact]
    public void Construir_DuplicaLasComillasInternas()
    {
        var filas = new List<IReadOnlyList<string?>>
        {
            new string?[] { "1", "El Comite dijo \"si\"", "Autor" }
        };

        var csv = ExportadorCsv.Construir(filas);

        csv.Should().Contain("\"El Comite dijo \"\"si\"\"\"");
    }

    [Fact]
    public void Construir_DejaEnBlancoLosValoresNulos()
    {
        var filas = new List<IReadOnlyList<string?>>
        {
            new string?[] { "1", null, "" }
        };

        var csv = ExportadorCsv.Construir(filas);

        csv.Should().Contain("1;;", Exactly.Once());
    }

    [Fact]
    public void Construir_EnvuelveEnComillasLosValoresConSaltoDeLinea()
    {
        var filas = new List<IReadOnlyList<string?>>
        {
            new string?[] { "1", "Linea 1\nLinea 2", "Autor" }
        };

        var csv = ExportadorCsv.Construir(filas);

        csv.Should().Contain("\"Linea 1\nLinea 2\"");
    }

    [Theory]
    [InlineData(38.97, "38.97")]
    [InlineData(120.0, "120")]
    [InlineData(null, "")]
    public void Numero_UsaPuntoDecimalYOmiteLosValoresAusentes(double? valor, string esperado)
    {
        ExportadorCsv.Numero(valor.HasValue ? (decimal)valor.Value : null).Should().Be(esperado);
    }
}
