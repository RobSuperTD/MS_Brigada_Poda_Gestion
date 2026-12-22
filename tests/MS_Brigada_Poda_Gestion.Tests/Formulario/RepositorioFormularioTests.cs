using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Snowflake;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Formulario;

/// <summary>Cliente de Snowflake falso: cuenta las consultas y devuelve lo que la prueba configure.</summary>
internal sealed class SnowflakeFalso : ISnowflakeClient
{
    public int Firmas { get; private set; }
    public int Lecturas { get; private set; }
    public Func<IReadOnlyList<FilaSnowflake>> Filas { get; set; } = () => Array.Empty<FilaSnowflake>();
    public Func<FilaSnowflake> Firma { get; set; } = () => Fila(("N", 0L), ("HASH", "h0"), ("INSERCION", "i0"));
    public bool Falla { get; set; }

    public Task<IReadOnlyList<FilaSnowflake>> ConsultarAsync(string sql, CancellationToken cancellationToken = default)
    {
        if (Falla)
        {
            throw new InvalidOperationException("Snowflake caído");
        }

        if (sql.Contains("COUNT(*)"))
        {
            Firmas++;
            return Task.FromResult<IReadOnlyList<FilaSnowflake>>(new[] { Firma() });
        }

        Lecturas++;
        return Task.FromResult(Filas());
    }

    public static FilaSnowflake Fila(params (string Columna, object? Valor)[] valores)
    {
        var fila = new FilaSnowflake();
        foreach (var (columna, valor) in valores)
        {
            fila[columna] = valor;
        }

        return fila;
    }

    public static FilaSnowflake Respuesta(long id) => Respuesta(id.ToString());

    /// <summary>RES_ID_RESPUESTA es VARCHAR: llega como texto («13», «EI-114»), o <c>null</c>.</summary>
    public static FilaSnowflake Respuesta(string? id) => Fila(
        ("RES_ID_RESPUESTA", id), ("RES_FECHA_INICIO", new DateTime(2026, 11, 1)), ("RES_FECHA_FINALIZACION", new DateTime(2026, 11, 1)),
        ("RES_COLABORADOR", "Persona"), ("RES_ID_COLABORADOR", "1000000001"), ("RES_ACTIVIDAD", $"Actividad {id}"),
        ("RES_TIPO_SITUACION", null), ("RES_DESCRIPCION_SITUACION", null), ("RES_FRECUENCIA", "Cada mes"),
        ("RES_VECES_DIA", null), ("RES_VECES_SEMANA", null), ("RES_VECES_MES", 2m), ("RES_VECES_ANIO", null),
        ("RES_MINUTOS_VEZ", 30m), ("RES_PERSONAS", 1L), ("RES_AFECTADO", null), ("RES_OTRA_AREA_INVOLUCRADA", null),
        ("RES_HERRAMIENTA", null), ("RES_CONTROL_LEGAL", null), ("RES_CAMINO_SUGERIDO", "Eliminar"), ("RES_IDEA_MEJORA", null));
}

public class RepositorioFormularioTests
{
    private readonly SnowflakeFalso _cliente = new();
    private readonly RelojManual _reloj = new();
    private readonly SnowflakeRespuestaFormularioRepository _repositorio;

    public RepositorioFormularioTests()
    {
        _cliente.Filas = () => new[] { SnowflakeFalso.Respuesta(1), SnowflakeFalso.Respuesta(2) };
        _cliente.Firma = () => SnowflakeFalso.Fila(("N", 2L), ("HASH", "h1"), ("INSERCION", "i1"));

        _repositorio = new SnowflakeRespuestaFormularioRepository(
            _cliente,
            Options.Create(new OpcionesSnowflake()),
            Options.Create(new OpcionesPropuestas { CacheMinutos = 5 }),
            _reloj,
            NullLogger<SnowflakeRespuestaFormularioRepository>.Instance);
    }

    [Fact]
    public async Task PrimeraLectura_LeeLaTablaCompleta_YMapeaLosTipos()
    {
        var instantanea = await _repositorio.ObtenerTodasAsync();

        instantanea.Respuestas.Should().HaveCount(2);
        instantanea.Desactualizada.Should().BeFalse();
        var primera = instantanea.PorId["1"];
        primera.Frecuencia.Should().Be("Cada mes");
        primera.VecesMes.Should().Be(2m);
        primera.Personas.Should().Be(1m, "un NUMBER entero también se convierte a decimal");
        primera.FechaFinalizacion.Should().Be(new DateTime(2026, 11, 1, 5, 0, 0, DateTimeKind.Utc),
            "la hora de Colombia (UTC-5) se convierte a UTC al leer");
        primera.FechaFinalizacion!.Value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public async Task IdsDeTexto_SeLeenTalCual_YSeOrdenanDeFormaNatural()
    {
        _cliente.Filas = () => new[]
        {
            SnowflakeFalso.Respuesta("NO-246"), SnowflakeFalso.Respuesta("100"), SnowflakeFalso.Respuesta("EI-114"),
            SnowflakeFalso.Respuesta(" 13 "), SnowflakeFalso.Respuesta("EI-9")
        };

        var instantanea = await _repositorio.ObtenerTodasAsync();

        // Los numéricos primero y por valor (13 antes que 100); luego los de prefijo, por prefijo y número.
        instantanea.Respuestas.Select(r => r.Id).Should().Equal("13", "100", "EI-9", "EI-114", "NO-246");
        (await _repositorio.ObtenerPorIdAsync("EI-114"))!.Actividad.Should().Be("Actividad EI-114");
        (await _repositorio.ObtenerPorIdAsync("  13 "))!.Id.Should().Be("13", "se normalizan los espacios");
        (await _repositorio.ObtenerPorIdAsync("ei-114")).Should().BeNull("el ID se compara tal cual, con mayúsculas");
        (await _repositorio.ObtenerPorIdAsync("999")).Should().BeNull();
        (await _repositorio.ObtenerPorIdAsync("  ")).Should().BeNull();
    }

    [Fact]
    public async Task UnaFilaSinId_OConIdRepetido_SeOmite_YElResto_SeLee()
    {
        _cliente.Filas = () => new[]
        {
            SnowflakeFalso.Respuesta("1"), SnowflakeFalso.Respuesta((string?)null), SnowflakeFalso.Respuesta("  "),
            SnowflakeFalso.Respuesta("1"), SnowflakeFalso.Respuesta("EI-2")
        };

        var instantanea = await _repositorio.ObtenerTodasAsync();

        instantanea.Respuestas.Select(r => r.Id).Should().Equal("1", "EI-2");
    }

    [Fact]
    public async Task DentroDeLaVigencia_NoConsultaSnowflake()
    {
        await _repositorio.ObtenerTodasAsync();
        _reloj.Avanzar(TimeSpan.FromMinutes(4));

        await _repositorio.ObtenerTodasAsync();
        await _repositorio.ObtenerPorIdAsync("1");

        _cliente.Firmas.Should().Be(1);
        _cliente.Lecturas.Should().Be(1);
    }

    [Fact]
    public async Task TrasLaVigencia_SiLaTablaNoCambio_ConsultaSoloLaFirma_YNoRelee()
    {
        await _repositorio.ObtenerTodasAsync();
        _reloj.Avanzar(TimeSpan.FromMinutes(6));

        var instantanea = await _repositorio.ObtenerTodasAsync();

        _cliente.Firmas.Should().Be(2);
        _cliente.Lecturas.Should().Be(1, "la firma no cambió: no hace falta releer la tabla");
        instantanea.Desactualizada.Should().BeFalse();
        instantanea.ActualizadoEnUtc.Should().Be(_reloj.GetUtcNow().UtcDateTime);
    }

    [Fact]
    public async Task TrasLaVigencia_SiLaTablaCambio_LaReleeCompleta()
    {
        await _repositorio.ObtenerTodasAsync();
        _cliente.Firma = () => SnowflakeFalso.Fila(("N", 3L), ("HASH", "h2"), ("INSERCION", "i2"));
        _cliente.Filas = () => new[] { SnowflakeFalso.Respuesta(1), SnowflakeFalso.Respuesta(2), SnowflakeFalso.Respuesta(3) };
        _reloj.Avanzar(TimeSpan.FromMinutes(6));

        var instantanea = await _repositorio.ObtenerTodasAsync();

        instantanea.Respuestas.Should().HaveCount(3);
        _cliente.Lecturas.Should().Be(2);
    }

    [Fact]
    public async Task UnaLecturaVacia_SeDescarta_YConservaElCacheAnterior()
    {
        await _repositorio.ObtenerTodasAsync();
        _cliente.Firma = () => SnowflakeFalso.Fila(("N", 0L), ("HASH", null), ("INSERCION", null));
        _cliente.Filas = () => Array.Empty<FilaSnowflake>();
        _reloj.Avanzar(TimeSpan.FromMinutes(6));

        var instantanea = await _repositorio.ObtenerTodasAsync();

        instantanea.Respuestas.Should().HaveCount(2, "el ETL externo estaba regenerando la tabla");
    }

    [Fact]
    public async Task SiSnowflakeCae_ServidoElUltimoCache_MarcadoComoDesactualizado()
    {
        await _repositorio.ObtenerTodasAsync();
        _cliente.Falla = true;
        _reloj.Avanzar(TimeSpan.FromMinutes(6));

        var instantanea = await _repositorio.ObtenerTodasAsync();

        instantanea.Desactualizada.Should().BeTrue();
        instantanea.Respuestas.Should().HaveCount(2);
    }

    [Fact]
    public async Task TrasUnFallo_NoConsultaDeNuevoAntesDelReintento_YSeRecuperaDespues()
    {
        await _repositorio.ObtenerTodasAsync();
        _cliente.Falla = true;
        _reloj.Avanzar(TimeSpan.FromMinutes(6));
        await _repositorio.ObtenerTodasAsync();

        _cliente.Falla = false;
        _reloj.Avanzar(TimeSpan.FromSeconds(10));
        (await _repositorio.ObtenerTodasAsync()).Desactualizada.Should().BeTrue("aún no toca reintentar");

        _reloj.Avanzar(TimeSpan.FromSeconds(30));
        (await _repositorio.ObtenerTodasAsync()).Desactualizada.Should().BeFalse("ya se recuperó");
    }

    [Fact]
    public async Task SinNingunaLecturaPrevia_ElFallo_Responde503FuenteNoDisponible()
    {
        _cliente.Falla = true;

        var accion = () => _repositorio.ObtenerTodasAsync();

        var error = (await accion.Should().ThrowAsync<ErrorNegocioException>()).Which;
        error.Codigo.Should().Be("FUENTE_NO_DISPONIBLE");
        error.StatusCode.Should().Be(503);
    }

    [Fact]
    public async Task Invalidar_ObligaAVolverAConsultar()
    {
        await _repositorio.ObtenerTodasAsync();

        _repositorio.Invalidar();
        await _repositorio.ObtenerTodasAsync();

        _cliente.Firmas.Should().Be(2);
    }

    [Fact]
    public async Task ObtenerPorId_DevuelveLaRespuesta_ONuloSiNoExiste()
    {
        (await _repositorio.ObtenerPorIdAsync("2"))!.Actividad.Should().Be("Actividad 2");
        (await _repositorio.ObtenerPorIdAsync("99")).Should().BeNull();
    }

    [Theory]
    [InlineData(2026, 11, 20, 9, 30, 14, 30)]
    [InlineData(2026, 12, 31, 22, 0, 3, 0)]
    public void ColombiaAUtc_SumaCincoHoras_YMarcaLaFechaComoUtc(int a, int m, int d, int h, int mi, int hUtc, int miUtc)
    {
        var utc = SnowflakeRespuestaFormularioRepository.ColombiaAUtc(new DateTime(a, m, d, h, mi, 0))!.Value;

        utc.Kind.Should().Be(DateTimeKind.Utc);
        utc.Hour.Should().Be(hUtc);
        utc.Minute.Should().Be(miUtc);
        SnowflakeRespuestaFormularioRepository.ColombiaAUtc(null).Should().BeNull();
    }

    [Fact]
    public void TablaCompleta_RechazaNombresConCaracteresPeligrosos()
    {
        var opciones = new OpcionesSnowflake { Tabla = "X; DROP TABLE Y" };

        var accion = () => opciones.TablaCompleta;

        accion.Should().Throw<InvalidOperationException>();
    }
}

public class MockRespuestaFormularioTests
{
    [Fact]
    public async Task Mock_Devuelve20RespuestasSinteticas_ConLosCasosBordeObservados()
    {
        var repositorio = new MockRespuestaFormularioRepository(new RelojManual());
        var mapeador = new MapeadorFormulario(new CalculadoraHoras(new Dictionary<string, decimal>()));

        var instantanea = await repositorio.ObtenerTodasAsync();
        var contenidos = instantanea.Respuestas.Select(r => mapeador.Mapear(r, CatalogosFormulario.Vacio)).ToList();

        instantanea.Respuestas.Should().HaveCount(20);
        instantanea.Respuestas.Select(r => r.Id).Should().OnlyHaveUniqueItems();
        contenidos.Should().Contain(c => c.Autor.Documento == null, "hay una cédula con texto libre");
        contenidos.Should().Contain(c => c.DecisionUsuario == null, "hay un camino sugerido desconocido");
        contenidos.Should().Contain(c => c.DecisionUsuario == "no_se");
        contenidos.Should().Contain(c => c.Frecuencia == "por_eventos");
        contenidos.Should().Contain(c => c.Herramientas.Any(h => h.Codigo == null), "hay herramientas de texto libre");
        instantanea.Respuestas.Should().OnlyContain(
            r => r.IdColaborador!.StartsWith("1000000") || !char.IsDigit(r.IdColaborador![0]),
            "las cédulas del mock son sintéticas");
    }
}
