using BrigadaDePoda.Api.Servicios.Gestion;

namespace MS_Brigada_Poda_Gestion.Tests.Soporte;

/// <summary>Atajos de las pruebas de servicio.</summary>
public static class ExtensionesDePrueba
{
    public const string JustificacionDePrueba = "Justificación de prueba del líder.";

    /// <summary>
    /// La decisión del líder con una justificación y una estimación válidas (tanda 4: son obligatorias): 2 personas, 4,5 horas/mes por persona.
    /// </summary>
    public static Task RegistrarDecisionLiderAsync(this GestionPropuestaService servicio, long id, string camino)
        => servicio.RegistrarDecisionLiderAsync(id.ToString(), camino, JustificacionDePrueba, 2, 4.5m);
}
