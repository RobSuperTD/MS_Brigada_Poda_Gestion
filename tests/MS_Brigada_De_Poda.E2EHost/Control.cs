using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Extensions.FileProviders;

namespace BrigadaDePoda.E2EHost;

/// <summary>
/// Antes de la aplicación: (1) los endpoints de control <c>/__e2e/*</c> con los que Playwright prepara cada escenario y lee lo que
/// pasó afuera (los DM de Slack, el estado de la base) y (2) el frontend compilado, servido desde el mismo origen de la API
/// (sin proxy ni CORS), con la redirección de las rutas de Angular a <c>index.html</c>.
/// </summary>
internal sealed class FiltroE2E : IStartupFilter
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly Mundo _mundo;
    private readonly string? _front;

    public FiltroE2E(Mundo mundo, string? front)
    {
        _mundo = mundo;
        _front = front;
    }

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Map("/__e2e", control => control.Run(contexto => ManejarAsync(contexto)));

        if (_front is not null)
        {
            var archivos = new PhysicalFileProvider(_front);

            // Las rutas de Angular (sin extensión y fuera de /api) devuelven index.html.
            app.Use(async (contexto, siguiente) =>
            {
                var ruta = contexto.Request.Path.Value ?? "/";
                if (HttpMethods.IsGet(contexto.Request.Method) && !ruta.StartsWith("/api", StringComparison.OrdinalIgnoreCase)
                    && !Path.HasExtension(ruta))
                {
                    contexto.Request.Path = "/index.html";
                }

                await siguiente();
            });
            app.UseStaticFiles(new StaticFileOptions { FileProvider = archivos });
        }

        next(app);
    };

    private async Task ManejarAsync(HttpContext contexto)
    {
        var ruta = (contexto.Request.Path.Value ?? "/").TrimEnd('/');
        var metodo = contexto.Request.Method;
        var servicios = contexto.RequestServices;

        switch ((metodo, ruta))
        {
            case ("GET", "/salud"):
                if (!_mundo.Listo)
                {
                    contexto.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return;
                }

                await contexto.Response.WriteAsync("ok");
                return;

            case ("POST", "/reiniciar"):
                await _mundo.ReiniciarAsync(servicios);
                return;

            case ("POST", "/respuestas"):
            {
                var lista = await Leer<List<RespuestaE2E>>(contexto) ?? new();
                _mundo.Respuestas.Reemplazar(lista.Select(Convertir));
                return;
            }

            case ("POST", "/organizacion"):
            {
                var cuerpo = await Leer<JsonElement>(contexto);
                if (cuerpo.TryGetProperty("falla", out var falla)) { _mundo.Organizacion.Falla = falla.GetBoolean(); }
                if (cuerpo.TryGetProperty("jefes", out var jefes))
                {
                    foreach (var par in jefes.EnumerateObject()) { _mundo.Organizacion.Jefes[par.Name] = par.Value.GetString()!; }
                }

                return;
            }

            case ("POST", "/miembros"):
            {
                var miembros = await Leer<List<MiembroE2E>>(contexto) ?? new();
                _mundo.Miembros.Miembros.Clear();
                _mundo.Miembros.Miembros.AddRange(miembros.Select(m => new MiembroBrigada(m.Documento, m.Nombre, null, null, null)));
                return;
            }

            case ("POST", "/fuente"):
            {
                var cuerpo = await Leer<JsonElement>(contexto);
                if (cuerpo.TryGetProperty("caida", out var caida)) { _mundo.Respuestas.Caida = caida.GetBoolean(); }
                if (cuerpo.TryGetProperty("desactualizada", out var vieja)) { _mundo.Respuestas.Desactualizada = vieja.GetBoolean(); }
                return;
            }

            case ("POST", "/slack/fallan"):
            {
                var correos = await Leer<List<string>>(contexto) ?? new();
                _mundo.Slack.Fallan.Clear();
                foreach (var correo in correos) { _mundo.Slack.Fallan.Add(correo); }
                return;
            }

            case ("GET", "/slack"):
                await Responder(contexto, _mundo.Slack.Mensajes.Select(m => new { correo = m.Correo, texto = m.Texto }));
                return;

            case ("POST", "/slack/limpiar"):
                _mundo.Slack.Limpiar();
                return;

            case ("GET", "/estado"):
            {
                using var scope = servicios.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                await Responder(contexto, new
                {
                    fichas = db.Propuesta.Count(p => p.PreIdRespuestaFormulario != null),
                    eventos = db.EventoPropuesta.Count(),
                    refrescos = _mundo.Respuestas.Refrescos
                });
                return;
            }

            default:
                contexto.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
        }
    }

    private static async Task<T?> Leer<T>(HttpContext contexto)
        => await JsonSerializer.DeserializeAsync<T>(contexto.Request.Body, Json);

    private static Task Responder(HttpContext contexto, object cuerpo)
    {
        contexto.Response.ContentType = "application/json";
        return JsonSerializer.SerializeAsync(contexto.Response.Body, cuerpo, Json);
    }

    private static RespuestaFormulario Convertir(RespuestaE2E r) => new()
    {
        Id = r.Id,
        FechaFinalizacion = r.Fecha ?? new DateTime(2026, 11, 20, 9, 30, 0),
        Colaborador = r.NombreAutor ?? Elenco.Personas.FirstOrDefault(x => x.Documento == r.Autor).Nombre ?? $"Autor {r.Autor}",
        IdColaborador = r.Autor,
        Actividad = r.Actividad ?? $"Actividad {r.Id}",
        Frecuencia = "Cada mes",
        VecesMes = 2,
        MinutosVez = 60,
        Personas = 2,
        CaminoSugerido = r.Camino ?? "Eliminar"
    };

    private sealed record RespuestaE2E(long Id, string Autor, string? Camino, string? Actividad, string? NombreAutor, DateTime? Fecha);

    private sealed record MiembroE2E(string Documento, string Nombre);
}
