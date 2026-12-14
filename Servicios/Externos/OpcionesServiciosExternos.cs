namespace BrigadaDePoda.Api.Servicios.Externos;

/// <summary>
/// Selección de la implementación de los servicios externos.
/// "mock" (v1) o "real" (cuando la fuente corporativa esté disponible).
/// </summary>
public class OpcionesServiciosExternos
{
    public const string Seccion = "ExternalServices";

    public string Identity { get; set; } = "mock";
    public string Organizacion { get; set; } = "mock";

    /// <summary>Fuente de las respuestas del formulario: <c>mock</c> o <c>snowflake</c> (tanda 3 §3.3).</summary>
    public string RespuestasFormulario { get; set; } = "mock";
}
