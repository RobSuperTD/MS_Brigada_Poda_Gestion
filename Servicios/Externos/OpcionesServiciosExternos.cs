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

    /// <summary>Personas activas: <c>mock</c> o <c>postgres</c> (tabla <c>tta_tabla_colaborador</c>, §3.4).</summary>
    public string PersonasActivas { get; set; } = "mock";

    /// <summary>Miembros de la brigada: <c>mock</c> (persona_rol) o <c>sqlserver</c> (SuperIdentity, §3.8).</summary>
    public string MiembrosBrigada { get; set; } = "mock";
}
