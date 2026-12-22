using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Domain.Servicios;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Formulario;

public class NormalizadorTextoTests
{
    [Theory]
    [InlineData("  Papel o Firma Física ", "papel o firma fisica")]
    [InlineData("SLACK", "slack")]
    [InlineData("¿No   sé?", "¿no se?")]
    [InlineData(null, "")]
    [InlineData("   ", "")]
    public void Normalizar_QuitaTildesMayusculasYEspacios(string? entrada, string esperado)
    {
        NormalizadorTexto.Normalizar(entrada).Should().Be(esperado);
    }

    [Fact]
    public void SinParentesis_QuitaLaExplicacionDeLaOpcion()
    {
        NormalizadorTexto.SinParentesis("Un problema  (algo falla, genera errores)").Should().Be("Un problema");
    }

    [Fact]
    public void SepararSeleccion_SeparaPorPuntoYComaSinVaciosNiRepetidos()
    {
        NormalizadorTexto.SepararSeleccion("Excel; Correo ;;excel;SAP o ERP")
            .Should().Equal("Excel", "Correo", "SAP o ERP");
        NormalizadorTexto.SepararSeleccion(null).Should().BeEmpty();
    }
}

/// <summary>Contrato de negocio: cómo se adapta una respuesta de Snowflake (tanda 3 §3.3).</summary>
public class MapeadorFormularioTests
{
    private static readonly CatalogosFormulario Catalogos = new()
    {
        TiposSituacion = CatalogosFormulario.Indexar(new[]
        {
            ("un problema", "Un Problema"), ("una dificultad", "Una Dificultad"),
            ("una oportunidad de mejora", "Una Oportunidad de Mejora")
        }),
        Afectaciones = CatalogosFormulario.Indexar(new[]
        {
            ("a_mi", "A Mí"), ("a_mi_area", "A Mi Área"), ("a_otra_area", "A Otra Área"), ("al_cliente_externo", "Al Cliente Externo")
        }),
        Herramientas = CatalogosFormulario.Indexar(new[]
        {
            ("Excel", "Excel"), ("Correo", "Correo"), ("SAP o ERP", "SAP o ERP"),
            ("Papel o firma física", "Papel o Firma Física"), ("Slack", "Slack"), ("OneDrive", "OneDrive")
        }),
        Controles = CatalogosFormulario.Indexar(new[] { ("si", "Sí"), ("no", "No"), ("no_se", "No Sé") }),
        Areas = CatalogosFormulario.Indexar(new[] { ("PRODUCCION", "Producción"), ("MERCADEO", "Mercadeo") })
    };

    private readonly MapeadorFormulario _mapeador = new(new CalculadoraHoras(new Dictionary<string, decimal>()));

    private static RespuestaFormulario Base() => new()
    {
        Id = "150",
        FechaFinalizacion = new DateTime(2026, 11, 20, 9, 30, 0),
        Colaborador = "  Persona Sintética  ",
        IdColaborador = " 1000000001 ",
        Actividad = "  Consolidar ventas ",
        TipoSituacion = "Una oportunidad de mejora (Funciona, Pero se podría hacer mejor)",
        DescripcionSituacion = "Se copia a mano.",
        Frecuencia = "Cada Semana",
        VecesSemana = 2,
        MinutosVez = 60,
        Personas = 3,
        Afectado = "A mi área;A otra área",
        OtraAreaInvolucrada = "PRODUCCION;Toda la organización",
        Herramienta = "Excel;SLACK;Inventor",
        ControlLegal = "No sé",
        CaminoSugerido = "Simplificar - Optimizar",
        IdeaMejora = "  Automatizar  "
    };

    [Fact]
    public void Mapear_RespuestaCompleta_ProduceElContratoDeNegocio()
    {
        var c = _mapeador.Mapear(Base(), Catalogos);

        c.IdRespuestaFormulario.Should().Be("150");
        c.Autor.Documento.Should().Be("1000000001");
        c.Autor.Nombre.Should().Be("Persona Sintética");
        c.Actividad.Should().Be("Consolidar ventas");
        c.TipoSituacion.Should().Be(new OpcionCatalogo("una oportunidad de mejora", "Una Oportunidad de Mejora"));
        c.Frecuencia.Should().Be("semanal");
        c.Veces.Should().Be(2);
        c.Control.Should().Be(new OpcionCatalogo("no_se", "No Sé"));
        c.DecisionUsuario.Should().Be(CaminoCodigo.Simplificar);
        c.IdeaMejora.Should().Be("Automatizar");
        c.DatosIncompletos.Should().BeFalse();
        c.HashContenido.Should().HaveLength(64);
    }

    [Fact]
    public void Mapear_CalculaLasHorasAlLeer_RCalc()
    {
        // 60 min x 2 veces x 4.33 semanas / 60 x 3 personas = 25.98 horas/mes.
        var c = _mapeador.Mapear(Base(), Catalogos);

        c.FactorMensual.Should().Be(4.33m);
        c.HorasMes.Should().Be(25.98m);
        c.HorasAno.Should().Be(311.76m);
    }

    [Theory]
    [InlineData("Todos los días", "diaria")]
    [InlineData("todos los dias", "diaria")]
    [InlineData("Cada Semana", "semanal")]
    [InlineData("Cada mes", "mensual")]
    [InlineData("Solo cuanto pasa algo puntual (Lanzamiento, cierre auditoria)", "por_eventos")]
    [InlineData("Solo cuando pasa algo puntual", "por_eventos")]
    [InlineData("Otra cosa", null)]
    [InlineData(null, null)]
    public void MapearFrecuencia_ConvierteElTextoDelFormularioEnCodigo(string? texto, string? esperado)
    {
        MapeadorFormulario.MapearFrecuencia(texto).Should().Be(esperado);
    }

    [Theory]
    [InlineData("Simplificar - Optimizar", CaminoCodigo.Simplificar)]
    [InlineData("Aclarar procedimiento", CaminoCodigo.AclararProcedimiento)]
    [InlineData("Eliminar", CaminoCodigo.Eliminar)]
    [InlineData("No sé", CaminoCodigo.NoSe)]
    [InlineData("Automatizar", CaminoCodigo.Simplificar)]
    [InlineData("Mantener", null)]
    [InlineData("Valor desconocido", null)]
    [InlineData(null, null)]
    public void MapearDecisionUsuario_ConvierteElCaminoSugerido(string? texto, string? esperado)
    {
        MapeadorFormulario.MapearDecisionUsuario(texto).Should().Be(esperado);
    }

    [Fact]
    public void Mapear_TipoDeSituacionLibre_SeConservaComoTexto_YNoEsDatoIncompleto()
    {
        var c = _mapeador.Mapear(Base() with { TipoSituacion = "Un antojo" }, Catalogos);

        c.TipoSituacion.Should().Be(new OpcionCatalogo(null, "Un antojo"));
        c.DatosIncompletos.Should().BeFalse();
    }

    [Fact]
    public void Mapear_Herramientas_NormalizaLasDelCatalogo_YConservaLasLibres()
    {
        var c = _mapeador.Mapear(Base(), Catalogos);

        c.Herramientas.Should().Equal(
            new OpcionCatalogo("Excel", "Excel"),
            new OpcionCatalogo("Slack", "Slack"),
            new OpcionCatalogo(null, "Inventor"));
    }

    [Fact]
    public void Mapear_AfectacionYAreas_SeSeparanPorPuntoYComa()
    {
        var c = _mapeador.Mapear(Base(), Catalogos);

        c.Afectacion.Select(a => a.Codigo).Should().Equal("a_mi_area", "a_otra_area");
        c.OtrasAreas.Should().Equal(
            new OpcionCatalogo("PRODUCCION", "Producción"),
            new OpcionCatalogo(null, "Toda la organización"));
    }

    [Fact]
    public void Mapear_CedulaConTexto_DejaElAutorSinDocumento_YMarcaIncompleto()
    {
        var c = _mapeador.Mapear(Base() with { IdColaborador = "No recuerdo la cédula" }, Catalogos);

        c.Autor.Documento.Should().BeNull();
        c.Autor.Nombre.Should().Be("Persona Sintética", "el nombre del formulario se conserva");
        c.DatosIncompletos.Should().BeTrue();
    }

    [Fact]
    public void Mapear_FrecuenciaDiariaConVecesCero_NoSumaHoras_YEsIncompleto()
    {
        var c = _mapeador.Mapear(
            Base() with { Frecuencia = "Todos los días", VecesDia = 0, VecesSemana = null }, Catalogos);

        c.HorasMes.Should().Be(0);
        c.DatosIncompletos.Should().BeTrue();
    }

    [Fact]
    public void Mapear_FrecuenciaPuntual_UsaLosEventosDelAnioDivididosEntre12()
    {
        // 6 eventos al año = 0.5 al mes; 120 min x 0.5 / 60 x 2 personas = 2 horas/mes.
        var c = _mapeador.Mapear(
            Base() with { Frecuencia = "Solo cuanto pasa algo puntual", VecesSemana = null, VecesAnio = 6, MinutosVez = 120, Personas = 2 },
            Catalogos);

        c.Frecuencia.Should().Be("por_eventos");
        c.EventosAlMes.Should().Be(0.5m);
        c.HorasMes.Should().Be(2m);
        c.DatosIncompletos.Should().BeFalse();
    }

    [Fact]
    public void Mapear_PuntualSinEventosDelAnio_EsIncompleto()
    {
        var c = _mapeador.Mapear(
            Base() with { Frecuencia = "Solo cuanto pasa algo puntual", VecesSemana = null, VecesAnio = null }, Catalogos);

        c.HorasMes.Should().Be(0);
        c.DatosIncompletos.Should().BeTrue();
    }

    [Fact]
    public void Mapear_CaminoSugeridoDesconocido_QuedaNulo_YEsIncompleto()
    {
        var c = _mapeador.Mapear(Base() with { CaminoSugerido = "Algo raro" }, Catalogos);

        c.DecisionUsuario.Should().BeNull("se comporta como no_se: no concuerda con nada");
        c.DatosIncompletos.Should().BeTrue();
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    public void Mapear_SinMinutosOPersonas_EsIncompleto(int? valor)
    {
        _mapeador.Mapear(Base() with { MinutosVez = valor }, Catalogos).DatosIncompletos.Should().BeTrue();
        _mapeador.Mapear(Base() with { Personas = valor }, Catalogos).DatosIncompletos.Should().BeTrue();
    }

    [Fact]
    public void Hash_CambiaSoloSiCambiaElContenidoDeLaRespuesta()
    {
        var original = Base();

        original.CalcularHash().Should().Be(Base().CalcularHash(), "es determinista");
        (original with { Actividad = "Otra actividad" }).CalcularHash().Should().NotBe(original.CalcularHash());
        (original with { CaminoSugerido = "Eliminar" }).CalcularHash().Should().NotBe(original.CalcularHash());
    }
}
