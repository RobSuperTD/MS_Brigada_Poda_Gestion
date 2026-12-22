using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Servicios.Gestion;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>Lectura: unión en memoria de contenido (Snowflake) y gestión (PostgreSQL), sin escribir nunca.</summary>
public class ConsultaPropuestasServiceTests : IDisposable
{
    private readonly GestionHarness _h = new();

    public ConsultaPropuestasServiceTests()
    {
        // 1 y 2: el jefe del autor es 800001; 3: el autor no tiene jefe; 4: cédula con texto libre.
        _h.Agregar(GestionHarness.Respuesta(2, "900002", "Simplificar - Optimizar") with
        {
            Actividad = "Reporte de producción", FechaFinalizacion = new DateTime(2026, 11, 25)
        });
        _h.Agregar(GestionHarness.Respuesta(3, "900003", "No sé") with
        {
            Actividad = "Conciliación bancaria", FechaFinalizacion = new DateTime(2026, 12, 1), MinutosVez = 120
        });
        _h.Agregar(GestionHarness.Respuesta(4, "no recuerdo", "Aclarar procedimiento") with
        {
            Actividad = "Archivo de documentos", FechaFinalizacion = new DateTime(2026, 12, 3)
        });
    }

    public void Dispose() => _h.Dispose();

    private static FiltroGestion Filtro(Action<FiltroGestion>? ajuste = null)
    {
        var f = new FiltroGestion { PageSize = 100 };
        ajuste?.Invoke(f);
        return f;
    }

    [Fact]
    public async Task Listar_MuestraTodasLasRespuestasComoNuevas_SinCrearFichasNiEventos()
    {
        var lista = await _h.CrearConsulta().ListarAsync(Filtro(), paraLider: false);

        lista.Total.Should().Be(4);
        lista.Items.Should().OnlyContain(i => i.Estado == EstadoPropuesta.Nueva);
        lista.Items.Should().OnlyContain(i => i.Responsable == null, "el responsable no se deriva");
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0, "consultar nunca crea la ficha");
        (await _h.Db.EventoPropuesta.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ElLiderDerivadoSeMuestraComoAsignadoNoConfirmado_YLuegoComoConfirmado()
    {
        var antes = (await _h.CrearConsulta().ListarAsync(Filtro(), false)).Items.Single(i => i.Id == "1");
        antes.Lider.Should().NotBeNull();
        antes.Lider!.Documento.Should().Be("800001");
        antes.Lider.Nombre.Should().Be("Líder Uno");
        antes.Lider.Cargo.Should().Be("JEFE DE PRODUCCION");
        antes.Lider.Origen.Should().Be("jerarquia");
        antes.Lider.Confirmado.Should().BeFalse();

        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);

        var despues = (await _h.CrearConsulta().ListarAsync(Filtro(), false)).Items.Single(i => i.Id == "1");
        despues.Lider!.Confirmado.Should().BeTrue();
        despues.Lider.Documento.Should().Be("800001");
    }

    [Fact]
    public async Task SinJefeEnLaEstructura_NoHayLider()
    {
        var item = (await _h.CrearConsulta().ListarAsync(Filtro(), false)).Items.Single(i => i.Id == "3");

        item.Lider.Should().BeNull();
        item.LiderNoDisponible.Should().BeFalse();
    }

    [Fact]
    public async Task SiLaEstructuraNoEstaDisponible_LasListasSiguenRespondiendo_ConElLiderNoDisponible()
    {
        _h.Organizacion.Falla = true;

        var lista = await _h.CrearConsulta().ListarAsync(Filtro(), false);

        lista.Total.Should().Be(4);
        lista.Items.Should().OnlyContain(i => i.Lider == null && i.LiderNoDisponible);
    }

    [Fact]
    public async Task Listar_UnaPropuestaGestionada_MuestraSuGestion()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Simplificar);
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Simplificar);

        var item = (await _h.CrearConsulta().ListarAsync(Filtro(), false)).Items.Single(i => i.Id == "1");

        item.Estado.Should().Be(EstadoPropuesta.EnProceso);
        item.DecisionUsuario.Should().Be("eliminar");
        item.DecisionBrigada.Should().Be("simplificar");
        item.DecisionLider.Should().Be("simplificar");
        item.DecisionFinal.Should().Be("simplificar");
        item.Responsable.Should().BeNull("el responsable no se asigna solo");
        item.Autor!.Documento.Should().Be("900001", "la brigada sí ve al autor");
    }

    [Fact]
    public async Task Filtros_PorEstadoDecisionLiderYResponsable()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarResponsableAsync("1", "700001");          // el responsable solo se asigna de forma explícita
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);
        var consulta = _h.CrearConsulta();

        (await consulta.ListarAsync(Filtro(f => f.Estado = new[] { EstadoPropuesta.EnRevision }), false)).Items
            .Select(i => i.Id).Should().Equal("1");
        (await consulta.ListarAsync(Filtro(f => f.Estado = new[] { EstadoPropuesta.Nueva }), false)).Total.Should().Be(3);
        (await consulta.ListarAsync(Filtro(f => f.DecisionUsuario = new[] { "no_se" }), false)).Items
            .Select(i => i.Id).Should().Equal("3");
        (await consulta.ListarAsync(Filtro(f => f.DecisionBrigada = new[] { "eliminar" }), false)).Items
            .Select(i => i.Id).Should().Equal("1");
        (await consulta.ListarAsync(Filtro(f => f.Responsable = new[] { "700001" }), false)).Items
            .Select(i => i.Id).Should().Equal("1");
        (await consulta.ListarAsync(Filtro(f => f.Lider = new[] { "800001" }), false)).Items
            .Select(i => i.Id).Should().BeEquivalentTo(new[] { "1", "2" }, "incluye al líder derivado de la que no tiene ficha");
    }

    [Fact]
    public async Task Filtros_PorBusquedaFechasYHoras()
    {
        var consulta = _h.CrearConsulta();

        (await consulta.ListarAsync(Filtro(f => f.Busqueda = "conciliacion"), false)).Items.Select(i => i.Id).Should().Equal("3");
        (await consulta.ListarAsync(Filtro(f => f.Busqueda = "4"), false)).Items.Select(i => i.Id).Should().Contain("4");
        (await consulta.ListarAsync(Filtro(f => f.Desde = new DateTime(2026, 12, 1)), false)).Items
            .Select(i => i.Id).Should().BeEquivalentTo(new[] { "3", "4" });
        (await consulta.ListarAsync(Filtro(f => f.Hasta = new DateTime(2026, 11, 25)), false)).Items
            .Select(i => i.Id).Should().BeEquivalentTo(new[] { "1", "2" }, "el límite superior incluye todo el día");
        (await consulta.ListarAsync(Filtro(f => f.HorasMesMin = 5), false)).Items.Select(i => i.Id).Should().Equal("3");
    }

    [Fact]
    public async Task Orden_Paginacion_YNulosAlFinal()
    {
        var consulta = _h.CrearConsulta();

        var porFechaDesc = await consulta.ListarAsync(Filtro(), false);
        porFechaDesc.Items.Select(i => i.Id).Should().Equal("4", "3", "2", "1");

        var porFechaAsc = await consulta.ListarAsync(Filtro(f => { f.Orden = "fecha"; f.Direccion = "asc"; }), false);
        porFechaAsc.Items.Select(i => i.Id).Should().Equal("1", "2", "3", "4");

        var pagina = await consulta.ListarAsync(Filtro(f => { f.PageSize = 2; f.Page = 2; f.Orden = "id"; f.Direccion = "asc"; }), false);
        pagina.Items.Select(i => i.Id).Should().Equal("3", "4");
        pagina.Total.Should().Be(4);

        // El líder de la 3 y la 4 no existe: va siempre al final, también al ordenar ascendente.
        var porLider = await consulta.ListarAsync(Filtro(f => { f.Orden = "lider"; f.Direccion = "asc"; }), false);
        porLider.Items.Take(2).Select(i => i.Id).Should().BeEquivalentTo(new[] { "1", "2" });
    }

    [Fact]
    public async Task VistaDelLider_SoloSusPropuestas_SinAutorResponsableNiImpacto()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Simplificar);
        _h.ComoUsuario("800001", "Líder Uno");

        var lista = await _h.CrearConsulta().ListarAsync(Filtro(), paraLider: true);

        lista.Items.Select(i => i.Id).Should().BeEquivalentTo(new[] { "1", "2" });
        lista.Items.Should().OnlyContain(i => i.Autor == null && i.Responsable == null && i.Impacto == null);
        var uno = lista.Items.Single(i => i.Id == "1");
        uno.DecisionBrigada.Should().BeNull("el líder no ve la decisión de la brigada hasta la final");
        uno.DocumentoDecisorBrigada.Should().BeNull();
    }

    [Fact]
    public async Task VistaDelLider_VeLaDecisionDeLaBrigadaCuandoYaHayDecisionFinal()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Simplificar);
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Simplificar);

        var uno = (await _h.CrearConsulta().ListarAsync(Filtro(), paraLider: true)).Items.Single(i => i.Id == "1");

        uno.DecisionFinal.Should().Be("simplificar");
        uno.DecisionBrigada.Should().Be("simplificar");
    }

    [Fact]
    public async Task VistaDelLider_UnLiderQueNoEsDeLaPropuesta_NoLaVe()
    {
        _h.ComoUsuario("800002");

        (await _h.CrearConsulta().ListarAsync(Filtro(), paraLider: true)).Total.Should().Be(0);
        (await _h.CrearConsulta().ObtenerAsync("1", paraLider: true)).Should().BeNull();
    }

    [Fact]
    public async Task Detalle_DeLaBrigada_IncluyeContenidoAutorYFuente()
    {
        var detalle = (await _h.CrearConsulta().ObtenerAsync("1", paraLider: false))!;

        detalle.Autor!.Documento.Should().Be("900001");
        detalle.Actividad.Should().Be("Actividad 1");
        detalle.HorasMes.Should().BeGreaterThan(0);
        detalle.Fuente.Should().NotBeNull();
        detalle.Fuente!.Desactualizada.Should().BeFalse();
        detalle.Clasificacion.Should().BeNull("sin ficha no hay clasificación");
    }

    [Fact]
    public async Task Detalle_DelLider_NoIncluyeAutorNiClasificacion()
    {
        _h.ComoUsuario("800001");

        var detalle = (await _h.CrearConsulta().ObtenerAsync("1", paraLider: true))!;

        detalle.Autor.Should().BeNull();
        detalle.Clasificacion.Should().BeNull();
        detalle.Lider!.Documento.Should().Be("800001");
    }

    [Fact]
    public async Task Detalle_DeUnaRespuestaQueNoExiste_EsNulo()
    {
        (await _h.CrearConsulta().ObtenerAsync("999", false)).Should().BeNull();
    }

    // ---------------- línea de tiempo ----------------

    [Fact]
    public async Task LineaDeTiempo_SinFicha_EstaVacia()
    {
        var eventos = await _h.CrearConsulta().ObtenerEventosAsync("1", false, null, null, null);

        eventos.Should().BeEmpty();
    }

    [Fact]
    public async Task LineaDeTiempo_SeOrdenaPorFechaDelEvento_ElIngresoPrimero()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);

        var eventos = (await _h.CrearConsulta().ObtenerEventosAsync("1", false, null, null, null))!;

        eventos.Select(e => e.Tipo).Should().Equal(
            TipoEventoPropuesta.IngresadaFormulario, TipoEventoPropuesta.LiderAsignado, TipoEventoPropuesta.DecisionBrigada);
        eventos[0].FechaEvento.Should().Be(new DateTime(2026, 11, 20, 9, 30, 0));
        eventos[0].Actor.Nombre.Should().Be("Sistema");
        eventos[2].Actor.Documento.Should().Be("700001");
        eventos[2].EstadoAnterior.Should().Be(EstadoPropuesta.Nueva);
        eventos[2].EstadoResultante.Should().Be(EstadoPropuesta.EnRevision);
        eventos[2].Datos!.Value.GetProperty("nueva").GetString().Should().Be("eliminar");
    }

    [Fact]
    public async Task LineaDeTiempo_ParaElLider_SoloLosEventosVisibles_YLaBrigadaSinNombre()
    {
        _h.ComoUsuario("700001", "Miembro Uno");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Simplificar);
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Simplificar);

        var eventos = (await _h.CrearConsulta().ObtenerEventosAsync("1", true, null, null, null))!;

        eventos.Select(e => e.Tipo).Should().Equal(
            TipoEventoPropuesta.IngresadaFormulario, TipoEventoPropuesta.LiderAsignado,
            TipoEventoPropuesta.DecisionLider, TipoEventoPropuesta.DecisionFinal);
        eventos.Should().NotContain(e => e.Tipo == TipoEventoPropuesta.DecisionBrigada);
        eventos.Should().NotContain(e => e.Tipo == TipoEventoPropuesta.ResponsableAsignado);
        eventos.Single(e => e.Tipo == TipoEventoPropuesta.DecisionLider).Actor.Nombre.Should().Be("Líder Uno");
        System.Text.Json.JsonSerializer.Serialize(eventos).Should().NotContain("900001").And.NotContain("Persona Sintética");
    }

    [Fact]
    public async Task LineaDeTiempo_FiltraPorTiposYFechas()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);

        var soloDecisiones = await _h.CrearConsulta().ObtenerEventosAsync(
            "1", false, null, null, new[] { TipoEventoPropuesta.DecisionBrigada });
        var futuros = await _h.CrearConsulta().ObtenerEventosAsync("1", false, DateTime.UtcNow.AddYears(1), null, null);

        soloDecisiones.Should().ContainSingle();
        futuros.Should().BeEmpty();
    }

    [Fact]
    public async Task LineaDeTiempo_DeUnLiderAjeno_EsNula()
    {
        _h.ComoUsuario("800002");

        (await _h.CrearConsulta().ObtenerEventosAsync("1", true, null, null, null)).Should().BeNull();
    }
}
