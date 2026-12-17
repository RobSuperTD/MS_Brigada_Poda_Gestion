using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Gestion;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>
/// Flujo de gestión de la tanda 3: ficha perezosa, reglas automáticas, decisiones (matriz de §2.3.1),
/// confirmación, impacto, cierre, responsable, líder y línea de tiempo.
/// </summary>
public class GestionPropuestaServiceTests : IDisposable
{
    private readonly GestionHarness _h = new();

    public void Dispose() => _h.Dispose();

    private async Task<Propuesta_> Ficha(long id = 1)
    {
        var ficha = await _h.Db.Propuesta
            .Include(p => p.PreCamCaminoBrigada).Include(p => p.PreCamCaminoLider).Include(p => p.PreCamCaminoFinal)
            .SingleAsync(p => p.PreIdRespuestaFormulario == id);
        var eventos = await _h.Db.EventoPropuesta
            .Include(e => e.EvtTieTipoEvento)
            .Where(e => e.EvtPreIdPropuesta == ficha.PreIdPropuesta)
            .OrderBy(e => e.EvtIdEvento)
            .ToListAsync();
        return new Propuesta_(ficha, eventos.Select(e => e.EvtTieTipoEvento!.TieTipoEvento).ToList(), eventos);
    }

    private sealed record Propuesta_(
        BrigadaDePoda.Api.Domain.Entidades.Propuesta F,
        List<string> Tipos,
        List<BrigadaDePoda.Api.Domain.Entidades.EventoPropuesta> Eventos);

    private async Task Brigada(string camino, string documento = "700001")
    {
        _h.ComoUsuario(documento);
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync(1, camino);
    }

    private async Task Lider(string camino)
    {
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, camino);
    }

    private static async Task<ErrorNegocioException> Falla(Func<Task> accion)
        => (await accion.Should().ThrowAsync<ErrorNegocioException>()).Which;

    // ---------------- ficha perezosa y reglas de la primera actualización ----------------

    [Fact]
    public async Task LaPrimeraActualizacion_CreaLaFicha_SinResponsable_AsignaLider_YRegistraLosEventosEnOrden()
    {
        await Brigada(CaminoCodigo.Eliminar);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnRevision);
        p.F.PreDocumentoResponsable.Should().BeNull("el responsable nunca se asigna solo: solo la brigada lo asigna, de forma explícita");
        p.F.PreIdDocumentoLider.Should().Be("800001");
        p.F.PreOrigenLider.Should().Be("jerarquia");
        p.F.PreIdDocumentoDecisorBrigada.Should().Be("700001");
        p.Tipos.Should().Equal(
            TipoEventoPropuesta.IngresadaFormulario, TipoEventoPropuesta.LiderAsignado, TipoEventoPropuesta.DecisionBrigada);
        p.Eventos.Select(e => e.EvtIdOperacion).Distinct().Should().ContainSingle("comparten la operación (R-EVT-09)");
        _h.Notificador.Avisos.Should().NotContain(a => a.Tipo == TipoAviso.ResponsableAsignado, "sin responsable no hay a quién avisarle");
    }

    [Fact]
    public async Task IngresadaFormulario_OcurrioCuandoElAutorEnvioElFormulario_NoCuandoSeCreaLaFicha()
    {
        await Brigada(CaminoCodigo.Eliminar);

        var ingresada = (await Ficha()).Eventos.First();
        ingresada.EvtFechaEvento.Should().Be(new DateTime(2026, 11, 20, 9, 30, 0));
        ingresada.EvtFechaCreacion.Should().BeAfter(ingresada.EvtFechaEvento);
        ingresada.EvtOrigen.Should().Be("sistema");
        ingresada.EvtDatos.Should().Contain("\"decisionUsuario\":\"eliminar\"");
    }

    [Fact]
    public async Task ElAutorNuncaApareceEnLosEventos()
    {
        await Brigada(CaminoCodigo.Eliminar);
        await Lider(CaminoCodigo.Simplificar);

        var texto = string.Join(" ", (await Ficha()).Eventos.Select(e => $"{e.EvtDescripcion} {e.EvtDatos}"));

        texto.Should().NotContain("900001").And.NotContain("Persona Sintética", "R-EVT-07: el autor vive solo en Snowflake");
    }

    [Fact]
    public async Task NingunaAccion_AsignaResponsableSola()
    {
        _h.Agregar(GestionHarness.Respuesta(2));
        _h.Agregar(GestionHarness.Respuesta(3));
        _h.ComoUsuario("700001");

        await _h.CrearServicio().RegistrarDecisionBrigadaAsync(1, CaminoCodigo.Eliminar);
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync(2, CaminoCodigo.Eliminar);
        await _h.CrearServicio().ComentarAsync(3, "Una nota interna.");

        foreach (var id in new long[] { 1, 2, 3 })
        {
            (await Ficha(id)).F.PreDocumentoResponsable.Should().BeNull($"la propuesta {id} no tiene responsable hasta que la brigada lo asigne");
        }

        _h.Notificador.Avisos.Should().NotContain(a => a.Tipo == TipoAviso.ResponsableAsignado);
    }

    [Fact]
    public async Task LaDecisionDeLaBrigadaNoCambiaAlResponsableYaAsignado()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarResponsableAsync(1, "700002");

        await Brigada(CaminoCodigo.Eliminar);

        (await Ficha()).F.PreDocumentoResponsable.Should().Be("700002");
    }

    [Fact]
    public async Task LaPrimeraAsignacionExplicita_CreaLaFichaConEseResponsable_YAvisaAlResponsableYAlLider()
    {
        _h.ComoUsuario("700001");

        await _h.CrearServicio().AsignarResponsableAsync(1, "700002");

        var p = await Ficha();
        p.F.PreDocumentoResponsable.Should().Be("700002");
        p.Eventos.Count(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.ResponsableAsignado).Should().Be(1);
        p.Eventos.Single(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.ResponsableAsignado)
            .EvtDatos.Should().Contain("asignacion").And.NotContain("reasignacion");
        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.ResponsableAsignado && a.DocumentoResponsable == "700002");
        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.LiderAsignado && a.DocumentoLider == "800001",
            "en la misma operación se asignó el líder por jerarquía: también se le avisa");
    }

    [Fact]
    public async Task CambiarElResponsable_EsUnaReasignacion_YAvisaAlNuevo()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarResponsableAsync(1, "700002");
        _h.Notificador.Avisos.Clear();

        await _h.CrearServicio().AsignarResponsableAsync(1, "700001");

        (await Ficha()).Eventos.Last(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.ResponsableAsignado)
            .EvtDatos.Should().Contain("reasignacion");
        _h.Notificador.Avisos.Should().ContainSingle(a => a.Tipo == TipoAviso.ResponsableAsignado && a.DocumentoResponsable == "700001");
    }

    [Fact]
    public async Task PedirAclararElProcedimiento_GeneraUnAvisoParaElLiderYElResponsable()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarResponsableAsync(1, "700002");
        _h.Notificador.Avisos.Clear();

        await Brigada(CaminoCodigo.AclararProcedimiento);

        _h.Notificador.Avisos.Should().ContainSingle(a => a.Tipo == TipoAviso.AclararProcedimiento
            && a.DocumentoLider == "800001" && a.DocumentoResponsable == "700002");
    }

    [Fact]
    public async Task LasDemasDecisionesDeLaBrigada_NoGeneranElAvisoDeAclarar()
    {
        await Brigada(CaminoCodigo.Eliminar);

        _h.Notificador.Avisos.Should().NotContain(a => a.Tipo == TipoAviso.AclararProcedimiento);
    }

    [Fact]
    public async Task UnaOperacionFallida_NoDejaFichaNiEventos()
    {
        _h.ComoUsuario("700001");

        var error = await Falla(() => _h.CrearServicio().CerrarAsync(1, 3, 10m));

        error.Codigo.Should().Be("TRANSICION_INVALIDA");
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
        (await _h.Db.EventoPropuesta.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task UnaRespuestaQueNoExiste_Responde404()
    {
        var error = await Falla(() => _h.CrearServicio().RegistrarDecisionBrigadaAsync(999, CaminoCodigo.Eliminar));

        error.StatusCode.Should().Be(404);
    }

    [Fact]
    public async Task LaDecisionDeBrigada_RechazaValoresQueNoSonUnaDecision()
    {
        var accion = () => _h.CrearServicio().RegistrarDecisionBrigadaAsync(1, "no_se");

        var error = await Falla(accion);

        error.Codigo.Should().Be("VALIDATION_ERROR");
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
    }

    // ---------------- concordancia (matriz §2.3.1) ----------------

    [Fact]
    public async Task BrigadaIgualALider_DaDecisionFinal_YElEstadoPasaAEnProceso()
    {
        await Brigada(CaminoCodigo.Simplificar);
        await Lider(CaminoCodigo.Simplificar);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnProceso);
        p.F.PreCamCaminoFinal!.CamCamino.Should().Be("simplificar");
        p.Tipos.TakeLast(2).Should().Equal(TipoEventoPropuesta.DecisionLider, TipoEventoPropuesta.DecisionFinal);
        System.Text.Json.JsonDocument.Parse(p.Eventos.Last().EvtDatos!).RootElement
            .GetProperty("concordancia").GetString().Should().Be("brigada+lider");
        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.DecisionFinal && a.DecisionFinal == "simplificar");
    }

    [Fact]
    public async Task LiderIgualAlUsuario_DaDecisionFinalSinQueLaBrigadaDecida_YLaBloquea()
    {
        // El autor sugirió `eliminar`: si el líder también decide `eliminar`, no hace falta la brigada (caso 2).
        await Lider(CaminoCodigo.Eliminar);

        var p = await Ficha();
        p.F.PreCamCaminoFinal!.CamCamino.Should().Be("eliminar");
        p.F.PreCamIdCaminoBrigada.Should().BeNull();

        var error = await Falla(() => Brigada(CaminoCodigo.Simplificar));
        error.Codigo.Should().Be("DECISION_FINAL_EXISTENTE");
        error.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task LiderYUsuario_PrevalecenSobreLaBrigada_AunQueEstaHayaDecididoMantener()
    {
        await Brigada(CaminoCodigo.Mantener);
        await Lider(CaminoCodigo.Eliminar);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnSeguimiento);
        p.F.PreCamCaminoFinal!.CamCamino.Should().Be("eliminar");
    }

    [Fact]
    public async Task UsuarioYBrigadaSinElLider_NoDanDecisionFinal()
    {
        await Brigada(CaminoCodigo.Eliminar);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnRevision);
        p.F.PreCamIdCaminoFinal.Should().BeNull();
        p.F.PreCamCaminoFinal.Should().BeNull();
    }

    [Fact]
    public async Task BrigadaYLiderEnMantener_PasanASeguimiento_YYaNoCierranSolos()
    {
        await Brigada(CaminoCodigo.Mantener);
        await Lider(CaminoCodigo.Mantener);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnSeguimiento);
        p.F.PreFechaCierre.Should().BeNull();
        p.Tipos.TakeLast(3).Should().Equal(
            TipoEventoPropuesta.DecisionLider, TipoEventoPropuesta.DecisionFinal, TipoEventoPropuesta.SeguimientoProgramado);
        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.DecisionFinal && !a.Cerrada && a.FechaSeguimiento != null);
    }

    [Fact]
    public async Task LaDecisionFinalEliminar_ProgramaElSeguimientoAutomatico_A30DiasConLiderYResponsableDeLaPropuesta()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarResponsableAsync(1, "700002");
        await Brigada(CaminoCodigo.Eliminar);
        await Lider(CaminoCodigo.Eliminar);

        var seguimiento = await _h.Db.Seguimiento.SingleAsync();
        seguimiento.SegOrigen.Should().Be("automatico");
        seguimiento.SegIncluyeLider.Should().BeTrue();
        seguimiento.SegEstadoSeguimiento.Should().Be("programado");
        seguimiento.SegIdDocumentoResponsable.Should().BeNull("el responsable se lee de la propuesta (R-SEG-08)");
        (await _h.CrearSeguimientos().ListarAsync(null, null, null, null, esBrigada: true)).Single().DocumentoResponsable.Should().Be("700002");
        seguimiento.SegTitulo.Should().Be("Seguimiento a 30 días");
        // Hoy (reloj de prueba) es lunes 2026-12-14; +30 días = miércoles 2027-01-13, 09:00 de Bogotá = 14:00 UTC.
        seguimiento.SegFechaProgramada.ToUniversalTime().Should().Be(new DateTime(2027, 1, 13, 14, 0, 0, DateTimeKind.Utc));
        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnSeguimiento);
        p.Eventos.Last().EvtDatos.Should().Contain("automatico");
    }

    [Fact]
    public async Task LaDecisionFinalSimplificar_QuedaEnProceso_SinSeguimientoHastaPasarloAseguimiento()
    {
        await LlevarAEnProcesoConSimplificarAsync();

        (await Ficha()).F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnProceso);
        (await _h.Db.Seguimiento.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task PasarASeguimiento_DesdeEnProcesoConDecisionFinal_ProgramaElSeguimientoYAvisaAlLiderYAlResponsable()
    {
        await LlevarAEnProcesoConSimplificarAsync();
        _h.ComoUsuario("700001");

        await _h.CrearServicio().PasarASeguimientoAsync(1, null);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnSeguimiento);
        p.Tipos.TakeLast(2).Should().Equal(TipoEventoPropuesta.PasadaASeguimiento, TipoEventoPropuesta.SeguimientoProgramado);
        var seguimiento = await _h.Db.Seguimiento.SingleAsync();
        seguimiento.SegOrigen.Should().Be("automatico");
        seguimiento.SegFechaProgramada.ToUniversalTime().Should().Be(new DateTime(2027, 1, 13, 14, 0, 0, DateTimeKind.Utc));
        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.PasoSeguimiento && a.DocumentoLider == "800001");
    }

    [Fact]
    public async Task PasarASeguimiento_ConUnaFechaEditada_LaRespeta_PeroDebeSerFutura()
    {
        await LlevarAEnProcesoConSimplificarAsync();
        _h.ComoUsuario("700001");

        var pasada = await Falla(() => _h.CrearServicio().PasarASeguimientoAsync(1, new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc)));
        pasada.Codigo.Should().Be("VALIDATION_ERROR");

        var elegida = new DateTime(2027, 1, 20, 21, 30, 0, DateTimeKind.Utc);
        await _h.CrearServicio().PasarASeguimientoAsync(1, elegida);

        (await _h.Db.Seguimiento.SingleAsync()).SegFechaProgramada.ToUniversalTime().Should().Be(elegida);
    }

    [Theory]
    [InlineData("nueva")]
    [InlineData("revision")]
    [InlineData("pendiente")]
    [InlineData("seguimiento")]
    public async Task PasarASeguimiento_FueraDeEnProcesoConDecisionFinal_Responde422(string situacion)
    {
        _h.ComoUsuario("700001");
        switch (situacion)
        {
            case "revision":
                await Brigada(CaminoCodigo.Eliminar);
                break;
            case "pendiente":
                await Brigada(CaminoCodigo.AclararProcedimiento);
                break;
            case "seguimiento":
                await Brigada(CaminoCodigo.Eliminar);
                await Lider(CaminoCodigo.Eliminar);
                break;
            default:
                await _h.CrearServicio().ComentarAsync(1, "Solo para crear la ficha.");
                break;
        }

        var error = await Falla(() => _h.CrearServicio().PasarASeguimientoAsync(1, null));

        error.Codigo.Should().Be("TRANSICION_INVALIDA");
        error.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task ElLiderPuedeCambiarSuDecision_MientrasNoHayaDecisionFinal()
    {
        await Lider(CaminoCodigo.Simplificar);
        await Lider(CaminoCodigo.Mantener);

        var decisiones = (await Ficha()).Eventos
            .Where(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.DecisionLider).ToList();
        decisiones.Should().HaveCount(2);
        decisiones[1].EvtDatos.Should().Contain("\"anterior\":\"simplificar\"").And.Contain("\"nueva\":\"mantener\"");
    }

    // ---------------- quién puede decidir como líder ----------------

    [Fact]
    public async Task SoloElLiderDeLaPropuestaPuedeDecidirComoLider()
    {
        _h.ComoUsuario("700001");

        var error = await Falla(() => _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Eliminar));

        error.StatusCode.Should().Be(403);
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ElLiderDerivadoQueActuaAntesDeLaFicha_LaCreaConEseLider_SinResponsable_YSeLeAvisa()
    {
        await Lider(CaminoCodigo.Simplificar);

        var p = await Ficha();
        p.F.PreIdDocumentoLider.Should().Be("800001");
        p.F.PreOrigenLider.Should().Be("jerarquia");
        p.F.PreDocumentoResponsable.Should().BeNull("el responsable nunca se asigna solo");
        p.Tipos.Should().Equal(
            TipoEventoPropuesta.IngresadaFormulario, TipoEventoPropuesta.LiderAsignado, TipoEventoPropuesta.DecisionLider);
        _h.Notificador.Avisos.Where(a => a.Tipo == TipoAviso.LiderAsignado)
            .Should().ContainSingle(a => a.DocumentoLider == "800001", "al asignar un líder se le avisa, incluso si es quien actúa");
    }

    [Fact]
    public async Task SiLaEstructuraNoEstaDisponible_LaDecisionDelLiderResponde503()
    {
        _h.Organizacion.Falla = true;
        _h.ComoUsuario("800001");

        var error = await Falla(() => _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Eliminar));

        error.StatusCode.Should().Be(503);
        error.Codigo.Should().Be("FUENTE_NO_DISPONIBLE");
    }

    [Fact]
    public async Task SiLaEstructuraNoEstaDisponible_LaBrigadaIgualPuedeActuar_YElLiderSeReintentaDespues()
    {
        _h.Organizacion.Falla = true;
        await Brigada(CaminoCodigo.Eliminar);
        (await Ficha()).F.PreIdDocumentoLider.Should().BeNull();

        _h.Organizacion.Falla = false;
        await Brigada(CaminoCodigo.Simplificar);

        (await Ficha()).F.PreIdDocumentoLider.Should().Be("800001", "cada actualización reintenta el líder mientras falte");
    }

    // ---------------- aclarar procedimiento y confirmación (R-DEC-05) ----------------

    [Fact]
    public async Task AclararProcedimiento_DejaLaConfirmacionPendiente_YBloqueaALaBrigada()
    {
        await Brigada(CaminoCodigo.AclararProcedimiento);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnProceso);
        p.F.PreConfirmacionPendiente.Should().BeTrue();
        p.F.PreCamIdCaminoFinal.Should().BeNull();
        p.F.PreCamCaminoFinal.Should().BeNull();

        var error = await Falla(() => Brigada(CaminoCodigo.Eliminar, "700002"));
        error.Codigo.Should().Be("DECISION_FINAL_EXISTENTE");
    }

    [Fact]
    public async Task LaConfirmacion_LaHaceOtroMiembro_YEsLaDecisionFinalSinConcordarConElLider()
    {
        await Brigada(CaminoCodigo.AclararProcedimiento);
        await Lider(CaminoCodigo.Mantener);

        _h.ComoUsuario("700002");
        await _h.CrearServicio().ConfirmarAsync(1, CaminoCodigo.Simplificar);

        var p = await Ficha();
        p.F.PreCamCaminoFinal!.CamCamino.Should().Be("simplificar");
        p.F.PreConfirmacionPendiente.Should().BeFalse();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnProceso);
        p.F.PreIdDocumentoConfirmador.Should().Be("700002");
        p.Tipos.Last().Should().Be(TipoEventoPropuesta.ConfirmacionFinal);
        p.Eventos.Last().EvtDatos.Should().Contain("700001", "registra quién pidió aclarar");
    }

    [Fact]
    public async Task ConfirmarConMantener_PasaASeguimiento_ConSuSeguimientoAutomatico()
    {
        await Brigada(CaminoCodigo.AclararProcedimiento);

        _h.ComoUsuario("700002");
        await _h.CrearServicio().ConfirmarAsync(1, CaminoCodigo.Mantener);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnSeguimiento);
        p.Tipos.TakeLast(2).Should().Equal(TipoEventoPropuesta.ConfirmacionFinal, TipoEventoPropuesta.SeguimientoProgramado);
        (await _h.Db.Seguimiento.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task ConfirmarElMismoQuePidioAclarar_Responde403()
    {
        await Brigada(CaminoCodigo.AclararProcedimiento);

        var error = await Falla(() => _h.CrearServicio().ConfirmarAsync(1, CaminoCodigo.Eliminar));

        error.Codigo.Should().Be("CONFIRMACION_MISMO_DECISOR");
        error.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task ConfirmarSinPendiente_Responde409()
    {
        await Brigada(CaminoCodigo.Eliminar);
        _h.ComoUsuario("700002");

        var error = await Falla(() => _h.CrearServicio().ConfirmarAsync(1, CaminoCodigo.Eliminar));

        error.Codigo.Should().Be("CONFIRMACION_NO_PENDIENTE");
    }

    [Fact]
    public async Task ConfirmarSinLiderAsignado_Responde422()
    {
        _h.Organizacion.Jefes.Clear();
        await Brigada(CaminoCodigo.AclararProcedimiento);
        _h.ComoUsuario("700002");

        var error = await Falla(() => _h.CrearServicio().ConfirmarAsync(1, CaminoCodigo.Eliminar));

        error.Codigo.Should().Be("LIDER_REQUERIDO");
        error.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task LaConfirmacion_SoloAceptaEliminarSimplificarOMantener()
    {
        await Brigada(CaminoCodigo.AclararProcedimiento);
        _h.ComoUsuario("700002");

        var error = await Falla(() => _h.CrearServicio().ConfirmarAsync(1, CaminoCodigo.AclararProcedimiento));

        error.Codigo.Should().Be("VALIDATION_ERROR");
        (await Falla(() => _h.CrearServicio().ConfirmarAsync(1, CaminoCodigo.Automatizar))).Codigo.Should().Be("VALIDATION_ERROR");
    }

    [Theory]
    [InlineData(CaminoCodigo.Automatizar)]
    [InlineData("inventada")]
    public async Task LasDecisionesDeBrigadaYLider_NoAceptanAutomatizar(string camino)
    {
        var brigada = await Falla(() => _h.CrearServicio().RegistrarDecisionBrigadaAsync(1, camino));
        _h.ComoUsuario("800001", "Líder Uno");
        var lider = await Falla(() => _h.CrearServicio().RegistrarDecisionLiderAsync(1, camino));

        brigada.Codigo.Should().Be("VALIDATION_ERROR");
        lider.Codigo.Should().Be("VALIDATION_ERROR");
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0, "una decisión inválida no crea la ficha");
    }

    // ---------------- impacto y cierre (R-CIERRE) ----------------

    private async Task LlevarAEnProcesoConSimplificarAsync()
    {
        await Brigada(CaminoCodigo.Simplificar);
        await Lider(CaminoCodigo.Simplificar);
        _h.ComoUsuario("700001");
    }

    /// <summary>Simplificar → «Pasar a seguimiento»: el estado desde el que se registra el impacto y se cierra.</summary>
    private async Task LlevarAEnSeguimientoConSimplificarAsync()
    {
        await LlevarAEnProcesoConSimplificarAsync();
        await _h.CrearServicio().PasarASeguimientoAsync(1, null);
    }

    [Fact]
    public async Task Cerrar_SinImpacto_Responde422ImpactoRequerido()
    {
        await LlevarAEnSeguimientoConSimplificarAsync();

        var error = await Falla(() => _h.CrearServicio().CerrarAsync(1, null, null));

        error.Codigo.Should().Be("IMPACTO_REQUERIDO");
        error.StatusCode.Should().Be(422);
    }

    [Theory]
    [InlineData(0, 5.0)]
    [InlineData(3, 0.0)]
    [InlineData(null, 5.0)]
    [InlineData(3, null)]
    public async Task Cerrar_ConUnImpactoInvalido_Responde422ImpactoRequerido_YNoCierra(int? personas, double? horas)
    {
        await LlevarAEnSeguimientoConSimplificarAsync();

        var error = await Falla(() => _h.CrearServicio().CerrarAsync(1, personas, horas is null ? null : (decimal)horas));

        error.Codigo.Should().Be("IMPACTO_REQUERIDO");
        (await Ficha()).F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnSeguimiento);
    }

    [Fact]
    public async Task ImpactoYCierre_SonUnSoloPaso_YRegistranSusEventos()
    {
        await LlevarAEnSeguimientoConSimplificarAsync();

        await _h.CrearServicio().CerrarAsync(1, 3, 12.5m);

        var p = await Ficha();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.Cerrada);
        p.F.PreCantidadPersonasImpacto.Should().Be(3);
        p.F.PreValorHorasMesImpacto.Should().Be(12.5m);
        p.Tipos.TakeLast(3).Should().Equal(
            TipoEventoPropuesta.ImpactoRegistrado, TipoEventoPropuesta.SeguimientoCancelado, TipoEventoPropuesta.Cerrada);
        p.Eventos.Last().EvtDatos.Should().Contain("manual").And.Contain("12.5");
        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.Cierre && a.Personas == 3);
    }

    [Fact]
    public async Task CerrarConDecisionFinalMantener_TambienPideImpacto_ComoConfirmacionDeLaBrigada()
    {
        await Brigada(CaminoCodigo.Mantener);
        await Lider(CaminoCodigo.Mantener);                              // en seguimiento
        _h.ComoUsuario("700001");

        (await Falla(() => _h.CrearServicio().CerrarAsync(1, null, null))).Codigo.Should().Be("IMPACTO_REQUERIDO");
        await _h.CrearServicio().CerrarAsync(1, 2, 4m);

        (await Ficha()).F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.Cerrada);
    }

    [Fact]
    public async Task AlCerrar_LosSeguimientosPendientesSeCancelan_YLosYaResueltosNo()
    {
        await LlevarAEnSeguimientoConSimplificarAsync();                // deja el seguimiento automático
        var ficha = await Ficha();
        _h.Db.Seguimiento.AddRange(
            new BrigadaDePoda.Api.Domain.Entidades.Seguimiento
            {
                SegPrePropuestaId = ficha.F.PreIdPropuesta, SegTitulo = "Llamar", SegFechaProgramada = DateTime.UtcNow.AddDays(3),
                SegEstadoSeguimiento = "programado", SegUsuarioCreacion = "700001"
            },
            new BrigadaDePoda.Api.Domain.Entidades.Seguimiento
            {
                SegPrePropuestaId = ficha.F.PreIdPropuesta, SegTitulo = "Ya hecho", SegFechaProgramada = DateTime.UtcNow.AddDays(-3),
                SegEstadoSeguimiento = "realizado", SegResultado = "ok", SegUsuarioCreacion = "700001"
            });
        await _h.Db.SaveChangesAsync();

        await _h.CrearServicio().CerrarAsync(1, 3, 12.5m);

        var seguimientos = await _h.Db.Seguimiento.AsNoTracking().OrderBy(s => s.SegIdSeguimiento).ToListAsync();
        seguimientos.Where(s => s.SegEstadoSeguimiento == "cancelado").Select(s => s.SegResultado).Should().Equal("Propuesta cerrada", "Propuesta cerrada");
        seguimientos.Single(s => s.SegTitulo == "Ya hecho").SegEstadoSeguimiento.Should().Be("realizado");
        (await Ficha()).Tipos.Count(t => t == TipoEventoPropuesta.SeguimientoCancelado).Should().Be(2);
        var cancelado = (await Ficha()).Eventos.First(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.SeguimientoCancelado);
        cancelado.EvtOrigen.Should().Be("sistema");
        cancelado.EvtDatos.Should().Contain("\"motivo\":\"cierre\"");
    }

    [Fact]
    public async Task Cerrar_EnUnEstadoQueNoEsEnSeguimiento_Responde422TransicionInvalida()
    {
        await Brigada(CaminoCodigo.Eliminar);                       // en revisión
        (await Falla(() => _h.CrearServicio().CerrarAsync(1, 3, 12m))).Codigo.Should().Be("TRANSICION_INVALIDA");

        await Lider(CaminoCodigo.Simplificar);                      // sin concordancia
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync(1, CaminoCodigo.Simplificar);   // final simplificar: en proceso
        var error = await Falla(() => _h.CrearServicio().CerrarAsync(1, 3, 12m));

        error.Codigo.Should().Be("TRANSICION_INVALIDA");
        error.Message.Should().Contain("seguimiento");
    }

    // ---------------- responsable y líder ----------------

    [Fact]
    public async Task Responsable_DebeSerUnMiembroActivoDeLaBrigada()
    {
        var error = await Falla(() => _h.CrearServicio().AsignarResponsableAsync(1, "800001"));

        error.Codigo.Should().Be("RESPONSABLE_INVALIDO");
        error.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task Responsable_ReasignarAlMismo_NoGeneraEventoNiAviso()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarResponsableAsync(1, "700002");
        var avisos = _h.Notificador.Avisos.Count;

        await _h.CrearServicio().AsignarResponsableAsync(1, "700002");

        (await Ficha()).Eventos.Count(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.ResponsableAsignado).Should().Be(1);
        _h.Notificador.Avisos.Count.Should().Be(avisos);
    }

    [Fact]
    public async Task Lider_AsignarUnaPersonaInactiva_Responde422()
    {
        var error = await Falla(() => _h.CrearServicio().AsignarLiderAsync(1, "0000"));

        error.Codigo.Should().Be("LIDER_INVALIDO");
    }

    [Fact]
    public async Task Lider_AsignarAQuienNoEstaEnLaListaDeLideres_Responde422_SinCrearLaFicha()
    {
        // 700002 es personal activo, pero no es jefe de nadie en la estructura.
        var error = await Falla(() => _h.CrearServicio().AsignarLiderAsync(1, "700002"));

        error.Codigo.Should().Be("LIDER_INVALIDO");
        error.StatusCode.Should().Be(422);
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Lider_ElAutorNuncaPuedeSerElLiderDeSuPropuesta_AunqueFigureComoJefe()
    {
        _h.Organizacion.LideresAdicionales.Add("900001");
        _h.FuentePersonas.Personas.Add(new BrigadaDePoda.Api.Servicios.Externos.Personas.PersonaActivaFuente(
            "900001", "Autor Uno", "ANALISTA", "AREA A", "x", null));

        var error = await Falla(() => _h.CrearServicio().AsignarLiderAsync(1, "900001"));

        error.Codigo.Should().Be("LIDER_INVALIDO");
        error.Message.Should().NotContain("autor", "el motivo no se revela para no exponer al autor");
    }

    [Fact]
    public async Task Lider_ConLaEstructuraCaida_Responde503()
    {
        _h.Organizacion.Falla = true;

        var error = await Falla(() => _h.CrearServicio().AsignarLiderAsync(1, "800002"));

        error.Codigo.Should().Be("FUENTE_NO_DISPONIBLE");
        error.StatusCode.Should().Be(503);
    }

    [Fact]
    public async Task CambiarElLider_DescartaLaDecisionDelAnterior_YVuelveAEvaluarElEstado()
    {
        await Brigada(CaminoCodigo.Eliminar);
        await Lider(CaminoCodigo.Simplificar);

        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarLiderAsync(1, "800002");

        var p = await Ficha();
        p.F.PreIdDocumentoLider.Should().Be("800002");
        p.F.PreOrigenLider.Should().Be("brigada");
        p.F.PreCamIdCaminoLider.Should().BeNull();
        p.F.PreCamCaminoLider.Should().BeNull();
        p.F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnRevision);
        p.Tipos.TakeLast(2).Should().Equal(TipoEventoPropuesta.DecisionLiderDescartada, TipoEventoPropuesta.LiderAsignado);
        p.Eventos.Last().EvtDatos.Should().Contain("800001").And.Contain("800002");
    }

    [Fact]
    public async Task CambiarElLider_ConDecisionFinal_Responde409()
    {
        await Brigada(CaminoCodigo.Simplificar);
        await Lider(CaminoCodigo.Simplificar);
        _h.ComoUsuario("700001");

        var error = await Falla(() => _h.CrearServicio().AsignarLiderAsync(1, "800002"));

        error.Codigo.Should().Be("DECISION_FINAL_EXISTENTE");
    }

    [Fact]
    public async Task AsignarElMismoLider_NoHaceNada()
    {
        await Brigada(CaminoCodigo.Eliminar);
        var antes = (await Ficha()).Eventos.Count;

        await _h.CrearServicio().AsignarLiderAsync(1, "800001");

        (await Ficha()).Eventos.Count.Should().Be(antes);
    }

    [Fact]
    public async Task AlAsignarUnLider_SeAvisaAlLider_YSinResponsableNoHayAvisoDeResponsable()
    {
        _h.ComoUsuario("700001");

        await _h.CrearServicio().AsignarLiderAsync(1, "800002");

        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.LiderAsignado && a.DocumentoLider == "800002");
        _h.Notificador.Avisos.Should().NotContain(a => a.Tipo == TipoAviso.ResponsableAsignado, "el responsable no se asigna solo");
    }

    // ---------------- contenido modificado ----------------

    [Fact]
    public async Task SiElContenidoCambioEnSnowflake_LaSiguienteActualizacionRegistraContenidoModificado()
    {
        await Brigada(CaminoCodigo.Eliminar);
        _h.Agregar(GestionHarness.Respuesta(1) with { Actividad = "Actividad corregida en el Excel" });

        await Brigada(CaminoCodigo.Simplificar);

        var p = await Ficha();
        p.Tipos.Should().Contain(TipoEventoPropuesta.ContenidoModificado);
        var evento = p.Eventos.Single(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.ContenidoModificado);
        evento.EvtDatos.Should().Contain("hashAnterior").And.Contain("hashNuevo");
        evento.EvtDatos.Should().NotContain("corregida", "no se copia el contenido");

        await Brigada(CaminoCodigo.Eliminar);
        (await Ficha()).Tipos.Count(t => t == TipoEventoPropuesta.ContenidoModificado).Should().Be(1, "el hash ya se actualizó");
    }

    // ---------------- no_se (R-DEC-08) ----------------

    [Fact]
    public async Task UsuarioNoSe_NoConcuerdaConNada_LaFinalDependeDeBrigadaIgualALider()
    {
        _h.Agregar(GestionHarness.Respuesta(1, camino: "No sé"));
        await Brigada(CaminoCodigo.Eliminar);
        await Lider(CaminoCodigo.Simplificar);
        (await Ficha()).F.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnRevision);

        await Brigada(CaminoCodigo.Simplificar);

        (await Ficha()).F.PreCamCaminoFinal!.CamCamino.Should().Be("simplificar");
    }
}
