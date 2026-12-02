# MS Brigada de Poda - Backend

API .NET 8 de la aplicacion **Brigada de Poda**.

## Stack

- .NET 8 (ASP.NET Core Web API)
- JWT Bearer + validacion de firma via JWKS de SuperIdentity
- Entity Framework Core + Npgsql (PostgreSQL)
- Swashbuckle (Swagger en Development)

## Estructura

```
MS_Brigada_De_Poda/
├── Authentication/
│   ├── DTOs/                     # LoginDirecto, ValidarUsuario, EnviarToken, VerificarToken
│   ├── ISuperIdentityClient.cs  # Contrato del microservicio SuperIdentity
│   ├── SuperIdentityClient.cs   # Cliente HTTP (App-Token) hacia SuperIdentity
│   └── JwksSigningKeyResolver.cs# Cache de llaves publicas JWKS (1 h)
├── Controllers/
│   ├── AuthController.cs         # Proxy de los endpoints de SuperIdentity
│   └── HealthController.cs
├── Data/
│   └── AppDbContext.cs           # DbContext de PostgreSQL
├── Properties/launchSettings.json
├── Dockerfile
└── Program.cs
```

## Autenticacion (SuperIdentity)

`AuthController` es un proxy transparente hacia `MS_SuperIdentity`:

| Endpoint                     | Metodo | SuperIdentity             |
| ---------------------------- | ------ | ------------------------- |
| `/api/auth/validar-usuario`  | POST   | `Api/Auth/ValidarUsuario` |
| `/api/auth/enviar-token`     | POST   | `Api/Auth/EnviarToken`    |
| `/api/auth/verificar-token`  | POST   | `Api/Auth/VerificarToken` |
| `/api/auth/login-directo`    | POST   | `Api/Auth/LoginDirecto`   |
| `/api/auth/refresh`          | POST   | `Api/Auth/RefreshToken`   |
| `/api/auth/silent`           | POST   | `Api/Auth/SilentLogin`    |
| `/api/auth/cerrar-sesion`    | POST   | `Api/Auth/CerrarSesion`   |

Las respuestas `Set-Cookie` se reenvian al frontend normalizando `Path=/` y eliminando `Domain`.

La proteccion de los endpoints de negocio se activa con `Auth:Enabled = true`:
un filtro global `AuthorizeFilter` protege todos los controllers salvo los que usan
`[AllowAnonymous]` (Auth y Health). Los tokens se validan contra el JWKS de SuperIdentity
con `ValidateIssuer`, `ValidateAudience`, `ValidateLifetime`, `ClockSkew = TimeSpan.Zero`
y `RoleClaimType = "rol"`.

### Rate limiting

- `auth-login`: 5 requests/minuto por IP.
- `auth-session`: 60 requests/minuto por IP.

## Configuracion (`appsettings.json`)

```jsonc
{
  "Auth": {
    "Enabled": true,
    "Issuer": "superidentity",
    "Audience": "Brigada_De_Poda"   // debe coincidir con el app registrado en SuperIdentity
  },
  "SuperIdentity": {
    "Url": "https://app.administracionsuper.com/Microservices/MS_SuperIdentity",
    "AppToken": "SET-VIA-ENVIRONMENT-VARIABLE",
    "JwksUrl": "https://app.administracionsuper.com/Microservices/MS_SuperIdentity/Api/Auth/.well-known/jwks.json"
  },
  "AllowedCorsOrigins": ["http://app.administracionsuper.com"],
  "ConnectionStrings": {
    "Default": "Host=localhost;Port=5432;Database=brigada_de_poda;Username=postgres;Password=postgres"
  }
}
```

> `SuperIdentity:AppToken` debe proveerse via variable de entorno o gestor de secretos.
> `appsettings.json` esta en `.gitignore`; `appsettings.example.json` es la plantilla.

## Comandos

```bash
dotnet restore
dotnet run --project BrigadaDePoda.Api.csproj   # http://localhost:5065
dotnet build
```

Swagger: `http://localhost:5065/swagger` (entorno Development).
