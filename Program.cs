using System.Text.Json;
using System.Threading.RateLimiting;
using BrigadaDePoda.Api.Authentication;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Data.Seeds;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Middleware;
using BrigadaDePoda.Api.Seguridad;
using Microsoft.AspNetCore.Authentication;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Mocks;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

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

var simularAuth = builder.Configuration.GetValue("Auth:Simular", false)
                  && builder.Environment.IsDevelopment();

if (simularAuth)
{
    // Autenticacion simulada para desarrollo local (ver US-AU-01 / §10.1 de la especificacion).
    builder.Services.AddAuthentication(AutenticacionSimuladaHandler.Esquema)
        .AddScheme<OpcionesAutenticacionSimulada, AutenticacionSimuladaHandler>(
            AutenticacionSimuladaHandler.Esquema,
            options =>
            {
                var configuracion = builder.Configuration.GetSection("Auth:Simulado")
                    .Get<OpcionesAutenticacionSimulada>() ?? new OpcionesAutenticacionSimulada();

                options.Documento = configuracion.Documento;
                options.Nombre = configuracion.Nombre;
                options.Rol = configuracion.Rol;
                options.Permisos = configuracion.Permisos;
                options.PermitirCambioPorCabecera = configuracion.PermitirCambioPorCabecera;
            });
}
else if (authEnabled)
{
    var issuer = builder.Configuration["Auth:Issuer"] ?? "superidentity";
    var audience = builder.Configuration["Auth:Audience"];
    var jwksUrl = builder.Configuration["SuperIdentity:JwksUrl"];
    var superIdentityUrl = builder.Configuration["SuperIdentity:Url"];
    var superIdentityAppToken = builder.Configuration["SuperIdentity:AppToken"];

    if (string.IsNullOrWhiteSpace(audience) || string.IsNullOrWhiteSpace(jwksUrl))
    {
        throw new InvalidOperationException(
            "Auth is enabled but Auth:Audience or SuperIdentity:JwksUrl is not configured.");
    }

    if (string.IsNullOrWhiteSpace(superIdentityUrl) || string.IsNullOrWhiteSpace(superIdentityAppToken))
    {
        throw new InvalidOperationException(
            "Auth is enabled but SuperIdentity:Url or SuperIdentity:AppToken is not configured.");
    }

    JwksSigningKeyResolver signingKeyResolver = null!;
    builder.Services.AddSingleton<JwksSigningKeyResolver>(sp =>
        signingKeyResolver = new JwksSigningKeyResolver(
            jwksUrl, sp.GetRequiredService<IHttpClientFactory>()));
    builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = issuer,
                ValidateAudience = true,
                ValidAudience = audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                ValidateIssuerSigningKey = true,
                IssuerSigningKeyResolver = (_, _, _, _) => signingKeyResolver.GetSigningKeys(),
                RoleClaimType = "rol"
            };
        });
}

builder.Services.AddAuthorization(options =>
{
    // Politicas de la aplicacion. Los roles se resuelven contra las fuentes externas
    // (miembro del Comite / jefe inmediato) ver PoliticasAutorizacion.
    options.AddPolicy(Permisos.PropuestaCrear, policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(Permisos.PropuestaLeerPropia, policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(Permisos.PropuestaEditarPropia, policy => policy.RequireAuthenticatedUser());
    options.AddPolicy(Permisos.PropuestaLeerTodas, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsMiembroComiteRequirement()));
    options.AddPolicy(Permisos.PropuestaGestionar, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsMiembroComiteRequirement()));
    options.AddPolicy(Permisos.PropuestaLeerEquipo, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsJefeInmediatoRequirement()));
    options.AddPolicy(Permisos.PropuestaAprobar, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsJefeInmediatoRequirement()));
    options.AddPolicy(Permisos.OlaGestionar, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsMiembroComiteRequirement()));
    options.AddPolicy(Permisos.CatalogoGestionar, policy =>
        policy.RequireAuthenticatedUser().AddRequirements(new EsMiembroComiteRequirement()));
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
        options.UseNpgsql(postgresConnectionString));
}

builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<CalculadoraHoras>(sp =>
{
    var db = sp.GetRequiredService<AppDbContext>();
    var parametros = db.Parametro
        .Where(p => p.ParEstado)
        .ToDictionary(p => p.ParParametro, p => p.ParValorParametro);

    return new CalculadoraHoras(parametros);
});

builder.Services.AddScoped<ResolutorOla>();
builder.Services.AddSingleton<CalculadoraCriticidad>();
builder.Services.AddScoped<PropuestaService>();
builder.Services.AddScoped<OlaService>();
builder.Services.AddScoped<CatalogoService>();

// ---------------------------------------------------------------------------
// Servicios externos (mock-first). El contrato no cambia al conectar la fuente real.
// ---------------------------------------------------------------------------
builder.Services.Configure<OpcionesServiciosExternos>(builder.Configuration.GetSection(OpcionesServiciosExternos.Seccion));
builder.Services.Configure<OpcionesMockIdentity>(builder.Configuration.GetSection("ExternalServices:Mocks:Identity"));
builder.Services.Configure<OpcionesMockOrganizacion>(builder.Configuration.GetSection("ExternalServices:Mocks:Organizacion"));

var externalServices = builder.Configuration.GetSection(OpcionesServiciosExternos.Seccion).Get<OpcionesServiciosExternos>()
                      ?? new OpcionesServiciosExternos();

if (externalServices.Identity.Equals("mock", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IIdentityService, MockIdentityService>();
}
else
{
    // La implementacion real (SuperIdentityService) se habilita con D-01 (§13 de la especificacion).
    builder.Services.AddScoped<IIdentityService, MockIdentityService>();
}

if (externalServices.Organizacion.Equals("mock", StringComparison.OrdinalIgnoreCase))
{
    builder.Services.AddScoped<IOrganizacionService, MockOrganizacionService>();
}
else
{
    // La implementacion real (TalentoHumanoService) se habilita con D-02 (§13 de la especificacion).
    builder.Services.AddScoped<IOrganizacionService, MockOrganizacionService>();
}

builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationHandler, PoliticasAutorizacionHandler>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

var app = builder.Build();

if (authEnabled && !simularAuth)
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

if (authEnabled || simularAuth)
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapControllers();

// ---------------------------------------------------------------------------
// Migraciones y seeders (solo en ambientes de desarrollo: en produccion se aplican
// con `dotnet ef database update` en el pipeline de despliegue).
// ---------------------------------------------------------------------------
if (app.Environment.IsDevelopment() && app.Configuration.GetValue("Seed:EjecutarAlIniciar", true))
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    // Las pruebas de integracion usan el proveedor en memoria, que no admite migraciones.
    if (db.Database.IsRelational())
    {
        await db.Database.MigrateAsync();
    }

    var incluirDemo = app.Configuration.GetValue("Seed:EjecutarDemo", true);
    await SeedDatos.AplicarAsync(db, incluirDemo);

    logger.LogInformation("Base de datos migrada y seeders aplicados. Demo: {Demo}", incluirDemo);
}

app.Run();

/// <summary>
/// Punto de entrada de la API. Se declara publico para que las pruebas de integracion
/// (<c>WebApplicationFactory&lt;Program&gt;</c>) puedan levantar la aplicacion completa.
/// </summary>
public partial class Program
{
}
