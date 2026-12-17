using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-LID: el líder se deriva de la jerarquía del autor, se guarda con la primera actualización y la brigada puede cambiarlo.</summary>
public class LiderE2E : E2EBase
{
    private static JsonElement Item(JsonElement lista, long id)
        => lista.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetInt64() == id);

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

        lider1.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt64()).Should().BeEquivalentTo(new[] { 100L, 101L });
        lider2.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt64()).Should().BeEquivalentTo(new[] { 102L });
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
}
