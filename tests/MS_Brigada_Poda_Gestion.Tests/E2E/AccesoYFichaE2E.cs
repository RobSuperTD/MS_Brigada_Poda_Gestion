using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-ACC (quién entra a qué) y CP-FIC (la ficha de gestión nace con la primera actualización).</summary>
public class AccesoYFichaE2E : E2EBase
{
    // ================================================================ CP-ACC · acceso y permisos

    [Caso("CP-ACC-01", "La brigada ve todas las respuestas como «Nueva» y un colaborador no entra al backlog")]
    public async Task Acc01()
    {
        Respuesta(100, Elenco.Autor1);
        Respuesta(101, Elenco.Autor3);

        var lista = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas?alcance=backlog"));

        lista.GetProperty("total").GetInt32().Should().Be(2);
        lista.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("estado").GetString()).Should().OnlyContain(e => e == "nueva");
        (await Cliente(Elenco.Colaborador).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(Elenco.Lider1).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Caso("CP-ACC-02", "Un colaborador que no es líder de nada ve «Mis decisiones» vacía y no puede abrir ni decidir")]
    public async Task Acc02()
    {
        Respuesta(100, Elenco.Autor1);

        var mias = await Exito(await Cliente(Elenco.Colaborador).GetAsync("/api/propuestas?alcance=lider"));
        mias.GetProperty("total").GetInt32().Should().Be(0);

        (await Cliente(Elenco.Colaborador).GetAsync("/api/propuestas/100")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        await Error(await DecidirLider(Elenco.Colaborador, 100, "eliminar"), HttpStatusCode.Forbidden, "FORBIDDEN");
        (await DecidirBrigada(Elenco.Colaborador, 100, "eliminar")).StatusCode.Should().Be(HttpStatusCode.Forbidden, "la decisión de brigada exige el permiso 923");
        FichasCreadas().Should().Be(0, "un intento rechazado no crea la ficha");
    }

    [Caso("CP-ACC-03", "El perfil entrega los permisos por código: la brigada tiene 923 y 924; el colaborador solo 924")]
    public async Task Acc03()
    {
        var brigada = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/me"));
        var colaborador = await Exito(await Cliente(Elenco.Colaborador).GetAsync("/api/me"));

        var permisosBrigada = brigada.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()).ToList();
        var permisosColaborador = colaborador.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()).ToList();

        permisosBrigada.Should().Contain(new[] { "GESTIONAR_PROPUESTAS_PODA", "GESTIONAR_PROPUESTAS_PODA_LIDER" });
        permisosColaborador.Should().Contain("GESTIONAR_PROPUESTAS_PODA_LIDER").And.NotContain("GESTIONAR_PROPUESTAS_PODA");
    }

    [Caso("CP-ACC-04", "Lo heredado está apagado: alcances «mio» y «equipo» y la radicación dentro de la app responden 404")]
    public async Task Acc04()
    {
        foreach (var alcance in new[] { "mio", "equipo" })
        {
            await Error(await Cliente(Elenco.Brigada1).GetAsync($"/api/propuestas?alcance={alcance}"), HttpStatusCode.NotFound, "FUNCIONALIDAD_DESHABILITADA");
        }

        var crear = await Cliente(Elenco.Colaborador).PostAsync("/api/propuestas", Json(new { actividadProceso = "x", quePasa = "y" }));
        crear.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // ================================================================ CP-FIC · ficha de gestión perezosa

    [Caso("CP-FIC-01", "Toda respuesta de Forms es una propuesta «Nueva», sin responsable ni proyecto; su id es el de Forms")]
    public async Task Fic01()
    {
        Respuesta(150, Elenco.Autor1, "Simplificar - Optimizar", "Pegar datos a mano");

        var detalle = await Detalle(Elenco.Brigada1, 150);

        detalle.GetProperty("id").GetInt64().Should().Be(150, "el id público es el ID de respuesta de Forms");
        detalle.GetProperty("estado").GetString().Should().Be("nueva");
        detalle.GetProperty("decisionUsuario").GetString().Should().Be("simplificar");
        detalle.GetProperty("responsable").ValueKind.Should().Be(JsonValueKind.Null);
        detalle.GetProperty("proyecto").ValueKind.Should().Be(JsonValueKind.Null);
        detalle.GetProperty("decisionBrigada").ValueKind.Should().Be(JsonValueKind.Null);
        detalle.GetProperty("decisionLider").ValueKind.Should().Be(JsonValueKind.Null);
        detalle.GetProperty("decisionFinal").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Caso("CP-FIC-02", "Consultar nunca crea la ficha ni genera eventos (listado, detalle, línea de tiempo, resumen, filtros)")]
    public async Task Fic02()
    {
        Respuesta(150, Elenco.Autor1);
        var brigada = Cliente(Elenco.Brigada1);

        await Exito(await brigada.GetAsync("/api/propuestas?alcance=backlog"));
        await Exito(await brigada.GetAsync("/api/propuestas/150"));
        await Exito(await brigada.GetAsync("/api/propuestas/150/eventos"));
        await Exito(await brigada.GetAsync("/api/propuestas/resumen?alcance=backlog"));
        await Exito(await brigada.GetAsync("/api/propuestas/opciones-filtro?alcance=backlog"));
        await Exito(await Cliente(Elenco.Lider1).GetAsync("/api/propuestas?alcance=lider"));
        await Exito(await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/150"));

        FichasCreadas().Should().Be(0);
        EnBase(db => db.EventoPropuesta.Count(e => e.EvtOrigen == "sistema")).Should().Be(0);
    }

    [Caso("CP-FIC-03", "Antes de la primera actualización la línea de tiempo está vacía")]
    public async Task Fic03()
    {
        Respuesta(150, Elenco.Autor1);

        (await Eventos(Elenco.Brigada1, 150)).Should().BeEmpty();
    }

    [Caso("CP-FIC-04", "La primera actualización crea la ficha y dispara responsable y líder, en ese orden")]
    public async Task Fic04()
    {
        Respuesta(150, Elenco.Autor1);

        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));

        FichasCreadas().Should().Be(1);
        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().Equal(
            "ingresada_formulario", "responsable_asignado", "lider_asignado", "decision_brigada");

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("responsable").GetProperty("documento").GetString().Should().NotBeNullOrEmpty();
        detalle.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider1);
        detalle.GetProperty("lider").GetProperty("confirmado").GetBoolean().Should().BeTrue("tras guardarse deja de ser «por jerarquía»");

        var ingreso = (await Eventos(Elenco.Brigada1, 150, "ingresada_formulario")).Single();
        ingreso.GetProperty("origen").GetString().Should().Be("sistema");
        Datos(ingreso)!.Value.GetProperty("idRespuestaFormulario").GetInt64().Should().Be(150);
    }

    [Caso("CP-FIC-05", "Si el contenido cambia en el formulario, la siguiente actualización lo registra sin guardar valores")]
    public async Task Fic05()
    {
        var original = Respuesta(150, Elenco.Autor1);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
        (await Eventos(Elenco.Brigada1, 150, "contenido_modificado")).Should().BeEmpty();

        App.Respuestas.Respuestas[150] = original with { Actividad = "Actividad editada en el Excel" };
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "simplificar"));

        var evento = (await Eventos(Elenco.Brigada1, 150, "contenido_modificado")).Single();
        var datos = Datos(evento)!.Value;
        datos.GetProperty("hashAnterior").GetString().Should().NotBeNullOrEmpty();
        datos.GetProperty("hashNuevo").GetString().Should().NotBe(datos.GetProperty("hashAnterior").GetString());
        evento.GetRawText().Should().NotContain("Actividad editada", "solo se guardan los hashes, no el contenido");
    }

    [Caso("CP-FIC-06", "Una respuesta inexistente responde 404 y no crea nada")]
    public async Task Fic06()
    {
        await Error(await DecidirBrigada(Elenco.Brigada1, 99999, "eliminar"), HttpStatusCode.NotFound, "NOT_FOUND");
        (await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/99999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
        FichasCreadas().Should().Be(0);
    }
}
