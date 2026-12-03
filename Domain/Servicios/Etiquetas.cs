namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>
/// Etiquetas legibles de los catálogos y de los estados que no viven en una tabla propia
/// (estado de la propuesta y estado de la ola). Los catálogos persistidos exponen su `label`
/// en la columna `<pre>_label`; aquí solo se cubren los estados del flujo.
/// </summary>
public static class Etiquetas
{
    /// <summary>Etiqueta legible de cada estado de la propuesta.</summary>
    public static readonly IReadOnlyDictionary<string, string> EstadoPropuesta = new Dictionary<string, string>
    {
        ["nueva"] = "Nueva",
        ["revisada"] = "Revisada",
        ["en_progreso"] = "En Progreso",
        ["ejecutada"] = "Ejecutada",
        ["cerrada"] = "Cerrada"
    };

    /// <summary>Etiqueta legible de cada estado de la ola.</summary>
    public static readonly IReadOnlyDictionary<string, string> EstadoOla = new Dictionary<string, string>
    {
        ["programada"] = "Programada",
        ["activa"] = "Activa",
        ["cerrada"] = "Cerrada"
    };

    /// <summary>Etiqueta legible de cada tipo de decisión del jefe.</summary>
    public static readonly IReadOnlyDictionary<string, string> DecisionJefe = new Dictionary<string, string>
    {
        ["aprobada"] = "Aprobada",
        ["rechazada"] = "Rechazada"
    };

    /// <summary>Etiqueta legible de cada tipo de proceso.</summary>
    public static readonly IReadOnlyDictionary<string, string> TipoProceso = new Dictionary<string, string>
    {
        ["critico"] = "Crítico",
        ["estrategico"] = "Estratégico",
        ["soporte"] = "Soporte"
    };

    /// <summary>Etiqueta legible de cada tipo de filtro de la población foco de una ola.</summary>
    public static readonly IReadOnlyDictionary<string, string> TipoPoblacion = new Dictionary<string, string>
    {
        ["area"] = "Área",
        ["subarea"] = "Subárea",
        ["nivel"] = "Nivel",
        ["miembro_comite"] = "Miembros del Comité"
    };

    /// <summary>Etiqueta legible de cada estado de la solicitud de aprobación.</summary>
    public static readonly IReadOnlyDictionary<string, string> EstadoSolicitud = new Dictionary<string, string>
    {
        ["pendiente"] = "Pendiente",
        ["aprobada"] = "Aprobada",
        ["rechazada"] = "Rechazada",
        ["cancelada"] = "Cancelada"
    };

    /// <summary>Devuelve la etiqueta legible o, si no existe, el propio código.</summary>
    public static string De(IReadOnlyDictionary<string, string> mapa, string? codigo)
        => codigo is not null && mapa.TryGetValue(codigo, out var etiqueta) ? etiqueta : (codigo ?? string.Empty);
}
