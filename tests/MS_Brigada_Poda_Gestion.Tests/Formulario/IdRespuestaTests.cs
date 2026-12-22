using BrigadaDePoda.Api.Domain.Formulario;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Formulario;

/// <summary>El ID de respuesta es texto («13», «EI-114»): normalización y orden natural.</summary>
public class IdRespuestaTests
{
    [Theory]
    [InlineData("13", "13")]
    [InlineData("  EI-114 ", "EI-114")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void Normalizar_QuitaLosEspacios_YDevuelveNullSiQuedaVacio(string? entrada, string? esperado)
        => IdRespuesta.Normalizar(entrada).Should().Be(esperado);

    [Fact]
    public void OrdenNatural_NumericosPorValor_ConPrefijoPorPrefijoYNumero()
    {
        var ids = new[] { "NO-246", "100", "EI-114", "13", "EI-9", "9", "ABC", "EI-9" };

        var ordenados = ids.OrderBy(i => i, IdRespuesta.OrdenNatural).ToList();

        ordenados.Should().Equal("9", "13", "100", "ABC", "EI-9", "EI-9", "EI-114", "NO-246");
    }

    [Fact]
    public void OrdenNatural_NoEsLexicografico()
    {
        string.CompareOrdinal("100", "13").Should().BeNegative("como texto «100» va antes que «13»");
        IdRespuesta.OrdenNatural.Compare("100", "13").Should().BePositive("en orden natural 100 va después de 13");
    }

    [Fact]
    public void OrdenNatural_IdsMuyLargos_NoDesbordan()
    {
        var largo = new string('9', 40);

        IdRespuesta.OrdenNatural.Compare(largo, "1").Should().NotBe(0);
    }

    [Fact]
    public void Comparador_DistingueMayusculas_IgualQueElIndiceUnicoDeLaBase()
        => IdRespuesta.Comparador.Equals("EI-114", "ei-114").Should().BeFalse();
}
