using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Formulario;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using MS_Brigada_Poda_Gestion.Tests.Soporte;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>
/// Base de las pruebas e2e: una aplicación nueva por prueba (base y fuentes aisladas), clientes HTTP por persona del
/// <see cref="Elenco"/> y atajos para las acciones de negocio. Todo se ejerce por HTTP, como lo haría la interfaz.
/// </summary>
public abstract class E2EBase : IAsyncLifetime
{
    private readonly Dictionary<string, HttpClient> _clientes = new();

    protected FabricaE2E App { get; } = new();

    protected SlackCaptura Slack => App.Slack;

    public async Task InitializeAsync()
    {
        await App.InitializeAsync();

        // Los tipos semilla de proyecto los deja la migración (la base en memoria no la ejecuta).
        using var scope = App.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        foreach (var (codigo, etiqueta) in new[] { ("organizacional", "Organizacional"), ("brigada", "Brigada") })
        {
            if (!db.TipoProyecto.Any(t => t.TipTipoProyecto == codigo))
            {
                db.TipoProyecto.Add(new TipoProyecto { TipTipoProyecto = codigo, TipLabel = etiqueta, TipSemilla = true, TipUsuarioCreacion = "migracion" });
            }
        }

        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        foreach (var cliente in _clientes.Values)
        {
            cliente.Dispose();
        }

        await App.DisposeAsync();
    }

    // ---------------------------------------------------------------- datos de entrada

    /// <summary>Agrega una respuesta del formulario: <paramref name="camino"/> es lo que sugirió el autor.</summary>
    protected RespuestaFormulario Respuesta(long id, string autor = Elenco.Autor1, string camino = "Eliminar", string? actividad = null)
    {
        var respuesta = GestionHarness.Respuesta(id, autor, camino, actividad ?? $"Actividad {id}") with
        {
            Colaborador = autor == Elenco.Autor1 ? Elenco.NombreAutor1 : $"Autor Reservado {autor}"
        };
        App.Respuestas.Respuestas[id] = respuesta;
        return respuesta;
    }

    // ---------------------------------------------------------------- HTTP

    protected HttpClient Cliente(string documento)
    {
        if (!_clientes.TryGetValue(documento, out var cliente))
        {
            cliente = App.CreateClient();
            cliente.DefaultRequestHeaders.Add("X-Usuario-Fake", documento);
            _clientes[documento] = cliente;
        }

        return cliente;
    }

    protected static StringContent Json(object cuerpo)
        => new(JsonSerializer.Serialize(cuerpo), Encoding.UTF8, "application/json");

    protected static async Task<JsonElement> Leer(HttpResponseMessage respuesta)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        return string.IsNullOrWhiteSpace(texto) ? default : JsonDocument.Parse(texto).RootElement.Clone();
    }

    /// <summary>La respuesta debe ser exitosa; devuelve el cuerpo (o vacío).</summary>
    protected static async Task<JsonElement> Exito(HttpResponseMessage respuesta)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        ((int)respuesta.StatusCode).Should().BeInRange(200, 299, $"se esperaba éxito: {texto}");
        return string.IsNullOrWhiteSpace(texto) ? default : JsonDocument.Parse(texto).RootElement.Clone();
    }

    /// <summary>La respuesta debe ser el error de negocio indicado (estado HTTP y código).</summary>
    protected static async Task Error(HttpResponseMessage respuesta, HttpStatusCode estado, string codigo)
    {
        var texto = await respuesta.Content.ReadAsStringAsync();
        respuesta.StatusCode.Should().Be(estado, $"cuerpo: {texto}");
        JsonDocument.Parse(texto).RootElement.GetProperty("error").GetProperty("code").GetString().Should().Be(codigo);
    }

    // ---------------------------------------------------------------- acciones de negocio

    protected Task<JsonElement> Detalle(string quien, long id) => Cliente(quien).GetAsync($"/api/propuestas/{id}").ContinueWith(t => Exito(t.Result)).Unwrap();

    protected Task<HttpResponseMessage> DecidirBrigada(string quien, long id, string camino)
        => Cliente(quien).PatchAsync($"/api/propuestas/{id}/decision-brigada", Json(new { camino }));

    protected Task<HttpResponseMessage> DecidirLider(string quien, long id, string camino)
        => Cliente(quien).PatchAsync($"/api/propuestas/{id}/decision-lider",
            Json(new { camino, justificacion = "Justificación de prueba del líder.", cantidadPersonas = 2, horasMes = 4.5m }));

    protected Task<HttpResponseMessage> RechazarAsignacion(string quien, long id, string? justificacion = "No corresponde a mi área.", string? nuevoLider = null)
        => Cliente(quien).PostAsync($"/api/propuestas/{id}/rechazar-asignacion", Json(new { justificacion, documentoNuevoLider = nuevoLider }));

    protected Task<HttpResponseMessage> Confirmar(string quien, long id, string camino)
        => Cliente(quien).PostAsync($"/api/propuestas/{id}/confirmacion", Json(new { camino }));

    /// <summary>«Pasar a seguimiento» (tanda 4): de «En proceso» con decisión final a «En seguimiento»; la fecha es opcional.</summary>
    protected Task<HttpResponseMessage> PasarASeguimiento(string quien, long id, DateTime? fecha = null)
        => Cliente(quien).PostAsync($"/api/propuestas/{id}/pasar-seguimiento", Json(fecha is null ? new { } : new { fechaSeguimiento = fecha }));

    protected Task<HttpResponseMessage> RegistrarImpacto(string quien, long id, int? personas, decimal? horasMes)
        => Cliente(quien).PatchAsync($"/api/propuestas/{id}/impacto", Json(new { cantidadPersonas = personas, horasMes }));

    protected Task<HttpResponseMessage> Cerrar(string quien, long id)
        => Cliente(quien).PostAsync($"/api/propuestas/{id}/cerrar", Json(new { }));

    protected Task<HttpResponseMessage> AsignarLider(string quien, long id, string documentoLider)
        => Cliente(quien).PatchAsync($"/api/propuestas/{id}/lider", Json(new { documento = documentoLider }));

    protected async Task<JsonElement> Lista(string quien, string consulta)
        => await Exito(await Cliente(quien).GetAsync($"/api/propuestas?{consulta}"));

    protected static IReadOnlyList<long> Ids(JsonElement lista)
        => lista.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt64()).ToList();

    protected Task<HttpResponseMessage> AsignarResponsable(string quien, long id, string documentoResponsable)
        => Cliente(quien).PatchAsync($"/api/propuestas/{id}/responsable", Json(new { documento = documentoResponsable }));

    protected Task<HttpResponseMessage> AsignarProyecto(string quien, long id, long? idProyecto)
        => Cliente(quien).PutAsync($"/api/propuestas/{id}/proyecto", Json(new { idProyecto }));

    protected Task<HttpResponseMessage> EnBloque(string quien, string accion, object cuerpo)
        => Cliente(quien).PostAsync($"/api/propuestas/bulk/{accion}", Json(cuerpo));

    protected async Task<long> IdTipoProyecto(string codigo)
    {
        var tipos = await Exito(await Cliente(Elenco.Brigada1).GetAsync("/api/tipos-proyecto?incluirInactivos=true"));
        return tipos.GetProperty("items").EnumerateArray().Single(t => t.GetProperty("codigo").GetString() == codigo).GetProperty("id").GetInt64();
    }

    protected async Task<long> CrearProyecto(string nombre, string tipo, string documentoLider)
    {
        var respuesta = await Cliente(Elenco.Brigada1).PostAsync(
            "/api/proyectos", Json(new { nombre, idTipoProyecto = await IdTipoProyecto(tipo), documentoLider }));
        return (await Exito(respuesta)).GetProperty("id").GetInt64();
    }

    protected async Task<List<JsonElement>> Eventos(string quien, long id, string? tipos = null)
    {
        // Varios tipos viajan como parámetros repetidos (tipos=a&tipos=b).
        var ruta = $"/api/propuestas/{id}/eventos" + (tipos is null ? string.Empty : "?" + string.Join("&", tipos.Split(',').Select(t => $"tipos={t}")));
        var cuerpo = await Exito(await Cliente(quien).GetAsync(ruta));
        return cuerpo.GetProperty("items").EnumerateArray().ToList();
    }

    /// <summary>Tipos de evento de la línea de tiempo, en orden; por defecto sin los avisos de Slack.</summary>
    protected async Task<List<string>> TiposDeEventos(string quien, long id, bool incluirSlack = false)
        => (await Eventos(quien, id)).Select(e => e.GetProperty("tipo").GetString()!)
            .Where(t => incluirSlack || t != "notificacion_slack").ToList();

    protected static JsonElement? Datos(JsonElement evento)
        => evento.TryGetProperty("datos", out var d) && d.ValueKind == JsonValueKind.Object ? d : null;

    /// <summary>Texto de todos los DM capturados, para buscar en ellos datos que no deben viajar.</summary>
    protected string TodoElSlack() => string.Join("\n---\n", Slack.Mensajes.Select(m => m.Texto));

    protected IReadOnlyList<(string Correo, string Texto)> SlackPara(string correo)
        => Slack.Mensajes.Where(m => m.Correo == correo).ToList();

    // ---------------------------------------------------------------- base de datos (solo lectura para verificar)

    protected T EnBase<T>(Func<AppDbContext, T> consulta)
    {
        using var scope = App.Services.CreateScope();
        return consulta(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    protected int FichasCreadas() => EnBase(db => db.Propuesta.Count(p => p.PreIdRespuestaFormulario != null));

    // ---------------------------------------------------------------- correos del elenco

    protected const string CorreoBrigada1 = "brigada1@ejemplo.invalid";
    protected const string CorreoBrigada2 = "brigada2@ejemplo.invalid";
    protected const string CorreoBrigada3 = "brigada3@ejemplo.invalid";
    protected const string CorreoLider1 = "lider1@ejemplo.invalid";
    protected const string CorreoLider3 = "lider3@ejemplo.invalid";
    protected const string CorreoAutor1 = "autor1@ejemplo.invalid";
    protected const string CorreoAutor2 = "autor2@ejemplo.invalid";
}
