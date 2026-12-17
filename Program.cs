using System.Text.Json;
using System.Threading.RateLimiting;
using BrigadaDePoda.Api.Authentication;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Data.Seeds;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Funcionalidades;
using BrigadaDePoda.Api.Middleware;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Seguridad.Proveedores;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;

using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Gestion;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Organizacion;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using BrigadaDePoda.Api.Servicios.Externos.Snowflake;
using Microsoft.Extensions.Options;

var builder = WebApplication.CreateBuilder(args);
var authEnabled = builder.Configuration.GetValue("Auth:Enabled", false);

builder.Services.AddControllers(options =>
{
    if (authEnabled)
    {
        options.Filters.Add(new AuthorizeFilter());
    }
}).ConfigureApiBehaviorOptions(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var details = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .Select(e => new
            {
                Field = e.Key,
                Message = string.Join("; ", e.Value!.Errors.Select(x => x.ErrorMessage))
            })
            .ToList();

        return new BadRequestObjectResult(new { error = new { code = "VALIDATION_ERROR", message = "Algunos parametros no son validos.", details } });
    };
});

builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    options.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "Brigada de Poda API", Version = "v1" });
});

builder.Services.AddHttpClient<ISuperIdentityClient, SuperIdentityClient>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseCookies = false });

// ---------------------------------------------------------------------------
// Autenticacion: patron de proveedor. `Auth:Proveedor` elige el mecanismo de
// sesion (`fake` para desarrollo local o `superidentity` para produccion) sin
// cambiar el resto de la aplicacion.
// ---------------------------------------------------------------------------
var proveedorAuth = SeleccionProveedorAutenticacion.Seleccionar(
    builder.Configuration,
    builder.Environment.IsDevelopment());

builder.Services.AddAuthentication(proveedorAuth.Esquema);
proveedorAuth.ConfigurarEsquema(builder.Services.AddAuthentication(proveedorAuth.Esquema), builder.Configuration);
proveedorAuth.ConfigurarServicios(builder.Services, builder.Configuration);

// El proveedor activo queda disponible para los controladores (por ejemplo, `AuthController`
// necesita saber si el login es el del proveedor fake o el de SuperIdentity).
builder.Services.AddSingleton<IProveedorAutenticacion>(proveedorAuth);

// Opciones y emisor del proveedor fake: `AuthController` los resuelve en cualquier modo; en
// SuperIdentity la seccion esta vacia y no se usan.
builder.Services.Configure<OpcionesAutenticacionFake>(
    builder.Configuration.GetSection(OpcionesAutenticacionFake.Seccion));
builder.Services.AddSingleton<EmisorTokenFake>();

var autenticacionActiva = authEnabled || proveedorAuth.Nombre == SeleccionProveedorAutenticacion.ProveedorFake;

builder.Services.AddAuthorization(options =>
{
    // Politicas de la aplicacion: la gestion y el rol de lider se autorizan por los permisos del token
    // (SuperIdentity 923 / 924); el flujo del jefe (apagado por flag) usa la estructura organizacional.
    options.AddPolicy(Permisos.PropuestaCrear, policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(Permisos.PropuestaLeerPropia, policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(Permisos.PropuestaEditarPropia, policy => policy.RequireAuthenticatedUser());
    // Gestión completa (brigada y administrador): permiso 923 de SuperIdentity o su nombre interno.
    // Se autoriza solo por permisos, nunca por el nombre del rol (tanda 3 §2.1).
    void PorPermiso(string nombre, params string[] aceptados)
        => options.AddPolicy(nombre, policy => policy.RequireAuthenticatedUser().AddRequirements(new PermisoRequirement(aceptados)));

    // Se acepta el nombre interno, el código o el id numérico (así llega en el token real de SuperIdentity).
    PorPermiso(Permisos.PropuestaLeerTodas, Permisos.PropuestaLeerTodas, CodigosPermiso.GestionarPropuestasPoda, CodigosPermiso.IdGestionarPropuestasPoda);
    PorPermiso(Permisos.PropuestaGestionar, Permisos.PropuestaGestionar, CodigosPermiso.GestionarPropuestasPoda, CodigosPermiso.IdGestionarPropuestasPoda);
    PorPermiso(Permisos.OlaGestionar, Permisos.OlaGestionar, CodigosPermiso.GestionarPropuestasPoda, CodigosPermiso.IdGestionarPropuestasPoda);
    PorPermiso(Permisos.CatalogoGestionar, Permisos.CatalogoGestionar, CodigosPermiso.GestionarPropuestasPoda, CodigosPermiso.IdGestionarPropuestasPoda);

    // Líder (924). La brigada y el administrador también lo tienen en SuperIdentity; se acepta el 923 por ser superconjunto.
    PorPermiso(Permisos.PropuestaGestionarLider, Permisos.PropuestaGestionarLider,
        CodigosPermiso.GestionarPropuestasPodaLider, CodigosPermiso.IdGestionarPropuestasPodaLider,
        Permisos.PropuestaGestionar, CodigosPermiso.GestionarPropuestasPoda, CodigosPermiso.IdGestionarPropuestasPoda);

    // Flujo del jefe (deshabilitado por flag): sigue resolviéndose por la estructura organizacional.
    options.AddPolicy(Permisos.PropuestaLeerEquipo, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsJefeInmediatoRequirement()));
    options.AddPolicy(Permisos.PropuestaAprobar, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsJefeInmediatoRequirement()));
});

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("AllowedCorsOrigins")
        .GetChildren()
        .Select(origin => origin.Value)
        .Where(origin => !string.IsNullOrWhiteSpace(origin))
        .Select(origin => origin!)
        .ToArray();

    if (allowedOrigins.Length == 0)
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyHeader()
                  .AllowAnyMethod();
        });
    }
    else
    {
        options.AddDefaultPolicy(policy =>
        {
            policy.WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod()
                .AllowCredentials();
        });
    }
});

builder.Services.AddRateLimiter(options =>
{
    options.AddPolicy("auth-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.AddPolicy("auth-session", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 60,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
});

// ---------------------------------------------------------------------------
// Base de datos (PostgreSQL) y servicios de dominio
// ---------------------------------------------------------------------------
var postgresConnectionString = builder.Configuration.GetConnectionString("Default");
if (!string.IsNullOrWhiteSpace(postgresConnectionString))
{
    builder.Services.AddDbContext<AppDbContext>(options =>
    {
        options.UseNpgsql(
            postgresConnectionString,
            npgsql => npgsql.MigrationsHistoryTable(HistorialMigracionBpg.Tabla, AppDbContext.Esquema));
        options.ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository, HistorialMigracionBpg>();
    });
}

builder.Services.AddSingleton(TimeProvider.System);

// Funcionalidades apagables (R-DESH): `Funcionalidades:<Nombre>`, apagadas por defecto.
builder.Services.Configure<OpcionesFuncionalidades>(
    builder.Configuration.GetSection(OpcionesFuncionalidades.Seccion));
builder.Services.AddSingleton<IFuncionalidades, FuncionalidadesConfiguradas>();

builder.Services.AddScoped<CalculadoraHoras>(sp =>
{
    var db = sp.GetRequiredService<AppDbContext>();
    var parametros = db.Parametro
        .Where(p => p.ParEstado)
        .ToDictionary(p => p.ParParametro, p => p.ParValorParametro);

    return new CalculadoraHoras(parametros);
});

// ---------------------------------------------------------------------------
// Contenido del formulario: se lee de Snowflake (sin sincronizar a PostgreSQL), tanda 3 §3.3.
// `ExternalServices:RespuestasFormulario` elige `mock` (datos sintéticos) o `snowflake`.
// ---------------------------------------------------------------------------
builder.Services.Configure<BrigadaDePoda.Api.Servicios.Gestion.OpcionesSeguimiento>(builder.Configuration.GetSection(BrigadaDePoda.Api.Servicios.Gestion.OpcionesSeguimiento.Seccion));
builder.Services.Configure<OpcionesSnowflake>(builder.Configuration.GetSection(OpcionesSnowflake.Seccion));
builder.Services.Configure<OpcionesPropuestas>(builder.Configuration.GetSection(OpcionesPropuestas.Seccion));
builder.Services.AddSingleton<ISnowflakeClient, SnowflakeClient>();
if (string.Equals(builder.Configuration["ExternalServices:RespuestasFormulario"], "snowflake", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IRespuestaFormularioRepository, SnowflakeRespuestaFormularioRepository>();
}
else
{
    builder.Services.AddSingleton<IRespuestaFormularioRepository, MockRespuestaFormularioRepository>();
}

// ---------------------------------------------------------------------------
// Personas, estructura de jefes y miembros de la brigada (tanda 3 §3.4 y §3.8). Cada fuente se elige con
// `ExternalServices:*`; los servicios con caché son singleton para que el caché dure entre solicitudes.
// ---------------------------------------------------------------------------
builder.Services.Configure<OpcionesPersonas>(builder.Configuration.GetSection(OpcionesPersonas.Seccion));
builder.Services.Configure<OpcionesOrganizacion>(builder.Configuration.GetSection(OpcionesOrganizacion.Seccion));
builder.Services.Configure<OpcionesBrigada>(builder.Configuration.GetSection(OpcionesBrigada.Seccion));

if (string.Equals(builder.Configuration["ExternalServices:PersonasActivas"], "postgres", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IPersonasActivasFuente, PostgresPersonasActivasFuente>();
}
else
{
    builder.Services.AddSingleton<IPersonasActivasFuente, MockPersonasActivasFuente>();
}

builder.Services.AddSingleton<IPersonaActivaService, PersonaActivaService>();

// La estructura real sustituye a la registrada por el proveedor de autenticación (el último registro gana).
if (string.Equals(builder.Configuration["ExternalServices:Organizacion"], "sqlserver", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IEstructuraFuente, SqlServerEstructuraFuente>();
    builder.Services.AddSingleton<IOrganizacionService, OrganizacionDesdeFuenteService>();
}

// La identidad real (nombre, cargo, área y pertenencia a la brigada) sale de la base de personas y de SuperIdentity.
if (string.Equals(builder.Configuration["ExternalServices:Identity"], "personas", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IIdentityService, PersonasIdentityService>();
}

if (string.Equals(builder.Configuration["ExternalServices:MiembrosBrigada"], "sqlserver", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddSingleton<IMiembrosBrigadaFuente, SqlServerMiembrosBrigadaFuente>();
    builder.Services.AddSingleton<IMiembrosBrigadaService, MiembrosBrigadaService>();
}
else
{
    builder.Services.AddSingleton<IMiembrosBrigadaService, SinMiembrosBrigadaService>();
}

// ---- Gestión de propuestas (tanda 3 §2 y §3.3) ----
builder.Services.AddScoped<IRegistradorEventos, RegistradorEventos>();
builder.Services.AddScoped<ResolutorLider>();
builder.Services.AddScoped<ILideresService, LideresService>();
builder.Services.AddScoped<GestionPropuestaService>();
builder.Services.AddScoped<ConsultaPropuestasService>();
builder.Services.AddScoped<ProyectoService>();
builder.Services.AddScoped<AsociacionProyectosService>();
builder.Services.AddScoped<SeguimientoService>();

// ---- Avisos por Slack: DM por correo vía MS_Mensajeria, síncronos tras confirmar el cambio (tanda 3 §2.8 y §3.9) ----
builder.Services.Configure<OpcionesMensajeria>(builder.Configuration.GetSection(OpcionesMensajeria.Seccion));
builder.Services.Configure<OpcionesSlack>(builder.Configuration.GetSection(OpcionesSlack.Seccion));
builder.Services.AddHttpClient(MensajeriaSlackNotifier.NombreCliente, c =>
{
    var segundos = builder.Configuration.GetValue<int?>("Mensajeria:TimeoutSegundos") ?? new OpcionesMensajeria().TimeoutSegundos;
    c.Timeout = TimeSpan.FromSeconds(Math.Max(1, segundos));
});
builder.Services.AddSingleton<ISlackNotifier>(sp =>
{
    var configuracion = sp.GetRequiredService<IConfiguration>();
    var urlBase = configuracion["Mensajeria:UrlBase"];
    var token = configuracion["SuperIdentity:AppToken"];
    var quiereReal = string.Equals(configuracion["ExternalServices:Slack"], "real", StringComparison.OrdinalIgnoreCase);

    ISlackNotifier notificador;
    if (quiereReal && !string.IsNullOrWhiteSpace(urlBase) && !string.IsNullOrWhiteSpace(token))
    {
        notificador = new MensajeriaSlackNotifier(
            sp.GetRequiredService<IHttpClientFactory>(),
            sp.GetRequiredService<IOptions<OpcionesMensajeria>>(),
            token,
            sp.GetRequiredService<ILogger<MensajeriaSlackNotifier>>());
    }
    else
    {
        if (quiereReal)
        {
            sp.GetRequiredService<ILogger<MockSlackNotifier>>().LogWarning(
                "ExternalServices:Slack=real pero falta Mensajeria:UrlBase o SuperIdentity:AppToken: se usa el envío simulado.");
        }

        notificador = new MockSlackNotifier(sp.GetRequiredService<ILogger<MockSlackNotifier>>());
    }

    var correoPruebas = configuracion["Slack:CorreoPruebas"];
    return string.IsNullOrWhiteSpace(correoPruebas) ? notificador : new SlackNotifierConRedireccion(notificador, correoPruebas.Trim());
});
builder.Services.AddScoped<INotificadorPropuestas, NotificadorPropuestas>();
builder.Services.AddScoped<ICatalogosFormularioProvider, CatalogosFormularioProvider>();
builder.Services.AddScoped<MapeadorFormulario>();

builder.Services.AddScoped<ResolutorOla>();
builder.Services.AddSingleton<CalculadoraCriticidad>();
builder.Services.AddScoped<PropuestaService>();
builder.Services.AddScoped<OlaService>();
builder.Services.AddScoped<CatalogoService>();

// ---------------------------------------------------------------------------
// Servicios externos: los registra el proveedor de autenticacion elegido
// (identidad y estructura organizacional coherentes con el modo de sesion).
// ---------------------------------------------------------------------------

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, PoliticasAutorizacionHandler>();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, PermisoHandler>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

var app = builder.Build();

if (proveedorAuth.Nombre == SeleccionProveedorAutenticacion.ProveedorSuperIdentity && authEnabled)
{
    app.Services.GetRequiredService<JwksSigningKeyResolver>();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseMiddleware<ManejadorExcepciones>();

app.UseHttpsRedirection();

app.UseCors();

app.UseRateLimiter();

if (autenticacionActiva)
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapControllers();

// ---------------------------------------------------------------------------
// Migraciones y seeders: NUNCA corren solos al arrancar el servicio (en ningún ambiente).
// ---------------------------------------------------------------------------
// Son tareas puntuales, no parte del arranque. Se piden de forma explícita:
//   dotnet run --project BrigadaDePoda.Api.csproj -- --migrar            aplica las migraciones pendientes y termina
//   dotnet run --project BrigadaDePoda.Api.csproj -- --seed              carga catálogos y parámetros (idempotente) y termina
//   dotnet run --project BrigadaDePoda.Api.csproj -- --migrar --seed     ambas, en ese orden
//   ... -- --seed-demo                                                   además, los datos de demostración
// También existen los interruptores `Database:MigrarAlIniciar` y `Seed:EjecutarAlIniciar` (por defecto, apagados) para quien
// de verdad necesite que corran al arrancar; con ellos el servicio sigue funcionando después de aplicarlos.
// En producción el esquema lo crea el DBA con Database/dba/01_brigada_poda_gestion.sql (el usuario de la aplicación solo lee y escribe).
var soloMigrar = args.Contains("--migrar");
var soloSeed = args.Contains("--seed") || args.Contains("--seed-demo");
var tareaPuntual = soloMigrar || soloSeed;

var migrarAlIniciar = soloMigrar || app.Configuration.GetValue("Database:MigrarAlIniciar", false);
var sembrarAlIniciar = soloSeed || app.Configuration.GetValue("Seed:EjecutarAlIniciar", false);

if (migrarAlIniciar || sembrarAlIniciar)
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    // Las pruebas de integracion usan el proveedor en memoria, que no admite migraciones.
    if (migrarAlIniciar && db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
        logger.LogInformation("Migraciones aplicadas.");
    }

    if (sembrarAlIniciar)
    {
        var incluirDemo = args.Contains("--seed-demo") || app.Configuration.GetValue("Seed:EjecutarDemo", false);
        await SeedDatos.AplicarAsync(db, incluirDemo);
        logger.LogInformation("Seeders aplicados. Demo: {Demo}", incluirDemo);
    }
}

if (tareaPuntual)
{
    return;   // tarea puntual: no se levanta el servicio
}

app.Run();

/// <summary>
/// Punto de entrada de la API. Se declara publico para que las pruebas de integracion
/// (<c>WebApplicationFactory&lt;Program&gt;</c>) puedan levantar la aplicacion completa.
/// </summary>
public partial class Program
{
}
