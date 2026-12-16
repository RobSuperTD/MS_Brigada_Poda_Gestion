using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using FluentAssertions;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>Lista de líderes disponibles (tanda 4, R-LID-03 a R-LID-05): estructura organizacional ∩ personal activo.</summary>
public class LideresServiceTests : IDisposable
{
    private readonly GestionHarness _h = new();

    public void Dispose() => _h.Dispose();

    [Fact]
    public async Task Lista_SonLosJefesDeLaEstructuraQueSonPersonalActivo_OrdenadosPorNombre()
    {
        var lideres = await _h.Lideres.ListarAsync();

        lideres.Select(l => l.Documento).Should().Equal("800002", "800001");   // «Líder Dos», «Líder Uno»
        lideres.Select(l => l.Nombre).Should().BeInAscendingOrder(StringComparer.OrdinalIgnoreCase);
        lideres[0].Cargo.Should().Be("COORDINADOR");
        lideres[0].TieneCorreo.Should().BeFalse();
        lideres[1].Cargo.Should().Be("JEFE DE PRODUCCION");
        lideres[1].TieneCorreo.Should().BeTrue();
    }

    [Fact]
    public async Task Lista_NoIncluyeAJefesQueYaNoSonPersonalActivo()
    {
        _h.Organizacion.LideresAdicionales.Add("999999");

        var lideres = await _h.Lideres.ListarAsync();

        lideres.Select(l => l.Documento).Should().NotContain("999999");
    }

    [Fact]
    public async Task Lista_NoRepiteAUnJefeQueApareceVariasVeces()
    {
        _h.Organizacion.LideresAdicionales.Add("800001");
        _h.Organizacion.Jefes["900003"] = "800001";

        var lideres = await _h.Lideres.ListarAsync();

        lideres.Count(l => l.Documento == "800001").Should().Be(1);
    }

    [Fact]
    public async Task ElPersonalActivoQueNoEsJefe_NoEsLider()
    {
        (await _h.Lideres.EsLiderAsync("700001")).Should().BeFalse();
        (await _h.Lideres.ObtenerAsync("700001")).Should().BeNull();
    }

    [Theory]
    [InlineData("800001")]
    [InlineData("  800001  ")]
    public async Task EsLider_IgnoraEspaciosAlrededorDelDocumento(string documento)
    {
        (await _h.Lideres.EsLiderAsync(documento)).Should().BeTrue();
        (await _h.Lideres.ObtenerAsync(documento))!.Nombre.Should().Be("Líder Uno");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UnDocumentoVacio_NoEsLider(string? documento)
        => (await _h.Lideres.EsLiderAsync(documento)).Should().BeFalse();

    [Fact]
    public async Task ConLaEstructuraCaida_Responde503()
    {
        _h.Organizacion.Falla = true;

        var error = (await ((Func<Task>)(() => _h.Lideres.ListarAsync())).Should().ThrowAsync<ErrorNegocioException>()).Which;

        error.Codigo.Should().Be("FUENTE_NO_DISPONIBLE");
        error.StatusCode.Should().Be(503);
    }

    [Fact]
    public async Task ConElPersonalActivoCaido_Responde503()
    {
        _h.FuentePersonas.Falla = true;

        var error = (await ((Func<Task>)(() => _h.Lideres.ListarAsync())).Should().ThrowAsync<ErrorNegocioException>()).Which;

        error.Codigo.Should().Be("FUENTE_NO_DISPONIBLE");
    }
}
