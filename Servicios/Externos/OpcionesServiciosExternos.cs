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
}
