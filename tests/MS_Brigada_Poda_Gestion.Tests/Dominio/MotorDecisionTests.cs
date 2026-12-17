using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Dominio;

/// <summary>Pruebas del motor de decisión (R-DEC) contra la matriz completa de 100 combinaciones (sin «automatizar», tanda 4).</summary>
public class MotorDecisionTests
{
    public static IEnumerable<object?[]> Matriz => MatrizDecisionCasos.Todas;

    [Fact]
    public void LaMatriz_TieneLas100Combinaciones()
    {
        MatrizDecisionCasos.Todas.Count().Should().Be(4 * 5 * 5);
        MatrizDecisionCasos.Todas.SelectMany(c => c.OfType<string>()).Should().NotContain(CaminoCodigo.Automatizar);
    }

    [Theory]
    [MemberData(nameof(Matriz))]
    public void Evaluar_CoincideConLaMatrizDeDecision(
        string usuario, string? brigada, string? lider, string estado, string? final, bool pendiente)
    {
        var resultado = MotorDecision.Evaluar(usuario, brigada, lider);

        resultado.Estado.Should().Be(estado);
        resultado.DecisionFinal.Should().Be(final);
        resultado.ConfirmacionPendiente.Should().Be(pendiente);
        resultado.TieneDecisionFinal.Should().Be(final is not null);
    }

    [Theory]
    [InlineData(CaminoCodigo.Automatizar, CaminoCodigo.Simplificar)]
    [InlineData(CaminoCodigo.Eliminar, CaminoCodigo.Eliminar)]
    [InlineData(null, null)]
    public void Normalizar_LeeAutomatizarComoSimplificar(string? entrada, string? esperado)
    {
        CaminoCodigo.Normalizar(entrada).Should().Be(esperado);
    }

    [Fact]
    public void Evaluar_UnaDecisionGuardadaComoAutomatizar_SeTrataComoSimplificar()
    {
        // Datos anteriores a la tanda 4: brigada «automatizar» y líder «simplificar» concuerdan.
        var resultado = MotorDecision.Evaluar(CaminoCodigo.NoSe, CaminoCodigo.Automatizar, CaminoCodigo.Simplificar);

        resultado.DecisionFinal.Should().Be(CaminoCodigo.Simplificar);
        resultado.Concordancia.Should().Be(Concordancia.BrigadaYLider);
        CaminoCodigo.EsAccion(CaminoCodigo.Automatizar).Should().BeTrue("una decisión final «automatizar» anterior sigue exigiendo impacto");
    }

    [Fact]
    public void Evaluar_UsuarioSinMapear_NoConcuerdaConNada()
    {
        // `null` = el camino del formulario no se pudo mapear: se comporta como `no_se`.
        MotorDecision.Evaluar(null, null, CaminoCodigo.Eliminar).Estado.Should().Be(EstadoPropuesta.EnRevision);
        MotorDecision.Evaluar(null, CaminoCodigo.Eliminar, CaminoCodigo.Eliminar).DecisionFinal
            .Should().Be(CaminoCodigo.Eliminar, "brigada = líder basta sin el usuario");
    }

    [Fact]
    public void Evaluar_BrigadaIgualALider_ReportaBrigadaYLider()
    {
        var resultado = MotorDecision.Evaluar(CaminoCodigo.NoSe, CaminoCodigo.Eliminar, CaminoCodigo.Eliminar);

        resultado.Concordancia.Should().Be(Concordancia.BrigadaYLider);
    }

    [Fact]
    public void Evaluar_UsuarioIgualALider_ReportaUsuarioYLider()
    {
        var resultado = MotorDecision.Evaluar(CaminoCodigo.Eliminar, CaminoCodigo.Simplificar, CaminoCodigo.Eliminar);

        resultado.DecisionFinal.Should().Be(CaminoCodigo.Eliminar, "líder y usuario prevalecen sobre la brigada");
        resultado.Concordancia.Should().Be(Concordancia.UsuarioYLider);
    }

    [Fact]
    public void Evaluar_CuandoLosTresCoinciden_ReportaBrigadaYLider()
    {
        var resultado = MotorDecision.Evaluar(CaminoCodigo.Simplificar, CaminoCodigo.Simplificar, CaminoCodigo.Simplificar);

        resultado.Concordancia.Should().Be(Concordancia.BrigadaYLider);
        resultado.Regla.Should().Be(ReglaDecision.Accion);
    }

    [Fact]
    public void Evaluar_MantenerPasaASeguimiento_YNingunaDecisionCierraSola()
    {
        var resultado = MotorDecision.Evaluar(CaminoCodigo.NoSe, CaminoCodigo.Mantener, CaminoCodigo.Mantener);

        resultado.Estado.Should().Be(EstadoPropuesta.EnSeguimiento);
        resultado.Regla.Should().Be(ReglaDecision.Mantener);
        MatrizDecisionCasos.Todas.Select(c => (string)c[3]!).Should().NotContain(EstadoPropuesta.Cerrada);
    }

    [Theory]
    [InlineData(CaminoCodigo.Eliminar, EstadoPropuesta.EnSeguimiento)]
    [InlineData(CaminoCodigo.Simplificar, EstadoPropuesta.EnProceso)]
    [InlineData(CaminoCodigo.Mantener, EstadoPropuesta.EnSeguimiento)]
    public void Confirmar_EsLaDecisionFinal_SinConcordanciaConElLider(string decision, string estado)
    {
        var resultado = MotorDecision.Confirmar(decision);

        resultado.DecisionFinal.Should().Be(decision);
        resultado.Estado.Should().Be(estado);
        resultado.ConfirmacionPendiente.Should().BeFalse();
        resultado.Concordancia.Should().Be(Concordancia.Confirmacion);
    }

    [Theory]
    [InlineData(CaminoCodigo.AclararProcedimiento)]
    [InlineData(CaminoCodigo.NoSe)]
    [InlineData(CaminoCodigo.Automatizar)]
    [InlineData("otra")]
    public void Confirmar_RechazaValoresQueNoSonUnaDecision(string decision)
    {
        var accion = () => MotorDecision.Confirmar(decision);

        accion.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(CaminoCodigo.Eliminar, true)]
    [InlineData(CaminoCodigo.AclararProcedimiento, true)]
    [InlineData(CaminoCodigo.Mantener, true)]
    [InlineData(CaminoCodigo.NoSe, false)]
    [InlineData(CaminoCodigo.Automatizar, false)]
    [InlineData(null, false)]
    [InlineData("x", false)]
    public void EsDecisionValida_AceptaSoloLasDecisionesDeGestion(string? valor, bool esperado)
    {
        MotorDecision.EsDecisionValida(valor).Should().Be(esperado);
    }
}

/// <summary>Pruebas de las reglas de cierre (tanda 4, R-IMP-01 y R-IMP-02).</summary>
public class ReglasCierreTests
{
    [Fact]
    public void Cierre_ConAccionEImpactoValido_EsPermitido()
    {
        ReglasCierre.ValidarCierre(EstadoPropuesta.EnSeguimiento, CaminoCodigo.Simplificar, 3, 12.5m)
            .Permitido.Should().BeTrue();
    }

    [Theory]
    [InlineData(null, 10.0)]
    [InlineData(0, 10.0)]
    [InlineData(-1, 10.0)]
    [InlineData(3, null)]
    [InlineData(3, 0.0)]
    [InlineData(3, -2.0)]
    public void Cierre_SinImpactoValido_ExigeImpacto(int? personas, double? horas)
    {
        var resultado = ReglasCierre.ValidarCierre(
            EstadoPropuesta.EnSeguimiento, CaminoCodigo.Eliminar, personas, horas is null ? null : (decimal)horas);

        resultado.Permitido.Should().BeFalse();
        resultado.Codigo.Should().Be(ReglasCierre.ImpactoRequerido);
    }

    [Theory]
    [InlineData(EstadoPropuesta.Nueva)]
    [InlineData(EstadoPropuesta.EnRevision)]
    [InlineData(EstadoPropuesta.EnProceso)]
    [InlineData(EstadoPropuesta.Cerrada)]
    public void Cierre_FueraDeEnSeguimiento_EsTransicionInvalida(string estado)
    {
        var resultado = ReglasCierre.ValidarCierre(estado, CaminoCodigo.Eliminar, 3, 12m);

        resultado.Permitido.Should().BeFalse();
        resultado.Codigo.Should().Be(ReglasCierre.TransicionInvalida);
    }

    [Fact]
    public void Cierre_ConConfirmacionPendiente_SinDecisionFinal_EsTransicionInvalida()
    {
        var resultado = ReglasCierre.ValidarCierre(EstadoPropuesta.EnSeguimiento, null, 3, 12m);

        resultado.Permitido.Should().BeFalse();
        resultado.Codigo.Should().Be(ReglasCierre.TransicionInvalida);
    }

    [Theory]
    [InlineData(CaminoCodigo.Eliminar)]
    [InlineData(CaminoCodigo.Simplificar)]
    [InlineData(CaminoCodigo.Mantener)]
    public void Cierre_SiempreExigeImpacto_TambienConMantener(string decisionFinal)
    {
        var sinImpacto = ReglasCierre.ValidarCierre(EstadoPropuesta.EnSeguimiento, decisionFinal, null, null);
        var conImpacto = ReglasCierre.ValidarCierre(EstadoPropuesta.EnSeguimiento, decisionFinal, 2, 3.5m);

        sinImpacto.Permitido.Should().BeFalse();
        sinImpacto.Codigo.Should().Be(ReglasCierre.ImpactoRequerido);
        conImpacto.Permitido.Should().BeTrue();
    }
}
