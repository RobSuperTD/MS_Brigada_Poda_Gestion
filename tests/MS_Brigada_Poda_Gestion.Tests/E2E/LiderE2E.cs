using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-LID: el líder se deriva de la jerarquía del autor, se guarda con la primera actualización y la brigada puede cambiarlo.</summary>
public class LiderE2E : E2EBase
{
    private static JsonElement Item(JsonElement lista, long id)
        => lista.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetString() == id.ToString());

    [Caso("CP-LID-01", "El líder se muestra desde el principio: es el jefe del autor, «por jerarquía» y sin confirmar")]
    public async Task Lid01()
    {
        Respuesta(100, Elenco.Autor1);
        Respuesta(101, Elenco.Autor3);
        Respuesta(102, Elenco.AutorSinJefe);

        var backlog = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas?alcance=backlog"));

        var uno = Item(backlog, 100).GetProperty("lider");
        uno.GetProperty("documento").GetString().Should().Be(Elenco.Lider1);
        uno.GetProperty("origen").GetString().Should().Be("jerarquia");
        uno.GetProperty("confirmado").GetBoolean().Should().BeFalse();
        Item(backlog, 101).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider2);
        Item(backlog, 102).GetProperty("lider").ValueKind.Should().Be(JsonValueKind.Null, "el autor no tiene jefe: «Sin líder»");
        Item(backlog, 102).GetProperty("liderNoDisponible").GetBoolean().Should().BeFalse();
    }

    [Caso("CP-LID-02", "«Gestionar decisiones» del líder lista solo sus propuestas, incluidas las derivadas que aún no tienen ficha")]
    public async Task Lid02()
    {
        Respuesta(100, Elenco.Autor1);
        Respuesta(101, Elenco.Autor2);
        Respuesta(102, Elenco.Autor3);

        var lider1 = await Exito(await Cliente(Elenco.Lider1).GetAsync("/api/propuestas?alcance=lider"));
        var lider2 = await Exito(await Cliente(Elenco.Lider2).GetAsync("/api/propuestas?alcance=lider"));

        lider1.GetProperty("items").EnumerateArray().Select(i => long.Parse(i.GetProperty("id").GetString()!)).Should().BeEquivalentTo(new[] { 100L, 101L });
        lider2.GetProperty("items").EnumerateArray().Select(i => long.Parse(i.GetProperty("id").GetString()!)).Should().BeEquivalentTo(new[] { 102L });
        FichasCreadas().Should().Be(0, "ver «Gestionar decisiones» no crea fichas");
    }

    [Caso("CP-LID-03", "Si la estructura de jefes no responde, las listas siguen y el líder se marca «no disponible»")]
    public async Task Lid03()
    {
        Respuesta(100, Elenco.Autor1);
        App.Organizacion.Falla = true;

        var backlog = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas?alcance=backlog"));
        var item = Item(backlog, 100);
        item.GetProperty("lider").ValueKind.Should().Be(JsonValueKind.Null);
        item.GetProperty("liderNoDisponible").GetBoolean().Should().BeTrue();

        await Error(await Cliente(Elenco.Lider1).GetAsync("/api/propuestas?alcance=lider"), HttpStatusCode.ServiceUnavailable, "FUENTE_NO_DISPONIBLE");
        await Error(await DecidirLider(Elenco.Lider1, 100, "eliminar"), HttpStatusCode.ServiceUnavailable, "FUENTE_NO_DISPONIBLE");
    }

        [Caso("CP-LID-04", "El líder derivado decide una propuesta sin ficha: se crea con él y le llega un solo aviso, el de la decisión final")]
    public async Task Lid04()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");

        var detalle = await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));

        detalle.GetProperty("lider").GetProperty("confirmado").GetBoolean().Should().BeTrue();
        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().Equal(
            "ingresada_formulario", "lider_asignado", "decision_lider", "decision_final", "seguimiento_programado");
        SlackPara(CorreoLider1).Should().HaveCount(1, "el aviso de líder asignado y el de decisión final se funden en uno");
        SlackPara(CorreoLider1)[0].Texto.Should().Contain("decisión final");
        SlackPara(CorreoAutor1).Should().HaveCount(1, "el autor también se entera de la decisión final");
    }

    [Caso("CP-LID-05", "Anonimato: el líder no ve al autor en listas, detalle, línea de tiempo ni avisos; los eventos nunca lo guardan")]
    public async Task Lid05()
    {
        Respuesta(150, Elenco.Autor1);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "simplificar"));
        await Exito(await DecidirLider(Elenco.Lider1, 150, "simplificar"));

        var lider = Cliente(Elenco.Lider1);
        var lista = await (await lider.GetAsync("/api/propuestas?alcance=lider")).Content.ReadAsStringAsync();
        var detalle = await (await lider.GetAsync("/api/propuestas/150")).Content.ReadAsStringAsync();
        var linea = await (await lider.GetAsync("/api/propuestas/150/eventos")).Content.ReadAsStringAsync();
        foreach (var texto in new[] { lista, detalle, linea })
        {
            texto.Should().NotContain(Elenco.Autor1).And.NotContain(Elenco.NombreAutor1).And.NotContain("autor1@");
        }

        JsonDocument.Parse(detalle).RootElement.GetProperty("autor").ValueKind.Should().Be(JsonValueKind.Null);
        SlackPara(CorreoLider1).Should().OnlyContain(m => !m.Texto.Contains(Elenco.NombreAutor1) && !m.Texto.Contains(Elenco.Autor1));

        // La brigada sí ve al autor en el detalle, pero ningún evento lo guarda (R-EVT-07).
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("autor").GetProperty("documento").GetString().Should().Be(Elenco.Autor1);
        var todos = await (await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/150/eventos")).Content.ReadAsStringAsync();
        todos.Should().NotContain(Elenco.Autor1).And.NotContain(Elenco.NombreAutor1).And.NotContain("autor1@");
    }

    [Caso("CP-LID-11", "El líder no puede encontrar, ordenar ni filtrar por el autor, el responsable ni la decisión de la brigada")]
    public async Task Lid11()
    {
        Respuesta(300, Elenco.Autor1, "Eliminar", "Revisar turnos");        // «Autora Reservada Uno»
        Respuesta(301, Elenco.Autor2, "Eliminar", "Conteo semanal");        // «Autor Reservado 9000002»: va antes por nombre
        await Exito(await AsignarResponsable(Elenco.Brigada1, 300, Elenco.Brigada2));
        await Exito(await DecidirBrigada(Elenco.Brigada1, 301, "simplificar"));

        // La brigada sí: ordena por autor y filtra por responsable y por su decisión.
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&orden=autor&direccion=asc")).Should().Equal(301L, 300L);
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&responsable={Elenco.Brigada2}")).Should().Equal(300L);
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&decisionBrigada=simplificar")).Should().Equal(301L);

        // El líder no: ni encuentra por autor o responsable, ni el orden o un filtro le delatan lo que no ve.
        var predeterminado = Ids(await Lista(Elenco.Lider1, "alcance=lider"));
        predeterminado.Should().BeEquivalentTo(new[] { 300L, 301L });
        Ids(await Lista(Elenco.Lider1, "alcance=lider&orden=autor&direccion=asc")).Should().Equal(predeterminado, "el orden por autor no existe para el líder");
        Ids(await Lista(Elenco.Lider1, "alcance=lider&orden=responsable&direccion=asc")).Should().Equal(predeterminado);
        Ids(await Lista(Elenco.Lider1, "alcance=lider&orden=decisionBrigada&direccion=asc")).Should().Equal(predeterminado);
        Ids(await Lista(Elenco.Lider1, $"alcance=lider&responsable={Elenco.Brigada2}")).Should().BeEquivalentTo(predeterminado, "el filtro por responsable se ignora");
        Ids(await Lista(Elenco.Lider1, "alcance=lider&decisionBrigada=simplificar")).Should().BeEquivalentTo(predeterminado, "el filtro por decisión de la brigada se ignora");
        foreach (var busqueda in new[] { "reservada", "Reservado 9000002", "Autora", Elenco.NombreAutor1, "brigada dos", "Brigada" })
        {
            Ids(await Lista(Elenco.Lider1, $"alcance=lider&busqueda={Uri.EscapeDataString(busqueda)}")).Should().BeEmpty($"«{busqueda}» no es de lo que ve el líder");
        }

        // Lo que sí ve, lo encuentra: ID y actividad.
        Ids(await Lista(Elenco.Lider1, "alcance=lider&busqueda=turnos")).Should().Equal(300L);
        Ids(await Lista(Elenco.Lider1, "alcance=lider&busqueda=301")).Should().Equal(301L);

        // Y ni el resumen ni el detalle ni la línea de tiempo lo delatan.
        var resumen = await (await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/resumen?alcance=lider&busqueda=reservada")).Content.ReadAsStringAsync();
        JsonDocument.Parse(resumen).RootElement.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Caso("CP-LID-06", "La brigada asigna un líder a mano: reemplaza al anterior, descarta su decisión y avisa al nuevo")]
    public async Task Lid06()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // sin concordancia: sigue en revisión
        Slack.Limpiar();

        await Exito(await AsignarLider(Elenco.Brigada1, 150, Elenco.Lider3));

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);
        detalle.GetProperty("lider").GetProperty("origen").GetString().Should().Be("brigada");
        detalle.GetProperty("decisionLider").ValueKind.Should().Be(JsonValueKind.Null, "la decisión del líder anterior se descarta");

        var asignado = (await Eventos(Elenco.Brigada1, 150, "lider_asignado")).Last();
        Datos(asignado)!.Value.GetProperty("liderAnterior").GetString().Should().Be(Elenco.Lider1);
        Datos(asignado)!.Value.GetProperty("liderNuevo").GetString().Should().Be(Elenco.Lider3);
        Datos(asignado)!.Value.GetProperty("motivo").GetString().Should().Be("brigada");
        (await Eventos(Elenco.Brigada1, 150, "decision_lider_descartada")).Should().HaveCount(1);

        // El anterior ya no es líder; el nuevo sí lo ve y recibe el aviso.
        (await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/150")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        await Error(await DecidirLider(Elenco.Lider1, 150, "eliminar"), HttpStatusCode.Forbidden, "FORBIDDEN");
        (await Cliente(Elenco.Lider3).GetAsync("/api/propuestas/150")).StatusCode.Should().Be(HttpStatusCode.OK);
        SlackPara(CorreoLider3).Should().HaveCount(1);
        SlackPara(CorreoLider3)[0].Texto.Should().Contain("líder").And.Contain("#150");
    }

    [Caso("CP-LID-07", "Con decisión final ya no se puede cambiar el líder")]
    public async Task Lid07()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // usuario = líder → decisión final

        await Error(await AsignarLider(Elenco.Brigada1, 150, Elenco.Lider3), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider1);
    }

    [Caso("CP-LID-08", "El líder asignado a mano debe estar en la lista de líderes y no puede ser el autor")]
    public async Task Lid08()
    {
        Respuesta(150, Elenco.Autor1);

        await Error(await AsignarLider(Elenco.Brigada1, 150, "1234567"), HttpStatusCode.UnprocessableEntity, "LIDER_INVALIDO");
        // Persona activa que no es jefe de nadie en la estructura.
        await Error(await AsignarLider(Elenco.Brigada1, 150, Elenco.Autor2), HttpStatusCode.UnprocessableEntity, "LIDER_INVALIDO");
        // El autor nunca es el líder de su propia propuesta, aunque figure como jefe en la estructura (mismo error: no se revela el motivo).
        App.Organizacion.LideresAdicionales.Add(Elenco.Autor1);
        await Error(await AsignarLider(Elenco.Brigada1, 150, Elenco.Autor1), HttpStatusCode.UnprocessableEntity, "LIDER_INVALIDO");
        FichasCreadas().Should().Be(0, "una asignación rechazada no crea la ficha");
        (await Cliente(Elenco.Brigada1).PatchAsync("/api/propuestas/150/lider", Json(new { documento = "" }))).StatusCode
            .Should().Be(HttpStatusCode.BadRequest);
        (await AsignarLider(Elenco.Colaborador, 150, Elenco.Lider3)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "solo la brigada asigna líderes");
    }

    [Caso("CP-LID-12", "La lista de líderes: jefes de la estructura que son personal activo, por nombre y sin correos; la ven la brigada y los líderes")]
    public async Task Lid12()
    {
        var porBrigada = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/lideres"));
        var porLider = await Exito(await Cliente(Elenco.Lider1).GetAsync("/api/lideres"));

        var documentos = porBrigada.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("documento").GetString()).ToList();
        documentos.Should().Equal(Elenco.Lider2, Elenco.Lider3, Elenco.Lider1);   // por nombre: Lider Dos, Lider Tres, Lider Uno
        porBrigada.GetProperty("total").GetInt32().Should().Be(3);
        porLider.GetProperty("total").GetInt32().Should().Be(3);

        var items = porBrigada.GetProperty("items");
        items[0].GetProperty("tieneCorreo").GetBoolean().Should().BeFalse("Lider2 no tiene correo");
        items[2].GetProperty("cargo").GetString().Should().Be("JEFE DE PRODUCCION");
        items[2].GetProperty("tieneCorreo").GetBoolean().Should().BeTrue();
        porBrigada.GetRawText().Should().NotContain("@", "la lista nunca expone correos");

        App.Organizacion.Falla = true;
        await Error(await Cliente(Elenco.Brigada1).GetAsync("/api/lideres"), HttpStatusCode.ServiceUnavailable, "FUENTE_NO_DISPONIBLE");
    }

    [Caso("CP-LID-09", "Un líder ya guardado no cambia aunque cambie la jerarquía; las propuestas sin ficha sí siguen a la estructura")]
    public async Task Lid09()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor1);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));   // guarda a Lider1 en la 150

        App.Organizacion.Jefes[Elenco.Autor1] = Elenco.Lider2;                  // la estructura cambia

        var guardada = (await Detalle(Elenco.Brigada1, 150)).GetProperty("lider");
        guardada.GetProperty("documento").GetString().Should().Be(Elenco.Lider1);
        guardada.GetProperty("confirmado").GetBoolean().Should().BeTrue();
        var derivada = (await Detalle(Elenco.Brigada1, 151)).GetProperty("lider");
        derivada.GetProperty("documento").GetString().Should().Be(Elenco.Lider2);
        derivada.GetProperty("confirmado").GetBoolean().Should().BeFalse();
    }

    [Caso("CP-LID-10", "El líder no ve la decisión de la brigada hasta que hay decisión final")]
    public async Task Lid10()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "simplificar"));

        (await Detalle(Elenco.Lider1, 150)).GetProperty("decisionBrigada").ValueKind.Should().Be(JsonValueKind.Null);
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("decisionBrigada").GetString().Should().Be("simplificar");

        await Exito(await DecidirLider(Elenco.Lider1, 150, "simplificar"));   // brigada = líder → final

        (await Detalle(Elenco.Lider1, 150)).GetProperty("decisionBrigada").GetString().Should().Be("simplificar");
    }
    [Caso("CP-LID-13", "La decisión del líder exige justificación y estimación de coste laboral; las ven la brigada y el líder, nunca revelan al autor")]
    public async Task Lid13()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        var cliente = Cliente(Elenco.Lider1);
        string Ruta(long id) => $"/api/propuestas/{id}/decision-lider";

        await Error(await cliente.PatchAsync(Ruta(150), Json(new { camino = "eliminar", cantidadPersonas = 2, horasMes = 3m })), HttpStatusCode.UnprocessableEntity, "JUSTIFICACION_REQUERIDA");
        await Error(await cliente.PatchAsync(Ruta(150), Json(new { camino = "eliminar", justificacion = "corta", cantidadPersonas = 2, horasMes = 3m })), HttpStatusCode.UnprocessableEntity, "JUSTIFICACION_REQUERIDA");
        await Error(await cliente.PatchAsync(Ruta(150), Json(new { camino = "eliminar", justificacion = "Una justificación suficiente." })), HttpStatusCode.UnprocessableEntity, "ESTIMACION_REQUERIDA");
        await Error(await cliente.PatchAsync(Ruta(150), Json(new { camino = "eliminar", justificacion = "Una justificación suficiente.", cantidadPersonas = 0, horasMes = 3m })), HttpStatusCode.UnprocessableEntity, "ESTIMACION_REQUERIDA");
        FichasCreadas().Should().Be(0, "una decisión inválida no crea la ficha");

        var detalle = await Exito(await cliente.PatchAsync(Ruta(150),
            Json(new { camino = "mantener", justificacion = "Se hace una vez al mes y es necesaria.", cantidadPersonas = 4, horasMes = 2.5m })));

        foreach (var vista in new[] { detalle, await Detalle(Elenco.Brigada1, 150) })
        {
            vista.GetProperty("justificacionLider").GetString().Should().Be("Se hace una vez al mes y es necesaria.");
            vista.GetProperty("estimacionLider").GetProperty("personas").GetInt32().Should().Be(4);
            vista.GetProperty("estimacionLider").GetProperty("horasMes").GetDecimal().Should().Be(2.5m);
        }

        var fila = Item(await Lista(Elenco.Lider1, "alcance=lider"), 150);
        fila.GetProperty("estimacionLider").GetProperty("personas").GetInt32().Should().Be(4);
        Item(await Lista(Elenco.Brigada1, "alcance=backlog"), 150).GetProperty("estimacionLider").GetProperty("horasMes").GetDecimal().Should().Be(2.5m);
        var evento = (await Eventos(Elenco.Lider1, 150, "decision_lider")).Single();
        Datos(evento)!.Value.GetProperty("justificacion").GetString().Should().Contain("una vez al mes");
        TodoElSlack().Should().NotContain(Elenco.NombreAutor1);
    }

    [Caso("CP-LID-14", "Rechazar asignación (jerarquía): el líder elige a otro de la lista; el anterior deja de verla, el nuevo la ve y recibe el aviso")]
    public async Task Lid14()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "mantener"));
        Slack.Limpiar();

        await Error(await RechazarAsignacion(Elenco.Lider1, 150, "corta", Elenco.Lider3), HttpStatusCode.UnprocessableEntity, "JUSTIFICACION_REQUERIDA");
        await Error(await RechazarAsignacion(Elenco.Lider1, 150), HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        await Error(await RechazarAsignacion(Elenco.Lider1, 150, nuevoLider: Elenco.Autor2), HttpStatusCode.UnprocessableEntity, "LIDER_INVALIDO");
        await Error(await RechazarAsignacion(Elenco.Lider1, 150, nuevoLider: Elenco.Lider1), HttpStatusCode.UnprocessableEntity, "LIDER_INVALIDO");
        (await RechazarAsignacion(Elenco.Lider2, 150, nuevoLider: Elenco.Lider3)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "no es el líder");
        (await RechazarAsignacion(Elenco.Brigada1, 150, nuevoLider: Elenco.Lider3)).StatusCode.Should().Be(HttpStatusCode.Forbidden, "la brigada reasigna con «líder», no rechaza");

        var respuesta = await Exito(await RechazarAsignacion(Elenco.Lider1, 150, "Esto lo lleva Logística, no Producción.", Elenco.Lider3));

        respuesta.GetProperty("rechazada").GetBoolean().Should().BeTrue();
        (await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/150")).StatusCode.Should().Be(HttpStatusCode.NotFound, "quien rechazó deja de verla");
        Ids(await Lista(Elenco.Lider1, "alcance=lider")).Should().BeEmpty();
        Ids(await Lista(Elenco.Lider3, "alcance=lider")).Should().Equal(150);

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);
        detalle.GetProperty("lider").GetProperty("origen").GetString().Should().Be("rechazo");
        detalle.GetProperty("decisionLider").ValueKind.Should().Be(JsonValueKind.Null, "se descartó la decisión del líder anterior");
        detalle.GetProperty("estimacionLider").ValueKind.Should().Be(JsonValueKind.Null);
        detalle.GetProperty("justificacionLider").ValueKind.Should().Be(JsonValueKind.Null);

        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().Contain(new[] { "asignacion_rechazada", "decision_lider_descartada" });
        (await TiposDeEventos(Elenco.Lider3, 150)).Should().NotContain("asignacion_rechazada", "la justificación es para la brigada");
        SlackPara(CorreoLider3).Should().HaveCount(1);
        SlackPara(CorreoLider3)[0].Texto.Should().Contain("líder").And.NotContain("Logística", "el nuevo líder no recibe la justificación");
        SlackPara(CorreoLider1).Should().BeEmpty("a quien rechazó no se le avisa");
    }

    [Caso("CP-LID-15", "Rechazar asignación (proyecto): la propuesta vuelve a la brigada sin líder ni proyecto, no se re-deriva, se avisa a toda la brigada y se resuelve asignando un líder")]
    public async Task Lid15()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        var proyecto = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("lider").GetProperty("origen").GetString().Should().Be("proyecto");
        Slack.Limpiar();

        // El líder del proyecto puede rechazar; el de la propuesta anterior (Lider1) ya no es su líder.
        await Error(await RechazarAsignacion(Elenco.Lider1, 150, nuevoLider: Elenco.Lider2), HttpStatusCode.Forbidden, "FORBIDDEN");
        var respuesta = await Exito(await RechazarAsignacion(Elenco.Lider3, 150, "Este proceso no pertenece al proyecto."));
        respuesta.GetProperty("rechazada").GetBoolean().Should().BeTrue();

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("lider").ValueKind.Should().Be(JsonValueKind.Null, "queda sin líder");
        detalle.GetProperty("liderNoDisponible").GetBoolean().Should().BeFalse();
        detalle.GetProperty("proyecto").ValueKind.Should().Be(JsonValueKind.Null, "se desasoció el proyecto");
        Ids(await Lista(Elenco.Lider1, "alcance=lider")).Should().BeEmpty("el jefe del autor no la recibe por jerarquía: vuelve a la brigada");
        Ids(await Lista(Elenco.Lider3, "alcance=lider")).Should().BeEmpty();
        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().EndWith(new[] { "asignacion_rechazada", "proyecto_desasociado" });
        (await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/150/eventos")).StatusCode.Should().Be(HttpStatusCode.NotFound, "ya no es su propuesta");

        // Sin responsable: lo reciben todos los miembros de la brigada, con la justificación; nadie más.
        foreach (var correo in new[] { CorreoBrigada1, CorreoBrigada2, CorreoBrigada3 })
        {
            SlackPara(correo).Should().ContainSingle().Which.Texto
                .Should().Contain("rechazó la asignación").And.Contain("Macro Ahorro").And.Contain("Este proceso no pertenece al proyecto.");
        }

        SlackPara(CorreoLider1).Should().BeEmpty();
        SlackPara(CorreoAutor1).Should().BeEmpty();
        TodoElSlack().Should().NotContain(Elenco.NombreAutor1);

        // Otra actualización de gestión no vuelve a derivar al jefe del autor.
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("lider").ValueKind.Should().Be(JsonValueKind.Null);

        // La brigada la resuelve asignando un líder: vuelve a fluir.
        var resuelta = await Exito(await AsignarLider(Elenco.Brigada1, 150, Elenco.Lider1));
        resuelta.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider1);
        Ids(await Lista(Elenco.Lider1, "alcance=lider")).Should().Equal(150);
    }

    [Caso("CP-LID-16", "Rechazar asignación (proyecto) con responsable: el aviso va solo al responsable")]
    public async Task Lid16()
    {
        Respuesta(150, Elenco.Autor1);
        var proyecto = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada2));
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        Slack.Limpiar();

        await Exito(await RechazarAsignacion(Elenco.Lider3, 150, "No es de este proyecto, revisen otro."));

        SlackPara(CorreoBrigada2).Should().ContainSingle().Which.Texto.Should().Contain("No es de este proyecto");
        SlackPara(CorreoBrigada1).Should().BeEmpty();
        SlackPara(CorreoBrigada3).Should().BeEmpty();
    }
}
