using System.Net;
using System.Text.Json;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using BrigadaDePoda.Api.Servicios.Gestion;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

internal sealed class SlackFalso : ISlackNotifier
{
    public List<(string Correo, string Mensaje)> Enviados { get; } = new();
    public ResultadoEnvioSlack Resultado { get; set; } = new(true);
    public bool EsReal => true;

    public Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default)
    {
        lock (Enviados)
        {
            Enviados.Add((correo, mensaje));
        }

        return Task.FromResult(Resultado);
    }
}

/// <summary>Avisos por Slack (tanda 3 §2.8 y §3.9): destinatarios, anonimato, correo, agrupación y resiliencia.</summary>
public class SlackNotificacionesTests : IDisposable
{
    private const string CorreoAutor = "autor@ejemplo.invalid";

    private readonly GestionHarness _h = new();
    private readonly SlackFalso _slack = new();

    public SlackNotificacionesTests()
    {
        _h.FuentePersonas.Personas.Add(new PersonaActivaFuente("900001", "Autor Sintético", "ANALISTA", "AREA", "x", CorreoAutor));
    }

    public void Dispose() => _h.Dispose();

    private GestionPropuestaService Servicio() => _h.CrearServicio(_h.CrearNotificadorReal(_slack));

    /// <summary>Brigada y líder coinciden. Por defecto la propuesta ya tiene responsable (Miembro Uno), que solo se asigna explícitamente.</summary>
    private async Task DecisionFinalAsync(long id = 1, bool conResponsable = true)
    {
        _h.ComoUsuario("700001", "Miembro Uno");
        if (conResponsable)
        {
            await Servicio().AsignarResponsableAsync(id.ToString(), "700001");
        }

        await Servicio().RegistrarDecisionBrigadaAsync(id.ToString(), CaminoCodigo.Eliminar);
        _h.ComoUsuario("800001", "Líder Uno");
        await Servicio().RegistrarDecisionLiderAsync(id, CaminoCodigo.Eliminar);
    }

    private sealed record EventoSlack(string Datos);

    private async Task<List<EventoSlack>> EventosSlack()
        => (await _h.Db.EventoPropuesta.AsNoTracking()
                .Where(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.NotificacionSlack)
                .OrderBy(e => e.EvtIdEvento)
                .Select(e => e.EvtDatos)
                .ToListAsync())
            .Select(d => new EventoSlack(d ?? string.Empty))
            .ToList();

    // ---------------- destinatarios y contenido ----------------

    [Fact]
    public async Task LaPrimeraDecision_AvisaSoloAlLider_PorqueNoHayResponsable()
    {
        _h.ComoUsuario("700001", "Miembro Uno");

        await Servicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);

        // El responsable no se asigna solo: solo se avisa al líder derivado.
        var mensaje = _slack.Enviados.Should().ContainSingle().Subject;
        mensaje.Correo.Should().Be("lider1@ejemplo.invalid");
        mensaje.Mensaje.Should().Contain("líder").And.Contain("#1").And.Contain("Actividad 1")
            .And.Contain("<https://app.ejemplo.invalid/Brigada/propuesta/1|Ir a la propuesta>");
    }

    [Fact]
    public async Task LaDecisionFinal_AvisaALosTres_ElAutorSinEnlaceNiNombres_YElLiderYElResponsableConEnlace()
    {
        await DecisionFinalAsync();

        var alAutor = _slack.Enviados.Single(e => e.Correo == CorreoAutor).Mensaje;
        alAutor.Should().Contain("decisión final").And.Contain("eliminar");
        alAutor.Should().NotContain("<http", "el autor no entra a la app");
        alAutor.Should().NotContain("Líder Uno").And.NotContain("Miembro Uno");

        var alResponsable = _slack.Enviados.Single(e => e.Correo == "uno@ejemplo.invalid" && e.Mensaje.Contains("decisión final")).Mensaje;
        alResponsable.Should().Contain("<https://app.ejemplo.invalid/Brigada/propuesta/1|Ir a la propuesta>").And.Contain("Concordaron");

        // El líder fue quien actuó, pero también es parte involucrada: se le avisa.
        var alLider = _slack.Enviados.Single(e => e.Correo == "lider1@ejemplo.invalid" && e.Mensaje.Contains("decisión final")).Mensaje;
        alLider.Should().Contain("<https://app.ejemplo.invalid/Brigada/propuesta/1|Ir a la propuesta>").And.Contain("Concordaron");
    }

    [Fact]
    public async Task LaDecisionFinal_SinResponsable_AvisaSoloAlAutorYAlLider()
    {
        await DecisionFinalAsync(conResponsable: false);

        _slack.Enviados.Where(e => e.Mensaje.Contains("decisión final")).Select(e => e.Correo)
            .Should().BeEquivalentTo(new[] { CorreoAutor, "lider1@ejemplo.invalid" });
    }

    [Fact]
    public async Task AlAsignarElResponsable_SeAvisaAlResponsable_YAlLiderSiEnLaMismaOperacionSeAsignoElLider()
    {
        _h.ComoUsuario("700001", "Miembro Uno");

        await Servicio().AsignarResponsableAsync("1", "700002");

        _slack.Enviados.Should().HaveCount(2);
        _slack.Enviados.Single(e => e.Correo == "dos@ejemplo.invalid").Mensaje.Should().Contain("*responsable*");
        _slack.Enviados.Single(e => e.Correo == "lider1@ejemplo.invalid").Mensaje.Should().Contain("*líder*");
    }

    [Fact]
    public async Task AlAsignarseElResponsableAsiMismo_TambienSeLeAviso()
    {
        _h.ComoUsuario("700001", "Miembro Uno");

        await Servicio().AsignarResponsableAsync("1", "700001");

        _slack.Enviados.Should().Contain(e => e.Correo == "uno@ejemplo.invalid" && e.Mensaje.Contains("*responsable*"),
            "es una parte involucrada aunque haya sido quien actuó");
    }

    [Fact]
    public async Task AlPedirAclarar_SeAvisaAlLiderYAlResponsable_PeroNoAlAutor()
    {
        _h.ComoUsuario("700001", "Miembro Uno");
        await Servicio().AsignarResponsableAsync("1", "700002");
        _slack.Enviados.Clear();

        await Servicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.AclararProcedimiento);

        _slack.Enviados.Select(e => e.Correo).Should().BeEquivalentTo(new[] { "lider1@ejemplo.invalid", "dos@ejemplo.invalid" });
        _slack.Enviados.Should().OnlyContain(e => e.Mensaje.Contains("aclarar el procedimiento") && e.Mensaje.Contains("#1")
            && e.Mensaje.Contains("<https://app.ejemplo.invalid/Brigada/propuesta/1|Ir a la propuesta>"));
    }

    [Fact]
    public async Task AclararEnBloque_UnSoloMensajePorDestinatario_ConElResumen()
    {
        _h.Agregar(GestionHarness.Respuesta(2));
        _h.ComoUsuario("700001", "Miembro Uno");
        var servicio = Servicio();
        await servicio.AsignarResponsableAsync("1", "700002");
        await servicio.AsignarResponsableAsync("2", "700002");
        _slack.Enviados.Clear();

        await servicio.EnBloqueAsync(new[] { "1", "2" }, id => servicio.RegistrarDecisionBrigadaAsync(id, CaminoCodigo.AclararProcedimiento));

        _slack.Enviados.Should().HaveCount(2, "uno al líder y uno al responsable, no cuatro");
        _slack.Enviados.Should().OnlyContain(e => e.Mensaje.Contains("*2*") && e.Mensaje.Contains("aclarar el procedimiento"));
    }

    [Fact]
    public async Task TodoMensaje_AbreConLaMarcaDeLaBrigadaDePoda_ConElTipoDeAviso()
    {
        // Asignaciones, decisión final y cierre de una propuesta; aclarar procedimiento y un resumen en bloque en otras.
        await DecisionFinalAsync(1);
        _h.ComoUsuario("700001", "Miembro Uno");
        await Servicio().CerrarAsync("1", 3, 12m);
        _h.Agregar(GestionHarness.Respuesta(2));
        _h.Agregar(GestionHarness.Respuesta(3));
        await Servicio().AsignarResponsableAsync("2", "700002");
        await Servicio().RegistrarDecisionBrigadaAsync("2", CaminoCodigo.AclararProcedimiento);
        var servicio = Servicio();
        await servicio.EnBloqueAsync(new[] { "2", "3" }, id => servicio.AsignarResponsableAsync(id, "700001"));

        _slack.Enviados.Should().NotBeEmpty();
        _slack.Enviados.Should().OnlyContain(e => e.Mensaje.StartsWith(":scissors: *Brigada de Poda* · "),
            "todo mensaje dice de dónde viene");
        var encabezados = _slack.Enviados.Select(e => e.Mensaje.Split('\n')[0]).Distinct().ToList();
        encabezados.Should().Contain(new[]
        {
            ":scissors: *Brigada de Poda* · Te asignaron como líder",
            ":scissors: *Brigada de Poda* · Te asignaron como responsable",
            ":scissors: *Brigada de Poda* · Aclarar procedimiento",
            ":scissors: *Brigada de Poda* · Decisión final",
            ":scissors: *Brigada de Poda* · Propuesta cerrada"
        });
    }

    [Fact]
    public async Task NingunMensaje_LlevaCedulasNiLaIdentidadDelAutorAlLider()
    {
        await DecisionFinalAsync();

        foreach (var (_, mensaje) in _slack.Enviados)
        {
            mensaje.Should().NotContain("900001").And.NotContain("800001").And.NotContain("700001");
        }

        _slack.Enviados.Where(e => e.Correo == "lider1@ejemplo.invalid")
            .Should().OnlyContain(e => !e.Mensaje.Contains("Autor Sintético") && !e.Mensaje.Contains("Persona Sintética"));
    }

    [Fact]
    public async Task ElTextoDelUsuario_SeEscapa_ParaNoInyectarMencionesNiEnlaces()
    {
        _h.Agregar(GestionHarness.Respuesta(2, actividad: "<!channel> & <https://malo.invalid|click>"));
        _h.ComoUsuario("700001", "Miembro Uno");

        await Servicio().RegistrarDecisionBrigadaAsync("2", CaminoCodigo.Eliminar);

        var mensaje = _slack.Enviados.Single().Mensaje;
        mensaje.Should().Contain("&lt;!channel&gt; &amp; &lt;https://malo.invalid|click&gt;");
        mensaje.Should().NotContain("<!channel>").And.NotContain("<https://malo.invalid");
    }

    [Fact]
    public void Escapar_CambiaAmpersandYMenorMayorEnElOrdenCorrecto()
    {
        ConstructorMensajesSlack.Escapar("a & b < c > d &lt;").Should().Be("a &amp; b &lt; c &gt; d &amp;lt;");
        ConstructorMensajesSlack.Escapar(null).Should().BeEmpty();
    }

    // ---------------- correo, fallos y eventos ----------------

    [Fact]
    public async Task SinCorreo_NoSeLlamaAlMicroservicio_YQuedaFallidaSinDatosPersonales()
    {
        _h.ComoUsuario("700001", "Miembro Uno");

        await Servicio().AsignarLiderAsync("1", "800002"); // 800002 no tiene correo

        _slack.Enviados.Should().BeEmpty();
        var evento = (await EventosSlack()).Should().ContainSingle().Subject;
        evento.Datos.Should().Contain("\"estado\":\"fallida\"").And.Contain("SIN_CORREO").And.Contain("\"tipoDestinatario\":\"lider\"");
        evento.Datos.Should().NotContain("800002").And.NotContain("@");
    }

    [Fact]
    public async Task UnFalloDeSlack_NoAfectaLaOperacion_YQuedaComoEventoFallido()
    {
        _slack.Resultado = new ResultadoEnvioSlack(false, "HTTP_500");
        _h.ComoUsuario("700001", "Miembro Uno");

        await Servicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);

        (await _h.Db.Propuesta.AsNoTracking().SingleAsync()).PreCamIdCaminoBrigada.Should().NotBeNull("la decisión se confirmó");
        (await EventosSlack()).Should().ContainSingle().Which.Datos.Should().Contain("fallida").And.Contain("HTTP_500");
    }

    [Fact]
    public async Task SiElEnvioExplota_ElNotificadorRealNoLanza()
    {
        var real = _h.CrearNotificadorReal(new SlackQueLanza());
        var aviso = new AvisoPropuesta { Tipo = TipoAviso.LiderAsignado, IdRespuestaFormulario = "1", Operacion = Guid.NewGuid(), DocumentoLider = "800001" };

        var envio = () => real.NotificarAsync(new[] { aviso });

        await envio.Should().NotThrowAsync();
    }

    [Fact]
    public async Task ElEventoDeSlack_ComparteLaOperacion_ElActorEsElSistema_Y_NoLoVeElLider()
    {
        await DecisionFinalAsync();

        var eventos = await _h.Db.EventoPropuesta.AsNoTracking()
            .Include(e => e.EvtTieTipoEvento).OrderBy(e => e.EvtIdEvento).ToListAsync();
        var decisionFinal = eventos.Last(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.DecisionLider);
        var slack = eventos.Where(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.NotificacionSlack).ToList();

        slack.Should().NotBeEmpty();
        slack.Should().OnlyContain(e => e.EvtOrigen == "sistema" && e.EvtNombreActor == "Sistema" && !e.EvtVisibleParaLider);
        slack.Select(e => e.EvtIdOperacion).Should().Contain(decisionFinal.EvtIdOperacion);
    }

    // ---------------- acciones en bloque ----------------

    [Fact]
    public async Task EnBloque_UnSoloMensajePorDestinatario_ConElResumen()
    {
        _h.Agregar(GestionHarness.Respuesta(2));
        _h.Agregar(GestionHarness.Respuesta(3));
        _h.ComoUsuario("700001", "Miembro Uno");
        var servicio = Servicio();

        var resultados = await servicio.EnBloqueAsync(new[] { "1", "2", "3" }, id => servicio.AsignarResponsableAsync(id, "700002"));

        resultados.Should().OnlyContain(r => r.Ok);
        _slack.Enviados.Should().HaveCount(2, "uno al responsable y uno al líder, no seis");
        var alResponsable = _slack.Enviados.Single(e => e.Correo == "dos@ejemplo.invalid").Mensaje;
        alResponsable.Should().Contain("*3*").And.Contain("#1").And.Contain("#3");
        var alLider = _slack.Enviados.Single(e => e.Correo == "lider1@ejemplo.invalid").Mensaje;
        alLider.Should().Contain("*3*");

        // Cada propuesta conserva su propio evento de aviso.
        (await EventosSlack()).Should().HaveCount(6).And.OnlyContain(e => e.Datos.Contains("\"agrupado\":true"));
    }

    [Fact]
    public async Task EnBloque_ConUnaSolaPropuesta_VaElMensajeIndividual()
    {
        _h.ComoUsuario("700001", "Miembro Uno");
        var servicio = Servicio();

        await servicio.EnBloqueAsync(new[] { "1" }, id => servicio.AsignarResponsableAsync(id, "700002"));

        _slack.Enviados.Single(e => e.Correo == "dos@ejemplo.invalid").Mensaje.Should().Contain("*responsable* de la propuesta *#1*");
    }

    [Fact]
    public async Task UnaOperacionRevertida_NoAvisaNada()
    {
        _h.ComoUsuario("700001", "Miembro Uno");

        var accion = () => Servicio().RegistrarDecisionBrigadaAsync("1", "no_existe");

        await accion.Should().ThrowAsync<Exception>();
        _slack.Enviados.Should().BeEmpty();
    }

    // ---------------- piezas del envío ----------------

    [Fact]
    public async Task ElModoPruebas_RedirigeTodoYConservaElDestinatarioOriginalEnElTexto()
    {
        var interno = new SlackFalso();
        var redirigido = new SlackNotifierConRedireccion(interno, "pruebas@ejemplo.invalid");

        await redirigido.EnviarDmAsync("persona.real@ejemplo.invalid", "Hola *mundo*");

        var (correo, mensaje) = interno.Enviados.Should().ContainSingle().Subject;
        correo.Should().Be("pruebas@ejemplo.invalid");
        mensaje.Should().Contain("persona.real@ejemplo.invalid").And.Contain("Hola *mundo*");
    }

    [Fact]
    public void LosMensajesDeResumen_ListanLosPrimerosDiezYContanElResto()
    {
        var avisos = Enumerable.Range(1, 13)
            .Select(i => new AvisoPropuesta { Tipo = TipoAviso.ResponsableAsignado, IdRespuestaFormulario = i.ToString(), Operacion = Guid.NewGuid() })
            .ToList();

        var texto = ConstructorMensajesSlack.Resumen(TipoAviso.ResponsableAsignado, TipoDestinatario.Brigada, avisos, "https://app.invalid/x/");

        texto.Should().Contain("*13*").And.Contain("#10").And.NotContain("#11").And.Contain("y 3 más")
            .And.Contain("<https://app.invalid/x/|Ir a la aplicación>");
    }

    [Fact]
    public void ElCierre_IncluyePersonasYHoras_ParaLiderYBrigada_PeroElAutorSoloSabeQueSeCerro()
    {
        var aviso = new AvisoPropuesta
        {
            Tipo = TipoAviso.Cierre, IdRespuestaFormulario = "7", Operacion = Guid.NewGuid(), Actividad = "Cuadrar caja",
            DecisionFinal = "simplificar", Cerrada = true, Personas = 3, HorasMes = 12.5m, Concordancia = "brigada+lider"
        };

        ConstructorMensajesSlack.Individual(TipoAviso.Cierre, TipoDestinatario.Brigada, aviso, "https://a/").Should()
            .Contain("cerrada").And.Contain("3 persona(s)").And.Contain("12.5 horas");
        ConstructorMensajesSlack.Individual(TipoAviso.Cierre, TipoDestinatario.Autor, aviso, "https://a/").Should()
            .Contain("cerrada").And.NotContain("<https").And.NotContain("Concordaron");
    }

    // ---------------- MS_Mensajeria ----------------

    private sealed class ManejadorFalso : HttpMessageHandler
    {
        public HttpRequestMessage? Solicitud { get; private set; }
        public string? Cuerpo { get; private set; }
        public Func<HttpResponseMessage> Responder { get; set; } = () => new HttpResponseMessage(HttpStatusCode.OK);

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Solicitud = request;
            Cuerpo = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return Responder();
        }
    }

    private sealed class FabricaFalsa : IHttpClientFactory
    {
        private readonly HttpMessageHandler _manejador;

        public FabricaFalsa(HttpMessageHandler manejador) => _manejador = manejador;

        public HttpClient CreateClient(string name) => new(_manejador, disposeHandler: false);
    }

    private static MensajeriaSlackNotifier Real(ManejadorFalso manejador)
        => new(new FabricaFalsa(manejador),
            Options.Create(new OpcionesMensajeria { UrlBase = "https://mensajeria.invalid/Api/" }),
            "token-de-prueba", NullLogger<MensajeriaSlackNotifier>.Instance);

    [Fact]
    public async Task MensajeriaSlackNotifier_PublicaElDmConElAppToken_YMarkdown()
    {
        var manejador = new ManejadorFalso();

        var resultado = await Real(manejador).EnviarDmAsync("a@ejemplo.invalid", "Hola *mundo*");

        resultado.Enviado.Should().BeTrue();
        manejador.Solicitud!.Method.Should().Be(HttpMethod.Post);
        manejador.Solicitud.RequestUri!.ToString().Should().Be("https://mensajeria.invalid/Api/Mensajeria/EnviarSlack");
        manejador.Solicitud.Headers.GetValues("App-Token").Should().Equal("token-de-prueba");
        using var json = JsonDocument.Parse(manejador.Cuerpo!);
        json.RootElement.GetProperty("destinatario").GetString().Should().Be("a@ejemplo.invalid");
        json.RootElement.GetProperty("cuerpoMensaje").GetString().Should().Be("Hola *mundo*");
        json.RootElement.GetProperty("tipoCuerpoMensaje").GetInt32().Should().Be(2);
    }

    [Theory]
    [InlineData(HttpStatusCode.InternalServerError, "HTTP_500")]
    [InlineData(HttpStatusCode.Unauthorized, "HTTP_401")]
    [InlineData(HttpStatusCode.BadRequest, "HTTP_400")]
    public async Task MensajeriaSlackNotifier_TraduceLosCodigosDeError(HttpStatusCode codigo, string esperado)
    {
        var manejador = new ManejadorFalso { Responder = () => new HttpResponseMessage(codigo) };

        var resultado = await Real(manejador).EnviarDmAsync("a@ejemplo.invalid", "x");

        resultado.Should().Be(new ResultadoEnvioSlack(false, esperado));
    }

    [Fact]
    public async Task MensajeriaSlackNotifier_ElTimeoutYLaRedNoLanzan()
    {
        var timeout = new ManejadorFalso { Responder = () => throw new TaskCanceledException("tiempo") };
        var red = new ManejadorFalso { Responder = () => throw new HttpRequestException("sin red") };

        (await Real(timeout).EnviarDmAsync("a@ejemplo.invalid", "x")).Error.Should().Be("TIMEOUT");
        (await Real(red).EnviarDmAsync("a@ejemplo.invalid", "x")).Error.Should().Be("SIN_CONEXION");
    }

    private sealed class SlackQueLanza : ISlackNotifier
    {
        public bool EsReal => true;

        public Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("explotó");
    }
}
