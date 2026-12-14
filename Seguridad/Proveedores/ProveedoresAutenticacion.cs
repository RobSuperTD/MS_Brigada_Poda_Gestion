using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;

using BrigadaDePoda.Api.Authentication;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Mocks;

namespace BrigadaDePoda.Api.Seguridad.Proveedores;

/// <summary>
/// Proveedor de autenticación **fake**: usuarios simulados para desarrollo local.
/// No depende de SuperIdentity; además resuelve la identidad y la estructura organizacional
/// a partir de la misma lista de usuarios simulados.
/// </summary>
public class ProveedorAutenticacionFake : IProveedorAutenticacion
{
    public const string NombreEsquema = "Fake";

    public string Nombre => SeleccionProveedorAutenticacion.ProveedorFake;

    public string Esquema => NombreEsquema;

    public void ConfigurarEsquema(AuthenticationBuilder builder, IConfiguration configuracion)
    {
        builder.AddScheme<OpcionesAutenticacionFake, AutenticacionFakeHandler>(
            NombreEsquema,
            options => configuracion.GetSection(OpcionesAutenticacionFake.Seccion).Bind(options));
    }

    public void ConfigurarServicios(IServiceCollection services, IConfiguration configuracion)
    {
        // La identidad y la organización salen de los mismos usuarios simulados: una sola
        // fuente de verdad para el rol, el comité y la relación jefe-colaborador.
        services.AddScoped<IIdentityService, Servicios.Externos.Mocks.IdentidadFakeService>();
        services.AddScoped<IOrganizacionService, Servicios.Externos.Mocks.OrganizacionFakeService>();
    }
}

/// <summary>
/// Proveedor de autenticación **SuperIdentity**: valida el token JWT emitido por
/// SuperIdentity (JWKS) y es el proveedor por defecto de la aplicación.
/// </summary>
public class ProveedorAutenticacionSuperIdentity : IProveedorAutenticacion
{
    public string Nombre => SeleccionProveedorAutenticacion.ProveedorSuperIdentity;

    public string Esquema => JwtBearerDefaults.AuthenticationScheme;

    public void ConfigurarEsquema(AuthenticationBuilder builder, IConfiguration configuracion)
    {
        var issuer = configuracion["Auth:Issuer"] ?? "superidentity";
        var audience = configuracion["Auth:Audience"];
        var jwksUrl = configuracion["SuperIdentity:JwksUrl"];
        var superIdentityUrl = configuracion["SuperIdentity:Url"];
        var superIdentityAppToken = configuracion["SuperIdentity:AppToken"];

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

        // El resolutor se crea una vez (cache de las claves publicas de SuperIdentity).
        JwksSigningKeyResolver? resolutorJwks = null;
        builder.Services.AddSingleton<JwksSigningKeyResolver>(sp =>
            resolutorJwks = new JwksSigningKeyResolver(jwksUrl, sp.GetRequiredService<IHttpClientFactory>()));

        builder.AddJwtBearer(options =>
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
                IssuerSigningKeyResolver = (_, _, _, _) => resolutorJwks!.GetSigningKeys(),
                RoleClaimType = "rol"
            };

            // Un 401 sin explicación es imposible de diagnosticar: se registra el motivo (audiencia, firma,
            // vencimiento…). El mensaje de la excepción nunca incluye el token.
            options.Events = new JwtBearerEvents
            {
                OnAuthenticationFailed = contexto =>
                {
                    contexto.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
                        .CreateLogger("Autenticacion")
                        .LogWarning("Token rechazado ({Tipo}): {Motivo}", contexto.Exception.GetType().Name, contexto.Exception.Message);
                    return Task.CompletedTask;
                }
            };
        });
    }

    public void ConfigurarServicios(IServiceCollection services, IConfiguration configuracion)
    {
        // La identidad y la organización reales (D-01 / D-02) se conectan aquí; mientras
        // tanto siguen los mocks configurados en `ExternalServices`.
        services.Configure<OpcionesServiciosExternos>(
            configuracion.GetSection(OpcionesServiciosExternos.Seccion));
        services.Configure<OpcionesMockIdentity>(
            configuracion.GetSection("ExternalServices:Mocks:Identity"));
        services.Configure<OpcionesMockOrganizacion>(
            configuracion.GetSection("ExternalServices:Mocks:Organizacion"));

        services.AddScoped<IIdentityService, Servicios.Externos.Mocks.MockIdentityService>();
        services.AddScoped<IOrganizacionService, Servicios.Externos.Mocks.MockOrganizacionService>();
    }
}
