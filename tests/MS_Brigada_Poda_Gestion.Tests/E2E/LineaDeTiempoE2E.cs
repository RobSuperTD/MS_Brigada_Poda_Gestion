using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-EVT: la línea de tiempo de cada propuesta (R-EVT-01 a R-EVT-09).</summary>
public class LineaDeTiempoE2E : E2EBase
{
    /// <summary>
    /// Recorre toda la vida de una propuesta: el líder decide distinto al autor, la brigada primero coincide con el autor (sin
    /// efecto) y luego con el líder (decisión final), se registra el impacto y se cierra.
    /// </summary>
    private async Task VidaCompleta(long id)
    {
        Respuesta(id, Elenco.Autor1, "Eliminar");
        await Exito(await AsignarResponsable(Elenco.Brigada1, id, Elenco.Brigada1));   // el responsable solo se asigna de forma explícita
        await Exito(await DecidirLider(Elenco.Lider1, id, "simplificar"));
        await Exito(await DecidirBrigada(Elenco.Brigada1, id, "eliminar"));
        await Exito(await DecidirBrigada(Elenco.Brigada2, id, "simplificar"));
        await Exito(await PasarASeguimiento(Elenco.Brigada1, id));
        await Exito(await RegistrarImpacto(Elenco.Brigada1, id, 3, 12m));
        await Exito(await Cerrar(Elenco.Brigada1, id));
    }

    [Caso("CP-EVT-01", "Toda la vida de una propuesta queda en la línea de tiempo, en orden y con el estado anterior y el resultante")]
    public async Task Evt01()
    {
        await VidaCompleta(150);

        var eventos = await Eventos(Elenco.Brigada1, 150);
        eventos.Where(e => e.GetProperty("tipo").GetString() != "notificacion_slack").Select(e => e.GetProperty("tipo").GetString()).Should().Equal(
            "ingresada_formulario", "lider_asignado", "responsable_asignado", "decision_lider",
            "decision_brigada", "decision_brigada", "decision_final", "pasada_a_seguimiento", "seguimiento_programado",
            "impacto_registrado", "cerrada");

        var fechas = eventos.Select(e => e.GetProperty("fechaEvento").GetDateTime()).ToList();
        fechas.Should().BeInAscendingOrder("la línea de tiempo se ordena por fecha del evento");

        string Resultante(string tipo, int indice = 0)
            => eventos.Where(e => e.GetProperty("tipo").GetString() == tipo).ElementAt(indice).GetProperty("estadoResultante").GetString()!;
        Resultante("ingresada_formulario").Should().Be("nueva");
        Resultante("decision_lider").Should().Be("en_revision");
        Resultante("decision_brigada", 0).Should().Be("en_revision", "coincide con el autor pero no con el líder");
        Resultante("decision_brigada", 1).Should().Be("en_proceso");
        Resultante("decision_final").Should().Be("en_proceso", "simplificar espera «Pasar a seguimiento»");
        Resultante("pasada_a_seguimiento").Should().Be("en_seguimiento");
        Resultante("cerrada").Should().Be("cerrada");
        eventos.Select(e => e.GetProperty("origen").GetString()).Should().Contain(new[] { "sistema", "usuario" });
    }

    [Caso("CP-EVT-02", "Una misma operación genera varios eventos que comparten su identificador de operación")]
    public async Task Evt02()
    {
        await VidaCompleta(150);

        var porOperacion = EnBase(db => db.EventoPropuesta.AsEnumerable()
            .Where(e => e.EvtTieTipoEvento == null || e.EvtTieTipoEvento != null)
            .GroupBy(e => e.EvtIdOperacion).Where(g => g.Key != null)
            .Select(g => g.OrderBy(e => e.EvtIdEvento).Select(e => e.EvtTieIdTipoEvento).ToList()).ToList());
        // Los eventos de la primera actualización (ingreso, responsable, líder y la decisión del líder) van en una sola operación.
        EnBase(db => db.EventoPropuesta.Where(e => e.EvtOrigen == "sistema").Select(e => e.EvtIdOperacion).Distinct().Count())
            .Should().BeGreaterThan(0);
        porOperacion.Should().Contain(g => g.Count >= 4, "la primera actualización deja ingreso, responsable, líder y decisión juntos");
    }

    [Caso("CP-EVT-03", "A partir de los eventos se puede reproducir el estado de gestión actual de la propuesta")]
    public async Task Evt03()
    {
        await VidaCompleta(150);
        var proyecto = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        await Exito(await AsignarResponsable(Elenco.Brigada2, 150, Elenco.Brigada3));

        var eventos = await Eventos(Elenco.Brigada1, 150);
        string? Ultimo(string tipo, string campo)
            => eventos.Where(e => e.GetProperty("tipo").GetString() == tipo).Select(e => Datos(e)?.GetProperty(campo)).LastOrDefault()?.ToString();

        var repro = new
        {
            Estado = eventos.Last(e => e.GetProperty("tipo").GetString() != "notificacion_slack").GetProperty("estadoResultante").GetString(),
            DecisionBrigada = Ultimo("decision_brigada", "nueva"),
            DecisionLider = Ultimo("decision_lider", "nueva"),
            DecisionFinal = Ultimo("decision_final", "decisionFinal"),
            Lider = Ultimo("lider_asignado", "liderNuevo"),
            Responsable = Ultimo("responsable_asignado", "responsableNuevo"),
            Personas = Ultimo("impacto_registrado", "personasNueva"),
            HorasMes = Ultimo("impacto_registrado", "horasMesNueva")
        };

        var detalle = await Detalle(Elenco.Brigada1, 150);
        repro.Estado.Should().Be(detalle.GetProperty("estado").GetString());
        repro.DecisionBrigada.Should().Be(detalle.GetProperty("decisionBrigada").GetString());
        repro.DecisionLider.Should().Be(detalle.GetProperty("decisionLider").GetString());
        repro.DecisionFinal.Should().Be(detalle.GetProperty("decisionFinal").GetString());
        repro.Lider.Should().Be(detalle.GetProperty("lider").GetProperty("documento").GetString());
        repro.Responsable.Should().Be(detalle.GetProperty("responsable").GetProperty("documento").GetString());
        repro.Personas.Should().Be(detalle.GetProperty("impacto").GetProperty("personas").GetInt32().ToString());
        decimal.Parse(repro.HorasMes!, System.Globalization.CultureInfo.InvariantCulture).Should().Be(detalle.GetProperty("impacto").GetProperty("horasMes").GetDecimal());
        Datos((await Eventos(Elenco.Brigada1, 150, "proyecto_asociado")).Last())!.Value.GetProperty("idProyecto").GetInt64()
            .Should().Be(detalle.GetProperty("proyecto").GetProperty("id").GetInt64());
    }

    [Caso("CP-EVT-04", "Los eventos son de solo anexar: no hay forma de editarlos o borrarlos y los anteriores no cambian")]
    public async Task Evt04()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
        var antes = (await Eventos(Elenco.Brigada1, 150)).Select(e => e.GetRawText()).ToList();

        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "simplificar"));
        var proyecto = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        (await Cliente(Elenco.Brigada1).DeleteAsync($"/api/proyectos/{proyecto}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        var despues = (await Eventos(Elenco.Brigada1, 150)).Select(e => e.GetRawText()).ToList();
        despues.Take(antes.Count).Should().Equal(antes, "los eventos ya registrados no se tocan");
        despues.Count.Should().BeGreaterThan(antes.Count);
        foreach (var metodo in new[] { HttpMethod.Put, HttpMethod.Patch, HttpMethod.Delete })
        {
            var respuesta = await Cliente(Elenco.Brigada1).SendAsync(new HttpRequestMessage(metodo, "/api/propuestas/150/eventos/1") { Content = Json(new { descripcion = "x" }) });
            respuesta.StatusCode.Should().BeOneOf(HttpStatusCode.NotFound, HttpStatusCode.MethodNotAllowed);
        }
    }

    [Caso("CP-EVT-05", "El líder solo ve los eventos que le corresponden; el filtro lo aplica el backend y no ve nombres de la brigada")]
    public async Task Evt05()
    {
        await VidaCompleta(150);
        var proyecto = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/propuestas/150/comentarios", Json(new { comentario = "Nota interna." })));

        var visibles = await TiposDeEventos(Elenco.Lider1, 150, incluirSlack: true);

        visibles.Should().BeSubsetOf(new[]
        {
            "ingresada_formulario", "contenido_modificado", "lider_asignado", "decision_lider_descartada", "decision_lider",
            "decision_final", "confirmacion_final", "cerrada", "proyecto_asociado", "proyecto_desasociado", "pasada_a_seguimiento"
        });
        visibles.Should().Contain(new[] { "ingresada_formulario", "lider_asignado", "decision_lider", "decision_final", "cerrada" });
        visibles.Should().NotContain(new[] { "responsable_asignado", "decision_brigada", "impacto_registrado", "comentario", "notificacion_slack" });

        // Pedir a propósito un tipo reservado a la brigada no lo revela.
        (await Eventos(Elenco.Lider1, 150, "decision_brigada,responsable_asignado,comentario")).Should().BeEmpty();

        var raw = await (await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/150/eventos")).Content.ReadAsStringAsync();
        raw.Should().NotContain("Brigada Uno").And.NotContain("Brigada Dos").And.NotContain(Elenco.Brigada1);
    }

    [Caso("CP-EVT-06", "La línea de tiempo se puede filtrar por tipos y por rango de fechas")]
    public async Task Evt06()
    {
        await VidaCompleta(150);

        (await Eventos(Elenco.Brigada1, 150, "decision_brigada")).Should().HaveCount(2);
        (await Eventos(Elenco.Brigada1, 150, "decision_brigada,cerrada")).Should().HaveCount(3);
        var ayer = DateTime.UtcNow.AddDays(-1).ToString("yyyy-MM-dd");
        var manana = DateTime.UtcNow.AddDays(1).ToString("yyyy-MM-dd");
        var dentro = await Exito(await Cliente(Elenco.Brigada1).GetAsync($"/api/propuestas/150/eventos?desde={ayer}&hasta={manana}"));
        var fuera = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/150/eventos?desde=2020-01-01&hasta=2020-01-31"));
        dentro.GetProperty("total").GetInt32().Should().BeGreaterThan(5);
        fuera.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Caso("CP-EVT-07", "La brigada deja comentarios internos; el líder no los ve ni puede dejarlos")]
    public async Task Evt07()
    {
        Respuesta(150, Elenco.Autor1);

        await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/propuestas/150/comentarios", Json(new { comentario = "Revisar con calidad." })));

        var comentario = (await Eventos(Elenco.Brigada1, 150, "comentario")).Single();
        Datos(comentario)!.Value.GetProperty("texto").GetString().Should().Be("Revisar con calidad.");
        (await Eventos(Elenco.Lider1, 150, "comentario")).Should().BeEmpty();
        (await Cliente(Elenco.Lider1).PostAsync("/api/propuestas/150/comentarios", Json(new { comentario = "Hola" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(Elenco.Brigada1).PostAsync("/api/propuestas/150/comentarios", Json(new { comentario = "" }))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Cliente(Elenco.Brigada1).PostAsync("/api/propuestas/150/comentarios", Json(new { comentario = new string('x', 2001) }))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    /// <summary>Lo que cambia con la gestión (sin la marca de hora de la fuente, que cambia en cada lectura).</summary>
    private async Task<string> Instantanea(long id)
    {
        var d = await Detalle(Elenco.Brigada1, id);
        return string.Join("|", new[] { "estado", "decisionBrigada", "decisionLider", "decisionFinal", "lider", "responsable", "proyecto", "impacto" }
            .Select(c => d.GetProperty(c).GetRawText()));
    }

    [Caso("CP-EVT-08", "Si una operación falla no queda ni el cambio ni sus eventos")]
    public async Task Evt08()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // decisión final
        var eventosAntes = EnBase(db => db.EventoPropuesta.Count());
        var detalleAntes = await Instantanea(150);

        await Error(await DecidirBrigada(Elenco.Brigada1, 150, "simplificar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
        await Error(await AsignarLider(Elenco.Brigada1, 150, Elenco.Lider3), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
        await Error(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Lider1), HttpStatusCode.UnprocessableEntity, "RESPONSABLE_INVALIDO");
        await Error(await Cerrar(Elenco.Brigada1, 150), HttpStatusCode.UnprocessableEntity, "IMPACTO_REQUERIDO");

        EnBase(db => db.EventoPropuesta.Count()).Should().Be(eventosAntes, "los intentos rechazados no dejan eventos");
        (await Instantanea(150)).Should().Be(detalleAntes);
    }

    [Caso("CP-EVT-09", "Cada evento dice quién lo hizo: el sistema, la brigada o el líder (nunca el autor)")]
    public async Task Evt09()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));
        await Exito(await DecidirBrigada(Elenco.Brigada2, 150, "simplificar"));

        var eventos = await Eventos(Elenco.Brigada1, 150);
        var ingreso = eventos.Single(e => e.GetProperty("tipo").GetString() == "ingresada_formulario");
        ingreso.GetProperty("origen").GetString().Should().Be("sistema");
        var deLider = eventos.Single(e => e.GetProperty("tipo").GetString() == "decision_lider").GetProperty("actor");
        deLider.GetProperty("documento").GetString().Should().Be(Elenco.Lider1);
        var deBrigada = eventos.Single(e => e.GetProperty("tipo").GetString() == "decision_brigada").GetProperty("actor");
        deBrigada.GetProperty("documento").GetString().Should().Be(Elenco.Brigada2);
        deBrigada.GetProperty("nombre").GetString().Should().Be("Brigada Dos");
        eventos.Select(e => e.GetProperty("actor").GetProperty("documento").GetString()).Should().NotContain(Elenco.Autor1);
    }
}
