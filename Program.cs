using System.Threading.RateLimiting;
using BrigadaDePoda.Api.Authentication;
using BrigadaDePoda.Api.Data;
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

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo { Title = "Brigada de Poda API", Version = "v1" });
});

builder.Services.AddHttpClient<ISuperIdentityClient, SuperIdentityClient>()
    .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { UseCookies = false });

if (authEnabled)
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

    builder.Services.AddAuthorization();
}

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

var postgresConnectionString = builder.Configuration.GetConnectionString("Default");
if (!string.IsNullOrWhiteSpace(postgresConnectionString))
{
    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(postgresConnectionString));
}

var app = builder.Build();

if (authEnabled)
{
    app.Services.GetRequiredService<JwksSigningKeyResolver>();
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseCors();

app.UseRateLimiter();

if (authEnabled)
{
    app.UseAuthentication();
    app.UseAuthorization();
}

app.MapControllers();

app.Run();
