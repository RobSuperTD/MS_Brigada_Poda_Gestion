namespace BrigadaDePoda.Api.Servicios.Externos.Formulario;

/// <summary>Sección <c>Propuestas</c> de la configuración.</summary>
public class OpcionesPropuestas
{
    public const string Seccion = "Propuestas";

    /// <summary>Vigencia del caché de Snowflake, en minutos (por defecto 5).</summary>
    public int CacheMinutos { get; set; } = 5;

    /// <summary>
    /// Cantidad de eventos de la línea de tiempo desde la que el detalle marca «Posible reproceso» (tanda 4 §8.1; 20 por defecto). Un recorrido
    /// normal suma de 10 a 12.
    /// </summary>
    public int UmbralEventosAlerta { get; set; } = 20;
}
