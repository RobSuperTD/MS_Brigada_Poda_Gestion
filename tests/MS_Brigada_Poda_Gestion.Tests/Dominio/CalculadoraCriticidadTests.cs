using BrigadaDePoda.Api.Domain.Servicios;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Dominio;

/// <summary>Reglas R-CRIT: puntaje y criticidad derivada (especificación §4.3).</summary>
public class CalculadoraCriticidadTests
{
    // El puntaje es la suma de cinco componentes:
    //   puntos_tipo_proceso + puntos_horas_ano + puntos_productividad + puntos_control_legal + puntos_calidad
    // Los tramos de horas, productividad, calidad y control arrancan en 1 punto.
    private const decimal PuntosSinTipoProceso = 4m;   // horas (0 h) + productividad (1) + calidad (1) + control (1)
    private const decimal PuntosSinControl = 1m;
    private const decimal PuntosSinTramoHoras = 6m;     // critico (3) + productividad (1) + calidad (1) + control (1)

    private readonly CalculadoraCriticidad _calculadora = new();

    [Theory]
    [InlineData("critico", 3)]
    [InlineData("estrategico", 2)]
    [InlineData("soporte", 1)]
    public void Calcular_UsaLosPuntosDelTipoDeProceso(string tipoProceso, int esperado)
    {
        var resultado = _calculadora.Calcular(tipoProceso, 0m, "no");

        resultado.Puntaje.Should().Be(esperado + PuntosSinTipoProceso);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(49, 1)]
    [InlineData(50, 2)]
    [InlineData(199, 2)]
    [InlineData(200, 3)]
    public void Calcular_UsaLosTramosDeHorasAnuales(decimal horasAno, int puntosEsperados)
    {
        var resultado = _calculadora.Calcular("critico", horasAno, "no");

        // Se aísla el tramo de horas restando los puntos fijos del resto de componentes.
        (resultado.Puntaje - PuntosSinTramoHoras).Should().Be(puntosEsperados);
    }

    [Theory]
    [InlineData("no", 1)]
    [InlineData("no_se", 2)]
    [InlineData("si", 3)]
    public void Calcular_UsaLosPuntosDelControlLegal(string control, int puntosEsperados)
    {
        var resultado = _calculadora.Calcular("critico", 0m, control);

        // critico (3) + horas (1) + productividad (1) + calidad (1) = 6 puntos fijos.
        (resultado.Puntaje - 6m).Should().Be(puntosEsperados);
    }

    [Fact]
    public void Calcular_SinTipoDeProceso_UsaElPuntajeMinimo()
    {
        var resultado = _calculadora.Calcular(null, 0m, "no");

        // Sin tipo de proceso se aplica el mínimo (1) más los cuatro componentes restantes.
        resultado.Puntaje.Should().Be(1 + PuntosSinTipoProceso);
    }

    [Fact]
    public void Calcular_SinControl_UsaElPuntajeMinimo()
    {
        var resultado = _calculadora.Calcular("critico", 0m, null);

        // critico (3) + horas (1) + productividad (1) + calidad (1) = 6 puntos fijos.
        (resultado.Puntaje - 6m).Should().Be(PuntosSinControl);
    }

    [Theory]
    [InlineData(0, "baja")]
    [InlineData(5, "baja")]
    [InlineData(6, "media")]
    [InlineData(7, "media")]
    [InlineData(8, "alta")]
    [InlineData(12, "alta")]
    public void CriticidadDesdePuntaje_AplicaLosUmbrales(int puntaje, string esperada)
    {
        CalculadoraCriticidad.CriticidadDesdePuntaje(puntaje).Should().Be(esperada);
    }

    [Fact]
    public void Calcular_MarcaDatosIncompletos_SinProductividadYCalidad()
    {
        var resultado = _calculadora.Calcular("critico", 0m, "no");

        resultado.DatosIncompletos.Should().BeTrue();
    }

    [Fact]
    public void Calcular_NoMarcaIncompletos_SiSeInformanProductividadYCalidad()
    {
        var resultado = _calculadora.Calcular("critico", 0m, "no", puntosProductividad: 2, puntosCalidad: 2);

        resultado.DatosIncompletos.Should().BeFalse();
        // critico (3) + horas (1) + productividad (2) + control (1) + calidad (2) = 9
        resultado.Puntaje.Should().Be(9m);
        resultado.Criticidad.Should().Be("alta");
    }

    [Fact]
    public void Calcular_DerivaLaCriticidadDesdeElPuntaje()
    {
        var resultado = _calculadora.Calcular("soporte", 0m, "no", puntosProductividad: 3, puntosCalidad: 3);

        // soporte (1) + horas (1) + productividad (3) + control (1) + calidad (3) = 9
        resultado.Puntaje.Should().Be(9m);
        resultado.Criticidad.Should().Be("alta");
    }
}
