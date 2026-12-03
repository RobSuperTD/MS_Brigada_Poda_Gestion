# MS Brigada de Poda - Backend

API .NET 8 de la aplicación **Brigada de Poda**.

## Stack

- .NET 8 (ASP.NET Core Web API)
- JWT Bearer + validación de firma via JWKS de SuperIdentity
- Entity Framework Core 8 + Npgsql (**PostgreSQL 18.6**)
- Swashbuckle (Swagger en Development)

## Estructura

```
MS_Brigada_De_Poda/
├── Authentication/                 # SuperIdentity (login, OTP, refresh, silent, JWKS)
│   ├── DTOs/
│   ├── ISuperIdentityClient.cs
│   ├── SuperIdentityClient.cs
│   └── JwksSigningKeyResolver.cs
├── Controllers/
│   ├── AuthController.cs           # proxy de SuperIdentity
│   ├── PropuestasController.cs     # flujo principal de propuestas
│   ├── OlasController.cs
│   ├── CatalogosController.cs
│   ├── ParametrosController.cs
│   ├── OrganizacionController.cs   # mock de estructura organizacional
│   ├── MeController.cs             # perfil y permisos
│   └── HealthController.cs
├── Data/
│   ├── AppDbContext.cs
│   ├── AppDbContextFactory.cs      # design-time (migraciones)
│   ├── Migraciones/                # migraciones EF Core
│   └── Seeds/SeedDatos.cs          # seeders de catálogos, parámetros y demo
├── Domain/
│   ├── Entidades/                  # Propuesta, Ola, EventoPropuesta, DecisionJefe, catálogos...
│   ├── Enumeraciones/              # estados del flujo (constantes de dominio)
│   └── Servicios/                  # CalculadoraHoras, CalculadoraCriticidad, ResolutorOla
├── Dtos/                           # requests/responses (camelCase, sin prefijo de BD)
├── Middleware/ManejadorExcepciones.cs
├── Seguridad/                      # ICurrentUser, permisos, policies, auth simulada (dev)
├── Servicios/                      # casos de uso (PropuestaService, OlaService, CatalogoService)
│   └── Externos/                   # IIdentityService, IOrganizacionService (+ Mocks, + Real)
├── Properties/launchSettings.json
├── Dockerfile
└── docker-compose.yml              # PostgreSQL 18.6 para desarrollo local
```

## Base de datos y nomenclatura

Esquema conforme al **Gobierno de Datos** (`db_brigada_poda`, esquema `public`):

- Tablas `snake_case` en **singular** y sin tildes: `propuesta`, `evento_propuesta`, `decision_jefe`.
- Campos con prefijo de 3 letras derivado del nombre de la tabla: `pre_id_propuesta`, `evt_id_evento`,
  `dec_id_decision_jefe`, `ola_id_ola`.
- PK `<PREFIJO>_id_<TABLA>`; FK con doble prefijo (`evt_pre_id_propuesta`, `dec_sol_id_solicitud_aprobacion`).
- Identificadores = `ID`; numéricos no-ID con `CANTIDAD`/`VALOR`.
- Bloque de auditoría de 6 campos en cada tabla (`*_usuario_creacion`, `*_fecha_creacion`,
  `*_usuario_modificacion`, `*_fecha_modificacion`, `*_estado`, `*_fecha_insercion`).
- **Nunca** hay `DELETE`: el borrado lógico es `*_estado = false`.
- Las personas **no** se persisten aquí: se referencian por documento (`*_id_documento_*`).

## Desarrollo local

```bash
docker compose up -d                      # PostgreSQL 18.6 (base brigada_de_poda)
dotnet ef database update                 # aplica migraciones
dotnet run --project BrigadaDePoda.Api.csproj
```

Al arrancar en `Development` la API ejecuta `MigrateAsync()` y los **seeders**
(catálogos, parámetros y datos demo). Se controlan con:

```jsonc
"Seed": { "EjecutarAlIniciar": true, "EjecutarDemo": true }
```

### Autenticación simulada (solo Development)

Para ejercitar el flujo completo sin SuperIdentity:

```jsonc
"Auth": { "Simular": true, "Simulado": { "Documento": "1000000301", "Rol": "COMITE" } }
```

La cabecera `X-Usuario-Simulado: <documento>` permite cambiar de actor en cada petición
(colaborador, comité o jefe inmediato).

## API del flujo principal

| Método | Ruta | Descripción |
|---|---|---|
| `GET` | `/api/health` | Estado + origen de los servicios externos (`mock`/`real`) |
| `GET` | `/api/me` | Perfil, atributos (comité/jefe) y permisos |
| `GET` | `/api/catalogos/{tipo}` | Catálogos maestros |
| `POST` | `/api/propuestas` | Crear propuesta (calcula horas y asocia la Ola vigente) |
| `GET` | `/api/propuestas?alcance=mio\|equipo\|backlog` | Listado por alcance con filtros combinables |
| `GET` | `/api/propuestas/resumen?alcance=...` | Resumen estadístico del alcance (tarjetas del backlog) |
| `GET` | `/api/propuestas/{id}` | Detalle + línea de tiempo + decisiones |
| `PATCH` | `/api/propuestas/{id}` | Complementar (autor) |
| `PATCH` | `/api/propuestas/{id}/clasificacion` | Clasificación del Comité |
| `POST` | `/api/propuestas/{id}/acciones` | Acción a tomar (pasa a `en_progreso`) |
| `PATCH` | `/api/propuestas/{id}/estado` | Cambio de estado |
| `POST` | `/api/propuestas/{id}/solicitud-aprobacion` | Solicita aprobación al jefe |
| `POST` | `/api/propuestas/{id}/decision` | Aprobar/rechazar (justificación obligatoria) |
| `GET` | `/api/propuestas/aprobaciones/pendientes` | Solicitudes abiertas dirigidas al jefe (anónimas) |
| `PATCH` | `/api/propuestas/{id}/duplicado` | Asignar grupo de duplicados (R-DUP) |
| `GET` | `/api/propuestas/duplicados` | Grupos de duplicados: horas reportadas vs. sin duplicar |
| `POST` | `/api/propuestas/acciones-masivas` | Acción en bloque sobre varias propuestas |
| `GET/POST/PATCH` | `/api/olas` | Olas (reglas R-OLA-01..08) |
| `GET` | `/api/organizacion/estructura` | Estructura organizacional (mock) |

El alcance `equipo` devuelve el DTO **anónimo** (`PropuestaJefeResponse`): ningún dato de
identidad del autor viaja en la respuesta.

### Filtros combinables del listado

`estado`, `busqueda`, `caminoDecidido`, `caminoSugerido`, `criticidad`, `proceso`, `area`,
`subarea`, `grupoDuplicadoId`, `requiereAprobacion`, `horasMesMin`, `horasMesMax`, `desde`,
`hasta` y `orden` (`fecha`, `horas`, `criticidad`).

`area` y `subarea` son atributos de la **identidad del autor**: se resuelven contra
`IIdentityService.ObtenerDocumentosPorAreaAsync` y se traducen a un conjunto de documentos;
no se persisten en la propuesta.

### Acciones masivas

`POST /api/propuestas/acciones-masivas` aplica `estado`, `accion` o `aprobacion` a un conjunto
de propuestas y devuelve el resultado **por propuesta** (las que fallan no revierten las demás).

### Códigos de error relevantes

| HTTP | `code` | Cuándo |
|---|---|---|
| 409 | `OLA_EN_CURSO` | Hay una ola en curso; el `details` trae `olaId` y `olaNombre` |
| 409 | `JEFE_NO_ENCONTRADO` | El autor no tiene jefe inmediato (la propuesta queda para seguimiento manual) |
| 409 | `AUTORES_DISTINTOS` | El grupo de duplicados ya tiene propuestas de otros autores |
| 422 | `JUSTIFICACION_REQUERIDA` | La justificación del jefe es menor de 10 caracteres |

## Servicios externos (mock-first)

`IIdentityService` (identidad/rol) e `IOrganizacionService` (jefe inmediato) se implementan con
`Mock*` en v1; el cambio a la fuente real es solo DI (`ExternalServices:Identity|Organizacion`).
Detalle de las dependencias en `docs/especificaciones.md` §13.

`IIdentityService` expone tres operaciones: `ObtenerPersonaAsync`, `EsMiembroComiteAsync` y
`ObtenerDocumentosPorAreaAsync` (para el filtro por área/subárea del backlog). El contrato no
cambia al conectar SuperIdentity: la implementación real debe resolverlas contra la fuente.

## Autenticación (SuperIdentity)

`AuthController` es un proxy transparente hacia `MS_SuperIdentity`: `validar-usuario`,
`enviar-token`, `verificar-token`, `login-directo`, `refresh`, `silent`, `cerrar-sesion`.
La protección de negocio se activa con `Auth:Enabled = true` (filtro `AuthorizeFilter` global
salvo `[AllowAnonymous]`), validando el token contra el JWKS de SuperIdentity.
