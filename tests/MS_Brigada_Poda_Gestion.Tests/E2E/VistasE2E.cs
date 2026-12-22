using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-VST (tanda 4 §8): contador de eventos, marca «Asignación rechazada» y columnas de estimación e impacto.</summary>
public class VistasE2E : E2EBase
{
    private static JsonElement Item(JsonElement lista, long id)
        => lista.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetString() == id.ToString());

    [Caso("CP-VST-01", "El detalle cuenta los eventos que ve el usuario (sin lectura, avisos de Slack ni comentarios) y trae el umbral de alerta")]
    public async Task Vst01()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "mantener"));
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
        await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/propuestas/150/comentarios", Json(new { comentario = "Nota interna." })));

        var todos = await Eventos(Elenco.Brigada1, 150);
        var cuentan = todos.Count(e => e.GetProperty("tipo").GetString() is not ("notificacion_slack" or "lectura" or "comentario"));
        todos.Count.Should().BeGreaterThan(cuentan, "hay avisos de Slack y un comentario que no cuentan");

        var brigada = await Detalle(Elenco.Brigada1, 150);
        brigada.GetProperty("cantidadEventos").GetInt32().Should().Be(cuentan);
        brigada.GetProperty("umbralEventosAlerta").GetInt32().Should().Be(20);

        var visiblesParaLider = (await Eventos(Elenco.Lider1, 150)).Count(e => e.GetProperty("tipo").GetString() is not ("notificacion_slack" or "lectura" or "comentario"));
        var lider = await Detalle(Elenco.Lider1, 150);
        lider.GetProperty("cantidadEventos").GetInt32().Should().Be(visiblesParaLider)
            .And.BeLessThan(cuentan, "el líder cuenta solo los eventos que ve");

        // Una propuesta sin ficha todavía no tiene eventos.
        Respuesta(151, Elenco.Autor1);
        (await Detalle(Elenco.Brigada1, 151)).GetProperty("cantidadEventos").GetInt32().Should().Be(0);
    }

    [Caso("CP-VST-02", "«Asignación rechazada»: la brigada ve la marca, el detalle del rechazo, la tarjeta «Por reasignar» y el filtro; se quita al asignar un líder")]
    public async Task Vst02()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor1);
        var proyecto = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        await Exito(await RechazarAsignacion(Elenco.Lider3, 150, "Este proceso no pertenece al proyecto."));

        var backlog = await Lista(Elenco.Brigada1, "alcance=backlog");
        Item(backlog, 150).GetProperty("asignacionRechazada").GetBoolean().Should().BeTrue();
        Item(backlog, 151).GetProperty("asignacionRechazada").GetBoolean().Should().BeFalse();

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("asignacionRechazada").GetBoolean().Should().BeTrue();
        var aviso = detalle.GetProperty("asignacionRechazadaDetalle");
        aviso.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);
        aviso.GetProperty("lider").GetProperty("nombre").GetString().Should().Be("Lider Tres");
        aviso.GetProperty("proyecto").GetString().Should().Be("Macro Ahorro");
        aviso.GetProperty("justificacion").GetString().Should().Be("Este proceso no pertenece al proyecto.");
        (await Detalle(Elenco.Brigada1, 151)).GetProperty("asignacionRechazadaDetalle").ValueKind.Should().Be(JsonValueKind.Null);

        var resumen = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/resumen?alcance=backlog"));
        resumen.GetProperty("porReasignar").GetInt32().Should().Be(1);

        var opciones = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/opciones-filtro"));
        var primera = opciones.GetProperty("lideres")[0];
        primera.GetProperty("valor").GetString().Should().Be("__rechazada");
        primera.GetProperty("etiqueta").GetString().Should().Be("Asignación rechazada");
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&lider=__rechazada")).Should().Equal(150);
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&lider=__rechazada&lider={Elenco.Lider1}")).Should().BeEquivalentTo(new[] { 150L, 151L }, "las opciones se suman");

        // El líder nunca ve la marca (la propuesta ya no es suya) ni la tarjeta.
        Ids(await Lista(Elenco.Lider1, "alcance=lider")).Should().Equal(151);
        Item(await Lista(Elenco.Lider1, "alcance=lider"), 151).GetProperty("asignacionRechazada").GetBoolean().Should().BeFalse();
        (await Exito(await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/resumen?alcance=lider"))).GetProperty("porReasignar").GetInt32().Should().Be(0);

        await Exito(await AsignarLider(Elenco.Brigada1, 150, Elenco.Lider1));
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("asignacionRechazada").GetBoolean().Should().BeFalse();
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("asignacionRechazadaDetalle").ValueKind.Should().Be(JsonValueKind.Null);
        (await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/resumen?alcance=backlog"))).GetProperty("porReasignar").GetInt32().Should().Be(0);
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&lider=__rechazada")).Should().BeEmpty();
    }

    [Caso("CP-VST-03", "Las filas traen la estimación del líder y el impacto y cierre; el líder no ve el impacto")]
    public async Task Vst03()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        Respuesta(151, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));            // estimación 2 personas × 4,5 h/mes
        await Exito(await DecidirLider(Elenco.Lider1, 151, "eliminar"));
        await Exito(await Cerrar(Elenco.Brigada1, 151, 5, 20m));

        var brigada = await Lista(Elenco.Brigada1, "alcance=backlog");
        Item(brigada, 150).GetProperty("estimacionLider").GetProperty("personas").GetInt32().Should().Be(2);
        Item(brigada, 150).GetProperty("estimacionLider").GetProperty("horasMes").GetDecimal().Should().Be(4.5m);
        Item(brigada, 150).GetProperty("impacto").ValueKind.Should().Be(JsonValueKind.Null, "todavía no se cierra");
        Item(brigada, 151).GetProperty("impacto").GetProperty("personas").GetInt32().Should().Be(5);
        Item(brigada, 151).GetProperty("impacto").GetProperty("horasMes").GetDecimal().Should().Be(20m);

        var lider = await Lista(Elenco.Lider1, "alcance=lider");
        Item(lider, 151).GetProperty("estimacionLider").GetProperty("personas").GetInt32().Should().Be(2);
        Item(lider, 151).GetProperty("impacto").ValueKind.Should().Be(JsonValueKind.Null, "el líder no ve el impacto y cierre");
        (await Detalle(Elenco.Lider1, 151)).GetProperty("impacto").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Caso("CP-VST-04", "Las columnas de estimación e impacto se pueden ordenar; el líder no ordena por el impacto (no lo ve)")]
    public async Task Vst04()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        Respuesta(151, Elenco.Autor1, "Eliminar");
        Respuesta(152, Elenco.Autor1, "Eliminar");
        await Exito(await Cliente(Elenco.Lider1).PatchAsync("/api/propuestas/150/decision-lider", Json(new { camino = "eliminar", justificacion = "Una justificación suficiente.", cantidadPersonas = 7, horasMes = 1m })));
        await Exito(await Cliente(Elenco.Lider1).PatchAsync("/api/propuestas/151/decision-lider", Json(new { camino = "eliminar", justificacion = "Una justificación suficiente.", cantidadPersonas = 2, horasMes = 9m })));
        await Exito(await Cerrar(Elenco.Brigada1, 150, 4, 3m));
        await Exito(await Cerrar(Elenco.Brigada1, 151, 1, 8m));

        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&orden=estimacionPersonas&direccion=asc")).Take(2).Should().Equal(151, 150);
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&orden=estimacionHoras&direccion=desc")).Take(2).Should().Equal(151, 150);
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&orden=impactoPersonas&direccion=asc")).Take(2).Should().Equal(151, 150);
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&orden=impactoHoras&direccion=desc")).Take(2).Should().Equal(151, 150);
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&orden=estimacionPersonas&direccion=asc")).Last().Should().Be(152, "sin valor va siempre al final");

        // El líder no puede deducir el impacto: el orden por impacto se ignora (queda el orden por fecha).
        var porFecha = Ids(await Lista(Elenco.Lider1, "alcance=lider"));
        Ids(await Lista(Elenco.Lider1, "alcance=lider&orden=impactoPersonas&direccion=asc")).Should().Equal(porFecha);
    }
}
