using System.Net;
using System.Text.Json;
using BrigadaDePoda.Api.Data;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>CP-DEC: las tres decisiones, la decisión final automática, la confirmación y los bloqueos (R-DEC-01 a R-DEC-09).</summary>
public class DecisionesE2E : E2EBase
{
    // Lo que sugirió el autor, tal como lo escribe el formulario.
    private const string Eliminar = "Eliminar";
    private const string Simplificar = "Simplificar - Optimizar";
    private const string Aclarar = "Aclarar procedimiento";
    private const string NoSe = "No sé";

    /// <summary>
    /// Las 26 filas de la tabla de decisión (§2.3.1). Usuario = lo que sugirió el autor; brigada y líder = lo que cada uno
    /// registra (<c>null</c> = no ha decidido). La brigada decide primero y luego el líder: es el orden que hace
    /// alcanzables todas las filas.
    /// </summary>
    public static IEnumerable<object?[]> TablaDeDecision() => new[]
    {
        //     caso  usuario     brigada                 líder                   estado        final         pendiente
        new object?[] { 1, Eliminar,   null,                   null,                   "nueva",       null,         false },
        new object?[] { 2, Eliminar,   null,                   "eliminar",             "en_seguimiento",  "eliminar",   false },
        new object?[] { 3, Eliminar,   null,                   "simplificar",          "en_revision", null,         false },
        new object?[] { 4, Aclarar,    null,                   "aclarar_procedimiento","en_revision", null,         false },
        new object?[] { 5, Eliminar,   null,                   "aclarar_procedimiento","en_revision", null,         false },
        new object?[] { 6, Eliminar,   null,                   "mantener",             "en_revision", null,         false },
        new object?[] { 7, Eliminar,   "eliminar",             null,                   "en_revision", null,         false },
        new object?[] { 8, Eliminar,   "eliminar",             "eliminar",             "en_seguimiento",  "eliminar",   false },
        new object?[] { 9, NoSe,       "eliminar",             "eliminar",             "en_seguimiento",  "eliminar",   false },
        new object?[] { 10, Simplificar,"eliminar",            "simplificar",          "en_proceso",  "simplificar",false },
        new object?[] { 11, Simplificar,"simplificar",         "eliminar",             "en_revision", null,         false },
        new object?[] { 12, Aclarar,   "eliminar",             "aclarar_procedimiento","en_revision", null,         false },
        new object?[] { 13, Eliminar,  "simplificar",          "aclarar_procedimiento","en_revision", null,         false },
        new object?[] { 14, Eliminar,  "eliminar",             "mantener",             "en_revision", null,         false },
        new object?[] { 15, Eliminar,  "aclarar_procedimiento",null,                   "en_proceso",  null,         true  },
        new object?[] { 16, Eliminar,  "aclarar_procedimiento","eliminar",             "en_proceso",  null,         true  },
        new object?[] { 17, Eliminar,  "aclarar_procedimiento","simplificar",          "en_proceso",  null,         true  },
        new object?[] { 18, Aclarar,   "aclarar_procedimiento","aclarar_procedimiento","en_proceso",  null,         true  },
        new object?[] { 19, Eliminar,  "aclarar_procedimiento","aclarar_procedimiento","en_proceso",  null,         true  },
        new object?[] { 20, Eliminar,  "aclarar_procedimiento","mantener",             "en_proceso",  null,         true  },
        new object?[] { 21, Eliminar,  "mantener",             null,                   "en_revision", null,         false },
        new object?[] { 22, Eliminar,  "mantener",             "eliminar",             "en_seguimiento",  "eliminar",   false },
        new object?[] { 23, Eliminar,  "mantener",             "simplificar",          "en_revision", null,         false },
        new object?[] { 24, Aclarar,   "mantener",             "aclarar_procedimiento","en_revision", null,         false },
        new object?[] { 25, Eliminar,  "mantener",             "aclarar_procedimiento","en_revision", null,         false },
        new object?[] { 26, Eliminar,  "mantener",             "mantener",             "en_seguimiento",     "mantener",   false }
    };

    [CasoTeoria("CP-DEC-01", "Tabla de decisión: cada combinación de usuario, brigada y líder da el estado y la decisión final esperados")]
    [MemberData(nameof(TablaDeDecision))]
    public async Task Dec01(int fila, string usuario, string? brigada, string? lider, string estado, string? final, bool pendiente)
    {
        Respuesta(150, Elenco.Autor1, usuario);

        if (brigada is not null)
        {
            await Exito(await DecidirBrigada(Elenco.Brigada1, 150, brigada));
        }

        if (lider is not null)
        {
            await Exito(await DecidirLider(Elenco.Lider1, 150, lider));
        }

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("estado").GetString().Should().Be(estado, $"fila {fila} de la tabla");
        Texto(detalle, "decisionFinal").Should().Be(final, $"fila {fila} de la tabla");
        detalle.GetProperty("confirmacionPendiente").GetBoolean().Should().Be(pendiente, $"fila {fila} de la tabla");
    }

    private static string? Texto(JsonElement e, string campo)
        => e.GetProperty(campo).ValueKind == JsonValueKind.Null ? null : e.GetProperty(campo).GetString();

    [Caso("CP-DEC-02", "La primera decisión de brigada o de líder pasa la propuesta de «Nueva» a «En revisión»")]
    public async Task Dec02()
    {
        Respuesta(150, Elenco.Autor1, Simplificar);
        Respuesta(151, Elenco.Autor1, Simplificar);

        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
        await Exito(await DecidirLider(Elenco.Lider1, 151, "eliminar"));

        (await Detalle(Elenco.Brigada1, 150)).GetProperty("estado").GetString().Should().Be("en_revision");
        (await Detalle(Elenco.Brigada1, 151)).GetProperty("estado").GetString().Should().Be("en_revision");
        var evento = (await Eventos(Elenco.Brigada1, 150, "decision_brigada")).Single();
        evento.GetProperty("estadoAnterior").GetString().Should().Be("nueva");
        evento.GetProperty("estadoResultante").GetString().Should().Be("en_revision");
    }

    [Caso("CP-DEC-03", "Mientras no hay decisión final, brigada y líder pueden cambiar su decisión y queda el historial")]
    public async Task Dec03()
    {
        Respuesta(150, Elenco.Autor1, Simplificar);

        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));
        await Exito(await DecidirBrigada(Elenco.Brigada2, 150, "simplificar"));   // otro miembro, otro valor
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));
        await Exito(await DecidirLider(Elenco.Lider1, 150, "mantener"));

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("decisionBrigada").GetString().Should().Be("simplificar");
        detalle.GetProperty("decisionLider").GetString().Should().Be("mantener");
        detalle.GetProperty("estado").GetString().Should().Be("en_revision");

        var cambios = await Eventos(Elenco.Brigada1, 150, "decision_brigada");
        cambios.Should().HaveCount(2);
        Datos(cambios[1])!.Value.GetProperty("anterior").GetString().Should().Be("eliminar");
        Datos(cambios[1])!.Value.GetProperty("nueva").GetString().Should().Be("simplificar");
    }

    [Caso("CP-DEC-04", "Con decisión final, la decisión de brigada y la del líder quedan bloqueadas")]
    public async Task Dec04()
    {
        Respuesta(150, Elenco.Autor1, Eliminar);
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));   // usuario = líder → final

        await Error(await DecidirBrigada(Elenco.Brigada1, 150, "simplificar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
        await Error(await DecidirLider(Elenco.Lider1, 150, "simplificar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("decisionFinal").GetString().Should().Be("eliminar");
        detalle.GetProperty("decisionBrigada").ValueKind.Should().Be(JsonValueKind.Null, "la decisión bloqueada no quedó registrada");
    }

    [Caso("CP-DEC-05", "Solo valen eliminar, simplificar, aclarar procedimiento y mantener («automatizar» ya no existe)")]
    public async Task Dec05()
    {
        Respuesta(150, Elenco.Autor1);

        foreach (var invalido in new[] { "no_se", "automatizar", "inventada", "" })
        {
            (await DecidirBrigada(Elenco.Brigada1, 150, invalido)).StatusCode.Should().Be(HttpStatusCode.BadRequest, $"«{invalido}» no es válida");
            (await DecidirLider(Elenco.Lider1, 150, invalido)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        FichasCreadas().Should().Be(0, "una decisión inválida no crea la ficha");
    }

    [Caso("CP-DEC-06", "Aclarar procedimiento: queda pendiente; otro miembro de la brigada confirma y esa es la decisión final")]
    public async Task Dec06()
    {
        Respuesta(150, Elenco.Autor1, Eliminar);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "aclarar_procedimiento"));

        // Quien pidió aclarar no puede confirmar; la propuesta sigue pendiente.
        await Error(await Confirmar(Elenco.Brigada1, 150, "simplificar"), HttpStatusCode.Forbidden, "CONFIRMACION_MISMO_DECISOR");
        // La confirmación exige a un miembro de la brigada.
        (await Confirmar(Elenco.Lider1, 150, "simplificar")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var confirmada = await Exito(await Confirmar(Elenco.Brigada2, 150, "simplificar"));

        confirmada.GetProperty("decisionFinal").GetString().Should().Be("simplificar");
        confirmada.GetProperty("estado").GetString().Should().Be("en_proceso");
        confirmada.GetProperty("confirmacionPendiente").GetBoolean().Should().BeFalse();
        var evento = (await Eventos(Elenco.Brigada1, 150, "confirmacion_final")).Single();
        Datos(evento)!.Value.GetProperty("decisionFinal").GetString().Should().Be("simplificar");
        Datos(evento)!.Value.GetProperty("documentoQuienAclaro").GetString().Should().Be(Elenco.Brigada1);

        // Ya hay decisión final: nadie puede volver a confirmar ni a decidir.
        await Error(await Confirmar(Elenco.Brigada3, 150, "eliminar"), HttpStatusCode.Conflict, "CONFIRMACION_NO_PENDIENTE");
        await Error(await DecidirBrigada(Elenco.Brigada3, 150, "eliminar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
        await Error(await DecidirLider(Elenco.Lider1, 150, "eliminar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");
    }

    [Caso("CP-DEC-07", "Mientras la confirmación está pendiente, brigada y líder ya no pueden cambiar su decisión")]
    public async Task Dec07()
    {
        Respuesta(150, Elenco.Autor1, Eliminar);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "aclarar_procedimiento"));

        await Error(await DecidirBrigada(Elenco.Brigada2, 150, "eliminar"), HttpStatusCode.Conflict, "DECISION_FINAL_EXISTENTE");

        // El líder todavía puede dejar su decisión (solo cuenta para la concordancia, no hay decisión final).
        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));
        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("decisionFinal").ValueKind.Should().Be(JsonValueKind.Null, "la brigada pidió aclarar: la final la fija la confirmación");
        detalle.GetProperty("confirmacionPendiente").GetBoolean().Should().BeTrue();
    }

    [Caso("CP-DEC-08", "Confirmar «mantener» pasa la propuesta a «En seguimiento» (ya no cierra sola)")]
    public async Task Dec08()
    {
        Respuesta(150, Elenco.Autor1, Eliminar);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "aclarar_procedimiento"));

        var enSeguimiento = await Exito(await Confirmar(Elenco.Brigada2, 150, "mantener"));

        enSeguimiento.GetProperty("estado").GetString().Should().Be("en_seguimiento");
        enSeguimiento.GetProperty("decisionFinal").GetString().Should().Be("mantener");
        (await TiposDeEventos(Elenco.Brigada1, 150)).Should().EndWith(new[] { "confirmacion_final", "seguimiento_programado" });
    }

    [Caso("CP-DEC-09", "No se confirma sin una confirmación pendiente, con un valor inválido ni sin líder")]
    public async Task Dec09()
    {
        Respuesta(150, Elenco.Autor1, Eliminar);
        Respuesta(151, Elenco.AutorSinJefe, Eliminar);

        await Error(await Confirmar(Elenco.Brigada2, 150, "eliminar"), HttpStatusCode.Conflict, "CONFIRMACION_NO_PENDIENTE");

        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "aclarar_procedimiento"));
        (await Confirmar(Elenco.Brigada2, 150, "aclarar_procedimiento")).StatusCode.Should().Be(HttpStatusCode.BadRequest, "confirmar exige eliminar, simplificar o mantener");

        await Exito(await DecidirBrigada(Elenco.Brigada1, 151, "aclarar_procedimiento"));
        await Error(await Confirmar(Elenco.Brigada2, 151, "eliminar"), HttpStatusCode.UnprocessableEntity, "LIDER_REQUERIDO");
    }

    [Caso("CP-DEC-10", "El evento de decisión final dice qué regla y qué concordancia la produjeron")]
    public async Task Dec10()
    {
        Respuesta(150, Elenco.Autor1, Eliminar);   // usuario = líder
        Respuesta(151, Elenco.Autor1, Simplificar);   // brigada = líder

        await Exito(await DecidirLider(Elenco.Lider1, 150, "eliminar"));
        await Exito(await DecidirBrigada(Elenco.Brigada1, 151, "eliminar"));
        await Exito(await DecidirLider(Elenco.Lider1, 151, "eliminar"));

        var porUsuario = Datos((await Eventos(Elenco.Brigada1, 150, "decision_final")).Single())!.Value;
        porUsuario.GetProperty("decisionFinal").GetString().Should().Be("eliminar");
        porUsuario.GetProperty("concordancia").GetString().Should().Be("usuario+lider");

        var porBrigada = Datos((await Eventos(Elenco.Brigada1, 151, "decision_final")).Single())!.Value;
        porBrigada.GetProperty("concordancia").GetString().Should().Be("brigada+lider");
        porBrigada.GetProperty("brigada").GetString().Should().Be("eliminar");
        porBrigada.GetProperty("lider").GetString().Should().Be("eliminar");
        porBrigada.GetProperty("usuario").GetString().Should().Be("simplificar");
    }

    [Caso("CP-DEC-12", "Una decisión guardada como «automatizar» antes de la tanda 4 se lee, se filtra y se agrupa como «simplificar»")]
    public async Task Dec12()
    {
        Respuesta(150, Elenco.Autor1, NoSe);
        await Exito(await DecidirBrigada(Elenco.Brigada1, 150, "eliminar"));

        // Dato anterior: la decisión de la brigada quedó guardada como «automatizar».
        using (var scope = App.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var camino = await db.Camino.FirstOrDefaultAsync(c => c.CamCamino == "automatizar" && c.CamTipoCamino == "decidido");
            if (camino is null)
            {
                camino = new BrigadaDePoda.Api.Domain.Entidades.Camino { CamCamino = "automatizar", CamLabel = "Automatizar", CamTipoCamino = "decidido", CamUsuarioCreacion = "migracion" };
                db.Camino.Add(camino);
            }

            (await db.Propuesta.SingleAsync(p => p.PreIdRespuestaFormulario == 150)).PreCamCaminoBrigada = camino;
            await db.SaveChangesAsync();
        }

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("decisionBrigada").GetString().Should().Be("simplificar");
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&decisionBrigada=simplificar")).Should().Equal(150);
        Ids(await Lista(Elenco.Brigada1, "alcance=backlog&decisionBrigada=automatizar")).Should().BeEmpty("ya no existe como valor");

        // Con el líder en «simplificar» concuerdan: decisión final «simplificar» y ya no exige nada especial.
        await Exito(await DecidirLider(Elenco.Lider1, 150, "simplificar"));
        (await Detalle(Elenco.Brigada1, 150)).GetProperty("decisionFinal").GetString().Should().Be("simplificar");
    }

    [Caso("CP-DEC-11", "La decisión del usuario viene solo del formulario: ni la clasificación ni nada la cambia")]
    public async Task Dec11()
    {
        Respuesta(150, Elenco.Autor1, Simplificar);

        var clasificar = await Cliente(Elenco.Brigada1).PatchAsync(
            "/api/propuestas/150/clasificacion", Json(new { analisisInformacion = "Se revisó con el área.", caminoDecididoId = 999 }));
        clasificar.StatusCode.Should().NotBe(HttpStatusCode.InternalServerError);

        var detalle = await Detalle(Elenco.Brigada1, 150);
        detalle.GetProperty("decisionUsuario").GetString().Should().Be("simplificar");
        detalle.GetProperty("decisionFinal").ValueKind.Should().Be(JsonValueKind.Null);
        detalle.GetProperty("estado").GetString().Should().NotBe("cerrada");
    }
}
