using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-SEG: seguimientos de una propuesta (solo la brigada los gestiona; el líder los ve si está involucrado) y el calendario (tanda 4 §7).</summary>
public class SeguimientosE2E : E2EBase
{
    private Task<HttpResponseMessage> Programar(string quien, object cuerpo) => Cliente(quien).PostAsync("/api/seguimientos", Json(cuerpo));

    private static object SobrePropuesta(long id, string titulo = "Llamar al área", string fecha = "2026-12-22T15:00:00Z", string? responsable = null, bool incluyeLider = false)
        => new { idPropuesta = id.ToString(), titulo, fechaProgramada = fecha, documentoResponsable = responsable, incluyeLider };

    private static object SobreProyecto(long id, string titulo = "Revisar avance", string fecha = "2026-12-23T15:00:00Z")
        => new { idProyecto = id, titulo, fechaProgramada = fecha };

    private async Task<IReadOnlyList<long>> Calendario(string quien, string consulta = "")
    {
        var lista = await Exito(await Cliente(quien).GetAsync("/api/seguimientos" + consulta));
        return lista.GetProperty("items").EnumerateArray().Select(s => s.GetProperty("id").GetInt64()).ToList();
    }

    [Caso("CP-SEG-01", "La brigada programa un seguimiento de una propuesta; el líder y un colaborador no pueden")]
    public async Task Seg01()
    {
        Respuesta(150, Elenco.Autor1);

        (await Programar(Elenco.Lider1, SobrePropuesta(150))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Programar(Elenco.Colaborador, SobrePropuesta(150))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var creado = await Programar(Elenco.Brigada2, SobrePropuesta(150));
        creado.StatusCode.Should().Be(HttpStatusCode.Created);
        var seguimiento = await Leer(creado);
        seguimiento.GetProperty("estado").GetString().Should().Be("programado");
        seguimiento.GetProperty("documentoResponsable").ValueKind.Should().Be(JsonValueKind.Null, "el responsable es el de la propuesta, y esta no tiene");
        seguimiento.GetProperty("origen").GetString().Should().Be("manual");
        seguimiento.GetProperty("incluyeLider").GetBoolean().Should().BeFalse();
        (await Eventos(Elenco.Brigada1, 150, "seguimiento_programado")).Should().HaveCount(1);
    }

    [Caso("CP-SEG-02", "El responsable del seguimiento es el de la propuesta (se ignora el del cuerpo y sigue las reasignaciones); título y fecha son obligatorios")]
    public async Task Seg02()
    {
        Respuesta(150, Elenco.Autor1);
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada2));

        var creado = await Leer(await Programar(Elenco.Brigada1, SobrePropuesta(150, responsable: Elenco.Lider1)));
        creado.GetProperty("documentoResponsable").GetString().Should().Be(Elenco.Brigada2);
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada3));
        (await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/seguimientos?propuesta=150"))).GetProperty("items")[0]
            .GetProperty("documentoResponsable").GetString().Should().Be(Elenco.Brigada3, "si se reasigna la propuesta, el seguimiento lo sigue");

        (await Programar(Elenco.Brigada1, SobrePropuesta(150, titulo: ""))).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Programar(Elenco.Brigada1, new { titulo = "Sin destino", fechaProgramada = "2026-12-22T15:00:00Z" })).StatusCode
            .Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity);
    }

    [Caso("CP-SEG-03", "Los seguimientos de proyecto están deshabilitados: la API rechaza idProyecto, también al líder del proyecto")]
    public async Task Seg03()
    {
        var deBrigada = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);

        foreach (var quien in new[] { Elenco.Brigada1, Elenco.Lider3 })
        {
            var respuesta = await Programar(quien, SobreProyecto(deBrigada));
            respuesta.StatusCode.Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.Forbidden);
        }

        await Error(await Programar(Elenco.Brigada1, SobreProyecto(deBrigada)), HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        (await Calendario(Elenco.Brigada1)).Should().BeEmpty();
    }

    [Caso("CP-SEG-04", "Estados: se reprograma mientras está programado; realizado (con nota) y cancelado ya no se modifican")]
    public async Task Seg04()
    {
        Respuesta(150, Elenco.Autor1);
        var id = (await Leer(await Programar(Elenco.Brigada1, SobrePropuesta(150)))).GetProperty("id").GetInt64();

        var reprogramado = await Exito(await Cliente(Elenco.Brigada1).PutAsync($"/api/seguimientos/{id}", Json(SobrePropuesta(150, "Llamar al área", "2026-12-30T10:00:00Z"))));
        reprogramado.GetProperty("fechaProgramada").GetDateTime().Day.Should().Be(30);
        (await Eventos(Elenco.Brigada1, 150, "seguimiento_reprogramado")).Should().HaveCount(1);

        var hecho = await Exito(await Cliente(Elenco.Brigada1).PatchAsync($"/api/seguimientos/{id}/estado", Json(new { estado = "realizado", resultado = "Se acordó eliminar el paso." })));
        hecho.GetProperty("estado").GetString().Should().Be("realizado");
        hecho.GetProperty("resultado").GetString().Should().Be("Se acordó eliminar el paso.");
        Datos((await Eventos(Elenco.Brigada1, 150, "seguimiento_realizado")).Single())!.Value.GetProperty("resultado").GetString().Should().NotBeNullOrEmpty();

        await Error(await Cliente(Elenco.Brigada1).PatchAsync($"/api/seguimientos/{id}/estado", Json(new { estado = "cancelado" })), HttpStatusCode.Conflict, "SEGUIMIENTO_CERRADO");
        await Error(await Cliente(Elenco.Brigada1).PutAsync($"/api/seguimientos/{id}", Json(SobrePropuesta(150, "Otro título"))), HttpStatusCode.Conflict, "SEGUIMIENTO_CERRADO");
    }

    [Caso("CP-SEG-05", "Cancelar un seguimiento lo deja registrado y ya no se puede reprogramar")]
    public async Task Seg05()
    {
        Respuesta(150, Elenco.Autor1);
        var id = (await Leer(await Programar(Elenco.Brigada1, SobrePropuesta(150)))).GetProperty("id").GetInt64();

        var cancelado = await Exito(await Cliente(Elenco.Brigada1).PatchAsync($"/api/seguimientos/{id}/estado", Json(new { estado = "cancelado" })));

        cancelado.GetProperty("estado").GetString().Should().Be("cancelado");
        (await Eventos(Elenco.Brigada1, 150, "seguimiento_cancelado")).Should().HaveCount(1);
        (await Cliente(Elenco.Brigada1).PatchAsync($"/api/seguimientos/{id}/estado", Json(new { estado = "inventado" }))).StatusCode
            .Should().BeOneOf(HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity, HttpStatusCode.Conflict);
    }

    [Caso("CP-SEG-06", "Calendario: la brigada ve todos; el líder ve en solo lectura los de sus propuestas en los que está involucrado; filtra por fechas")]
    public async Task Seg06()
    {
        Respuesta(150, Elenco.Autor1);        // líder 1
        Respuesta(151, Elenco.Autor3);        // líder 2
        var s1 = (await Leer(await Programar(Elenco.Brigada1, SobrePropuesta(150, fecha: "2026-12-22T15:00:00Z", incluyeLider: true)))).GetProperty("id").GetInt64();
        var s2 = (await Leer(await Programar(Elenco.Brigada1, SobrePropuesta(150, fecha: "2026-12-29T15:00:00Z", incluyeLider: false)))).GetProperty("id").GetInt64();
        var s3 = (await Leer(await Programar(Elenco.Brigada1, SobrePropuesta(151, fecha: "2026-12-30T15:00:00Z", incluyeLider: true)))).GetProperty("id").GetInt64();

        (await Calendario(Elenco.Brigada1)).Should().BeEquivalentTo(new[] { s1, s2, s3 });
        (await Calendario(Elenco.Lider1)).Should().BeEquivalentTo(new[] { s1 }, "solo los de su propuesta en los que está involucrado");
        (await Calendario(Elenco.Lider2)).Should().BeEquivalentTo(new[] { s3 });
        (await Calendario(Elenco.Lider3)).Should().BeEmpty();
        (await Calendario(Elenco.Colaborador)).Should().BeEmpty();
        (await Calendario(Elenco.Brigada1, "?desde=2026-12-23&hasta=2026-12-31")).Should().BeEquivalentTo(new[] { s2, s3 }, "el seguimiento del 22 queda fuera del rango");
        (await Calendario(Elenco.Brigada1, "?propuesta=150")).Should().BeEquivalentTo(new[] { s1, s2 });

        // El líder solo lee: no reprograma ni resuelve.
        (await Cliente(Elenco.Lider1).PutAsync($"/api/seguimientos/{s1}", Json(SobrePropuesta(150)))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(Elenco.Lider1).PatchAsync($"/api/seguimientos/{s1}/estado", Json(new { estado = "realizado" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Caso("CP-SEG-07", "Los seguimientos de una propuesta quedan en la línea de tiempo de la brigada y no en la del líder")]
    public async Task Seg07()
    {
        Respuesta(150, Elenco.Autor1);
        var id = (await Leer(await Programar(Elenco.Brigada1, SobrePropuesta(150)))).GetProperty("id").GetInt64();
        await Exito(await Cliente(Elenco.Brigada1).PatchAsync($"/api/seguimientos/{id}/estado", Json(new { estado = "realizado" })));
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));

        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().Contain(new[] { "seguimiento_programado", "seguimiento_realizado" });
        (await TiposDeEventos(Elenco.Lider1, 150)).Should().NotContain(t => t.StartsWith("seguimiento_"));
    }
    [Caso("CP-SEG-08", "Al entrar a «En seguimiento» (final «eliminar») se programa solo el seguimiento a 30 días o más, en día hábil, con el líder involucrado")]
    public async Task Seg08()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada2));

        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));

        var lista = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/seguimientos?propuesta=150"));
        var seguimiento = lista.GetProperty("items").EnumerateArray().Single();
        seguimiento.GetProperty("origen").GetString().Should().Be("automatico");
        seguimiento.GetProperty("incluyeLider").GetBoolean().Should().BeTrue();
        seguimiento.GetProperty("estado").GetString().Should().Be("programado");
        seguimiento.GetProperty("documentoResponsable").GetString().Should().Be(Elenco.Brigada2, "el responsable de la propuesta");
        seguimiento.GetProperty("titulo").GetString().Should().Be("Seguimiento a 30 días");

        var fecha = seguimiento.GetProperty("fechaProgramada").GetDateTime().ToUniversalTime();
        fecha.Hour.Should().Be(14, "09:00 de Bogotá");
        fecha.DayOfWeek.Should().NotBe(DayOfWeek.Saturday).And.NotBe(DayOfWeek.Sunday);
        DateOnly.FromDateTime(fecha).Should().BeOnOrAfter(DateOnly.FromDateTime(DateTime.UtcNow.AddHours(-5)).AddDays(30));
        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().Contain("seguimiento_programado");
    }

    [Caso("CP-SEG-09", "«Pasar a seguimiento»: solo la brigada, solo desde «En proceso» con decisión final; la fecha y la hora se pueden editar")]
    public async Task Seg09()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "simplificar"));          // usuario = líder: final «simplificar», en proceso
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("estado").GetString().Should().Be("en_proceso");
        (await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/seguimientos?propuesta=150"))).GetProperty("total").GetInt32().Should().Be(0);

        (await PasarASeguimiento(Elenco.Lider1, 150)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await PasarASeguimiento(Elenco.Colaborador, 150)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await PasarASeguimiento(Elenco.Brigada1, 150, DateTime.UtcNow.AddDays(-2))).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var elegida = DateTime.UtcNow.Date.AddDays(45).AddHours(21).AddMinutes(30);
        var detalle = await Exito(await PasarASeguimiento(Elenco.Brigada1, 150, elegida));

        detalle.GetProperty("estado").GetString().Should().Be("en_seguimiento");
        var seguimiento = (await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/seguimientos?propuesta=150"))).GetProperty("items").EnumerateArray().Single();
        seguimiento.GetProperty("fechaProgramada").GetDateTime().ToUniversalTime().Should().Be(DateTime.SpecifyKind(elegida, DateTimeKind.Utc));
        (await TiposDeEventos(Elenco.Lider1, 150)).Should().Contain("pasada_a_seguimiento").And.NotContain("seguimiento_programado");
        await Error(await PasarASeguimiento(Elenco.Brigada1, 150), HttpStatusCode.UnprocessableEntity, "TRANSICION_INVALIDA");
    }

    [Caso("CP-SEG-10", "No se programan seguimientos sobre una propuesta cerrada y «Reprogramar» puede cambiar si involucra al líder")]
    public async Task Seg10()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));          // en seguimiento
        var automatico = (await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/seguimientos?propuesta=150"))).GetProperty("items")[0];

        var reprogramado = await Exito(await Cliente(Elenco.Brigada1).PutAsync($"/api/seguimientos/{automatico.GetProperty("id").GetInt64()}",
            Json(SobrePropuesta(150, titulo: "Seguimiento a 30 días", fecha: "2027-02-10T21:30:00Z", incluyeLider: false))));
        reprogramado.GetProperty("incluyeLider").GetBoolean().Should().BeFalse();
        reprogramado.GetProperty("fechaProgramada").GetDateTime().ToUniversalTime().Hour.Should().Be(21, "la hora es editable");
        (await Calendario(Elenco.Lider1)).Should().BeEmpty("el líder ya no está involucrado");

        await Exito(await Cerrar(Elenco.Brigada1, 150));
        await Error(await Programar(Elenco.Brigada1, SobrePropuesta(150)), HttpStatusCode.Conflict, "PROPUESTA_CERRADA");
    }
}
