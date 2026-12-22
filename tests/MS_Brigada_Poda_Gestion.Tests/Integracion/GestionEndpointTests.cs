using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Integracion;

/// <summary>
/// Modo nuevo (funcionalidades apagadas): respuestas controladas, un líder <c>20000001</c> (colaborador, no
/// miembro de la brigada) y un autor <c>20000002</c> cuyo jefe es ese líder.
/// </summary>
public class ApiFactoryGestion : ApiFactorySinFuncionalidades
{
    public RespuestasFalsas Respuestas { get; } = new();
    public MiembrosFalsos Miembros { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Auth:Fake:Usuarios:4:Documento"] = "20000001",
            ["Auth:Fake:Usuarios:4:Nombre"] = "Líder de Prueba",
            ["Auth:Fake:Usuarios:4:Area"] = "PRODUCCION",
            ["Auth:Fake:Usuarios:4:Subarea"] = "PRODUCCION SUPER",
            ["Auth:Fake:Usuarios:4:Rol"] = "COLABORADOR",
            ["Auth:Fake:Usuarios:4:EsMiembroComite"] = "false",
            ["Auth:Fake:Usuarios:4:Colaboradores:0"] = "20000002",
            ["Auth:Fake:Usuarios:5:Documento"] = "20000002",
            ["Auth:Fake:Usuarios:5:Nombre"] = "Autor de Prueba",
            ["Auth:Fake:Usuarios:5:Area"] = "PRODUCCION",
            ["Auth:Fake:Usuarios:5:Subarea"] = "PRODUCCION SUPER",
            ["Auth:Fake:Usuarios:5:Rol"] = "COLABORADOR",
            ["Auth:Fake:Usuarios:5:EsMiembroComite"] = "false",
            ["Auth:Fake:Usuarios:5:DocumentoJefe"] = "20000001",

            // Permisos como los entrega SuperIdentity (solo códigos) y un rol que no decide nada.
            ["Auth:Fake:Usuarios:6:Documento"] = "30000001",
            ["Auth:Fake:Usuarios:6:Nombre"] = "Solo código 923",
            ["Auth:Fake:Usuarios:6:Rol"] = "COLABORADOR",
            ["Auth:Fake:Usuarios:6:Permisos:0"] = "GESTIONAR_PROPUESTAS_PODA",
            ["Auth:Fake:Usuarios:7:Documento"] = "30000002",
            ["Auth:Fake:Usuarios:7:Nombre"] = "Rol de brigada sin permisos",
            ["Auth:Fake:Usuarios:7:Rol"] = "COMITE",
            ["Auth:Fake:Usuarios:7:EsMiembroComite"] = "true",
            ["Auth:Fake:Usuarios:7:Permisos:0"] = "propuesta.crear",
            ["Auth:Fake:Usuarios:8:Documento"] = "30000003",
            ["Auth:Fake:Usuarios:8:Nombre"] = "Solo código 924",
            ["Auth:Fake:Usuarios:8:Rol"] = "COLABORADOR",
            ["Auth:Fake:Usuarios:8:Permisos:0"] = "GESTIONAR_PROPUESTAS_PODA_LIDER",

            // Como llegan en el token real de SuperIdentity: ids numéricos ("permisos":[890,924]) y rol por nombre.
            ["Auth:Fake:Usuarios:9:Documento"] = "30000004",
            ["Auth:Fake:Usuarios:9:Nombre"] = "Colaborador con ids",
            ["Auth:Fake:Usuarios:9:Rol"] = "Colaborador",
            ["Auth:Fake:Usuarios:9:Permisos:0"] = "890",
            ["Auth:Fake:Usuarios:9:Permisos:1"] = "924",
            ["Auth:Fake:Usuarios:10:Documento"] = "30000005",
            ["Auth:Fake:Usuarios:10:Nombre"] = "Brigada con ids",
            ["Auth:Fake:Usuarios:10:Rol"] = "Miembro de brigada",
            ["Auth:Fake:Usuarios:10:Permisos:0"] = "890",
            ["Auth:Fake:Usuarios:10:Permisos:1"] = "923",
            ["Auth:Fake:Usuarios:10:Permisos:2"] = "924",

            // «Líder Sintético 1» de las personas simuladas, jefe de la persona 1000000001: figura en la lista de líderes.
            ["Auth:Fake:Usuarios:11:Documento"] = "1000000101",
            ["Auth:Fake:Usuarios:11:Nombre"] = "Líder Sintético 1",
            ["Auth:Fake:Usuarios:11:Rol"] = "COLABORADOR",
            ["Auth:Fake:Usuarios:11:Colaboradores:0"] = "1000000001"
        }));

        Respuestas.Agregar(500, "20000002", "Eliminar");
        Respuestas.Agregar(501, "20000002", "Simplificar - Optimizar");
        Miembros.Miembros.Add(new BrigadaDePoda.Api.Servicios.Externos.Brigada.MiembroBrigada("700001", "Miembro Uno", "ANALISTA", "AREA", null));
        Miembros.Miembros.Add(new BrigadaDePoda.Api.Servicios.Externos.Brigada.MiembroBrigada("700002", "Miembro Dos", "JEFE", "AREA", null));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IRespuestaFormularioRepository>();
            services.AddSingleton<IRespuestaFormularioRepository>(Respuestas);
            services.RemoveAll<BrigadaDePoda.Api.Servicios.Externos.Brigada.IMiembrosBrigadaService>();
            services.AddSingleton<BrigadaDePoda.Api.Servicios.Externos.Brigada.IMiembrosBrigadaService>(Miembros);
        });
    }
}

internal static class RespuestasFalsasExtensiones
{
    public static void Agregar(this RespuestasFalsas repositorio, long id, string autor, string camino)
        => repositorio.Respuestas[id.ToString()] = GestionHarness.Respuesta(id, autor, camino);
}

public class GestionEndpointTests : IAsyncLifetime
{
    private const string Brigada = "1000000301";
    private const string Lider = "20000001";
    private const string Ajeno = "1000000302";

    private readonly ApiFactoryGestion _factory = new();

    public async Task InitializeAsync()
    {
        await _factory.InitializeAsync();
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Tipos semilla, como los deja la migración (la base en memoria no la ejecuta).
        foreach (var (codigo, etiqueta) in new[] { ("organizacional", "Organizacional"), ("brigada", "Brigada") })
        {
            if (!db.TipoProyecto.Any(t => t.TipTipoProyecto == codigo))
            {
                db.TipoProyecto.Add(new BrigadaDePoda.Api.Domain.Entidades.TipoProyecto
                {
                    TipTipoProyecto = codigo, TipLabel = etiqueta, TipSemilla = true, TipUsuarioCreacion = "migracion"
                });
            }
        }

        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    private HttpClient Cliente(string documento)
    {
        var cliente = _factory.CreateClient();
        cliente.DefaultRequestHeaders.Add("X-Usuario-Fake", documento);
        return cliente;
    }

    private static StringContent Json(object cuerpo)
        => new(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

    private static async Task<JsonElement> Leer(HttpResponseMessage respuesta)
        => await respuesta.Content.ReadFromJsonAsync<JsonElement>();

    [Fact]
    public async Task Backlog_LaBrigadaVeLasRespuestasComoNuevas_ConElLiderDerivado()
    {
        var respuesta = await Cliente(Brigada).GetAsync("/api/propuestas?alcance=backlog");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var cuerpo = await Leer(respuesta);
        cuerpo.GetProperty("total").GetInt32().Should().Be(2);
        var item = cuerpo.GetProperty("items").EnumerateArray().Single(i => i.GetProperty("id").GetString() == "500");
        item.TryGetProperty("sinGestionar", out _).Should().BeFalse("«sin gestionar» no es un estado: el estado por defecto es «nueva»");
        item.GetProperty("estado").GetString().Should().Be("nueva");
        item.GetProperty("autor").GetProperty("documento").GetString().Should().Be("20000002");
        item.GetProperty("lider").GetProperty("documento").GetString().Should().Be(Lider);
        item.GetProperty("lider").GetProperty("confirmado").GetBoolean().Should().BeFalse();
        cuerpo.GetProperty("fuente").GetProperty("desactualizada").GetBoolean().Should().BeFalse();
    }

    [Fact]
    public async Task Backlog_UnColaboradorRecibe403()
    {
        (await Cliente(Ajeno).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AlcanceLider_ElLiderVeSusPropuestas_SinAutorNiResponsable()
    {
        var respuesta = await Cliente(Lider).GetAsync("/api/propuestas?alcance=lider");

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var texto = await respuesta.Content.ReadAsStringAsync();
        var cuerpo = JsonDocument.Parse(texto).RootElement;
        cuerpo.GetProperty("total").GetInt32().Should().Be(2);
        texto.Should().NotContain("20000002", "el autor es anónimo para el líder");
        cuerpo.GetProperty("items")[0].TryGetProperty("autor", out var autor).Should().BeTrue();
        autor.ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task AlcanceLider_UnColaboradorQueNoEsLider_NoVeNada()
    {
        var cuerpo = await Leer(await Cliente(Ajeno).GetAsync("/api/propuestas?alcance=lider"));

        cuerpo.GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task AlcancesHeredados_EquipoYMio_Responden404Deshabilitada()
    {
        foreach (var alcance in new[] { "equipo", "mio" })
        {
            var respuesta = await Cliente(Brigada).GetAsync($"/api/propuestas?alcance={alcance}");

            respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
            (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("FUNCIONALIDAD_DESHABILITADA");
        }
    }

    [Fact]
    public async Task FlujoCompleto_LiderDecide_BrigadaQuedaBloqueada_YLaLineaDeTiempoRespetaLosRoles()
    {
        // El autor sugirió «eliminar»: el líder (derivado) decide «eliminar» → decisión final sin la brigada.
        var decision = await Cliente(Lider).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "eliminar", justificacion = "Justificación de prueba del líder.", cantidadPersonas = 2, horasMes = 4.5 }));
        decision.StatusCode.Should().Be(HttpStatusCode.OK);
        var detalle = await Leer(decision);
        detalle.GetProperty("estado").GetString().Should().Be("en_seguimiento");
        detalle.GetProperty("decisionFinal").GetString().Should().Be("eliminar");
        detalle.GetProperty("lider").GetProperty("confirmado").GetBoolean().Should().BeTrue();
        detalle.GetProperty("autor").ValueKind.Should().Be(JsonValueKind.Null, "la vista del líder no trae al autor");

        var bloqueada = await Cliente(Brigada).PatchAsync("/api/propuestas/500/decision-brigada", Json(new { camino = "simplificar" }));
        bloqueada.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Leer(bloqueada)).GetProperty("error").GetProperty("code").GetString().Should().Be("DECISION_FINAL_EXISTENTE");

        var brigada = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/500/eventos"));
        // Los avisos por Slack (simulados aquí) también quedan en la línea de tiempo de la brigada.
        var tiposBrigada = brigada.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("tipo").GetString())
            .Where(t => t != "notificacion_slack").ToList();
        tiposBrigada.Should().Equal("ingresada_formulario", "lider_asignado", "decision_lider", "decision_final", "seguimiento_programado");

        var lider = await Leer(await Cliente(Lider).GetAsync("/api/propuestas/500/eventos"));
        var tiposLider = lider.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("tipo").GetString()).ToList();
        tiposLider.Should().Equal("ingresada_formulario", "lider_asignado", "decision_lider", "decision_final");
    }

    [Fact]
    public async Task DecisionDelLider_UnoQueNoEsElLider_Recibe403()
    {
        var respuesta = await Cliente(Ajeno).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "eliminar", justificacion = "Justificación de prueba del líder.", cantidadPersonas = 2, horasMes = 4.5 }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("FORBIDDEN");
    }

    [Fact]
    public async Task DecisionDeBrigada_ValidaElCamino()
    {
        var respuesta = await Cliente(Brigada).PatchAsync("/api/propuestas/501/decision-brigada", Json(new { camino = "no_se" }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task Detalle_UnoQueNoEsBrigadaNiLider_Recibe404ConElSobreEstandar()
    {
        var respuesta = await Cliente(Ajeno).GetAsync("/api/propuestas/500");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("NOT_FOUND");
    }

    [Fact]
    public async Task Detalle_DeLaBrigada_TraeElContenidoYElAutor()
    {
        var detalle = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/501"));

        detalle.GetProperty("actividad").GetString().Should().Be("Actividad 501");
        detalle.GetProperty("decisionUsuario").GetString().Should().Be("simplificar");
        detalle.GetProperty("autor").GetProperty("documento").GetString().Should().Be("20000002");
        detalle.GetProperty("horasMes").GetDecimal().Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task Consultar_NuncaCreaLaFicha()
    {
        var cliente = Cliente(Brigada);
        await cliente.GetAsync("/api/propuestas?alcance=backlog");
        await cliente.GetAsync("/api/propuestas/500");
        await cliente.GetAsync("/api/propuestas/500/eventos");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // La semilla de la fábrica deja una fila heredada (sin ID de Forms): no cuenta.
        db.Propuesta.Count(p => p.PreIdRespuestaFormulario != null).Should().Be(0);
        db.EventoPropuesta.Count(e => e.EvtOrigen == "sistema").Should().Be(0);
    }

    [Fact]
    public async Task Bloque_AsignaResponsable_YReportaElResultadoDeCadaPropuesta()
    {
        var respuesta = await Cliente(Brigada).PostAsync(
            "/api/propuestas/bulk/responsable", Json(new { ids = new[] { "500", "501", "999" }, documento = "700002" }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var resultados = (await Leer(respuesta)).GetProperty("resultados").EnumerateArray().ToList();
        resultados.Select(r => r.GetProperty("ok").GetBoolean()).Should().Equal(true, true, false);
        resultados[2].GetProperty("codigo").GetString().Should().Be("NOT_FOUND");

        var detalle = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/501"));
        detalle.GetProperty("responsable").GetProperty("documento").GetString().Should().Be("700002");
    }

    [Fact]
    public async Task UnIdDeTexto_ComoEI114_FuncionaDePuntaAPunta()
    {
        // El histórico trae IDs con prefijo («EI-114», «NO-246»): llave de la ficha, de la ruta y de las acciones en bloque.
        _factory.Respuestas.Respuestas["EI-114"] = GestionHarness.Respuesta("EI-114", "20000002", "Simplificar - Optimizar");
        _factory.Respuestas.Respuestas["NO-246"] = GestionHarness.Respuesta("NO-246", "20000002", "Eliminar");

        var lista = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas?alcance=backlog&busqueda=EI-1"));
        lista.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetString()).Should().Equal("EI-114");

        var detalle = await Cliente(Brigada).GetAsync("/api/propuestas/EI-114");
        detalle.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Leer(detalle)).GetProperty("id").GetString().Should().Be("EI-114");
        (await Cliente(Brigada).GetAsync("/api/propuestas/XX-1")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var decision = await Cliente(Brigada).PatchAsync("/api/propuestas/EI-114/decision-brigada", Json(new { camino = "simplificar" }));
        decision.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Leer(decision)).GetProperty("decisionBrigada").GetString().Should().Be("simplificar");

        var bloque = await Cliente(Brigada).PostAsync(
            "/api/propuestas/bulk/responsable", Json(new { ids = new[] { "EI-114", "NO-246", "ZZ-0" }, documento = "700002" }));
        var resultados = (await Leer(bloque)).GetProperty("resultados").EnumerateArray().ToList();
        resultados.Select(r => r.GetProperty("id").GetString()).Should().Equal("EI-114", "NO-246", "ZZ-0");
        resultados.Select(r => r.GetProperty("ok").GetBoolean()).Should().Equal(true, true, false);

        var seguimiento = await Cliente(Brigada).PostAsync(
            "/api/seguimientos", Json(new { idPropuesta = "EI-114", titulo = "Llamar", fechaProgramada = "2026-12-22T15:00:00Z" }));
        seguimiento.StatusCode.Should().Be(HttpStatusCode.Created);
        (await Leer(seguimiento)).GetProperty("idPropuesta").GetString().Should().Be("EI-114");
        var filtrados = await Leer(await Cliente(Brigada).GetAsync("/api/seguimientos?propuesta=EI-114"));
        filtrados.GetProperty("total").GetInt32().Should().Be(1);
        (await Leer(await Cliente(Brigada).GetAsync("/api/seguimientos?propuesta=NO-246"))).GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Bloque_ConUnaAccionDesconocida_Responde409()
    {
        var respuesta = await Cliente(Brigada).PostAsync("/api/propuestas/bulk/inventada", Json(new { ids = new[] { "500" } }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task ImpactoYCierre_ElFlujoCompletoPorHttp()
    {
        var brigada = Cliente(Brigada);
        await Cliente(Lider).PatchAsync("/api/propuestas/501/decision-lider", Json(new { camino = "simplificar", justificacion = "Justificación de prueba del líder.", cantidadPersonas = 2, horasMes = 4.5 }));
        // Usuario = líder = simplificar → decisión final «en proceso»; la brigada la pasa a seguimiento, registra el impacto y cierra.
        var sinSeguimiento = await brigada.PostAsync("/api/propuestas/501/cerrar", Json(new { }));
        (await Leer(sinSeguimiento)).GetProperty("error").GetProperty("code").GetString().Should().Be("TRANSICION_INVALIDA", "primero se pasa a seguimiento");
        var sugerida = (await Leer(await brigada.GetAsync("/api/propuestas/501"))).GetProperty("fechaSeguimientoSugerida");
        sugerida.ValueKind.Should().Be(JsonValueKind.String, "el modal de «Pasar a seguimiento» propone fecha y hora");
        (await Leer(await Cliente(Lider).GetAsync("/api/propuestas/501"))).GetProperty("fechaSeguimientoSugerida").ValueKind
            .Should().Be(JsonValueKind.Null, "solo la brigada la ve");
        var pasada = await brigada.PostAsync("/api/propuestas/501/pasar-seguimiento", Json(new { }));
        pasada.StatusCode.Should().Be(HttpStatusCode.OK);
        (await Leer(pasada)).GetProperty("estado").GetString().Should().Be("en_seguimiento");

        var sinImpacto = await brigada.PostAsync("/api/propuestas/501/cerrar", Json(new { }));
        sinImpacto.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await Leer(sinImpacto)).GetProperty("error").GetProperty("code").GetString().Should().Be("IMPACTO_REQUERIDO");

        var cierre = await brigada.PostAsync("/api/propuestas/501/cerrar", Json(new { cantidadPersonas = 3, horasMes = 12.5 }));
        cierre.StatusCode.Should().Be(HttpStatusCode.OK);
        var detalle = await Leer(cierre);
        detalle.GetProperty("estado").GetString().Should().Be("cerrada");
        detalle.GetProperty("impacto").GetProperty("personas").GetInt32().Should().Be(3);
    }

    [Fact]
    public async Task SeAutorizaPorPermisos_ElCodigo923Basta_ElNombreDelRolNo()
    {
        const string SoloCodigo923 = "30000001";
        const string RolDeBrigadaSinPermisos = "30000002";

        (await Cliente(SoloCodigo923).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Cliente(SoloCodigo923).GetAsync("/api/miembros-brigada")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await Cliente(RolDeBrigadaSinPermisos).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(RolDeBrigadaSinPermisos).PostAsync("/api/proyectos", Json(new { nombre = "x" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ElPermiso924_HabilitaLaVistaDeLider_YSuAusenciaLaCierra()
    {
        const string Solo924 = "30000003";
        const string SinPermisoDeLider = "30000002";

        (await Cliente(Solo924).GetAsync("/api/propuestas?alcance=lider")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Cliente(Solo924).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await Cliente(SinPermisoDeLider).GetAsync("/api/propuestas?alcance=lider")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(SinPermisoDeLider).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "eliminar", justificacion = "Justificación de prueba del líder.", cantidadPersonas = 2, horasMes = 4.5 })))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(SinPermisoDeLider).GetAsync("/api/propuestas/500")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(SinPermisoDeLider).GetAsync("/api/seguimientos")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ElTokenRealTraeIdsNumericos_924AbreLaVistaDeLider_923LaDeBrigada()
    {
        const string ColaboradorConIds = "30000004"; // permisos [890, 924]
        const string BrigadaConIds = "30000005";     // permisos [890, 923, 924]

        (await Cliente(ColaboradorConIds).GetAsync("/api/propuestas?alcance=lider")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Cliente(ColaboradorConIds).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(ColaboradorConIds).GetAsync("/api/proyectos")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await Cliente(BrigadaConIds).GetAsync("/api/propuestas?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Cliente(BrigadaConIds).PostAsync("/api/propuestas/500/comentarios", Json(new { comentario = "ok" }))).StatusCode.Should().Be(HttpStatusCode.OK);

        var yo = await Leer(await Cliente(ColaboradorConIds).GetAsync("/api/me"));
        var permisos = yo.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()).ToList();
        permisos.Should().Contain("GESTIONAR_PROPUESTAS_PODA_LIDER").And.NotContain("GESTIONAR_PROPUESTAS_PODA");
        yo.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).Should().Equal("Colaborador");

        var brigada = await Leer(await Cliente(BrigadaConIds).GetAsync("/api/me"));
        brigada.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()).Should().Contain("GESTIONAR_PROPUESTAS_PODA");
    }

    [Fact]
    public async Task Me_EntregaLosPermisosPorCodigo_YLosRolesPorNombre()
    {
        var brigada = await Leer(await Cliente(Brigada).GetAsync("/api/me"));
        var permisos = brigada.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()).ToList();
        permisos.Should().Contain(new[] { "GESTIONAR_PROPUESTAS_PODA", "GESTIONAR_PROPUESTAS_PODA_LIDER" });
        brigada.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).Should().Equal("Miembro de brigada");

        var colaborador = await Leer(await Cliente(Lider).GetAsync("/api/me"));
        var suyos = colaborador.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()).ToList();
        suyos.Should().Contain("GESTIONAR_PROPUESTAS_PODA_LIDER").And.NotContain("GESTIONAR_PROPUESTAS_PODA");
        colaborador.GetProperty("roles").EnumerateArray().Select(r => r.GetString()).Should().Equal("Colaborador");

        var solo923 = await Leer(await Cliente("30000001").GetAsync("/api/me"));
        solo923.GetProperty("permisos").EnumerateArray().Select(p => p.GetString()).Should().Contain("GESTIONAR_PROPUESTAS_PODA");
    }

    [Fact]
    public async Task Resumen_LasTarjetasUsanElMismoCorteQueElListado()
    {
        var inicial = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/resumen?alcance=backlog"));
        inicial.GetProperty("total").GetInt32().Should().Be(2);
        inicial.GetProperty("porEstado").GetProperty("nueva").GetInt32().Should().Be(2);
        inicial.GetProperty("horasMesTotal").GetDecimal().Should().BeGreaterThan(0);

        await Cliente(Brigada).PatchAsync("/api/propuestas/500/decision-brigada", Json(new { camino = "eliminar" }));

        var tras = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/resumen?alcance=backlog"));
        tras.GetProperty("porEstado").GetProperty("nueva").GetInt32().Should().Be(1);
        tras.GetProperty("porEstado").GetProperty("en_revision").GetInt32().Should().Be(1);

        var filtrado = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/resumen?alcance=backlog&estado=en_revision"));
        filtrado.GetProperty("total").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Resumen_ElLiderSoloCuentaLasSuyas_YNadieSaltaDeAlcance()
    {
        var lider = await Leer(await Cliente(Lider).GetAsync("/api/propuestas/resumen?alcance=lider"));
        lider.GetProperty("total").GetInt32().Should().Be(2, "el autor de ambas tiene a este líder como jefe");
        lider.GetProperty("pendientesDeLider").GetInt32().Should().Be(2);

        (await Cliente(Lider).GetAsync("/api/propuestas/resumen?alcance=backlog")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Leer(await Cliente(Ajeno).GetAsync("/api/propuestas/resumen?alcance=lider"))).GetProperty("total").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task OpcionesFiltro_ListanLosLideres_SoloParaLaBrigada_YElOrdenPorAutorFunciona()
    {
        var opciones = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/opciones-filtro"));
        opciones.GetProperty("lideres").EnumerateArray().Select(l => l.GetProperty("valor").GetString()).Should().Contain(Lider);

        (await Cliente(Lider).GetAsync("/api/propuestas/opciones-filtro")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(Brigada).GetAsync("/api/propuestas?alcance=backlog&orden=autor&direccion=asc")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Health_ReportaLasFuentes_SinExponerDatosPersonales()
    {
        var cuerpo = await _factory.CreateClient().GetStringAsync("/api/health");
        using var json = JsonDocument.Parse(cuerpo);

        json.RootElement.GetProperty("slack").GetString().Should().Be("mock");
        json.RootElement.GetProperty("snowflake").GetString().Should().Be("mock");
        json.RootElement.GetProperty("slackModoPruebas").ValueKind.Should().BeOneOf(JsonValueKind.True, JsonValueKind.False);
        cuerpo.Should().NotContain("@").And.NotContain("App-Token");
    }

    [Fact]
    public async Task Refrescar_SoloLaBrigada_YReportaLasFichasHuerfanas()
    {
        (await Cliente(Lider).PostAsync("/api/admin/propuestas/refrescar", Json(new { }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Una ficha cuya respuesta ya no está en la fuente queda como huérfana (no se borra).
        await Cliente(Brigada).PostAsync("/api/propuestas/501/comentarios", Json(new { comentario = "x" }));
        _factory.Respuestas.Respuestas.Remove("501");

        var respuesta = await Cliente(Brigada).PostAsync("/api/admin/propuestas/refrescar", Json(new { }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var cuerpo = await Leer(respuesta);
        cuerpo.GetProperty("fichasHuerfanas").GetInt32().Should().Be(1);
        cuerpo.GetProperty("idsHuerfanos")[0].GetString().Should().Be("501");
    }

    private async Task<long> IdTipoAsync(string codigo)
    {
        var tipos = await Leer(await Cliente(Brigada).GetAsync("/api/tipos-proyecto"));
        return tipos.GetProperty("items").EnumerateArray().Single(t => t.GetProperty("codigo").GetString() == codigo).GetProperty("id").GetInt64();
    }

    [Fact]
    public async Task Proyectos_SoloLaBrigadaEscribe_ElCatalogoLoLeeCualquiera()
    {
        var tipo = await IdTipoAsync("organizacional");

        (await Cliente(Lider).GetAsync("/api/proyectos")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Cliente(Lider).PostAsync("/api/proyectos", Json(new { nombre = "X", idTipoProyecto = tipo, documentoLider = "1000000101" })))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await Cliente(Lider).PostAsync("/api/tipos-proyecto", Json(new { label = "Nuevo" }))).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var creado = await Cliente(Brigada).PostAsync("/api/proyectos", Json(new { nombre = "Macro HTTP", idTipoProyecto = tipo, documentoLider = "1000000101" }));
        creado.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await Leer(creado)).GetProperty("id").GetInt64();

        var duplicado = await Cliente(Brigada).PostAsync("/api/proyectos", Json(new { nombre = "macro http", idTipoProyecto = tipo, documentoLider = "1000000101" }));
        duplicado.StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await Cliente(Brigada).DeleteAsync($"/api/proyectos/{id}")).StatusCode.Should().Be(HttpStatusCode.NoContent);
        var activos = await Leer(await Cliente(Brigada).GetAsync("/api/proyectos"));
        activos.GetProperty("items").EnumerateArray().Should().NotContain(p => p.GetProperty("id").GetInt64() == id);
    }

    [Fact]
    public async Task TiposSemilla_NoSePuedenInactivarPorHttp()
    {
        var id = await IdTipoAsync("brigada");

        var respuesta = await Cliente(Brigada).DeleteAsync($"/api/tipos-proyecto/{id}");

        respuesta.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await Leer(respuesta)).GetProperty("error").GetProperty("code").GetString().Should().Be("TIPO_PROYECTO_SEMILLA");
    }

    [Fact]
    public async Task AsociarProyectoOrganizacional_CambiaElLiderEnElDetalle()
    {
        var tipo = await IdTipoAsync("organizacional");
        var proyecto = await Leer(await Cliente(Brigada).PostAsync(
            "/api/proyectos", Json(new { nombre = "Macro líder", idTipoProyecto = tipo, documentoLider = "1000000101" })));
        proyecto.TryGetProperty("id", out var id).Should().BeTrue($"se esperaba un proyecto: {proyecto}");

        var respuesta = await Cliente(Brigada).PutAsync("/api/propuestas/500/proyecto", Json(new { idProyecto = id.GetInt64() }));

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var detalle = await Leer(respuesta);
        detalle.GetProperty("proyecto").GetProperty("id").GetInt64().Should().Be(id.GetInt64());
        detalle.GetProperty("lider").GetProperty("documento").GetString().Should().Be("1000000101");
        (await Cliente(Lider).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "eliminar", justificacion = "Justificación de prueba del líder.", cantidadPersonas = 2, horasMes = 4.5 })))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden, "el líder anterior ya no lo es");
    }

    [Fact]
    public async Task Seguimientos_LaBrigadaProgramaYElLiderNoPuedeSobreUnaPropuesta()
    {
        var nuevo = new { idPropuesta = "500", titulo = "Llamar", fechaProgramada = "2026-12-22T15:00:00Z" };

        (await Cliente(Lider).PostAsync("/api/seguimientos", Json(nuevo))).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        var creado = await Cliente(Brigada).PostAsync("/api/seguimientos", Json(nuevo));
        creado.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await Leer(creado)).GetProperty("id").GetInt64();

        var lista = await Leer(await Cliente(Brigada).GetAsync("/api/seguimientos?propuesta=500&desde=2026-12-01&hasta=2026-12-31"));
        lista.GetProperty("total").GetInt32().Should().Be(1);
        (await Leer(await Cliente(Lider).GetAsync("/api/seguimientos"))).GetProperty("total").GetInt32().Should().Be(0);

        var hecho = await Cliente(Brigada).PatchAsync($"/api/seguimientos/{id}/estado", Json(new { estado = "realizado", resultado = "ok" }));
        (await Leer(hecho)).GetProperty("estado").GetString().Should().Be("realizado");

        var lineaLider = await Leer(await Cliente(Lider).GetAsync("/api/propuestas/500/eventos"));
        lineaLider.GetProperty("items").EnumerateArray().Select(e => e.GetProperty("tipo").GetString())
            .Should().NotContain(t => t!.StartsWith("seguimiento_"));
    }

    [Fact]
    public async Task Comentario_QuedaEnLaLineaDeTiempoDeLaBrigada_NoEnLaDelLider()
    {
        await Cliente(Brigada).PostAsync("/api/propuestas/500/comentarios", Json(new { comentario = "Revisar con calidad." }));
        await Cliente(Lider).PatchAsync("/api/propuestas/500/decision-lider", Json(new { camino = "simplificar", justificacion = "Justificación de prueba del líder.", cantidadPersonas = 2, horasMes = 4.5 }));

        var brigada = await Leer(await Cliente(Brigada).GetAsync("/api/propuestas/500/eventos?tipos=comentario"));
        var lider = await Leer(await Cliente(Lider).GetAsync("/api/propuestas/500/eventos?tipos=comentario"));

        brigada.GetProperty("total").GetInt32().Should().Be(1);
        lider.GetProperty("total").GetInt32().Should().Be(0);
    }
}
