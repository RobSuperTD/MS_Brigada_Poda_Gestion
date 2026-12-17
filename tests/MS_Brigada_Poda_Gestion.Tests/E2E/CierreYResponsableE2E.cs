using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-CIE (impacto y cierre, R-CIERRE) y CP-RES (responsable de la brigada, R-RESP).</summary>
public class CierreYResponsableE2E : E2EBase
{
    /// <summary>Deja la propuesta «En seguimiento» con decisión final «eliminar» (el usuario y el líder coinciden: pasa sola).</summary>
    private async Task EnSeguimiento(long id)
    {
        Respuesta(id, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, id, "eliminar"));
    }

    // ================================================================ CP-CIE

    [Caso("CP-CIE-01", "Cerrar exige personas y horas/mes; con ellos la propuesta se cierra y queda el impacto")]
    public async Task Cie01()
    {
        await EnSeguimiento(150);

        await Error(await Cerrar(Elenco.Brigada1, 150), HttpStatusCode.UnprocessableEntity, "IMPACTO_REQUERIDO");
        foreach (var (personas, horas) in new (int?, decimal?)[] { (0, 5m), (3, 0m), (-1, 5m), (3, -2m), (null, 5m), (3, null) })
        {
            var invalido = await RegistrarImpacto(Elenco.Brigada1, 150, personas, horas);
            new[] { HttpStatusCode.BadRequest, HttpStatusCode.UnprocessableEntity }.Should().Contain(invalido.StatusCode, $"impacto inválido: {personas}/{horas}");
        }

        await Exito(await RegistrarImpacto(Elenco.Brigada1, 150, 3, 12.5m));
        var cerrada = await Exito(await Cerrar(Elenco.Brigada1, 150));

        cerrada.GetProperty("estado").GetString().Should().Be("cerrada");
        cerrada.GetProperty("impacto").GetProperty("personas").GetInt32().Should().Be(3);
        cerrada.GetProperty("impacto").GetProperty("horasMes").GetDecimal().Should().Be(12.5m);
        cerrada.GetProperty("fechaCierre").ValueKind.Should().NotBe(JsonValueKind.Null);

        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().EndWith(new[] { "impacto_registrado", "cerrada" });
        var evento = (await Eventos(Elenco.Brigada1, 150, "cerrada")).Single();
        evento.GetProperty("estadoAnterior").GetString().Should().Be("en_seguimiento");
        evento.GetProperty("estadoResultante").GetString().Should().Be("cerrada");
        Datos(evento)!.Value.GetProperty("modo").GetString().Should().Be("manual");
        Datos(evento)!.Value.GetProperty("personas").GetInt32().Should().Be(3);
    }

    [Caso("CP-CIE-02", "El impacto se puede corregir antes de cerrar y el evento guarda el valor anterior y el nuevo")]
    public async Task Cie02()
    {
        await EnSeguimiento(150);

        await Exito(await RegistrarImpacto(Elenco.Brigada1, 150, 2, 8m));
        await Exito(await RegistrarImpacto(Elenco.Brigada2, 150, 5, 20m));

        var eventos = await Eventos(Elenco.Brigada1, 150, "impacto_registrado");
        eventos.Should().HaveCount(2);
        var segundo = Datos(eventos[1])!.Value;
        segundo.GetProperty("personasAnterior").GetInt32().Should().Be(2);
        segundo.GetProperty("personasNueva").GetInt32().Should().Be(5);
        segundo.GetProperty("horasMesNueva").GetDecimal().Should().Be(20m);
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("impacto").GetProperty("personas").GetInt32().Should().Be(5);
    }

    [Caso("CP-CIE-03", "Solo se cierra (y se registra el impacto) desde «En seguimiento»")]
    public async Task Cie03()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");   // en revisión: el líder pidió otra cosa
        Respuesta(151, Elenco.Autor1, "Eliminar");                  // confirmación pendiente
        Respuesta(152, Elenco.Autor1, "Eliminar");                  // sin ficha: «Nueva»
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));
        await Exito(await DecidirBrigada(Elenco.Brigada1, 151, "aclarar_procedimiento"));

        foreach (var id in new long[] { 150, 151, 152 })
        {
            await Error(await Cerrar(Elenco.Brigada1, id), HttpStatusCode.UnprocessableEntity, "TRANSICION_INVALIDA");
            await Error(await RegistrarImpacto(Elenco.Brigada1, id, 2, 5m), HttpStatusCode.UnprocessableEntity, "TRANSICION_INVALIDA");
        }

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("estado").GetString().Should().Be("en_revision");
        (await Detalle(Elenco.Brigada1, 151)).GetProperty("estado").GetString().Should().Be("en_proceso");
        FichasCreadas().Should().Be(2, "cerrar una respuesta sin ficha tampoco la crea");
    }

    [Caso("CP-CIE-04", "Solo la brigada registra el impacto y cierra: el líder y un colaborador reciben 403")]
    public async Task Cie04()
    {
        await EnSeguimiento(150);

        foreach (var quien in new[] { Elenco.Lider1, Elenco.Colaborador })
        {
            (await RegistrarImpacto(quien, 150, 3, 12m)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
            (await Cerrar(quien, 150)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        }

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("estado").GetString().Should().Be("en_seguimiento");
    }

    [Caso("CP-CIE-05", "Brigada y líder coinciden en «mantener»: pasa a «En seguimiento» con su seguimiento automático; ya no se cierra sola")]
    public async Task Cie05()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "mantener"));
        await Exito(await DecidirLider(Elenco.Lider1, 150, "mantener"));

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("estado").GetString().Should().Be("en_seguimiento");
        detalle.GetProperty("decisionFinal").GetString().Should().Be("mantener");
        detalle.GetProperty("impacto").ValueKind.Should().Be(JsonValueKind.Null);

        (await Eventos(Elenco.Brigada1, 150, "cerrada")).Should().BeEmpty("ninguna decisión cierra sola");
        var seguimiento = (await Eventos(Elenco.Brigada1, 150, "seguimiento_programado")).Single();
        seguimiento.GetProperty("origen").GetString().Should().Be("sistema");
        Datos(seguimiento)!.Value.GetProperty("origen").GetString().Should().Be("automatico");
        await Error(await RegistrarImpacto(Elenco.Brigada1, 150, 3, 5m), HttpStatusCode.UnprocessableEntity, "TRANSICION_INVALIDA");
    }

    [Caso("CP-CIE-06", "«Cerrada» es terminal: no admite más decisiones, impacto ni cierre")]
    public async Task Cie06()
    {
        await EnSeguimiento(150);
        await Exito(await RegistrarImpacto(Elenco.Brigada1, 150, 3, 12m));
        await Exito(await Cerrar(Elenco.Brigada1, 150));

        await Error(await DecidirBrigada(Elenco.Brigada1, 150, "simplificar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
        await Error(await DecidirLider(Elenco.Lider1, 150, "simplificar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
        await Error(await Cerrar(Elenco.Brigada1, 150), HttpStatusCode.UnprocessableEntity, "TRANSICION_INVALIDA");
        await Error(await RegistrarImpacto(Elenco.Brigada1, 150, 9, 9m), HttpStatusCode.UnprocessableEntity, "TRANSICION_INVALIDA");
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("estado").GetString().Should().Be("cerrada");
    }

    // ================================================================ CP-RES

        [Caso("CP-RES-01", "El responsable nunca se asigna solo: ninguna acción de la brigada ni del líder lo fija, ni se avisa a nadie como responsable")]
    public async Task Res01()
    {
        foreach (var id in new long[] { 150, 151, 152 })
        {
            Respuesta(id, Elenco.Autor1);
            await Exito(await DecidirBrigada(Elenco.Brigada1, id, "eliminar"));
        }

        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // decisión final: tampoco asigna responsable

        foreach (var id in new long[] { 150, 151, 152 })
        {
            (await Detalle(Elenco.Brigada1, id)).GetProperty("responsable").ValueKind.Should().Be(JsonValueKind.Null);
            (await Eventos(Elenco.Brigada1, id, "responsable_asignado")).Should().BeEmpty();
        }

        SlackPara(CorreoBrigada1).Should().BeEmpty();
        SlackPara(CorreoBrigada2).Should().BeEmpty();
        SlackPara(CorreoBrigada3).Should().BeEmpty();
    }

        [Caso("CP-RES-02", "Ni el impacto, ni el cierre, ni un comentario asignan responsable: sigue sin responsable hasta que la brigada lo asigne")]
    public async Task Res02()
    {
        await EnSeguimiento(150);
        await Exito(await RegistrarImpacto(Elenco.Brigada1, 150, 3, 12m));
        await Exito(await Cerrar(Elenco.Brigada1, 150));
        Respuesta(151, Elenco.Autor1);
        await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/propuestas/151/comentarios", Json(new { comentario = "Una nota interna." })));

        foreach (var id in new long[] { 150, 151 })
        {
            (await Detalle(Elenco.Brigada1, id)).GetProperty("responsable").ValueKind.Should().Be(JsonValueKind.Null);
            (await Eventos(Elenco.Brigada1, id, "responsable_asignado")).Should().BeEmpty();
        }
    }

        [Caso("CP-RES-03", "Sin responsable la propuesta se ve «sin responsable» y el filtro por responsable no la incluye")]
    public async Task Res03()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor1);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
        await Exito(await AsignarResponsable(Elenco.Brigada1, 151, Elenco.Brigada2));

        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&responsable={Elenco.Brigada1}")).Should().BeEmpty();
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&responsable={Elenco.Brigada2}")).Should().BeEquivalentTo(new[] { 151L });
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("responsable").ValueKind.Should().Be(JsonValueKind.Null);
    }

        [Caso("CP-RES-04", "Cualquier miembro reasigna a otro miembro: queda el evento y se avisa al nuevo responsable")]
    public async Task Res04()
    {
        Respuesta(150, Elenco.Autor1);
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));   // asignación explícita: Brigada1
        Slack.Limpiar();

        await Exito(await AsignarResponsable(Elenco.Brigada2, 150, Elenco.Brigada3));   // otro miembro reasigna

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("responsable").GetProperty("documento").GetString().Should().Be(Elenco.Brigada3);
        var evento = (await Eventos(Elenco.Brigada1, 150, "responsable_asignado")).Last();
        evento.GetProperty("actor").GetProperty("documento").GetString().Should().Be(Elenco.Brigada2);
        Datos(evento)!.Value.GetProperty("motivo").GetString().Should().Be("reasignacion");
        Datos(evento)!.Value.GetProperty("responsableAnterior").GetString().Should().Be(Elenco.Brigada1);
        Datos(evento)!.Value.GetProperty("responsableNuevo").GetString().Should().Be(Elenco.Brigada3);
        SlackPara(CorreoBrigada3).Should().HaveCount(1);
        SlackPara(CorreoBrigada3)[0].Texto.Should().Contain("responsable").And.Contain("#150");
    }

    [Caso("CP-RES-05", "El responsable debe ser un miembro de la brigada y solo la brigada reasigna")]
    public async Task Res05()
    {
        Respuesta(150, Elenco.Autor1);
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));

        await Error(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Lider1), HttpStatusCode.UnprocessableEntity, "RESPONSABLE_INVALIDO");
        await Error(await AsignarResponsable(Elenco.Brigada1, 150, "1234567"), HttpStatusCode.UnprocessableEntity, "RESPONSABLE_INVALIDO");
        (await AsignarResponsable(Elenco.Lider1, 150, Elenco.Brigada2)).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("responsable").GetProperty("documento").GetString().Should().Be(Elenco.Brigada1);
    }

        [Caso("CP-RES-06", "Si la primera acción es asignar responsable, se crea la ficha con él: motivo «asignacion» y se avisa al responsable y al líder")]
    public async Task Res06()
    {
        Respuesta(150, Elenco.Autor1);

        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada3));

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("responsable").GetProperty("documento").GetString().Should().Be(Elenco.Brigada3);
        var eventos = await Eventos(Elenco.Brigada1, 150, "responsable_asignado");
        eventos.Should().HaveCount(1);
        Datos(eventos[0])!.Value.GetProperty("motivo").GetString().Should().Be("asignacion");
        SlackPara(CorreoBrigada3).Should().HaveCount(1);
        SlackPara(CorreoLider1).Should().HaveCount(1, "en la misma operación se asignó el líder por jerarquía");
    }

    [Caso("CP-RES-07", "El líder no ve quién es el responsable de la brigada")]
    public async Task Res07()
    {
        Respuesta(150, Elenco.Autor1);
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));

        var detalle = await Detalle(Elenco.Lider1, 150);
        detalle.GetProperty("responsable").ValueKind.Should().Be(JsonValueKind.Null);
        (await Eventos(Elenco.Lider1, 150)).Select(e => e.GetProperty("tipo").GetString()).Should().NotContain("responsable_asignado");
    }
}
