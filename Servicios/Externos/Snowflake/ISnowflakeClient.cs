namespace BrigadaDePoda.Api.Servicios.Externos.Snowflake;

/// <summary>Fila de un resultado: nombre de columna (en mayúsculas) → valor.</summary>
public sealed class FilaSnowflake : Dictionary<string, object?>
{
    public FilaSnowflake()
        : base(StringComparer.OrdinalIgnoreCase)
    {
    }
}

/// <summary>
/// Único punto de acceso a Snowflake (AR-11): ningún servicio de aplicación lo usa directamente fuera de
/// <c>Servicios/Externos</c>. Solo lectura.
/// </summary>
public interface ISnowflakeClient
{
    /// <summary>Ejecuta una consulta de solo lectura y devuelve todas sus filas.</summary>
    Task<IReadOnlyList<FilaSnowflake>> ConsultarAsync(string sql, CancellationToken cancellationToken = default);
}
