# MS Brigada de Poda - Backend

API .NET 8 de la aplicación **Brigada de Poda**.

## Stack

- .NET 8 (ASP.NET Core Web API)
- JWT Bearer + validación de firma via JWKS de SuperIdentity
- Entity Framework Core 8 + Npgsql (**PostgreSQL 18.6**)
- Swashbuckle (Swagger en Development)

## Estructura

```
MS_Brigada_Poda_Gestion/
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

Esquema conforme al **Gobierno de Datos**. Todas las tablas (y el historial de migraciones) viven en el schema propio
**`brigada_poda_gestion`** (`AppDbContext.Esquema`), nunca en `public`, para no chocar con otros schemas de la base:

- Todo en **minúscula y `snake_case`**, sin comillas ni símbolos, en **singular** y sin tildes ni «ñ»; sin preposiciones ni
  conjunciones; sin las palabras `numero`, `clave` ni `codigo`.
- Las tablas llevan el **prefijo del schema**, `bpg_` (PostgreSQL organiza todo en una sola base): `bpg_propuesta`,
  `bpg_evento_propuesta`, `bpg_decision_jefe`. Si hubiera funciones o triggers, `bpg_ft_*` y `bpg_tr_*`; el historial de migraciones es
  `bpg_migracion` (`mig_id_migracion`, `mig_version_producto`).
- Campos con prefijo de 3 letras derivado del nombre de la tabla: `pre_id_propuesta`, `evt_id_evento_propuesta`,
  `dec_id_decision_jefe`, `ola_id_ola`.
- PK `<PREFIJO>_id_<TABLA>`; FK con doble prefijo (`evt_pre_id_propuesta`, `dec_sol_id_solicitud_aprobacion`).
- Identificadores = `ID`; el campo que describe a un ID lleva el nombre del objeto, **no** `NOMBRE_x` (`pre_lider`, no
  `pre_nombre_lider`); numéricos no-ID con `CANTIDAD`/`VALOR`.
- Restricciones e índices: `pk_<tabla>`, `fk_<tabla>_<columna>`, `ix_/ux_<tabla>_<columnas>` (EF Core los nombra por defecto
  con mayúsculas; `AppDbContext.AplicarNomenclaturaDeObjetos` los corrige).
- Bloque de auditoría de 6 campos en cada tabla (`*_usuario_creacion`, `*_fecha_creacion`,
  `*_usuario_modificacion`, `*_fecha_modificacion`, `*_estado`, `*_fecha_insercion`).
- **Nunca** hay `DELETE`: el borrado lógico es `*_estado = false`.
- Las personas **no** se persisten aquí: se referencian por documento (`*_id_documento_*`).

## Desarrollo local

```bash
docker compose up -d                                                          # PostgreSQL 18.6 (base brigada_de_poda)
dotnet run --project BrigadaDePoda.Api.csproj -- --migrar --seed               # una sola vez (o al cambiar el modelo): migra, siembra y termina
dotnet run --project BrigadaDePoda.Api.csproj                                  # el servicio: no migra, no siembra, no consulta nada al arrancar
```

**Migraciones y seeders no corren al iniciar el servicio**, en ningún ambiente: son tareas puntuales que se piden de forma explícita.

| Comando | Qué hace (y termina) |
|---|---|
| `dotnet run … -- --migrar` | aplica las migraciones pendientes (también sirve `dotnet ef database update`) |
| `dotnet run … -- --seed` | carga catálogos y parámetros (idempotente) |
| `dotnet run … -- --seed-demo` | lo anterior más los datos de demostración |

Existen los interruptores `"Database": { "MigrarAlIniciar": false }` y `"Seed": { "EjecutarAlIniciar": false, "EjecutarDemo": false }` (apagados por
defecto) para quien de verdad los necesite al arrancar. Para que el log no se llene de SQL, `Microsoft.EntityFrameworkCore.Database.Command` va en
`Warning` en `appsettings*.json` (ponerlo en `Information` muestra cada consulta).

### Despliegue con DBA (producción)

El usuario de la aplicación (`usr_mantenimiento`) solo **lee y escribe** datos; no crea objetos. El DBA crea el schema, las
tablas y los permisos con **`Database/dba/01_brigada_poda_gestion.sql`** (se ejecuta una
vez, con el rol dueño, sobre la base de la aplicación; también registra la migración en
`brigada_poda_gestion."__EFMigrationsHistory"`). **Tanda 4:** sobre una base que ya tiene el 01, el DBA ejecuta además **`Database/dba/03_tanda_cuatro.sql`**
(una vez, después del 01; una sola transacción; solo agrega columnas y amplía dos `CHECK`, no toca datos). **ID de respuesta de texto:**
`RES_ID_RESPUESTA` de Snowflake pasó de `NUMBER` a `VARCHAR` (el formulario trae «13»; el histórico, «EI-114» o «NO-246»), así que el DBA ejecuta además
**`Database/dba/05_id_respuesta_texto.sql`** (una vez, después del 04 o del consolidado 03_04, y **antes** de desplegar la versión nueva): pasa
`bpg_propuesta.pre_id_respuesta_formulario` de `bigint` a `varchar(50)` conservando los valores. Permisos: `SELECT, INSERT, UPDATE` (sin `DELETE`: el Gobierno de Datos
prohíbe el borrado físico). La API no migra ni siembra al arrancar; los catálogos se cargan una vez con `-- --seed` (idempotente) usando ese mismo usuario.

`Database/dba/02_verificar_nomenclatura.sql` (solo lectura) lista los objetos que incumplan estas reglas; debe devolver cero filas.
Permisos: el script crea el rol `rol_mantenimiento` (Gobierno de Datos: `rol_<usuario>`), le da los permisos y se lo asigna a
`usr_mantenimiento`.

Si cambia el modelo, se agrega una migración (`dotnet ef migrations add <Nombre>`) y se regenera el script del DBA con
`dotnet ef migrations script <migración_anterior> <nueva>` (para una base nueva: `dotnet ef migrations script 0 <última>`).

### Autenticación real con SuperIdentity en desarrollo

Con `Auth:Proveedor = superidentity` (o sin la clave) la API valida el token de SuperIdentity (JWKS) y las rutas
`/api/auth/*` son el proxy hacia `MS_SuperIdentity`; la cabecera `X-Usuario-Fake` deja de funcionar. Hacen falta
`SuperIdentity:Url`, `SuperIdentity:AppToken`, `SuperIdentity:JwksUrl`, `Auth:Issuer` y `Auth:Audience` (debe coincidir con
el `aud` del token: **`BRIGADA PODA`**, tal como lo emite SuperIdentity; con otro valor toda petición da 401). El frontend debe tener `environment.auth.fake = false` (valor por defecto) para usar el login real.
Para volver al modo simulado: `Auth:Proveedor = fake` en el backend y `fake: true` en `environment.ts` del frontend.

### Autenticación simulada (solo Development)

`Auth:Proveedor = fake` (en `appsettings.Development.json`) reemplaza a SuperIdentity con usuarios simulados:

```jsonc
"Auth": { "Proveedor": "fake", "Fake": {
  "UsuarioPorDefecto": "<cédula>", "ClaveFirma": "<clave larga solo de desarrollo>",
  "Usuarios": [ { "Documento": "<cédula>", "Nombre": "…", "Rol": "COMITE | COLABORADOR | JEFE | JEFE_COMITE", "EsMiembroComite": true } ] } }
```

El login es por cédula (sin doble factor). La cabecera `X-Usuario-Fake: <cédula>` cambia de actor en cada petición
(curl y pruebas). Cada rol simulado recibe sus permisos, incluidos los códigos `GESTIONAR_PROPUESTAS_PODA` (comité) y
`GESTIONAR_PROPUESTAS_PODA_LIDER` (todos); con `Permisos` explícitos se declaran a mano. **Use solo datos sintéticos**
(cédulas inventadas): estos archivos no se versionan, pero las cédulas de personas reales no deben copiarse al código ni a las pruebas.

## Flujo nuevo (tanda 3): propuestas leídas de Snowflake

La app **ya no guarda ni sincroniza el contenido** de las propuestas: lo lee de Snowflake
(`DB_MANTENIMIENTO.BRIGADA_DE_PODA.MAN_BDP_RESPUESTA_FORMULARIO`, lo carga un ETL externo) y solo
**gestiona**: la ficha de gestión (`propuesta`, creada de forma perezosa con la primera actualización),
decisiones, impacto, cierre, líder, responsable, proyectos, seguimientos y la línea de tiempo
(`evento_propuesta`, inmutable por trigger). El `id` público de una propuesta es el **ID de respuesta de Forms**.
Especificación: `../docs/correcciones_especificaciones_3.md` y, desde la **tanda 4**, `../docs/correcciones_especificaciones_4.md` (que reemplaza lo que
contradiga: estado «En seguimiento», líderes de la estructura organizacional, rechazo de asignación, impacto en tres momentos, seguimientos solo de
la brigada y mover proyectos de tipo) y `anexo_matriz_decision.md` (100 combinaciones).

Estados: `nueva → en_revision → en_proceso → en_seguimiento → cerrada`. Decisión final `eliminar` o `mantener` → `en_seguimiento` (con un seguimiento
automático a 30 días: primer día hábil igual o posterior, 09:00 de Bogotá, ver `Seguimiento:Dias` y `Seguimiento:Hora`); `simplificar` → `en_proceso`
hasta que la brigada la pase a seguimiento. Ninguna decisión cierra sola: el cierre (impacto y cierre) lo hace la brigada desde `en_seguimiento`.

El flujo heredado (formulario dentro de la app, olas, aprobación del jefe…) **no se borró**: queda detrás de
`Funcionalidades:*`, todo **apagado por defecto**. Con `Funcionalidades:FormularioPoda=true` las rutas
`/api/propuestas*` vuelven al comportamiento anterior (los controladores se eligen por ese flag).
`GET /api/config/funcionalidades` entrega los flags al frontend.

### Endpoints del flujo nuevo

| Método | Ruta | Permiso |
|---|---|---|
| `GET` | `/api/propuestas?alcance=backlog\|lider&…` | brigada (923) / líder (924) |
| `GET` | `/api/propuestas/{id}` y `/{id}/eventos` | brigada, o el líder de esa propuesta (vista anónima) |
| `PATCH` | `/api/propuestas/{id}/decision-brigada` · `/responsable` · `/lider` · `/clasificacion` | brigada |
| `PATCH` | `/api/propuestas/{id}/decision-lider` | líder de la propuesta (guardado o derivado por jerarquía): `{ camino, justificacion, cantidadPersonas, horasMes }` (todo obligatorio; horas **por persona**) |
| `POST` | `/api/propuestas/{id}/rechazar-asignacion` | líder de la propuesta: `{ justificacion, documentoNuevoLider }` (sin el nuevo líder si llegó por un proyecto: vuelve a la brigada). Responde `{ rechazada: true }` |
| `POST` | `/api/propuestas/{id}/pasar-seguimiento` · `/cerrar` · `/comentarios` | brigada. `/cerrar` recibe `{ cantidadPersonas, horasMes }` (obligatorios siempre) y cancela los seguimientos pendientes |
| `GET` | `/api/lideres` | 923 o 924: los jefes de la estructura organizacional que son personal activo (sin correos) |
| `POST` | `/api/proyectos/mover-tipo` | brigada: `{ ids, idTipoProyecto }`; resultado por proyecto, no toca al líder |
| `PUT` | `/api/propuestas/{id}/proyecto` | brigada: un solo proyecto por propuesta, reemplaza el anterior (R-PRY-02/03/04); índice único en la base |
| `POST` | `/api/propuestas/bulk/{responsable\|proyecto\|decision-brigada}` | brigada (cada propuesta en su transacción; un mensaje de Slack por destinatario) |
| `GET/POST/PUT/DELETE` | `/api/tipos-proyecto`, `/api/proyectos` | escribe la brigada; `DELETE` inactiva |
| `GET/POST/PUT`, `PATCH …/estado` | `/api/seguimientos` | escribe solo la brigada (siempre sobre una propuesta); el líder ve en solo lectura los de sus propuestas en los que está involucrado |
| `GET` | `/api/personas?q=` · `/api/miembros-brigada` | brigada (nunca devuelve correos) |
| `POST` | `/api/admin/propuestas/refrescar` | brigada (invalida el caché de Snowflake; informa fichas huérfanas) |
| `GET` | `/api/me` | autenticado: `permisos[]` por **código** y `roles[]` por nombre |

Errores nuevos: `FUNCIONALIDAD_DESHABILITADA` (404), `DECISION_FINAL_EXISTENTE` (409), `IMPACTO_REQUERIDO` (422),
`LIDER_REQUERIDO` (422), `CONFIRMACION_NO_PENDIENTE` (409), `CONFIRMACION_MISMO_DECISOR` (403),
`PROYECTO_DUPLICADO` (409), `TIPO_PROYECTO_SEMILLA` (409), `PROYECTO_INVALIDO` (422), `UN_PROYECTO_POR_PROPUESTA` (422), `SEGUIMIENTO_CERRADO` (409),
`FUENTE_NO_DISPONIBLE` (503). Tanda 4: `LIDER_INVALIDO` (422: fuera de la lista de líderes o el autor), `JUSTIFICACION_REQUERIDA` (422), `ESTIMACION_REQUERIDA` (422),
`PROPUESTA_CERRADA` (409), `SIN_PERMISO` (403, seguimientos), `EN_USO` (409). **Se retira** `PATCH /api/propuestas/{id}/impacto`.

### Autorización

Solo por **permisos de SuperIdentity** (aplicación 58), nunca por el nombre del rol: `GESTIONAR_PROPUESTAS_PODA`
(#923, brigada y administrador → `propuesta.gestionar`) y `GESTIONAR_PROPUESTAS_PODA_LIDER` (#924, todos los roles →
`propuesta.gestionar_lider`; el 924 no da acceso a ninguna propuesta por sí solo: hay que ser su líder). Se leen del
claim `permisos`. El token real trae **ids numéricos** (`"permisos":[890,924]`, rol `"rol":"Colaborador"`), así que las
políticas aceptan el nombre interno, el código o el id (923/924); `/api/me` los devuelve como códigos.

### Configuración (`appsettings*.json`, **nunca se versionan**)

```jsonc
{
  "Funcionalidades": { "FormularioPoda": false, "EdicionAutor": false, "Olas": false, "AprobacionJefe": false,
                       "MisPropuestas": false, "DerivacionCamino": false, "CambioEstadoManual": false, "CaminoDecidido": false,
                       "SeguimientosProyecto": false },
  "Seguimiento": { "Dias": 30, "Hora": "09:00" },        // seguimiento automático al entrar a «En seguimiento» (hora de Bogotá)
  "Propuestas": { "UmbralEventosAlerta": 20 },           // desde aquí el contador de eventos marca «Posible reproceso

  // Cada fuente: "mock" (datos sintéticos, por defecto) o la real.
  "ExternalServices": {
    "Identity": "mock",               // personas (nombre/cargo/área de la base de personas + pertenencia a la brigada; sin correo)
    "RespuestasFormulario": "mock",   // snowflake
    "PersonasActivas": "mock",        // postgres  (tta_tabla_colaborador, último corte, ACTIVO)
    "Organizacion": "mock",           // sqlserver (VW_ESTRUCTURA_FILTRADA: jefe inmediato)
    "MiembrosBrigada": "mock",        // mock = sin miembros; sqlserver (DB_GestionRoles: aplicación 58, rol 303)
    "Slack": "mock"                   // real (exige Mensajeria:UrlBase y SuperIdentity:AppToken; si faltan usa el simulado)
  },

  "ConnectionStrings": {
    "Default": "Host=…;Database=brigada_de_poda;…",   // gestión (PostgreSQL)
    "PersonasActivas": "Host=…",                      // PostgreSQL de talento humano (solo lectura)
    "SqlServer": "Server=…;Database=…"                // solo lectura
  },

  "Snowflake": { "Account": "", "User": "", "Role": "", "Warehouse": "", "PrivateKeyFile": "", "PrivateKeyPassphrase": "" },
  "Propuestas": { "CacheMinutos": 5 },
  "Personas": { "CacheMinutos": 10 }, "Organizacion": { "CacheMinutos": 10 }, "Brigada": { "CacheMinutos": 5 },

  "SuperIdentity": { "IdAplicacion": 58, "Roles": { "MiembroBrigada": 303 }, "AppToken": "" },
  "Mensajeria": { "UrlBase": "https://…/MS_Mensajeria/Api", "TimeoutSegundos": 10 },
  "Slack": { "CorreoPruebas": "", "UrlApp": "https://…/Brigada_Poda_Gestion/" }
}
```

- `Slack:CorreoPruebas`: si tiene valor, **todos** los DM van a ese correo (con el destinatario original en el texto).
  En producción debe quedar **vacío**; `GET /api/health` informa `slackModoPruebas`.
- Snowflake autentica con **par de llaves** (JWT); el `.p8` no se versiona (`*.p8` está ignorado).
- Las cuentas de solo lectura (SQL Server, Snowflake) y el `GRANT SELECT` sobre `tta_tabla_colaborador` para el
  usuario de la app son prerrequisitos de producción.

### Avisos por Slack

DM por correo vía MS_Mensajeria (`POST {UrlBase}/Mensajeria/EnviarSlack`, header `App-Token`), **síncronos tras
confirmar el cambio**: sin cola, outbox ni reintentos. El correo sale siempre de `clb_correoorganizacional` por cédula;
sin correo no se llama al servicio y queda `notificacion_slack` `fallida` (`SIN_CORREO`). El autor no recibe enlace ni
nombres; al líder nunca le llega la identidad del autor. Un fallo de Slack nunca revierte ni falla la operación.

Se avisa a **las partes involucradas**, incluso a quien ejecutó la acción:

| Evento | Recibe aviso |
|---|---|
| Responsable asignado o reasignado | el responsable (y el líder, si en la misma operación se le asignó por jerarquía) |
| Líder asignado o cambiado | el líder |
| La brigada pide **aclarar el procedimiento** (decisión neutral, sin confirmación) | el líder y el responsable (no el autor), solo cuando pasa a «aclarar» |
| Decisión final (y cierre) | el autor, el líder y el responsable; con `eliminar`/`mantener` dice cuándo es el primer seguimiento |
| **Pasar a seguimiento** (tanda 4) | el líder y el responsable |
| **Rechazo de asignación** (tanda 4) | con reasignación: el responsable (el nuevo líder recibe «te asignaron»); por proyecto: el responsable o, si no hay, toda la brigada. Siempre con la justificación, solo para la brigada |

El **responsable nunca se asigna solo**: queda vacío hasta que la brigada lo asigna, y mientras no exista no recibe avisos.
Una persona con varios avisos en la misma operación recibe un solo mensaje (el más completo).

### Pruebas

```bash
dotnet test tests/MS_Brigada_Poda_Gestion.Tests          # ~700 pruebas; la matriz de decisión (180 casos) sale del anexo
dotnet test tests/MS_Brigada_Poda_Gestion.Tests --filter "FullyQualifiedName~.E2E."   # 99 casos e2e de negocio (../docs/casos_de_prueba_e2e.md)
```

Hay pruebas **opcionales** contra las fuentes reales, activadas por variables de entorno
(`BDP_SF_ACCOUNT/USER/ROLE/WAREHOUSE/KEYFILE` para Snowflake, `BDP_SQL_CONN` para SQL Server y `BDP_PG_PERSONAS` para la
base de empleados en PostgreSQL; solo lecturas, imprimen únicamente conteos). Además, `SlackRealTests` envía **un** DM de
prueba a `Slack:CorreoPruebas` por MS_Mensajeria si están `BDP_SLACK_ENVIAR=1`, `BDP_SLACK_URL`, `BDP_SLACK_TOKEN` y
`BDP_SLACK_CORREO`.

Las pruebas de integración son **herméticas**: la fábrica fija el proveedor `fake` y todas las fuentes en `mock` como
ajustes del host, de modo que no dependen del `appsettings.Development.json` local (que puede apuntar a SuperIdentity y a
fuentes reales). Pasan igual sin ningún `appsettings`.

## API del flujo heredado (solo con `Funcionalidades:FormularioPoda=true`)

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
`Mock*` por defecto; el cambio a la fuente real es solo DI: `ExternalServices:Identity=personas`
(`PersonasIdentityService`: nombre, cargo, área y subárea de la base de personas y pertenencia a la brigada de
SuperIdentity; **nunca el correo**) y `ExternalServices:Organizacion=sqlserver`.
Detalle de las dependencias en `docs/especificaciones.md` §13.

`IIdentityService` expone tres operaciones: `ObtenerPersonaAsync`, `EsMiembroComiteAsync` y
`ObtenerDocumentosPorAreaAsync` (para el filtro por área/subárea del backlog). El contrato no
cambia al conectar SuperIdentity: la implementación real debe resolverlas contra la fuente.

## Autenticación (SuperIdentity)

`AuthController` es un proxy transparente hacia `MS_SuperIdentity`: `validar-usuario`,
`enviar-token`, `verificar-token`, `login-directo`, `refresh`, `silent`, `cerrar-sesion`.
La protección de negocio se activa con `Auth:Enabled = true` (filtro `AuthorizeFilter` global
salvo `[AllowAnonymous]`), validando el token contra el JWKS de SuperIdentity.
