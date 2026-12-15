using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using FluentAssertions;
using Moq;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>La identidad sale de la base de personas y de los miembros de la brigada, sin exponer el correo.</summary>
public class PersonasIdentityServiceTests
{
    private static (PersonasIdentityService Servicio, MiembrosFalsos Brigada) Crear()
    {
        var personas = new Mock<IPersonaActivaService>();
        var lista = new List<PersonaActiva>
        {
            new("1", "Ana Prueba", "ANALISTA", "PRODUCCION", "PRODUCCION SUPER", true),
            new("2", "Beto Prueba", "JEFE", "PRODUCCION", "EMPAQUE", false),
            new("3", "Carla Prueba", "ANALISTA", "VENTAS", null, true)
        };
        personas.Setup(p => p.ObtenerPorDocumentoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string d, CancellationToken _) => lista.FirstOrDefault(x => x.Documento == d));
        personas.Setup(p => p.ObtenerTodasAsync(It.IsAny<CancellationToken>())).ReturnsAsync(lista);

        var brigada = new MiembrosFalsos();
        brigada.Miembros.Add(new MiembroBrigada("2", "Beto Prueba", "JEFE", "PRODUCCION", null));
        return (new PersonasIdentityService(personas.Object, brigada), brigada);
    }

    [Fact]
    public async Task ObtenerPersona_DevuelveLosDatosDeLaBaseDePersonas_SinCorreo()
    {
        var (servicio, _) = Crear();

        var ana = await servicio.ObtenerPersonaAsync("1");

        ana.Should().NotBeNull();
        ana!.Nombre.Should().Be("Ana Prueba");
        ana.Cargo.Should().Be("ANALISTA");
        ana.Area.Should().Be("PRODUCCION");
        ana.Correo.Should().BeNull("la identidad nunca expone el correo");
        ana.EsMiembroComite.Should().BeFalse();
    }

    [Fact]
    public async Task ObtenerPersona_PerteneceALaBrigadaSiEstaEnElRolDeSuperIdentity()
    {
        var (servicio, _) = Crear();

        (await servicio.ObtenerPersonaAsync("2"))!.EsMiembroComite.Should().BeTrue();
        (await servicio.EsMiembroComiteAsync("2")).Should().BeTrue();
        (await servicio.EsMiembroComiteAsync("1")).Should().BeFalse();
    }

    [Theory]
    [InlineData("999")]
    [InlineData("")]
    [InlineData(null)]
    public async Task ObtenerPersona_ConUnDocumentoQueNoEsDeUnaPersonaActiva_DevuelveNull(string? documento)
    {
        var (servicio, _) = Crear();

        (await servicio.ObtenerPersonaAsync(documento!)).Should().BeNull();
    }

    [Fact]
    public async Task DocumentosPorArea_FiltraPorAreaYSubarea_IgnorandoMayusculas()
    {
        var (servicio, _) = Crear();

        (await servicio.ObtenerDocumentosPorAreaAsync("produccion", null)).Should().BeEquivalentTo("1", "2");
        (await servicio.ObtenerDocumentosPorAreaAsync("PRODUCCION", "empaque")).Should().BeEquivalentTo("2");
        (await servicio.ObtenerDocumentosPorAreaAsync(null, null)).Should().BeEmpty();
    }
}
