using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Organizacion;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MS_Brigada_De_Poda.Tests.Soporte;
using Xunit;

namespace MS_Brigada_De_Poda.Tests.Servicios;

internal sealed class PersonasFuenteFalsa : IPersonasActivasFuente
{
    public int Cargas { get; private set; }
    public bool Falla { get; set; }
    public List<PersonaActivaFuente> Personas { get; } = new();

    public Task<IReadOnlyList<PersonaActivaFuente>> CargarAsync(CancellationToken cancellationToken = default)
    {
        Cargas++;
        if (Falla)
        {
            throw new InvalidOperationException("fuente caída");
        }

        return Task.FromResult<IReadOnlyList<PersonaActivaFuente>>(Personas.ToList());
    }
}

public class PersonaActivaServiceTests
{
    private readonly PersonasFuenteFalsa _fuente = new();
    private readonly RelojManual _reloj = new();
    private readonly PersonaActivaService _servicio;

    public PersonaActivaServiceTests()
    {
        _fuente.Personas.AddRange(new[]
        {
            new PersonaActivaFuente("1000000003", "María José Ñáñez", "ANALISTA", "PRODUCCION", "PRODUCCION SUPER", "maria@ejemplo.invalid"),
            new PersonaActivaFuente("1000000001", "Carlos Pérez", "JEFE", "MERCADEO", "CONFITERIA", null),
            new PersonaActivaFuente("1000000002", "Carlos Gómez", "COORDINADOR", "MERCADEO", "CONFITERIA", "sin-arroba"),
            new PersonaActivaFuente("1000000001", "Duplicado", null, null, null, null)
        });
        _servicio = new PersonaActivaService(
            _fuente, Options.Create(new OpcionesPersonas { CacheMinutos = 10 }), _reloj,
            NullLogger<PersonaActivaService>.Instance);
    }

    [Fact]
    public async Task Buscar_PorNombreSinTildesNiMayusculas_OrdenadoPorNombre()
    {
        var resultado = await _servicio.BuscarAsync("CARLOS");

        resultado.Select(p => p.Nombre).Should().Equal("Carlos Gómez", "Carlos Pérez");
        (await _servicio.BuscarAsync("jose nanez")).Should().ContainSingle().Which.Documento.Should().Be("1000000003");
    }

    [Fact]
    public async Task Buscar_PorCedula_PorPrefijo()
    {
        (await _servicio.BuscarAsync("1000000002")).Should().ContainSingle().Which.Nombre.Should().Be("Carlos Gómez");
        (await _servicio.BuscarAsync("100000000")).Should().HaveCount(3);
    }

    [Fact]
    public async Task Buscar_ConVariasPalabras_ExigeTodas()
    {
        (await _servicio.BuscarAsync("carlos perez")).Should().ContainSingle();
        (await _servicio.BuscarAsync("carlos zapata")).Should().BeEmpty();
    }

    [Fact]
    public async Task Buscar_RespetaElLimite_YSinTextoDevuelveLosPrimeros()
    {
        (await _servicio.BuscarAsync(null, 2)).Should().HaveCount(2);
        (await _servicio.BuscarAsync("   ", 100)).Should().HaveCount(3);
    }

    [Fact]
    public async Task TieneCorreo_SoloSiElCorreoEsValido_YElDuplicadoSeIgnora()
    {
        var todas = await _servicio.ObtenerTodasAsync();

        todas.Should().HaveCount(3, "el documento repetido se ignora");
        todas.Single(p => p.Documento == "1000000003").TieneCorreo.Should().BeTrue();
        todas.Single(p => p.Documento == "1000000001").TieneCorreo.Should().BeFalse();
        todas.Single(p => p.Documento == "1000000002").TieneCorreo.Should().BeFalse("un correo sin @ no sirve");
    }

    [Fact]
    public async Task ObtenerCorreo_DevuelveElCorreoOrganizacional_ONuloSiNoLoTiene()
    {
        (await _servicio.ObtenerCorreoAsync("1000000003")).Should().Be("maria@ejemplo.invalid");
        (await _servicio.ObtenerCorreoAsync("1000000001")).Should().BeNull();
        (await _servicio.ObtenerCorreoAsync("9999")).Should().BeNull("no está activa");
        (await _servicio.ObtenerPorDocumentoAsync(" 1000000002 "))!.Cargo.Should().Be("COORDINADOR");
    }

    [Fact]
    public async Task ElCache_EvitaRecargar_HastaQueVence()
    {
        await _servicio.BuscarAsync("a");
        _reloj.Avanzar(TimeSpan.FromMinutes(9));
        await _servicio.BuscarAsync("b");
        _fuente.Cargas.Should().Be(1);

        _reloj.Avanzar(TimeSpan.FromMinutes(2));
        await _servicio.BuscarAsync("c");

        _fuente.Cargas.Should().Be(2);
    }

    [Fact]
    public async Task SiLaFuenteCae_SirveLaUltimaLista()
    {
        await _servicio.ObtenerTodasAsync();
        _fuente.Falla = true;
        _reloj.Avanzar(TimeSpan.FromMinutes(11));

        (await _servicio.ObtenerTodasAsync()).Should().HaveCount(3);
    }

    [Fact]
    public async Task SinListaPrevia_ElFalloDeLaFuenteSube()
    {
        _fuente.Falla = true;

        var accion = () => _servicio.ObtenerTodasAsync();

        await accion.Should().ThrowAsync<InvalidOperationException>();
    }
}

internal sealed class EstructuraFuenteFalsa : IEstructuraFuente
{
    public List<VinculoEstructura> Vinculos { get; } = new();

    public Task<IReadOnlyList<VinculoEstructura>> CargarAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<VinculoEstructura>>(Vinculos.ToList());
}

public class OrganizacionDesdeFuenteServiceTests
{
    private readonly EstructuraFuenteFalsa _estructura = new();
    private readonly OrganizacionDesdeFuenteService _servicio;

    public OrganizacionDesdeFuenteServiceTests()
    {
        _estructura.Vinculos.AddRange(new[]
        {
            new VinculoEstructura("100", "900"),
            new VinculoEstructura("101", "900"),
            new VinculoEstructura("900", "999"),
            new VinculoEstructura("555", "555"),
            new VinculoEstructura(" 102 ", " 901 ")
        });

        var personas = new PersonasFuenteFalsa();
        personas.Personas.AddRange(new[]
        {
            new PersonaActivaFuente("100", "A", null, "PRODUCCION", "PRODUCCION SUPER", null),
            new PersonaActivaFuente("101", "B", null, "PRODUCCION", "PRODUCCION BIANCHI", null),
            new PersonaActivaFuente("102", "C", null, "MERCADEO", null, null)
        });
        _servicio = new OrganizacionDesdeFuenteService(
            _estructura,
            new PersonaActivaService(personas, Options.Create(new OpcionesPersonas()), new RelojManual(), NullLogger<PersonaActivaService>.Instance),
            Options.Create(new OpcionesOrganizacion()),
            new RelojManual(),
            NullLogger<OrganizacionDesdeFuenteService>.Instance);
    }

    [Fact]
    public async Task ResolverJefe_DevuelveElJefeVigente_ONuloSiNoTiene()
    {
        (await _servicio.ResolverJefeInmediatoAsync("100")).Should().Be("900");
        (await _servicio.ResolverJefeInmediatoAsync("102")).Should().Be("901", "los espacios de la fuente se recortan");
        (await _servicio.ResolverJefeInmediatoAsync("999")).Should().BeNull("está en la cima de la estructura");
        (await _servicio.ResolverJefeInmediatoAsync("555")).Should().BeNull("una autorreferencia se ignora");
    }

    [Fact]
    public async Task EsJefe_YColaboradoresDeUnJefe()
    {
        (await _servicio.EsJefeInmediatoAsync("900")).Should().BeTrue();
        (await _servicio.EsJefeInmediatoAsync("100")).Should().BeFalse();
        (await _servicio.ObtenerDocumentosColaboradoresAsync("900")).Should().BeEquivalentTo(new[] { "100", "101" });
        (await _servicio.ObtenerDocumentosColaboradoresAsync("100")).Should().BeEmpty();
    }

    [Fact]
    public async Task ObtenerEstructura_IncluyeALosJefesDeLaCima()
    {
        var estructura = await _servicio.ObtenerEstructuraAsync();

        estructura.Single(v => v.Documento == "100").DocumentoJefeInmediato.Should().Be("900");
        estructura.Single(v => v.Documento == "900").EsJefe.Should().BeTrue();
        var cima = estructura.Single(v => v.Documento == "999");
        cima.DocumentoJefeInmediato.Should().BeNull();
        cima.EsJefe.Should().BeTrue();
    }

    [Fact]
    public async Task ObtenerAreas_SeDerivaDeLasPersonasActivas()
    {
        var areas = await _servicio.ObtenerAreasAsync();

        areas.Select(a => a.Area).Should().Equal("MERCADEO", "PRODUCCION");
        areas.Single(a => a.Area == "PRODUCCION").Subareas.Select(s => s.Subarea)
            .Should().Equal("PRODUCCION BIANCHI", "PRODUCCION SUPER");
    }
}

public class MiembrosBrigadaYEspejoTests
{
    private sealed class MiembrosFuenteFalsa : IMiembrosBrigadaFuente
    {
        public int Cargas { get; private set; }
        public List<MiembroBrigada> Miembros { get; } = new();

        public Task<IReadOnlyList<MiembroBrigada>> CargarAsync(CancellationToken cancellationToken = default)
        {
            Cargas++;
            return Task.FromResult<IReadOnlyList<MiembroBrigada>>(Miembros.ToList());
        }
    }

    private static MiembroBrigada M(string doc, string nombre) => new(doc, nombre, "CARGO", "AREA", null);

    [Fact]
    public async Task MiembrosService_OrdenaPorNombre_QuitaDuplicados_YCachea()
    {
        var fuente = new MiembrosFuenteFalsa();
        fuente.Miembros.AddRange(new[] { M("2", "Zoe"), M("1", "Ana"), M("2", "Zoe repetida") });
        var reloj = new RelojManual();
        var servicio = new MiembrosBrigadaService(
            fuente, Options.Create(new OpcionesBrigada { CacheMinutos = 5 }), reloj, NullLogger<MiembrosBrigadaService>.Instance);

        var primera = await servicio.ObtenerAsync();
        await servicio.ObtenerAsync();

        primera.Select(m => m.Nombre).Should().Equal("Ana", "Zoe");
        fuente.Cargas.Should().Be(1);
        reloj.Avanzar(TimeSpan.FromMinutes(6));
        await servicio.ObtenerAsync();
        fuente.Cargas.Should().Be(2);
    }

    [Fact]
    public async Task Espejo_CreaYReactivaLosMiembros_YNoBorraAQuienSale()
    {
        using var ctx = new ContextoEnMemoria();
        var espejo = new PersonaRolEspejo(ctx.Db, TimeProvider.System);

        await espejo.SincronizarAsync(new[] { M("1", "Ana"), M("2", "Beto") });
        (await ctx.Db.PersonaRol.CountAsync(p => p.PerEstado)).Should().Be(2);

        // Beto sale del rol: se inactiva, no se borra (la FK del responsable debe seguir resolviendo).
        await espejo.SincronizarAsync(new[] { M("1", "Ana Actualizada") });
        var beto = await ctx.Db.PersonaRol.SingleAsync(p => p.PerIdDocumentoPersona == "2");
        beto.PerEstado.Should().BeFalse();
        (await ctx.Db.PersonaRol.SingleAsync(p => p.PerIdDocumentoPersona == "1")).PerNombrePersona.Should().Be("Ana Actualizada");

        // Vuelve: se reactiva la misma fila.
        await espejo.SincronizarAsync(new[] { M("1", "Ana"), M("2", "Beto") });
        (await ctx.Db.PersonaRol.CountAsync()).Should().Be(2);
        (await ctx.Db.PersonaRol.SingleAsync(p => p.PerIdDocumentoPersona == "2")).PerEstado.Should().BeTrue();
    }

    [Fact]
    public async Task Espejo_ReusaLaFilaDelRolAnterior_YNoLaInactivaSiEstaEnElCatalogo()
    {
        using var ctx = new ContextoEnMemoria();
        var rolComite = new Rol { RolRol = RolComite.MiembroComite, RolLabel = "Comité", RolUsuarioCreacion = "t", RolFechaCreacion = DateTime.UtcNow };
        ctx.Db.Rol.Add(rolComite);
        await ctx.Db.SaveChangesAsync();
        ctx.Db.PersonaRol.Add(new PersonaRol
        {
            PerRolIdRol = rolComite.RolIdRol, PerIdDocumentoPersona = "1", PerNombrePersona = "Ana", PerUsuarioCreacion = "t", PerFechaCreacion = DateTime.UtcNow
        });
        await ctx.Db.SaveChangesAsync();
        var espejo = new PersonaRolEspejo(ctx.Db, TimeProvider.System);

        var persona = await espejo.AsegurarAsync(M("1", "Ana"));
        await espejo.SincronizarAsync(new[] { M("1", "Ana") });

        (await ctx.Db.PersonaRol.CountAsync()).Should().Be(1, "no se duplica la persona del rol anterior");
        persona.PerRolIdRol.Should().Be(rolComite.RolIdRol);
        persona.PerEstado.Should().BeTrue();
    }

    [Fact]
    public async Task MockMiembros_LeeLaTablaPersonaRol_SoloActivos()
    {
        using var ctx = new ContextoEnMemoria();
        var espejo = new PersonaRolEspejo(ctx.Db, TimeProvider.System);
        await espejo.SincronizarAsync(new[] { M("1", "Ana"), M("2", "Beto") });
        await espejo.SincronizarAsync(new[] { M("1", "Ana") });

        var miembros = await new MockMiembrosBrigadaService(ctx.Db).ObtenerAsync();

        miembros.Select(m => m.Documento).Should().Equal("1");
    }
}
