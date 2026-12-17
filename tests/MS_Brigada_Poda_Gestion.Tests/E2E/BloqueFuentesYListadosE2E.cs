using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-BLQ (acciones en bloque), CP-LST (listados, filtros y tarjetas) y CP-FUE (fuentes externas).</summary>
public class BloqueFuentesYListadosE2E : E2EBase
{
    // ================================================================ CP-BLQ

    [Caso("CP-BLQ-01", "Responsable en bloque: cada propuesta reporta su resultado y el responsable recibe un solo mensaje resumen")]
    public async Task Blq01()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor2);

        var cuerpo = await Exito(await EnBloque(Elenco.Brigada1, "responsable", new { ids = new long[] { 150, 151, 999 }, documento = Elenco.Brigada3 }));

        var resultados = cuerpo.GetProperty("resultados").EnumerateArray().ToList();
        resultados.Select(r => r.GetProperty("ok").GetBoolean()).Should().Equal(true, true, false);
        resultados[2].GetProperty("codigo").GetString().Should().Be("NOT_FOUND");
        foreach (var id in new long[] { 150, 151 })
        {
            (await Detalle(Elenco.Brigada1, id)).GetProperty("responsable").GetProperty("documento").GetString().Should().Be(Elenco.Brigada3);
        }

        SlackPara(CorreoBrigada3).Should().HaveCount(1, "un solo mensaje por destinatario");
        SlackPara(CorreoBrigada3)[0].Texto.Should().Contain("2").And.Contain("#150").And.Contain("#151");
    }

    [Caso("CP-BLQ-02", "Proyecto en bloque: reemplaza el proyecto de cada una; uno organizacional con líder cambia el líder de todas")]
    public async Task Blq02()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor2);
        var organizacional = await CrearProyecto("Macro Ahorro", "organizacional", Elenco.Lider3);
        var brigada = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);
        await Exito(await EnBloque(Elenco.Brigada1, "proyecto", new { ids = new long[] { 150, 151 }, idProyecto = brigada }));
        Slack.Limpiar();

        var cuerpo = await Exito(await EnBloque(Elenco.Brigada1, "proyecto", new { ids = new long[] { 150, 151 }, idProyecto = organizacional }));

        cuerpo.GetProperty("resultados").EnumerateArray().Should().OnlyContain(r => r.GetProperty("ok").GetBoolean());
        foreach (var id in new long[] { 150, 151 })
        {
            var detalle = await Detalle(Elenco.Brigada1, id);
            detalle.GetProperty("proyecto").GetProperty("id").GetInt64().Should().Be(organizacional, "reemplaza el anterior");
            detalle.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Elenco.Lider3);
        }

        SlackPara(CorreoLider3).Should().HaveCount(1);
        SlackPara(CorreoLider3)[0].Texto.Should().Contain("2").And.Contain("#150").And.Contain("#151");
        var invalido = await Exito(await EnBloque(Elenco.Brigada1, "proyecto", new { ids = new long[] { 150 }, idProyecto = 987654 }));
        invalido.GetProperty("resultados")[0].GetProperty("codigo").GetString().Should().Be("PROYECTO_INVALIDO");
    }

    [Caso("CP-BLQ-03", "Decisión de brigada en bloque: las que ya tienen decisión final fallan solas, las demás se aplican")]
    public async Task Blq03()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        Respuesta(151, Elenco.Autor1, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // la 150 ya tiene decisión final

        var cuerpo = await Exito(await EnBloque(Elenco.Brigada1, "decision-brigada", new { ids = new long[] { 150, 151 }, camino = "simplificar" }));

        var resultados = cuerpo.GetProperty("resultados").EnumerateArray().ToList();
        resultados[0].GetProperty("ok").GetBoolean().Should().BeFalse();
        resultados[0].GetProperty("codigo").GetString().Should().Be("DECISION_FINAL_EXISTENTE");
        resultados[1].GetProperty("ok").GetBoolean().Should().BeTrue();
        (await Detalle(Elenco.Brigada1, 151)).GetProperty("decisionBrigada").GetString().Should().Be("simplificar");
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("decisionFinal").GetString().Should().Be("eliminar");
    }

    [Caso("CP-BLQ-04", "Las acciones en bloque son solo de la brigada y validan la acción y los datos")]
    public async Task Blq04()
    {
        Respuesta(150, Elenco.Autor1);

        (await EnBloque(Elenco.Lider1, "responsable", new { ids = new long[] { 150 }, documento = Elenco.Brigada1 })).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await EnBloque(Elenco.Brigada1, "inventada", new { ids = new long[] { 150 } })).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await EnBloque(Elenco.Brigada1, "responsable", new { ids = new long[] { } })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var invalido = await Exito(await EnBloque(Elenco.Brigada1, "decision-brigada", new { ids = new long[] { 150 }, camino = "no_se" }));
        invalido.GetProperty("resultados")[0].GetProperty("ok").GetBoolean().Should().BeFalse();
        FichasCreadas().Should().Be(0);
    }

    [Caso("CP-BLQ-05", "Una operación en bloque crea las fichas que falten y los eventos de cada propuesta comparten operación")]
    public async Task Blq05()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor2);

        await Exito(await EnBloque(Elenco.Brigada1, "responsable", new { ids = new long[] { 150, 151 }, documento = Elenco.Brigada3 }));

        FichasCreadas().Should().Be(2);
        foreach (var id in new long[] { 150, 151 })
        {
            (await TiposDeEventos(Elenco.Brigada1, id)).Should().BeEquivalentTo(new[] { "ingresada_formulario", "responsable_asignado", "lider_asignado" });
            var operaciones = EnBase(db => db.EventoPropuesta
                .Where(e => e.EvtPrePropuesta!.PreIdRespuestaFormulario == id && e.EvtTieTipoEvento!.TieTipoEvento != "notificacion_slack")
                .Select(e => e.EvtIdOperacion).Distinct().ToList());
            operaciones.Should().HaveCount(1, $"los eventos de la propuesta {id} salen de una sola operación");
        }
    }

    // ================================================================ CP-LST

    [Caso("CP-LST-01", "El backlog filtra por estado, decisiones, líder, responsable y proyecto, y los filtros se combinan")]
    public async Task Lst01()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");               // en seguimiento, final eliminar, líder 1
        Respuesta(151, Elenco.Autor1, "Simplificar - Optimizar");   // en revisión, líder 1
        Respuesta(152, Elenco.Autor3, "Eliminar");               // nueva (sin tocar), líder 2
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));
        await Exito(await DecidirBrigada(Elenco.Brigada2, 151, "eliminar"));
        var proyecto = await CrearProyecto("Taller semanal", "brigada", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 151, proyecto));
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada1));   // el responsable solo se asigna de forma explícita
        await Exito(await AsignarResponsable(Elenco.Brigada1, 151, Elenco.Brigada2));

        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&estado=nueva")).Should().BeEquivalentTo(new[] { 152L });
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&estado=en_revision&estado=en_seguimiento")).Should().BeEquivalentTo(new[] { 150L, 151L });
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&estado=en_proceso")).Should().BeEmpty();
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&decisionFinal=eliminar")).Should().BeEquivalentTo(new[] { 150L });
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&decisionBrigada=eliminar")).Should().BeEquivalentTo(new[] { 151L });
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&decisionLider=eliminar")).Should().BeEquivalentTo(new[] { 150L });
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&decisionUsuario=simplificar")).Should().BeEquivalentTo(new[] { 151L });
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&lider={Elenco.Lider2}")).Should().BeEquivalentTo(new[] { 152L }, "el filtro incluye al líder derivado");
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&responsable={Elenco.Brigada1}")).Should().BeEquivalentTo(new[] { 150L }, "el balanceo dio la 151 a quien tenía menos activas");
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&responsable={Elenco.Brigada2}")).Should().BeEquivalentTo(new[] { 151L });
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&proyecto={proyecto}")).Should().BeEquivalentTo(new[] { 151L });
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&estado=en_revision&lider={Elenco.Lider1}&proyecto={proyecto}")).Should().BeEquivalentTo(new[] { 151L });
        Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&estado=nueva&lider={Elenco.Lider1}")).Should().BeEmpty();
    }

    [Caso("CP-LST-02", "Búsqueda por texto o ID de Forms, orden y paginación")]
    public async Task Lst02()
    {
        for (var i = 0; i < 5; i++)
        {
            Respuesta(200 + i, Elenco.Autor1, "Eliminar", i == 3 ? "Conciliar inventario" : $"Tarea rutinaria {i}");
        }

        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&busqueda=inventario")).Should().BeEquivalentTo(new[] { 203L });
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&busqueda=202")).Should().Contain(202);

        var primera = await Lista(Elenco.Brigada1, "alcance=backlog&page=1&pageSize=2");
        var segunda = await Lista(Elenco.Brigada1, "alcance=backlog&page=2&pageSize=2");
        primera.GetProperty("total").GetInt32().Should().Be(5);
        Ids(primera).Should().HaveCount(2);
        Ids(segunda).Should().HaveCount(2).And.NotIntersectWith(Ids(primera));
    }

    [Caso("CP-LST-05", "La búsqueda es «contiene», sin distinguir mayúsculas ni tildes, por ID, actividad, proyecto y —solo la brigada— autor, líder y responsable")]
    public async Task Lst05()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar", "Conciliación de Inventario");
        Respuesta(151, Elenco.Autor3, "Eliminar", "Otra tarea");
        var proyecto = await CrearProyecto("Taller Semanal", "brigada", Elenco.Lider3);
        await Exito(await AsignarProyecto(Elenco.Brigada1, 150, proyecto));
        await Exito(await AsignarResponsable(Elenco.Brigada1, 150, Elenco.Brigada2));

        async Task<IReadOnlyList<long>> Busca(string texto)
            => Ids(await Lista(Elenco.Brigada1, $"alcance=backlog&busqueda={Uri.EscapeDataString(texto)}"));

        (await Busca("CONCILIACION")).Should().Equal(150L);              // sin mayúsculas ni tildes
        (await Busca("inventar")).Should().Equal(150L);                  // contiene, no solo empieza por
        (await Busca("15")).Should().BeEquivalentTo(new[] { 150L, 151L }); // ID: contiene
        (await Busca("1 50")).Should().BeEmpty();
        (await Busca("reservada")).Should().Equal(150L);                 // autor (A1: «Autora Reservada Uno»)
        (await Busca("reservado 9000003")).Should().Equal(151L);         // autor (A3)
        (await Busca("lider uno")).Should().Equal(150L);                 // líder derivado de la 150
        (await Busca("LIDER DOS")).Should().Equal(151L);                 // líder derivado de la 151
        (await Busca("brigada dos")).Should().Equal(150L);               // responsable
        (await Busca("taller")).Should().Equal(150L);                    // proyecto
        (await Busca("zzz")).Should().BeEmpty();
    }

    [Caso("CP-LST-03", "Las tarjetas (resumen) cuentan el mismo conjunto que el listado, también con filtros y para el líder")]
    public async Task Lst03()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        Respuesta(151, Elenco.Autor1, "Simplificar - Optimizar");
        Respuesta(152, Elenco.Autor3, "Eliminar");
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));
        await Exito(await DecidirBrigada(Elenco.Brigada2, 151, "eliminar"));

        var resumen = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/resumen?alcance=backlog"));
        resumen.GetProperty("total").GetInt32().Should().Be(3);
        var porEstado = resumen.GetProperty("porEstado");
        porEstado.GetProperty("nueva").GetInt32().Should().Be(1);
        porEstado.GetProperty("en_revision").GetInt32().Should().Be(1);
        porEstado.GetProperty("en_proceso").GetInt32().Should().Be(0);
        porEstado.GetProperty("en_seguimiento").GetInt32().Should().Be(1);
        porEstado.GetProperty("cerrada").GetInt32().Should().Be(0);
        porEstado.EnumerateObject().Select(e => e.Name).Should().Equal("nueva", "en_revision", "en_proceso", "en_seguimiento", "cerrada");

        var filtrado = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/resumen?alcance=backlog&estado=en_seguimiento"));
        filtrado.GetProperty("total").GetInt32().Should().Be(1);

        var delLider = await Exito(await Cliente(Elenco.Lider1).GetAsync("/api/propuestas/resumen?alcance=lider"));
        delLider.GetProperty("total").GetInt32().Should().Be(2, "el líder solo cuenta las suyas");
        (await Cliente(Elenco.Colaborador).GetAsync("/api/propuestas/resumen?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Caso("CP-LST-04", "Las opciones de filtro de líder las lee solo la brigada; el líder no ordena ni filtra por autor")]
    public async Task Lst04()
    {
        Respuesta(150, Elenco.Autor1);
        Respuesta(151, Elenco.Autor3);

        var opciones = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas/opciones-filtro?alcance=backlog"));
        opciones.GetRawText().Should().Contain(Elenco.Lider1).And.Contain(Elenco.Lider2);
        (await Cliente(Elenco.Colaborador).GetAsync("/api/propuestas/opciones-filtro?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Ordenar o filtrar «por autor» como líder no revela nada: el orden por autor no existe para él.
        var ordenada = await Exito(await Cliente(Elenco.Lider1).GetAsync("/api/propuestas?alcance=lider&orden=autor&direccion=asc"));
        ordenada.GetRawText().Should().NotContain(Elenco.Autor1).And.NotContain(Elenco.NombreAutor1);
        Ids(await Lista(Elenco.Lider1, $"alcance=lider&busqueda={Elenco.NombreAutor1}")).Should().BeEmpty("el líder no puede buscar por el nombre del autor");
    }

    // ================================================================ CP-FUE

    [Caso("CP-FUE-01", "Sin acceso al formulario y sin caché, las listas y las actualizaciones responden 503 y no cambian nada")]
    public async Task Fue01()
    {
        Respuesta(150, Elenco.Autor1);
        App.Fuente.Caida = true;

        await Error(await Cliente(Elenco.Brigada1).GetAsync("/api/propuestas?alcance=backlog"), HttpStatusCode.ServiceUnavailable, "FUENTE_NO_DISPONIBLE");
        await Error(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"), HttpStatusCode.ServiceUnavailable, "FUENTE_NO_DISPONIBLE");
        FichasCreadas().Should().Be(0);

        App.Fuente.Caida = false;
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));   // se recupera sola
    }

    [Caso("CP-FUE-02", "Con el último corte vencido se sigue trabajando y las listas avisan que están desactualizadas")]
    public async Task Fue02()
    {
        Respuesta(150, Elenco.Autor1);
        App.Fuente.Desactualizada = true;

        var lista = await Lista(Elenco.Brigada1, "alcance=backlog");

        lista.GetProperty("fuente").GetProperty("desactualizada").GetBoolean().Should().BeTrue();
        Ids(lista).Should().Contain(150);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
    }

    [Caso("CP-FUE-03", "Si no se puede leer la base de personas, la operación sigue y el aviso queda como fallido")]
    public async Task Fue03()
    {
        Respuesta(150, Elenco.Autor1, "Eliminar");
        App.Personas.Falla = true;

        var respuesta = await DecidirBrigada(Elenco.Brigada2, 150, "eliminar");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        Slack.Mensajes.Should().BeEmpty();
        var avisos = (await Eventos(Elenco.Brigada1, 150, "notificacion_slack")).Select(e => Datos(e)!.Value).ToList();
        avisos.Should().NotBeEmpty();
        avisos.Should().OnlyContain(d => d.GetProperty("estado").GetString() == "fallida");
        avisos.Select(d => d.GetProperty("error").GetString()).Should().OnlyContain(e => e == "FUENTE_CORREO_NO_DISPONIBLE");
    }

    [Caso("CP-FUE-04", "Refrescar la fuente es solo de la brigada")]
    public async Task Fue04()
    {
        (await Cliente(Elenco.Colaborador).PostAsync("/api/admin/propuestas/refrescar", Json(new { }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(Elenco.Lider1).PostAsync("/api/admin/propuestas/refrescar", Json(new { }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await Exito(await Cliente(Elenco.Brigada1).PostAsync("/api/admin/propuestas/refrescar", Json(new { })))).ValueKind.Should().NotBe(JsonValueKind.Undefined);
        App.Fuente.RefrescosPedidos.Should().Be(1);
    }
}
