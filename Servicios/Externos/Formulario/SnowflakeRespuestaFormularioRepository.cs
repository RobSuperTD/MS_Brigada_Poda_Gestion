using System.Globalization;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Snowflake;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Externos.Formulario;

/// <summary>
/// Lee <c>MAN_BDP_RESPUESTA_FORMULARIO</c> de Snowflake con un caché en memoria (tanda 3 §3.3):
/// tabla pequeña que se lee completa; antes de releerla una consulta barata decide si cambió; una lectura
/// vacía o fallida nunca reemplaza el caché; si Snowflake cae se sirve el último caché marcado como
/// desactualizado.
/// </summary>
public sealed class SnowflakeRespuestaFormularioRepository : IRespuestaFormularioRepository
{
    /// <summary>Reintento tras un fallo, para no consultar a Snowflake en cada solicitud mientras está caído.</summary>
    public static readonly TimeSpan ReintentoTrasFallo = TimeSpan.FromSeconds(30);

    private static readonly string[] Columnas =
    {
        "RES_ID_RESPUESTA", "RES_FECHA_INICIO", "RES_FECHA_FINALIZACION", "RES_COLABORADOR", "RES_ID_COLABORADOR",
        "RES_ACTIVIDAD", "RES_TIPO_SITUACION", "RES_DESCRIPCION_SITUACION", "RES_FRECUENCIA",
        "RES_VECES_DIA", "RES_VECES_SEMANA", "RES_VECES_MES", "RES_VECES_ANIO", "RES_MINUTOS_VEZ", "RES_PERSONAS",
        "RES_AFECTADO", "RES_OTRA_AREA_INVOLUCRADA", "RES_HERRAMIENTA", "RES_CONTROL_LEGAL",
        "RES_CAMINO_SUGERIDO", "RES_IDEA_MEJORA"
    };

    private readonly ISnowflakeClient _cliente;
    private readonly OpcionesSnowflake _snowflake;
    private readonly OpcionesPropuestas _propuestas;
    private readonly TimeProvider _reloj;
    private readonly ILogger<SnowflakeRespuestaFormularioRepository> _log;
    private readonly SemaphoreSlim _candado = new(1, 1);

    private Estado? _estado;

    public SnowflakeRespuestaFormularioRepository(
        ISnowflakeClient cliente,
        IOptions<OpcionesSnowflake> snowflake,
        IOptions<OpcionesPropuestas> propuestas,
        TimeProvider reloj,
        ILogger<SnowflakeRespuestaFormularioRepository> log)
    {
        _cliente = cliente;
        _snowflake = snowflake.Value;
        _propuestas = propuestas.Value;
        _reloj = reloj;
        _log = log;
    }

    public async Task<InstantaneaRespuestas> ObtenerTodasAsync(CancellationToken cancellationToken = default)
    {
        var actual = _estado;
        if (actual is not null && Ahora() < actual.ProximaConsulta)
        {
            return actual.Instantanea;
        }

        await _candado.WaitAsync(cancellationToken);
        try
        {
            // Otro hilo pudo refrescar mientras esperábamos (single-flight).
            actual = _estado;
            if (actual is not null && Ahora() < actual.ProximaConsulta)
            {
                return actual.Instantanea;
            }

            try
            {
                return await RefrescarAsync(actual, cancellationToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                _log.LogError(ex, "No se pudo leer la tabla de respuestas del formulario en Snowflake.");

                if (actual is null)
                {
                    throw new ErrorNegocioException(
                        "FUENTE_NO_DISPONIBLE",
                        "No se pudo consultar las respuestas del formulario. Intente de nuevo en unos minutos.",
                        StatusCodes.Status503ServiceUnavailable);
                }

                var obsoleto = actual with
                {
                    Instantanea = actual.Instantanea with { Desactualizada = true },
                    ProximaConsulta = Ahora() + ReintentoTrasFallo
                };
                _estado = obsoleto;
                return obsoleto.Instantanea;
            }
        }
        finally
        {
            _candado.Release();
        }
    }

    public async Task<RespuestaFormulario?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var clave = IdRespuesta.Normalizar(id);
        if (clave is null)
        {
            return null;
        }

        var instantanea = await ObtenerTodasAsync(cancellationToken);
        return instantanea.PorId.TryGetValue(clave, out var respuesta) ? respuesta : null;
    }

    public InstantaneaRespuestas? UltimaLectura => _estado?.Instantanea;

    public void Invalidar()
    {
        var actual = _estado;
        if (actual is not null)
        {
            _estado = actual with { ProximaConsulta = DateTime.MinValue };
        }
    }

    private async Task<InstantaneaRespuestas> RefrescarAsync(Estado? anterior, CancellationToken cancellationToken)
    {
        var tabla = _snowflake.TablaCompleta;
        var ahora = Ahora();
        var vigencia = TimeSpan.FromMinutes(Math.Max(1, _propuestas.CacheMinutos));

        // Consulta barata: ¿cambió la tabla desde la última lectura?
        var firmaFilas = await _cliente.ConsultarAsync(
            $"SELECT COUNT(*) AS N, MAX(RES_ARCHIVO_HASH_SHA256) AS HASH, MAX(RES_FECHA_INSERCION) AS INSERCION FROM {tabla}",
            cancellationToken);
        var firma = FirmaDe(firmaFilas.FirstOrDefault());

        if (anterior is not null && firma == anterior.Firma)
        {
            var igual = anterior with
            {
                Instantanea = anterior.Instantanea with { ActualizadoEnUtc = ahora, Desactualizada = false },
                ProximaConsulta = ahora + vigencia
            };
            _estado = igual;
            return igual.Instantanea;
        }

        // Sin ORDER BY: RES_ID_RESPUESTA es texto y ordenaría «100» antes que «13». El orden natural se aplica abajo.
        var filas = await _cliente.ConsultarAsync(
            $"SELECT {string.Join(", ", Columnas)} FROM {tabla}", cancellationToken);

        // Lectura vacía mientras el caché tenía datos: el ETL externo está regenerando la tabla (§3.2).
        if (filas.Count == 0 && anterior is not null && anterior.Instantanea.Respuestas.Count > 0)
        {
            _log.LogWarning("La tabla de respuestas llegó vacía; se conserva el caché anterior ({Filas} filas).",
                anterior.Instantanea.Respuestas.Count);
            var conservado = anterior with { ProximaConsulta = ahora + ReintentoTrasFallo };
            _estado = conservado;
            return conservado.Instantanea;
        }

        var respuestas = MapearTodas(filas);
        var nueva = new Estado(new InstantaneaRespuestas(respuestas, ahora, false), firma, ahora + vigencia);
        _estado = nueva;
        return nueva.Instantanea;
    }

    private DateTime Ahora() => _reloj.GetUtcNow().UtcDateTime;

    private static string FirmaDe(FilaSnowflake? fila)
        => fila is null
            ? string.Empty
            : $"{fila.GetValueOrDefault("N")}|{fila.GetValueOrDefault("HASH")}|{fila.GetValueOrDefault("INSERCION")}";

    /// <summary>
    /// Mapea las filas y las deja en orden natural por ID. Una fila sin ID no se puede gestionar (no tiene llave): se omite con aviso.
    /// Un ID repetido tampoco es admisible: se conserva la primera y se avisa.
    /// </summary>
    private List<RespuestaFormulario> MapearTodas(IReadOnlyList<FilaSnowflake> filas)
    {
        var respuestas = new List<RespuestaFormulario>(filas.Count);
        var vistos = new HashSet<string>(IdRespuesta.Comparador);
        var sinId = 0;
        var repetidos = 0;

        foreach (var fila in filas)
        {
            var respuesta = Mapear(fila);
            if (respuesta.Id.Length == 0)
            {
                sinId++;
                continue;
            }

            if (!vistos.Add(respuesta.Id))
            {
                repetidos++;
                continue;
            }

            respuestas.Add(respuesta);
        }

        if (sinId > 0 || repetidos > 0)
        {
            _log.LogWarning(
                "Filas omitidas de la tabla de respuestas: {SinId} sin RES_ID_RESPUESTA y {Repetidas} con ID repetido.",
                sinId, repetidos);
        }

        respuestas.Sort((a, b) => IdRespuesta.OrdenNatural.Compare(a.Id, b.Id));
        return respuestas;
    }

    private static RespuestaFormulario Mapear(FilaSnowflake f) => new()
    {
        Id = IdRespuesta.Normalizar(Texto(f["RES_ID_RESPUESTA"])) ?? string.Empty,
        FechaInicio = Fecha(f["RES_FECHA_INICIO"]),
        FechaFinalizacion = Fecha(f["RES_FECHA_FINALIZACION"]),
        Colaborador = Texto(f["RES_COLABORADOR"]),
        IdColaborador = Texto(f["RES_ID_COLABORADOR"]),
        Actividad = Texto(f["RES_ACTIVIDAD"]),
        TipoSituacion = Texto(f["RES_TIPO_SITUACION"]),
        DescripcionSituacion = Texto(f["RES_DESCRIPCION_SITUACION"]),
        Frecuencia = Texto(f["RES_FRECUENCIA"]),
        VecesDia = Decimal(f["RES_VECES_DIA"]),
        VecesSemana = Decimal(f["RES_VECES_SEMANA"]),
        VecesMes = Decimal(f["RES_VECES_MES"]),
        VecesAnio = Decimal(f["RES_VECES_ANIO"]),
        MinutosVez = Decimal(f["RES_MINUTOS_VEZ"]),
        Personas = Decimal(f["RES_PERSONAS"]),
        Afectado = Texto(f["RES_AFECTADO"]),
        OtraAreaInvolucrada = Texto(f["RES_OTRA_AREA_INVOLUCRADA"]),
        Herramienta = Texto(f["RES_HERRAMIENTA"]),
        ControlLegal = Texto(f["RES_CONTROL_LEGAL"]),
        CaminoSugerido = Texto(f["RES_CAMINO_SUGERIDO"]),
        IdeaMejora = Texto(f["RES_IDEA_MEJORA"])
    };

    private static string? Texto(object? valor) => valor?.ToString();

    private static decimal? Decimal(object? valor) => valor switch
    {
        null => null,
        decimal d => d,
        _ => Convert.ToDecimal(valor, CultureInfo.InvariantCulture)
    };

    /// <summary>Colombia no tiene horario de verano: su desfase con UTC es fijo (-5 h).</summary>
    private static readonly TimeSpan DesfaseColombia = TimeSpan.FromHours(-5);

    /// <summary>
    /// Las fechas del formulario son <c>TIMESTAMP_NTZ</c> en <b>hora de Colombia</b> (sin zona). Se convierten
    /// a UTC al leer: PostgreSQL (<c>timestamptz</c>) y el resto de la app trabajan en UTC.
    /// </summary>
    public static DateTime? ColombiaAUtc(object? valor)
    {
        DateTime? local = valor switch
        {
            null => null,
            DateTime d => d,
            DateTimeOffset o => o.DateTime,
            _ => Convert.ToDateTime(valor, CultureInfo.InvariantCulture)
        };

        return local is null
            ? null
            : DateTime.SpecifyKind(local.Value - DesfaseColombia, DateTimeKind.Utc);
    }

    private static DateTime? Fecha(object? valor) => ColombiaAUtc(valor);

    private sealed record Estado(InstantaneaRespuestas Instantanea, string Firma, DateTime ProximaConsulta);
}
