using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Gestion;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>
/// Tanda 4 §4: la decisión del líder exige justificación y estimación de coste laboral (R-DEC-11/12) y «Rechazar asignación» tiene dos caminos:
/// el líder elige a otro (R-DEC-13) o, si llegó por un proyecto, la propuesta vuelve a la brigada (R-DEC-14).
/// Escenario del arnés: líder 800001 (jefe del autor), líder 800002 (en la estructura), brigada 700001 y 700002.
/// </summary>
public class DecisionLiderYRechazoTests : IDisposable
{
    private const string Justificacion = "No es de mi área; la hace Mercadeo.";
    private readonly GestionHarness _h = new();

    public DecisionLiderYRechazoTests()
    {
        _h.SembrarTiposAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _h.Dispose();

    private static async Task<ErrorNegocioException> Falla(Func<Task> accion)
        => (await accion.Should().ThrowAsync<ErrorNegocioException>()).Which;

    private async Task<BrigadaDePoda.Api.Domain.Entidades.Propuesta> Ficha(long id = 1)
        => await _h.Db.Propuesta.AsNoTracking().Include(p => p.PreCamCaminoLider).Include(p => p.PreCamCaminoBrigada).SingleAsync(p => p.PreIdRespuestaFormulario == id.ToString());

    private async Task<List<string>> Tipos(long id = 1)
    {
        var ficha = await Ficha(id);
        return await _h.Db.EventoPropuesta.AsNoTracking()
            .Where(e => e.EvtPreIdPropuesta == ficha.PreIdPropuesta).OrderBy(e => e.EvtIdEvento)
            .Select(e => e.EvtTieTipoEvento!.TieTipoEvento).ToListAsync();
    }

    private Task Decidir(string camino, string? justificacion = Justificacion, int? personas = 3, decimal? horas = 6m, string lider = "800001")
    {
        _h.ComoUsuario(lider, "Líder");
        return _h.CrearServicio().RegistrarDecisionLiderAsync("1", camino, justificacion, personas, horas);
    }

    private Task Rechazar(string usuario = "800001", string? justificacion = Justificacion, string? nuevo = "800002")
    {
        _h.ComoUsuario(usuario, "Líder");
        return _h.CrearServicio().RechazarAsignacionAsync("1", justificacion, nuevo);
    }

    // ---------------------------------------------------------------- R-DEC-11 / R-DEC-12

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("         ")]
    [InlineData("corta")]
    public async Task LaDecision_SinJustificacionValida_Responde422_SinCrearLaFicha(string? justificacion)
    {
        var error = await Falla(() => Decidir(CaminoCodigo.Eliminar, justificacion));

        error.Codigo.Should().Be("JUSTIFICACION_REQUERIDA");
        error.StatusCode.Should().Be(422);
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task LaJustificacion_NoPuedePasarDe2000Caracteres_YLosEspaciosDeLosExtremosNoCuentan()
    {
        (await Falla(() => Decidir(CaminoCodigo.Eliminar, new string('a', 2001)))).Codigo.Should().Be("JUSTIFICACION_REQUERIDA");
        (await Falla(() => Decidir(CaminoCodigo.Eliminar, "   corto   "))).Codigo.Should().Be("JUSTIFICACION_REQUERIDA");

        await Decidir(CaminoCodigo.Simplificar, "  " + new string('a', 2000) + "  ");

        (await Ficha()).PreJustificacionLider.Should().HaveLength(2000);
    }

    [Theory]
    [InlineData(null, 5.0)]
    [InlineData(0, 5.0)]
    [InlineData(-1, 5.0)]
    [InlineData(3, null)]
    [InlineData(3, 0.0)]
    [InlineData(3, -1.5)]
    public async Task LaDecision_SinEstimacionValida_Responde422(int? personas, double? horas)
    {
        var error = await Falla(() => Decidir(CaminoCodigo.Eliminar, Justificacion, personas, horas is null ? null : (decimal)horas));

        error.Codigo.Should().Be("ESTIMACION_REQUERIDA");
        error.StatusCode.Should().Be(422);
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData(CaminoCodigo.Eliminar)]
    [InlineData(CaminoCodigo.Simplificar)]
    [InlineData(CaminoCodigo.AclararProcedimiento)]
    [InlineData(CaminoCodigo.Mantener)]
    public async Task CualquierDecisionDelLider_GuardaJustificacionYEstimacion_YLasDejaEnElEvento(string camino)
    {
        await Decidir(camino, "  Se hace una vez al mes.  ", 3, 6.5m);

        var ficha = await Ficha();
        ficha.PreJustificacionLider.Should().Be("Se hace una vez al mes.");
        ficha.PreCantidadPersonasEstimacion.Should().Be(3);
        ficha.PreValorHorasMesEstimacion.Should().Be(6.5m);
        ficha.PreFechaEstimacion.Should().NotBeNull();
        var evento = await _h.Db.EventoPropuesta.AsNoTracking().OrderBy(e => e.EvtIdEvento)
            .LastAsync(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.DecisionLider);
        evento.EvtDatos.Should().Contain("Se hace una vez al mes.").And.Contain("\"personas\":3").And.Contain("6.5");
    }

    [Fact]
    public async Task AlCambiarSuDecision_LaEstimacionSeReemplaza_YLaAnteriorQuedaEnElEvento()
    {
        await Decidir(CaminoCodigo.Simplificar, "Primera justificación.", 2, 4m);
        await Decidir(CaminoCodigo.Mantener, "Segunda justificación.", 5, 8m);

        var ficha = await Ficha();
        ficha.PreCantidadPersonasEstimacion.Should().Be(5);
        ficha.PreJustificacionLider.Should().Be("Segunda justificación.");
        var segundo = await _h.Db.EventoPropuesta.AsNoTracking().OrderBy(e => e.EvtIdEvento)
            .LastAsync(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.DecisionLider);
        segundo.EvtDatos.Should().Contain("\"personasAnterior\":2").And.Contain("\"anterior\":\"simplificar\"");
    }

    [Fact]
    public async Task ElBloqueoPorDecisionFinal_SigueRigiendo_AntesQueNada()
    {
        await Decidir(CaminoCodigo.Eliminar);                         // usuario = líder: decisión final

        var error = await Falla(() => Decidir(CaminoCodigo.Simplificar));

        error.Codigo.Should().Be("DECISION_FINAL_EXISTENTE");
    }

    // ---------------------------------------------------------------- R-DEC-13 · rechazar con reasignación

    [Fact]
    public async Task Rechazar_ElLiderDerivado_CreaLaFichaYReasigna_SinAvisarleAEseLider()
    {
        await Rechazar();

        var ficha = await Ficha();
        ficha.PreIdDocumentoLider.Should().Be("800002");
        ficha.PreOrigenLider.Should().Be("rechazo");
        ficha.PreRechazoPendiente.Should().BeFalse();
        (await Tipos()).Should().Equal("ingresada_formulario", "lider_asignado", "asignacion_rechazada", "lider_asignado");
        _h.Notificador.Avisos.Should().NotContain(a => a.Tipo == TipoAviso.LiderAsignado && a.DocumentoLider == "800001");
        _h.Notificador.Avisos.Should().Contain(a => a.Tipo == TipoAviso.LiderAsignado && a.DocumentoLider == "800002",
            "el nuevo líder recibe «te asignaron como líder», sin la justificación");
        var rechazo = _h.Notificador.Avisos.Single(a => a.Tipo == TipoAviso.RechazoAsignacion);
        rechazo.Justificacion.Should().Be(Justificacion);
        rechazo.NombreLiderNuevo.Should().Be("Líder Dos");
        _h.Notificador.Avisos.Where(a => a.Tipo == TipoAviso.LiderAsignado).Should().OnlyContain(a => a.Justificacion == null);
    }

    [Fact]
    public async Task Rechazar_DescartaLaDecisionLaJustificacionYLaEstimacion_YRecalculaElEstado()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Simplificar);
        await Decidir(CaminoCodigo.Mantener);                          // sin concordancia: en revisión

        await Rechazar();

        var ficha = await Ficha();
        ficha.PreCamCaminoLider.Should().BeNull();
        ficha.PreJustificacionLider.Should().BeNull();
        ficha.PreCantidadPersonasEstimacion.Should().BeNull();
        ficha.PreValorHorasMesEstimacion.Should().BeNull();
        ficha.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnRevision);
        (await Tipos()).Should().Contain(TipoEventoPropuesta.DecisionLiderDescartada);
    }

    [Fact]
    public async Task Rechazar_ElEventoGuardaLaJustificacion_PeroElEventoDeLiderAsignadoNo()
    {
        await Rechazar();

        var eventos = await _h.Db.EventoPropuesta.AsNoTracking().Include(e => e.EvtTieTipoEvento).OrderBy(e => e.EvtIdEvento).ToListAsync();
        var rechazo = eventos.Single(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.AsignacionRechazada);
        System.Text.Json.JsonDocument.Parse(rechazo.EvtDatos!).RootElement.GetProperty("justificacion").GetString().Should().Be(Justificacion);
        rechazo.EvtDatos.Should().Contain("800001").And.Contain("800002");
        rechazo.EvtVisibleParaLider.Should().BeFalse("la justificación es para la brigada");
        var asignado = eventos.Last(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.LiderAsignado);
        asignado.EvtDatos.Should().Contain("rechazo").And.NotContain("justificacion");
        asignado.EvtVisibleParaLider.Should().BeTrue();
    }

    [Fact]
    public async Task Rechazar_ConLaBrigadaYaEnAclararProcedimiento_ConservaSuDecision()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.AclararProcedimiento);

        await Rechazar();

        var ficha = await Ficha();
        ficha.PreCamCaminoBrigada!.CamCamino.Should().Be("aclarar_procedimiento");
        ficha.PreIdDocumentoLider.Should().Be("800002");
    }

    [Fact]
    public async Task Rechazar_SinJustificacion_Responde422()
    {
        (await Falla(() => Rechazar(justificacion: null))).Codigo.Should().Be("JUSTIFICACION_REQUERIDA");
        (await Falla(() => Rechazar(justificacion: "poco"))).Codigo.Should().Be("JUSTIFICACION_REQUERIDA");
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
    }

    [Theory]
    [InlineData(null, "VALIDATION_ERROR")]
    [InlineData("", "VALIDATION_ERROR")]
    [InlineData("700002", "LIDER_INVALIDO")]      // personal activo que no es líder
    [InlineData("800001", "LIDER_INVALIDO")]      // él mismo
    [InlineData("0000", "LIDER_INVALIDO")]
    public async Task Rechazar_ElNuevoLiderDebeEstarEnLaListaYSerOtro(string? nuevo, string codigo)
    {
        var error = await Falla(() => Rechazar(nuevo: nuevo));

        error.Codigo.Should().Be(codigo);
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task Rechazar_ElNuevoLiderNoPuedeSerElAutor()
    {
        _h.Organizacion.LideresAdicionales.Add("900001");
        _h.FuentePersonas.Personas.Add(new BrigadaDePoda.Api.Servicios.Externos.Personas.PersonaActivaFuente("900001", "Autor Uno", "ANALISTA", "A", "B", null));

        (await Falla(() => Rechazar(nuevo: "900001"))).Codigo.Should().Be("LIDER_INVALIDO");
    }

    [Fact]
    public async Task Rechazar_SoloElLiderDeLaPropuesta()
    {
        var error = await Falla(() => Rechazar(usuario: "800002", nuevo: "800001"));

        error.Codigo.Should().Be("FORBIDDEN");
        error.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task Rechazar_ConDecisionFinal_Responde409()
    {
        await Decidir(CaminoCodigo.Eliminar);

        (await Falla(() => Rechazar())).Codigo.Should().Be("DECISION_FINAL_EXISTENTE");
    }

    [Fact]
    public async Task Rechazar_ConLaEstructuraCaida_Responde503()
    {
        _h.Organizacion.Falla = true;

        (await Falla(() => Rechazar())).StatusCode.Should().Be(503);
    }

    // ---------------------------------------------------------------- R-DEC-14 · el líder de un proyecto devuelve la propuesta

    /// <summary>Propuesta 1 asociada a un proyecto organizacional cuyo líder es 800002 (origen del líder: <c>proyecto</c>).</summary>
    private async Task<long> ConProyectoDelLider2Async(string? responsable = null)
    {
        _h.ComoUsuario("700001");
        if (responsable is not null)
        {
            await _h.CrearServicio().AsignarResponsableAsync("1", responsable);
        }

        var tipo = (await _h.Db.TipoProyecto.AsNoTracking().SingleAsync(t => t.TipTipoProyecto == "organizacional")).TipIdTipoProyecto;
        var proyecto = await _h.CrearProyectos().CrearAsync(new ProyectoRequest { Nombre = "Macro A", IdTipoProyecto = tipo, DocumentoLider = "800002" });
        await _h.CrearAsociacion().AsignarAsync("1", proyecto.Id);
        return proyecto.Id;
    }

    [Fact]
    public async Task RechazarPorProyecto_DevuelveLaPropuestaALaBrigada_SinProyectoNiLider_ConLaMarca()
    {
        var idProyecto = await ConProyectoDelLider2Async();
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Simplificar);
        await Decidir(CaminoCodigo.Mantener, lider: "800002");          // sin concordancia con la brigada ni con el autor: en revisión

        await Rechazar(usuario: "800002", nuevo: null);

        var ficha = await Ficha();
        ficha.PreIdDocumentoLider.Should().BeNull();
        ficha.PreNombreLider.Should().BeNull();
        ficha.PreOrigenLider.Should().BeNull();
        ficha.PreRechazoPendiente.Should().BeTrue();
        ficha.PreCamCaminoLider.Should().BeNull();
        ficha.PreJustificacionLider.Should().BeNull();
        ficha.PreCantidadPersonasEstimacion.Should().BeNull();
        ficha.PreEstadoPropuesta.Should().Be(EstadoPropuesta.EnRevision, "con el líder sin decidir y la brigada decidida");
        (await _h.Db.PropuestaProyecto.AsNoTracking().SingleAsync(x => x.PprPryIdProyecto == idProyecto)).PprEstado.Should().BeFalse();

        var tipos = await Tipos();
        tipos.TakeLast(3).Should().Equal(
            TipoEventoPropuesta.AsignacionRechazada, TipoEventoPropuesta.DecisionLiderDescartada, TipoEventoPropuesta.ProyectoDesasociado);
        var rechazo = await _h.Db.EventoPropuesta.AsNoTracking().OrderBy(e => e.EvtIdEvento)
            .LastAsync(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.AsignacionRechazada);
        System.Text.Json.JsonDocument.Parse(rechazo.EvtDatos!).RootElement.GetProperty("justificacion").GetString().Should().Be(Justificacion);
        rechazo.EvtDatos.Should().Contain("Macro A").And.NotContain("liderNuevo", "sin nuevo líder: la propuesta vuelve a la brigada");
        rechazo.EvtEstadoResultante.Should().Be(EstadoPropuesta.EnRevision);
    }

    [Fact]
    public async Task RechazarPorProyecto_YaNoSeDerivaElJefeDelAutor_NiConLasSiguientesAcciones()
    {
        await ConProyectoDelLider2Async();
        await Rechazar(usuario: "800002", nuevo: null);

        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);   // otra actualización de gestión
        await _h.CrearServicio().AsignarResponsableAsync("1", "700002");

        var ficha = await Ficha();
        ficha.PreIdDocumentoLider.Should().BeNull("la actualización no vuelve a guardar al jefe del autor (800001)");
        ficha.PreRechazoPendiente.Should().BeTrue();
        var detalle = await _h.CrearConsulta().ObtenerAsync("1", paraLider: false);
        detalle!.Lider.Should().BeNull();
        detalle.Proyecto.Should().BeNull();
        detalle.LiderNoDisponible.Should().BeFalse();
    }

    [Fact]
    public async Task RechazarPorProyecto_QuienRechazoYElJefeDelAutor_YaNoLaVenEnSusListas()
    {
        await ConProyectoDelLider2Async();
        await Rechazar(usuario: "800002", nuevo: null);

        _h.ComoUsuario("800002", "Líder Dos");
        (await _h.CrearConsulta().ObtenerAsync("1", paraLider: true)).Should().BeNull();
        (await _h.CrearConsulta().ListarAsync(new FiltroGestion { Alcance = "lider" }, paraLider: true)).Items.Should().BeEmpty();
        _h.ComoUsuario("800001", "Líder Uno");
        (await _h.CrearConsulta().ListarAsync(new FiltroGestion { Alcance = "lider" }, paraLider: true)).Items.Should().BeEmpty();
    }

    [Fact]
    public async Task RechazarPorProyecto_LaMarcaSeQuitaAlAsignarUnLider()
    {
        await ConProyectoDelLider2Async();
        await Rechazar(usuario: "800002", nuevo: null);
        _h.ComoUsuario("700001");

        await _h.CrearServicio().AsignarLiderAsync("1", "800001");

        var ficha = await Ficha();
        ficha.PreRechazoPendiente.Should().BeFalse();
        ficha.PreIdDocumentoLider.Should().Be("800001");
        ficha.PreOrigenLider.Should().Be("brigada");
    }

    [Fact]
    public async Task RechazarPorProyecto_LaMarcaSeQuitaAlAsociarOtroProyectoConLider()
    {
        await ConProyectoDelLider2Async();
        await Rechazar(usuario: "800002", nuevo: null);
        _h.ComoUsuario("700001");
        var tipo = (await _h.Db.TipoProyecto.AsNoTracking().SingleAsync(t => t.TipTipoProyecto == "organizacional")).TipIdTipoProyecto;
        var otro = await _h.CrearProyectos().CrearAsync(new ProyectoRequest { Nombre = "Macro B", IdTipoProyecto = tipo, DocumentoLider = "800001" });

        await _h.CrearAsociacion().AsignarAsync("1", otro.Id);

        var ficha = await Ficha();
        ficha.PreRechazoPendiente.Should().BeFalse();
        ficha.PreIdDocumentoLider.Should().Be("800001");
        ficha.PreOrigenLider.Should().Be("proyecto");
    }

    [Fact]
    public async Task RechazarPorProyecto_SinResponsable_AvisaATodaLaBrigada()
    {
        await ConProyectoDelLider2Async();
        _h.Notificador.Avisos.Clear();

        await Rechazar(usuario: "800002", nuevo: null);

        var aviso = _h.Notificador.Avisos.Single(a => a.Tipo == TipoAviso.RechazoProyecto);
        aviso.DocumentoResponsable.Should().BeNull();
        aviso.DocumentosBrigada.Should().BeEquivalentTo(new[] { "700001", "700002" });
        aviso.Justificacion.Should().Be(Justificacion);
        aviso.NombreProyecto.Should().Be("Macro A");
    }

    [Fact]
    public async Task RechazarPorProyecto_ConResponsable_AvisaSoloAlResponsable()
    {
        await ConProyectoDelLider2Async(responsable: "700002");
        _h.Notificador.Avisos.Clear();

        await Rechazar(usuario: "800002", nuevo: null);

        var aviso = _h.Notificador.Avisos.Single(a => a.Tipo == TipoAviso.RechazoProyecto);
        aviso.DocumentoResponsable.Should().Be("700002");
        aviso.DocumentosBrigada.Should().BeEmpty();
    }

    [Fact]
    public async Task RechazarPorProyecto_ConDecisionFinal_Responde409()
    {
        await ConProyectoDelLider2Async();
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);
        await Decidir(CaminoCodigo.Eliminar, lider: "800002");          // brigada = líder: decisión final

        (await Falla(() => Rechazar(usuario: "800002", nuevo: null))).Codigo.Should().Be("DECISION_FINAL_EXISTENTE");
        (await Ficha()).PreRechazoPendiente.Should().BeFalse();
    }
}
