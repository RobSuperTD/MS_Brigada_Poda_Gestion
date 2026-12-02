namespace BrigadaDePoda.Api.Dtos.Propuestas;

/// <summary>Detalle de una propuesta visto por el Comité (incluye identidad del autor).</summary>
public class PropuestaResponse
{
    public long IdPropuesta { get; init; }
    public string IdDocumentoCreador { get; init; } = string.Empty;
    public string? NombreCreador { get; init; }
    public string ActividadProceso { get; init; } = string.Empty;
    public string? TipoSituacion { get; init; }
    public string QuePasa { get; init; } = string.Empty;
    public string? Frecuencia { get; init; }
    public decimal? Veces { get; init; }
    public decimal? MinutosPorVez { get; init; }
    public decimal? EventosAlMes { get; init; }
    public decimal? Personas { get; init; }
    public decimal? FactorMensual { get; init; }
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public string? Control { get; init; }
    public string? OtrasAreasInvolucradas { get; init; }
    public string? CaminoSugerido { get; init; }
    public string? CaminoDecidido { get; init; }
    public string? Proceso { get; init; }
    public string? TipoProceso { get; init; }
    public string? Criticidad { get; init; }
    public decimal? PuntajeCriticidad { get; init; }
    public string? GrupoDuplicado { get; init; }
    public string? IdeaMejora { get; init; }
    public string? AnalisisInformacion { get; init; }
    public string? Responsable { get; init; }
    public string? AccionATomar { get; init; }
    public string EstadoPropuesta { get; init; } = string.Empty;
    public long? OlaId { get; init; }
    public string? OlaNombre { get; init; }
    public bool RequiereAprobacion { get; init; }
    public bool DatosIncompletos { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime? FechaModificacion { get; init; }
    public IReadOnlyList<string> Herramientas { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Afectaciones { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Categorias { get; init; } = Array.Empty<string>();
}

/// <summary>
/// Detalle de una propuesta visto por un jefe inmediato: idéntico al del Comité pero **sin
/// ningún dato de identidad del autor** (regla de anonimización R-04).
/// </summary>
public class PropuestaJefeResponse
{
    public long IdPropuesta { get; init; }
    public string ActividadProceso { get; init; } = string.Empty;
    public string? TipoSituacion { get; init; }
    public string QuePasa { get; init; } = string.Empty;
    public string? Frecuencia { get; init; }
    public decimal? Veces { get; init; }
    public decimal? MinutosPorVez { get; init; }
    public decimal? Personas { get; init; }
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public string? Control { get; init; }
    public string? CaminoSugerido { get; init; }
    public string? CaminoDecidido { get; init; }
    public string? Proceso { get; init; }
    public string? Criticidad { get; init; }
    public string? IdeaMejora { get; init; }
    public string? AccionATomar { get; init; }
    public string EstadoPropuesta { get; init; } = string.Empty;
    public bool RequiereAprobacion { get; init; }
    public DateTime FechaCreacion { get; init; }
    public IReadOnlyList<string> Herramientas { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Afectaciones { get; init; } = Array.Empty<string>();
    /// <summary>Siempre "Autor anónimo": el jefe no conoce quién creó la propuesta.</summary>
    public string Autor => "Autor anonimo";
}

/// <summary>Evento de la línea de tiempo.</summary>
public class EventoPropuestaResponse
{
    public long IdEvento { get; init; }
    public string TipoEvento { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? AccionATomar { get; init; }
    public string? EstadoResultante { get; init; }
    public string? Actor { get; init; }
    public DateTime Fecha { get; init; }
}

/// <summary>Decisión del jefe inmediato visible para el autor y el Comité.</summary>
public class DecisionJefeResponse
{
    public long IdDecision { get; init; }
    public string Decision { get; init; } = string.Empty;
    public string Justificacion { get; init; } = string.Empty;
    public string? NombreJefe { get; init; }
    public DateTime FechaDecision { get; init; }
}
