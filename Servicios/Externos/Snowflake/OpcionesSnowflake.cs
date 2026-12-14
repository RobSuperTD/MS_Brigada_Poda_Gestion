namespace BrigadaDePoda.Api.Servicios.Externos.Snowflake;

/// <summary>Sección <c>Snowflake</c> de la configuración (no se versiona: el <c>appsettings</c> es local).</summary>
public class OpcionesSnowflake
{
    public const string Seccion = "Snowflake";

    public string Account { get; set; } = string.Empty;
    public string User { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Warehouse { get; set; } = string.Empty;

    /// <summary>Ruta de la llave privada <c>.p8</c> (relativa a la carpeta de la aplicación o absoluta).</summary>
    public string PrivateKeyFile { get; set; } = string.Empty;

    /// <summary>Passphrase de la llave, si la tuviera (la actual no tiene).</summary>
    public string? PrivateKeyPassphrase { get; set; }

    public string Database { get; set; } = "DB_MANTENIMIENTO";
    public string Schema { get; set; } = "BRIGADA_DE_PODA";
    public string Tabla { get; set; } = "MAN_BDP_RESPUESTA_FORMULARIO";

    /// <summary>Nombre completo de la tabla de respuestas, validado para evitar inyección en el SQL.</summary>
    public string TablaCompleta
    {
        get
        {
            foreach (var parte in new[] { Database, Schema, Tabla })
            {
                if (parte.Length == 0 || !parte.All(c => char.IsLetterOrDigit(c) || c == '_'))
                {
                    throw new InvalidOperationException($"Nombre de objeto de Snowflake no válido: «{parte}».");
                }
            }

            return $"{Database}.{Schema}.{Tabla}";
        }
    }
}
