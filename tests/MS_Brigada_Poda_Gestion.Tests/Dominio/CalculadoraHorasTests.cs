using BrigadaDePoda.Api.Domain.Servicios;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Dominio;

/// <summary>Regla R-CALC: factor mensual y horas en juego (specificación §4.2).</summary>
public class CalculadoraHorasTests
{
    private static CalculadoraHoras CrearCalculadora(
        decimal diasHabiles = 22m,
        decimal semanasPorMes = 4.33m)
        => new(new Dictionary<string, decimal>
        {
            [CalculadoraHoras.ParametroDiasHabiles] = diasHabiles,
            [CalculadoraHoras.ParametroSemanasPorMes] = semanasPorMes
        });

    [Theory]
    [InlineData("diaria", 22)]
    [InlineData("semanal", 4.33)]
    [InlineData("mensual", 1)]
    public void ResolverFactor_UsaElValorDeLaFrecuencia(string frecuencia, double esperado)
    {
        var calculadora = CrearCalculadora();

        calculadora.ResolverFactor(frecuencia, null).Should().Be((decimal)esperado);
    }

    [Fact]
    public void ResolverFactor_PorEventos_UsaLosEventosAlMes()
    {
        var calculadora = CrearCalculadora();

        calculadora.ResolverFactor("por_eventos", 3m).Should().Be(3m);
    }

    [Fact]
    public void ResolverFactor_PorEventos_SinEventos_CaeAUno()
    {
        var calculadora = CrearCalculadora();

        calculadora.ResolverFactor("por_eventos", null).Should().Be(1m);
    }

    [Fact]
    public void ResolverFactor_FrecuenciaDesconocida_CaeAUno()
    {
        var calculadora = CrearCalculadora();

        calculadora.ResolverFactor("trimestral", null).Should().Be(1m);
    }

    [Fact]
    public void ResolverFactor_UsaLosParametrosConfigurables()
    {
        var calculadora = CrearCalculadora(diasHabiles: 20m, semanasPorMes: 4m);

        calculadora.ResolverFactor("diaria", null).Should().Be(20m);
        calculadora.ResolverFactor("semanal", null).Should().Be(4m);
    }

    [Fact]
    public void Calcular_Semanal_MultiplicaMinutosVecesFactorYPersonas()
    {
        var calculadora = CrearCalculadora();

        var resultado = calculadora.Calcular("semanal", 2m, 90m, 3m, null);

        // 90 min x 2 veces x 4.33 / 60 = 12.99 h por persona; x 3 personas = 38.97 h
        resultado.HorasMesPorPersona.Should().Be(12.99m);
        resultado.HorasMesTotal.Should().Be(38.97m);
        resultado.HorasAnoTotal.Should().Be(467.64m);
        resultado.DatosIncompletos.Should().BeFalse();
    }

    [Fact]
    public void Calcular_SinPersonas_QuedaMarcadaComoIncompletaYSinHoras()
    {
        var calculadora = CrearCalculadora();

        var resultado = calculadora.Calcular("semanal", 2m, 90m, null, null);

        resultado.DatosIncompletos.Should().BeTrue();
        resultado.HorasMesTotal.Should().Be(0m);
    }

    [Fact]
    public void Calcular_SinMinutosPorVez_QuedaMarcadaComoIncompleta()
    {
        var calculadora = CrearCalculadora();

        var resultado = calculadora.Calcular("semanal", 2m, null, 3m, null);

        resultado.DatosIncompletos.Should().BeTrue();
        resultado.HorasMesTotal.Should().Be(0m);
    }

    [Fact]
    public void Calcular_Mensual_NoMultiplicaPorVeces()
    {
        var calculadora = CrearCalculadora();

        var resultado = calculadora.Calcular("mensual", 3m, 60m, 1m, null);

        // 60 min x 3 veces x 1 / 60 = 3 h
        resultado.HorasMesTotal.Should().Be(3m);
    }

    [Fact]
    public void Calcular_Diaria_UsaLosDiasHabilesDelParametro()
    {
        var calculadora = CrearCalculadora(diasHabiles: 22m);

        var resultado = calculadora.Calcular("diaria", 1m, 60m, 1m, null);

        // 60 min x 1 vez x 22 dias / 60 = 22 h
        resultado.HorasMesTotal.Should().Be(22m);
    }
}
