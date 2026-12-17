using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-PRY: tipos de proyecto, proyectos y su asociación a una propuesta (R-PRY-01 a R-PRY-05).</summary>
public class ProyectosE2E : E2EBase
{
    private async Task<JsonElement> ListaProyectos(string quien, bool inactivos = false)
        => await Exito(await Cliente(quien).GetAsync($"/api/proyectos?incluirInactivos={inactivos.ToString().ToLowerInvariant()}"));

    [Caso("CP-PRY-01", "Los tipos «Organizacional» y «Brigada» existen y no se inactivan; se pueden crear tipos nuevos")]
    public async Task Pry01()
    {
        var tipos = await Exito(await Cliente(Elenco.Colaborador).GetAsync("/api/tipos-proyecto"));
        tipos.GetProperty("items").EnumerateArray().Select(t => t.GetProperty("codigo").GetString())
            .Should().Contain(new[] { "organizacional", "brigada" });

        foreach (var semilla in new[] { "organizacional", "brigada" })
        {
            await Error(await Cliente(Elenco.Brigada1).DeleteAsync($"/api/tipos-proyecto/{await IdTipoProyecto(semilla)}"), HttpStatusCode.Conflict, "TIPO_PROYECTO_SEMILLA");
        }

        var nuevo = await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/tipos-proyecto", Json(new { label = "Mejora continua" })));
        nuevo.GetProperty("semilla").GetBoolean().Should().BeFalse();
        await Error(await Cliente(Elenco.Brigada1).PostAsync("/api/tipos-proyecto", Json(new { label = "mejora continua" })), HttpStatusCode.Conflict, "TIPO_PROYECTO_DUPLICADO");
        (await Cliente(Elenco.Colaborador).PostAsync("/api/tipos-proyecto", Json(new { label = "Otro" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await Cliente(Elenco.Brigada1).DeleteAsync($"/api/tipos-proyecto/{nuevo.GetProperty("id").GetInt64()}")).StatusCode
            .Should().Be(HttpStatusCode.NoContent, "un tipo propio sin proyectos sí se inactiva");
    }

    [Caso("CP-PRY-02", "Un tipo con proyectos activos no se inactiva")]
    public async Task Pry02()
    {
        var tipo = await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/tipos-proyecto", Json(new { label = "Calidad" })));
        var idTipo = tipo.GetProperty("id").GetInt64();
        await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/proyectos", Json(new { nombre = "Proyecto calidad", idTipoProyecto = idTipo, documentoLider = Elenco.Lider1 })));

        await Error(await Cliente(Elenco.Brigada1).DeleteAsync($"/api/tipos-proyecto/{idTipo}"), HttpStatusCode.Conflict, "EN_USO");
    }

    [Caso("CP-PRY-03", "El nombre del proyecto es único entre los activos (sin distinguir mayúsculas) y el líder debe estar en la lista de líderes")]
    public async Task Pry03()
    {
        var tipo = await IdTipoProyecto("organizacional");
        var primero = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider1);

        await Error(await Cliente(Elenco.Brigada1).PostAsync("/api/proyectos", Json(new { nombre = "  macro AHORRO ", idTipoProyecto = tipo, documentoLider = Elenco.Lider3 })),
            HttpStatusCode.Conflict, "PROYECTO_DUPLICADO");
        await Error(await Cliente(Elenco.Brigada1).PostAsync("/api/proyectos", Json(new { nombre = "Sin líder válido", idTipoProyecto = tipo, documentoLider = "1234567" })),
            HttpStatusCode.UnprocessableEntity, "LIDER_INVALIDO");
        // Una persona activa que no figura como jefe en la estructura tampoco es un líder disponible.
        await Error(await Cliente(Elenco.Brigada1).PostAsync("/api/proyectos", Json(new { nombre = "No es líder", idTipoProyecto = tipo, documentoLider = Elenco.Autor2 })),
            HttpStatusCode.UnprocessableEntity, "LIDER_INVALIDO");
        (await Cliente(Elenco.Brigada1).PostAsync("/api/proyectos", Json(new { nombre = "", idTipoProyecto = tipo, documentoLider = Elenco.Lider1 })))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Cliente(Elenco.Colaborador).PostAsync("/api/proyectos", Json(new { nombre = "Intruso", idTipoProyecto = tipo, documentoLider = Elenco.Lider1 })))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Inactivado el primero, el nombre queda libre.
        (await Cliente(Elenco.Brigada1).DeleteAsync($"/api/proyectos/{primero}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/proyectos", Json(new { nombre = "Macro Ahorro", idTipoProyecto = tipo, documentoLider = Elenco.Lider3 })));
    }

    [Caso("CP-PRY-04", "Asociar un proyecto organizacional con líder cambia el líder de la propuesta y se lo avisa")]
    public async Task Pry04()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // sin concordancia: queda en revisión
        var proyecto = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);
        Slack.Limpiar();

        var detalle = await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));

        detalle.GetProperty("proyecto").GetProperty("id").GetInt64().Should().Be(proyecto);
        detalle.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);
        detalle.GetProperty("lider").GetProperty("origen").GetString().Should().Be("proyecto");
        detalle.GetProperty("decisionLider").ValueKind.Should().Be(JsonValueKind.Null, "se descarta la decisión del líder anterior");

        var asociado = Datos((await Eventos(Elenco.Brigada1, 150, "proyecto_asociado")).Single())!.Value;
        asociado.GetProperty("cambioLider").GetBoolean().Should().BeTrue();
        var lider = Datos((await Eventos(Elenco.Brigada1, 150, "lider_asignado")).Last())!.Value;
        lider.GetProperty("motivo").GetString().Should().Be("proyecto");
        lider.GetProperty("idProyecto").GetInt64().Should().Be(proyecto);
        (await Eventos(Elenco.Brigada1, 150, "decision_lider_descartada")).Should().HaveCount(1);
        SlackPara(CorreoLider3).Should().HaveCount(1);
        (await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/150")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Caso("CP-PRY-05", "Un proyecto de tipo brigada (u otro tipo) no cambia el líder")]
    public async Task Pry05()
    {
        Respuesta(150, Elenco.Autor1);
        var proyecto = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);

        var detalle = await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));

        detalle.GetProperty("proyecto").GetProperty("tipo").GetString().Should().Be("brigada");
        detalle.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider1, "el líder sigue siendo el jefe del autor");
        Datos((await Eventos(Elenco.Brigada1, 150, "proyecto_asociado")).Single())!.Value.GetProperty("cambioLider").GetBoolean().Should().BeFalse();
    }

    [Caso("CP-PRY-06", "Una propuesta tiene un solo proyecto: asignar otro reemplaza al anterior y «sin proyecto» lo quita")]
    public async Task Pry06()
    {
        Respuesta(150, Elenco.Autor1);
        var uno = await CrearProyecto("Proyecto uno", "brigada", Elenco.Lider3);
        var dos = await CrearProyecto("Proyecto dos", "brigada", Elenco.Lider3);

        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, uno));
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, uno));   // lo mismo: no cambia nada
        (await Eventos(Elenco.Brigada1, 150, "proyecto_asociado")).Should().HaveCount(1, "asignar el mismo proyecto no genera eventos");

        var reemplazo = await Exito(await AsignarProyecto(Elenco.Brigada1, 150, dos));
        reemplazo.GetProperty("proyecto").GetProperty("id").GetInt64().Should().Be(dos);
        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().EndWith(new[] { "proyecto_desasociado", "proyecto_asociado" });

        var sin = await Exito(await AsignarProyecto(Elenco.Brigada1, 150, null));
        sin.GetProperty("proyecto").ValueKind.Should().Be(JsonValueKind.Null);
        (await Eventos(Elenco.Brigada1, 150, "proyecto_desasociado")).Should().HaveCount(2);
    }

    [Caso("CP-PRY-07", "Con decisión final no se cambia el líder por proyecto, pero un proyecto sin cambio de líder sí se asocia")]
    public async Task Pry07()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // decisión final
        var organizacional = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);
        var brigada = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);

        await Error(await AsignarProyecto(Elenco.Brigada1, 150, organizacional), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider1);
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("proyecto").ValueKind.Should().Be(JsonValueKind.Null, "el intento rechazado no dejó nada a medias");

        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, brigada));
    }

    [Caso("CP-PRY-08", "Inactivar un proyecto no lo desasocia, pero no se puede asociar uno inactivo ni uno inexistente")]
    public async Task Pry08()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor1);
        var proyecto = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));

        (await Cliente(Elenco.Brigada1).DeleteAsync($"/api/proyectos/{proyecto}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("proyecto").GetProperty("id").GetInt64().Should().Be(proyecto);
        await Error(await AsignarProyecto(Elenco.Brigada1, 151, proyecto), HttpStatusCode.UnprocessableEntity, "PROYECTO_INVALIDO");
        await Error(await AsignarProyecto(Elenco.Brigada1, 151, 987654), HttpStatusCode.UnprocessableEntity, "PROYECTO_INVALIDO");
        (await AsignarProyecto(Elenco.Lider1, 150, null)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Caso("CP-PRY-09", "Precedencia del líder en la primera actualización: el del proyecto organizacional gana a la jerarquía, con un solo evento")]
    public async Task Pry09()
    {
        Respuesta(150, Elenco.Autor1);   // por jerarquía sería Lider1
        var proyecto = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);

        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);
        var asignaciones = await Eventos(Elenco.Brigada1, 150, "lider_asignado");
        asignaciones.Should().HaveCount(1, "un solo lider_asignado por operación");
        Datos(asignaciones[0])!.Value.GetProperty("motivo").GetString().Should().Be("proyecto");
    }

    [Caso("CP-PRY-10", "El listado de proyectos cuenta las propuestas de cada uno y lo puede leer cualquier colaborador")]
    public async Task Pry10()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor2);
        var proyecto = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        await Exito(await AsignarProyecto(Elenco.Brigada1, 151, proyecto));

        var lista = await ListaProyectos(Elenco.Colaborador);

        var fila = lista.GetProperty("items").EnumerateArray().Single(p => p.GetProperty("id").GetInt64() == proyecto);
        fila.GetProperty("propuestas").GetInt32().Should().Be(2);
        fila.GetProperty("documentoLider").GetString().Should().Be(Elenco.Lider3);
    }
    private Task<HttpResponseMessage> MoverTipo(string quien, object ids, long idTipo)
        => Cliente(quien).PostAsync("/api/proyectos/mover-tipo", Json(new { ids, idTipoProyecto = idTipo }));

    private async Task<JsonElement> ProyectoPorId(long id)
        => (await ListaProyectos(Elenco.Brigada1, inactivos: true)).GetProperty("items").EnumerateArray().Single(p => p.GetProperty("id").GetInt64() == id);

    [Caso("CP-PRY-11", "Mover proyectos a otro tipo, uno o en bloque: resultado por proyecto, sin tocar el líder (ni exigirlo); solo la brigada")]
    public async Task Pry11()
    {
        var organizacional = await IdTipoProyecto("organizacional");
        var brigada = await IdTipoProyecto("brigada");
        var a = await CrearProyecto("Macro A", "organizacional", Elenco.Lider3);
        var b = await CrearProyecto("Macro B", "organizacional", Elenco.Lider1);
        var inactivo = await CrearProyecto("Macro C", "organizacional", Elenco.Lider1);
        (await Cliente(Elenco.Brigada1).DeleteAsync($"/api/proyectos/{inactivo}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var propio = await CrearProyecto("Taller", "brigada", Elenco.Lider3);

        var respuesta = await Exito(await MoverTipo(Elenco.Brigada1, new long[] { a, b, inactivo, propio, 99999 }, brigada));

        var resultados = respuesta.GetProperty("resultados").EnumerateArray().ToDictionary(r => r.GetProperty("id").GetInt64());
        resultados[a].GetProperty("ok").GetBoolean().Should().BeTrue();
        resultados[b].GetProperty("ok").GetBoolean().Should().BeTrue();
        resultados[inactivo].GetProperty("codigo").GetString().Should().Be("PROYECTO_INACTIVO");
        resultados[propio].GetProperty("codigo").GetString().Should().Be("MISMO_TIPO");
        resultados[99999].GetProperty("codigo").GetString().Should().Be("NOT_FOUND");

        (await ProyectoPorId(a)).GetProperty("tipo").GetString().Should().Be("brigada");
        (await ProyectoPorId(a)).GetProperty("documentoLider").GetString().Should().Be(Elenco.Lider3, "el líder no cambia");
        (await ProyectoPorId(inactivo)).GetProperty("idTipoProyecto").GetInt64().Should().Be(organizacional);

        // Se puede mover un proyecto sin líder (como los de la semilla) y volver a otro tipo.
        EnBase(db => db.Proyecto.Count(p => p.PryIdProyecto == a)).Should().Be(1);
        await Exito(await MoverTipo(Elenco.Brigada1, new[] { a }, organizacional));
        (await ProyectoPorId(a)).GetProperty("tipo").GetString().Should().Be("organizacional");

        await Error(await MoverTipo(Elenco.Brigada1, new[] { a }, 99999), HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        await Error(await MoverTipo(Elenco.Brigada1, Array.Empty<long>(), brigada), HttpStatusCode.BadRequest, "VALIDATION_ERROR");
        (await MoverTipo(Elenco.Colaborador, new[] { a }, brigada)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await MoverTipo(Elenco.Lider3, new[] { a }, brigada)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Caso("CP-PRY-12", "Mover un proyecto no es retroactivo: las propuestas ya asociadas conservan su líder y desde entonces rigen las reglas del tipo nuevo")]
    public async Task Pry12()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor2);
        var brigada = await IdTipoProyecto("brigada");
        var proyecto = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);

        await Exito(await MoverTipo(Elenco.Brigada1, new[] { proyecto }, brigada));

        var ya = await Detalle(Elenco.Brigada1, 150);
        ya.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3, "la propuesta ya asociada conserva su líder");
        ya.GetProperty("proyecto").GetProperty("tipo").GetString().Should().Be("brigada");

        // Con el tipo «brigada» asociar el proyecto ya no cambia el líder (R-PRY-03): la 151 sigue con el jefe de su autor.
        await Exito(await AsignarProyecto(Elenco.Brigada1, 151, proyecto));
        (await Detalle(Elenco.Brigada1, 151)).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider1);

        // Y de vuelta a «organizacional», sí (R-PRY-02).
        await Exito(await MoverTipo(Elenco.Brigada1, new[] { proyecto }, await IdTipoProyecto("organizacional")));
        Respuesta(152, Elenco.Autor3);
        (await Detalle(Elenco.Brigada1, 152)).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider2);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 152, proyecto));
        (await Detalle(Elenco.Brigada1, 152)).GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);

        // Un tipo con proyectos activos sigue sin poder inactivarse: el mensaje manda a moverlos.
        var tipoNuevo = await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/tipos-proyecto", Json(new { label = "Temporal" })));
        var idTemporal = tipoNuevo.GetProperty("id").GetInt64();
        await Exito(await MoverTipo(Elenco.Brigada1, new[] { proyecto }, idTemporal));
        await Error(await Cliente(Elenco.Brigada1).DeleteAsync($"/api/tipos-proyecto/{idTemporal}"), HttpStatusCode.Conflict, "EN_USO");
        await Exito(await MoverTipo(Elenco.Brigada1, new[] { proyecto }, await IdTipoProyecto("organizacional")));
        (await Cliente(Elenco.Brigada1).DeleteAsync($"/api/tipos-proyecto/{idTemporal}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
