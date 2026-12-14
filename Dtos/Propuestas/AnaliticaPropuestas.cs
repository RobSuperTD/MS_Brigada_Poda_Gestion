namespace BrigadaDePoda.Api.Dtos.Propuestas;

/// <summary>
/// Serie de datos para las graficas de la analítica (una etiqueta y su valor).
/// </summary>
public class SerieAnalitica
{
    public string Etiqueta { get; init; } = string.Empty;
    public decimal Valor { get; init; }
}

/// <summary>
/// Punto de la tendencia temporal: mes y valor.
/// </summary>
public class PuntoTendencia
{
    public string Periodo { get; init; } = string.Empty;
    public decimal Propuestas { get; init; }
    public decimal HorasMes { get; init; }
}

/// <summary>
/// Fila del tablero de carga por responsable del Comité.
/// </summary>
public class CargaResponsable
{
    public string ResponsableDocumento { get; init; } = string.Empty;
    public string Responsable { get; init; } = string.Empty;
    public int Propuestas { get; init; }
    public decimal HorasMes { get; init; }
}

/// <summary>
/// Analítica consolidada del alcance consultado: alimenta las tarjetas y las graficas
/// de la página de analítica.
/// </summary>
public class AnaliticaPropuestas
{
    public int Total { get; init; }
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public int SinClasificar { get; init; }
    public int RequierenAprobacion { get; init; }
    public int SinDuplicar { get; init; }
    public int ConDuplicado { get; init; }
    public decimal HorasMesSinDuplicar { get; init; }
    public decimal HorasMesAhorro { get; init; }
    public decimal PromedioHorasPropuesta { get; init; }

    /// <summary>Propuestas por estado.</summary>
    public IReadOnlyList<SerieAnalitica> PorEstado { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Propuestas por camino sugerido.</summary>
    public IReadOnlyList<SerieAnalitica> PorCaminoSugerido { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Propuestas por camino decidido.</summary>
    public IReadOnlyList<SerieAnalitica> PorCaminoDecidido { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Propuestas por proceso.</summary>
    public IReadOnlyList<SerieAnalitica> PorProceso { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Propuestas por criticidad.</summary>
    public IReadOnlyList<SerieAnalitica> PorCriticidad { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Propuestas por ola.</summary>
    public IReadOnlyList<SerieAnalitica> PorOla { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Propuestas por área del autor.</summary>
    public IReadOnlyList<SerieAnalitica> PorArea { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Horas al mes por proceso.</summary>
    public IReadOnlyList<SerieAnalitica> HorasPorProceso { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Horas al mes por camino decidido.</summary>
    public IReadOnlyList<SerieAnalitica> HorasPorCamino { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Actividades más repetidas (top 10).</summary>
    public IReadOnlyList<SerieAnalitica> TopActividades { get; init; } = Array.Empty<SerieAnalitica>();

    /// <summary>Tendencia mensual de propuestas y horas.</summary>
    public IReadOnlyList<PuntoTendencia> Tendencia { get; init; } = Array.Empty<PuntoTendencia>();

    /// <summary>Carga de trabajo por responsable del Comité.</summary>
    public IReadOnlyList<CargaResponsable> CargaPorResponsable { get; init; } = Array.Empty<CargaResponsable>();
}
