using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Data.Seeds;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using Microsoft.EntityFrameworkCore;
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

    private readonly EstadoDeArranque _arranque;
    private readonly string? _front;

    public FiltroE2E(EstadoDeArranque arranque, string? front)
    {
        _arranque = arranque;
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
        using var scope = contexto.RequestServices.CreateScope();
        var servicios = scope.ServiceProvider;

        switch ((metodo, ruta))
        {
            case ("GET", "/salud"):
                if (!_arranque.EstaListo)
                {
                    contexto.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    return;
                }

                await contexto.Response.WriteAsync("ok");
                return;

            // Deja la base temporal como recién creada: sin fichas, eventos, proyectos ni seguimientos, con los catálogos.
            case ("POST", "/reiniciar"):
                await ReiniciarAsync(servicios);
                return;

            // Los miembros de la brigada reales (con ellos se ingresa como brigada) y algunas personas activas que no lo son.
            case ("GET", "/elenco"):
            {
                var miembros = await servicios.GetRequiredService<IMiembrosBrigadaService>().ObtenerAsync();
                var comite = miembros.Select(m => m.Documento).ToHashSet();
                var personas = await servicios.GetRequiredService<IPersonaActivaService>().ObtenerTodasAsync();
                await Responder(contexto, new
                {
                    brigada = miembros.Select(m => new { documento = m.Documento, nombre = m.Nombre }),
                    personas = personas.Where(p => !comite.Contains(p.Documento)).Take(300)
                        .Select(p => new { documento = p.Documento, nombre = p.Nombre }),
                    // Quiénes tienen correo (a los demás los avisos por Slack les salen «fallidos: SIN_CORREO»).
                    conCorreo = personas.Where(p => p.TieneCorreo).Select(p => p.Documento)
                });
                return;
            }

            case ("GET", "/estado"):
            {
                var db = servicios.GetRequiredService<AppDbContext>();
                await Responder(contexto, new
                {
                    fichas = db.Propuesta.Count(p => p.PreIdRespuestaFormulario != null),
                    eventos = db.EventoPropuesta.Count()
                });
                return;
            }

            default:
                contexto.Response.StatusCode = StatusCodes.Status404NotFound;
                return;
        }
    }

    private static async Task ReiniciarAsync(IServiceProvider servicios)
    {
        var db = servicios.GetRequiredService<AppDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            @"DO $$
              DECLARE t record;
              BEGIN
                FOR t IN SELECT tablename FROM pg_tables WHERE schemaname = {0} AND tablename <> {1} LOOP
                  EXECUTE format('TRUNCATE TABLE %I.%I RESTART IDENTITY CASCADE', {0}, t.tablename);
                END LOOP;
              END $$;".Replace("{0}", $"'{AppDbContext.Esquema}'").Replace("{1}", $"'{HistorialMigracionBpg.Tabla}'"));
        db.ChangeTracker.Clear();
        await SeedDatos.AplicarAsync(db, incluirDemo: false);
    }

    private static async Task<T?> Leer<T>(HttpContext contexto)
        => await JsonSerializer.DeserializeAsync<T>(contexto.Request.Body, Json);

    private static Task Responder(HttpContext contexto, object cuerpo)
    {
        contexto.Response.ContentType = "application/json";
        return JsonSerializer.SerializeAsync(contexto.Response.Body, cuerpo, Json);
    }
}
