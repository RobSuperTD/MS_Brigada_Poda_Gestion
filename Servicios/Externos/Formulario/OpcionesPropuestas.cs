namespace BrigadaDePoda.Api.Servicios.Externos.Formulario;

/// <summary>Sección <c>Propuestas</c> de la configuración.</summary>
public class OpcionesPropuestas
{
    public const string Seccion = "Propuestas";

    /// <summary>Vigencia del caché de Snowflake, en minutos (por defecto 5).</summary>
    public int CacheMinutos { get; set; } = 5;
}
