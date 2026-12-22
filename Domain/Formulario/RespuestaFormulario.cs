using System.Security.Cryptography;
using System.Text;

namespace BrigadaDePoda.Api.Domain.Formulario;

/// <summary>
/// Una respuesta del formulario tal como está en Snowflake (<c>MAN_BDP_RESPUESTA_FORMULARIO</c>),
/// <b>sin transformar</b>. Solo incluye las columnas que usa la app; las columnas del Excel que siempre
/// vienen vacías y los metadatos del archivo no se leen (tanda 3 §3.3).
/// </summary>
public sealed record RespuestaFormulario
{
    /// <summary>ID de la respuesta (`RES_ID_RESPUESTA`, texto): el ID de Forms como texto («13») o un código histórico («EI-114»).</summary>
    public string Id { get; init; } = string.Empty;

    public DateTime? FechaInicio { get; init; }
    public DateTime? FechaFinalizacion { get; init; }

    /// <summary>Nombre de quien responde (`RES_COLABORADOR`).</summary>
    public string? Colaborador { get; init; }

    /// <summary>Cédula de quien responde (`RES_ID_COLABORADOR`); puede traer texto libre.</summary>
    public string? IdColaborador { get; init; }

    public string? Actividad { get; init; }
    public string? TipoSituacion { get; init; }
    public string? DescripcionSituacion { get; init; }
    public string? Frecuencia { get; init; }
    public decimal? VecesDia { get; init; }
    public decimal? VecesSemana { get; init; }
    public decimal? VecesMes { get; init; }
    public decimal? VecesAnio { get; init; }
    public decimal? MinutosVez { get; init; }
    public decimal? Personas { get; init; }
    public string? Afectado { get; init; }
    public string? OtraAreaInvolucrada { get; init; }
    public string? Herramienta { get; init; }
    public string? ControlLegal { get; init; }
    public string? CaminoSugerido { get; init; }
    public string? IdeaMejora { get; init; }

    /// <summary>
    /// SHA-256 del contenido de <b>esta</b> respuesta (no del archivo). Cambia solo si cambia lo que el
    /// autor escribió; permite detectar <c>contenido_modificado</c> sin copiar el contenido.
    /// </summary>
    public string CalcularHash()
    {
        var campos = new object?[]
        {
            Id, FechaFinalizacion, Colaborador, IdColaborador, Actividad, TipoSituacion, DescripcionSituacion,
            Frecuencia, VecesDia, VecesSemana, VecesMes, VecesAnio, MinutosVez, Personas, Afectado,
            OtraAreaInvolucrada, Herramienta, ControlLegal, CaminoSugerido, IdeaMejora
        };

        var canonico = string.Join('\u001f', campos.Select(c => c switch
        {
            null => string.Empty,
            DateTime fecha => fecha.ToString("O"),
            decimal numero => numero.ToString(System.Globalization.CultureInfo.InvariantCulture),
            _ => c.ToString()
        }));

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonico))).ToLowerInvariant();
    }
}
