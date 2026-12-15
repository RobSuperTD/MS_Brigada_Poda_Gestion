using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using FluentAssertions;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Dominio;

/// <summary>
/// Reglas de Olas R-OLA-01..08 (especificación §7): solo una ola global activa, las olas con
/// población foco pueden coexistir, el cierre se confirma y la asociación de la propuesta
/// sigue la población foco.
/// </summary>
public class ResolutorOlaTests
{
    private static OlaPoblacion Poblacion(string tipo, string valor) => new()
    {
        OpoTipoFiltro = tipo,
        OpoValorFiltro = valor,
        OpoUsuarioCreacion = "test",
        OpoFechaCreacion = DateTime.UtcNow
    };

    [Fact]
    public async Task EvaluarCreacion_SinOlasActivas_NoRequiereConfirmacion()
    {
        using var contexto = new ContextoEnMemoria();
        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);

        var resultado = await resolutor.EvaluarCreacionAsync(tienePoblacionFoco: false);

        resultado.RequiereConfirmacionCierre.Should().BeFalse();
        resultado.OlaACerrar.Should().BeNull();
    }

    [Fact]
    public async Task EvaluarCreacion_OlaGlobalActiva_BloqueaUnaNuevaGlobal()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Global", hoy.AddDays(-1), hoy.AddDays(10));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var resultado = await resolutor.EvaluarCreacionAsync(tienePoblacionFoco: false);

        resultado.RequiereConfirmacionCierre.Should().BeTrue();
        resultado.OlaACerrar!.OlaOla.Should().Be("Ola Global");
    }

    [Fact]
    public async Task EvaluarCreacion_OlaGlobalActiva_BloqueaOlaConPoblacionFoco()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Global", hoy.AddDays(-1), hoy.AddDays(10));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var resultado = await resolutor.EvaluarCreacionAsync(tienePoblacionFoco: true);

        // R-OLA-02: una ola global activa bloquea cualquier nueva ola.
        resultado.RequiereConfirmacionCierre.Should().BeTrue();
        resultado.OlaACerrar!.OlaOla.Should().Be("Ola Global");
    }

    [Fact]
    public async Task EvaluarCreacion_OlasConPoblacionFocoDistintas_Coexisten()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Produccion", hoy.AddDays(-1), hoy.AddDays(10),
            EstadoOla.Activa, Poblacion(TipoFiltroPoblacion.Area, "PRODUCCION"));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var resultado = await resolutor.EvaluarCreacionAsync(tienePoblacionFoco: true);

        // R-OLA-03: con olas de población foco distintas se puede crear otra.
        resultado.RequiereConfirmacionCierre.Should().BeFalse();
    }

    [Fact]
    public async Task EvaluarCreacion_OlaProgramada_NoCuentaComoActiva()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Futura", hoy.AddDays(5), hoy.AddDays(20), EstadoOla.Programada);

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var resultado = await resolutor.EvaluarCreacionAsync(tienePoblacionFoco: false);

        resultado.RequiereConfirmacionCierre.Should().BeFalse();
    }

    [Fact]
    public async Task EvaluarCreacion_OlaVencida_NoCuentaComoActiva()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Vencida", hoy.AddDays(-20), hoy.AddDays(-1));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var resultado = await resolutor.EvaluarCreacionAsync(tienePoblacionFoco: false);

        resultado.RequiereConfirmacionCierre.Should().BeFalse();
    }

    [Fact]
    public async Task ResolverOlaParaAutor_EmparejaPorArea()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Produccion", hoy.AddDays(-1), hoy.AddDays(10),
            EstadoOla.Activa, Poblacion(TipoFiltroPoblacion.Area, "PRODUCCION"));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var ola = await resolutor.ResolverOlaParaAutorAsync(new PersonaIdentidadResumen
        {
            Documento = "123",
            Area = "PRODUCCION"
        });

        ola.Should().NotBeNull();
        ola!.OlaOla.Should().Be("Ola Produccion");
    }

    [Fact]
    public async Task ResolverOlaParaAutor_NoEmparejaSiElAreaNoCoincide()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Produccion", hoy.AddDays(-1), hoy.AddDays(10),
            EstadoOla.Activa, Poblacion(TipoFiltroPoblacion.Area, "PRODUCCION"));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var ola = await resolutor.ResolverOlaParaAutorAsync(new PersonaIdentidadResumen
        {
            Documento = "123",
            Area = "COMERCIAL"
        });

        ola.Should().BeNull();
    }

    [Fact]
    public async Task ResolverOlaParaAutor_CaeALaOlaGlobalSiNoHayPoblacionFoco()
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Global", hoy.AddDays(-1), hoy.AddDays(10));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var ola = await resolutor.ResolverOlaParaAutorAsync(new PersonaIdentidadResumen
        {
            Documento = "123",
            Area = "CUALQUIERA"
        });

        ola.Should().NotBeNull();
        ola!.OlaOla.Should().Be("Ola Global");
    }

    [Fact]
    public async Task ResolverOlaParaAutor_SinOlasActivas_NoAsocia()
    {
        using var contexto = new ContextoEnMemoria();
        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);

        var ola = await resolutor.ResolverOlaParaAutorAsync(new PersonaIdentidadResumen { Documento = "123" });

        ola.Should().BeNull();
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task ResolverOlaParaAutor_FiltraPorPertenenciaAlComite(bool esMiembro, bool debeAsociar)
    {
        using var contexto = new ContextoEnMemoria();
        var hoy = DateOnly.FromDateTime(contexto.Reloj.GetUtcNow().UtcDateTime);
        contexto.AgregarOla("Ola Comite", hoy.AddDays(-1), hoy.AddDays(10),
            EstadoOla.Activa, Poblacion(TipoFiltroPoblacion.MiembroComite, "1"));

        var resolutor = new ResolutorOla(contexto.Db, contexto.Reloj);
        var ola = await resolutor.ResolverOlaParaAutorAsync(new PersonaIdentidadResumen
        {
            Documento = "123",
            EsMiembroComite = esMiembro
        });

        if (debeAsociar)
        {
            ola.Should().NotBeNull();
            ola!.OlaOla.Should().Be("Ola Comite");
        }
        else
        {
            ola.Should().BeNull();
        }
    }
}
