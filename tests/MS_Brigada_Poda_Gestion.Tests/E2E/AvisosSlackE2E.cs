using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-SLK: avisos por Slack (R-SLACK, §2.8): a quién, qué dicen, qué no dicen y qué pasa si fallan.</summary>
public class AvisosSlackE2E : E2EBase
{
    /// <summary>
    /// Deja la propuesta con decisión final «eliminar» por brigada + líder: el usuario sugiere simplificar, el líder decide
    /// eliminar y la brigada 2 coincide con él. Responsable (asignado de forma explícita): brigada 1. Quien actúa al final: brigada 2,
    /// que no es parte de la propuesta (ni autor, ni líder, ni responsable).
    /// </summary>
    private async Task ConDecisionFinal(long id, string actividad = "Pegar datos a mano")
    {
        Respuesta(id, Elenco.Autor1, "Simplificar - Optimizar", actividad);
        await Exito(await AsignarResponsable(Elenco.Brigada1, id, Elenco.Brigada1));
        await Exito(await DecidirLider(Elenco.Lider1, id, "eliminar"));
        Slack.Limpiar();
        await Exito(await DecidirBrigada(Elenco.Brigada2, id, "eliminar"));
    }

    private static string Unico(IReadOnlyList<(string Correo, string Texto)> mensajes)
    {
        mensajes.Should().HaveCount(1);
        return mensajes[0].Texto;
    }

    [Caso("CP-SLK-01", "Líder asignado: el líder recibe un DM con el ID de Forms, la actividad y el enlace; sin datos del autor")]
    public async Task Slk01()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar", "Pegar datos a mano");

        await Exito(await DecidirBrigada(Elenco.Brigada2, 150, "eliminar"));

        var texto = Unico(SlackPara(CorreoLider1));
        texto.Should().Contain("líder").And.Contain("#150").And.Contain("Pegar datos a mano").And.Contain("/propuesta/150");
        texto.Should().NotContain(Elenco.NombreAutor1).And.NotContain(Elenco.Autor1);
    }

        [Caso("CP-SLK-02", "Responsable asignado: el responsable recibe un DM con el ID de Forms, la actividad y el enlace; el líder también si se le asignó en la misma operación")]
    public async Task Slk02()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar", "Pegar datos a mano");

        await Exito(await AsignarResponsable(Elenco.Brigada2, 150, Elenco.Brigada1));

        var texto = Unico(SlackPara(CorreoBrigada1));
        texto.Should().Contain("responsable").And.Contain("#150").And.Contain("Pegar datos a mano").And.Contain("/propuesta/150");
        Unico(SlackPara(CorreoLider1)).Should().Contain("líder");
        SlackPara(CorreoBrigada2).Should().BeEmpty("quien asigna no es parte de la propuesta");
    }

    [Caso("CP-SLK-03", "Decisión final: avisa al autor (sin enlace ni nombres), al líder y al responsable (con quién concordó y enlace)")]
    public async Task Slk03()
    {
        await ConDecisionFinal(150);

        var autor = Unico(SlackPara(CorreoAutor1));
        autor.Should().Contain("decisión final").And.Contain("eliminar").And.Contain("#150");
        autor.Should().NotContain("/propuesta/", "el autor no entra a la aplicación")
            .And.NotContain("Lider Uno").And.NotContain("Brigada Uno").And.NotContain("Concordaron");

        var lider = Unico(SlackPara(CorreoLider1));
        lider.Should().Contain("decisión final").And.Contain("Concordaron: brigada y líder").And.Contain("/propuesta/150");
        var responsable = Unico(SlackPara(CorreoBrigada1));
        responsable.Should().Contain("decisión final").And.Contain("/propuesta/150");
        SlackPara(CorreoBrigada2).Should().BeEmpty("no es parte de la propuesta: ni autor, ni líder, ni responsable");
    }

        [Caso("CP-SLK-04", "Si el líder y el autor coinciden la decisión final concordó con el formulario y se avisa a los tres, también al líder que la tomó")]
    public async Task Slk04()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));
        Slack.Limpiar();

        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));

        var autor = Unico(SlackPara(CorreoAutor1));
        autor.Should().Contain("decisión final");
        var responsable = Unico(SlackPara(CorreoBrigada1));
        responsable.Should().Contain("decisión final").And.Contain("Concordaron: líder y la decisión sugerida en el formulario");
        Unico(SlackPara(CorreoLider1)).Should().Contain("decisión final").And.Contain("/propuesta/150");
    }

        [Caso("CP-SLK-05", "«Mantener» por brigada y líder: el aviso dice que pasó a seguimiento y cuándo es el primero")]
    public async Task Slk05()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));
        await Exito(await DecidirBrigada(Elenco.Brigada2, 150, "mantener"));
        Slack.Limpiar();

        await Exito(await DecidirLider(Elenco.Lider1, 150, "mantener"));

        Unico(SlackPara(CorreoAutor1)).Should().Contain("decisión final").And.Contain("mantener").And.Contain("En seguimiento").And.NotContain("cerrada");
        Unico(SlackPara(CorreoBrigada1)).Should().Contain("En seguimiento: el primer seguimiento es el");
        Unico(SlackPara(CorreoLider1)).Should().Contain("En seguimiento: el primer seguimiento es el");
    }

    [Caso("CP-SLK-06", "Cierre manual: el aviso incluye las personas y las horas/mes registradas")]
    public async Task Slk06()
    {
        await ConDecisionFinal(150);
        await Exito(await RegistrarImpacto(Elenco.Brigada2, 150, 3, 12.5m));
        Slack.Limpiar();

        await Exito(await Cerrar(Elenco.Brigada2, 150));

        var lider = Unico(SlackPara(CorreoLider1));
        lider.Should().Contain("cerrada").And.Contain("3 persona(s)").And.Contain("12.5");
        Unico(SlackPara(CorreoAutor1)).Should().Contain("cerrada");
        Unico(SlackPara(CorreoBrigada1)).Should().Contain("3 persona(s)");
    }

        [Caso("CP-SLK-07", "Un solo mensaje por persona y operación: gana el más completo")]
    public async Task Slk07()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");

        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // asigna al líder y deja decisión final en la misma operación

        SlackPara(CorreoLider1).Should().HaveCount(1, "el aviso de líder asignado y el de decisión final se funden en uno");
        SlackPara(CorreoLider1)[0].Texto.Should().Contain("decisión final");
    }

    [Caso("CP-SLK-08", "Sin correo no se envía: queda un evento «fallida» con el motivo SIN_CORREO")]
    public async Task Slk08()
    {
        Respuesta(150, Elenco.Autor3, "Eliminar");   // su líder (Lider2) no tiene correo organizacional

        await Exito(await DecidirBrigada(Elenco.Brigada2, 150, "eliminar"));

        Slack.Mensajes.Should().NotContain(m => m.Texto.Contains("líder"), "al líder sin correo no se le llama a Slack");
        var fallido = (await Eventos(Elenco.Brigada1, 150, "notificacion_slack"))
            .Select(Datos).Single(d => d!.Value.GetProperty("tipoDestinatario").GetString() == "lider")!.Value;
        fallido.GetProperty("estado").GetString().Should().Be("fallida");
        fallido.GetProperty("error").GetString().Should().Be("SIN_CORREO");
    }

    [Caso("CP-SLK-09", "Si Slack falla, la operación igual se completa y queda el aviso como «fallida», sin reintentos")]
    public async Task Slk09()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        Slack.CorreosQueFallan.Add(CorreoLider1);

        var respuesta = await DecidirBrigada(Elenco.Brigada2, 150, "eliminar");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK, "un fallo de Slack no hace fallar la operación");
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("decisionBrigada").GetString().Should().Be("eliminar");
        SlackPara(CorreoLider1).Should().HaveCount(1, "no hay reintentos automáticos");
        var datos = (await Eventos(Elenco.Brigada1, 150, "notificacion_slack"))
            .Select(Datos).Single(d => d!.Value.GetProperty("tipoDestinatario").GetString() == "lider")!.Value;
        datos.GetProperty("estado").GetString().Should().Be("fallida");
        datos.GetProperty("error").GetString().Should().Be("HTTP_500");
    }

    [Caso("CP-SLK-10", "El evento de aviso guarda el resultado sin correo ni cédula y solo lo ve la brigada")]
    public async Task Slk10()
    {
        await ConDecisionFinal(150);

        var avisos = await Eventos(Elenco.Brigada1, 150, "notificacion_slack");
        avisos.Should().NotBeEmpty();
        avisos.Select(e => Datos(e)!.Value.GetProperty("estado").GetString()).Should().OnlyContain(e => e == "enviada");
        foreach (var aviso in avisos)
        {
            aviso.GetRawText().Should().NotContain("@").And.NotContain(Elenco.Autor1).And.NotContain(Elenco.Lider1);
            Datos(aviso)!.Value.GetProperty("evento").GetString().Should().NotBeNullOrEmpty();
        }

        (await Eventos(Elenco.Lider1, 150, "notificacion_slack")).Should().BeEmpty();
    }

    [Caso("CP-SLK-11", "Lo que escribe el autor no puede inyectar menciones ni enlaces en el mensaje")]
    public async Task Slk11()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar", "<!channel> mira & <http://malo.invalid|clic aquí>");

        await Exito(await DecidirBrigada(Elenco.Brigada2, 150, "eliminar"));

        var todo = TodoElSlack();
        todo.Should().NotContain("<!channel>").And.NotContain("<http://malo.invalid");
        todo.Should().Contain("&lt;!channel&gt;").And.Contain("&amp;");
    }

    [Caso("CP-SLK-12", "El correo del destinatario sale de la base de personas por su cédula")]
    public async Task Slk12()
    {
        await ConDecisionFinal(150);

        Slack.Mensajes.Select(m => m.Correo).Should().BeEquivalentTo(new[] { CorreoAutor1, CorreoLider1, CorreoBrigada1 });
    }

    [Caso("CP-SLK-13", "Al pedir aclarar el procedimiento se avisa al líder y al responsable, no al autor")]
    public async Task Slk13()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar", "Pegar datos a mano");
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));
        Slack.Limpiar();

        await Exito(await DecidirBrigada(Elenco.Brigada2, 150, "aclarar_procedimiento"));

        var lider = Unico(SlackPara(CorreoLider1));
        lider.Should().Contain("aclarar el procedimiento").And.Contain("#150").And.Contain("Pegar datos a mano").And.Contain("/propuesta/150");
        Unico(SlackPara(CorreoBrigada1)).Should().Contain("aclarar el procedimiento").And.Contain("/propuesta/150");
        SlackPara(CorreoAutor1).Should().BeEmpty("el autor no se entera de la deliberación de la brigada");
        SlackPara(CorreoBrigada2).Should().BeEmpty("no es parte de la propuesta");
    }

    [Caso("CP-SLK-14", "Quien se asigna a sí mismo como responsable también recibe el aviso: es una parte involucrada")]
    public async Task Slk14()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");

        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));

        Unico(SlackPara(CorreoBrigada1)).Should().Contain("responsable").And.Contain("#150");
    }
}
