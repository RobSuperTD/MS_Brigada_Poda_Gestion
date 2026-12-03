namespace BrigadaDePoda.Api.Dtos.Propuestas;

/// <summary>
/// Detalle de una propuesta visto por el Comité (incluye identidad del autor).
/// </summary>
public class PropuestaResponse
{
    public long IdPropuesta { get; init; }
    public string IdDocumentoCreador { get; init; } = string.Empty;
    public string? NombreCreador { get; init; }
    public string ActividadProceso { get; init; } = string.Empty;
    public string? TipoSituacion { get; init; }
    public string? TipoSituacionLabel { get; init; }
    public string QuePasa { get; init; } = string.Empty;
    public string? Frecuencia { get; init; }
    public string? FrecuenciaLabel { get; init; }
    public decimal? Veces { get; init; }
    public decimal? MinutosPorVez { get; init; }
    public decimal? EventosAlMes { get; init; }
    public decimal? Personas { get; init; }
    public decimal? FactorMensual { get; init; }
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public string? Control { get; init; }
    public string? ControlLabel { get; init; }
    public string? OtrasAreasInvolucradas { get; init; }
    public string? CaminoSugerido { get; init; }
    public string? CaminoSugeridoLabel { get; init; }
    public string? CaminoDecidido { get; init; }
    public string? CaminoDecididoLabel { get; init; }
    public string? Proceso { get; init; }
    public string? ProcesoLabel { get; init; }
    public string? TipoProceso { get; init; }
    public string? TipoProcesoLabel { get; init; }
    public string? Criticidad { get; init; }
    public string? CriticidadLabel { get; init; }
    public decimal? PuntajeCriticidad { get; init; }
    public string? GrupoDuplicado { get; init; }
    public string? GrupoDuplicadoLabel { get; init; }
    public string? IdeaMejora { get; init; }
    public string? AnalisisInformacion { get; init; }

    /// <summary>Identificador del responsable en el catálogo <c>persona_rol</c>.</summary>
    public long? ResponsableId { get; init; }

    /// <summary>Documento del responsable (referencia lógica a la fuente de identidad).</summary>
    public string? ResponsableDocumento { get; init; }

    /// <summary>Nombre legible del responsable (miembro del Comité).</summary>
    public string? Responsable { get; init; }

    public string EstadoPropuesta { get; init; } = string.Empty;
    public string EstadoPropuestaLabel { get; init; } = string.Empty;
    public long? OlaId { get; init; }
    public string? OlaNombre { get; init; }
    public string? OlaEstado { get; init; }
    public string? OlaEstadoLabel { get; init; }
    public DateTime? OlaFechaInicio { get; init; }
    public DateTime? OlaFechaFin { get; init; }
    public bool RequiereAprobacion { get; init; }
    public bool DatosIncompletos { get; init; }
    public DateTime FechaCreacion { get; init; }
    public DateTime? FechaModificacion { get; init; }
    public IReadOnlyList<string> Herramientas { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> HerramientasLabel { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Afectaciones { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AfectacionesLabel { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Categorias { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> CategoriasLabel { get; init; } = Array.Empty<string>();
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
    public string? TipoSituacionLabel { get; init; }
    public string QuePasa { get; init; } = string.Empty;
    public string? Frecuencia { get; init; }
    public string? FrecuenciaLabel { get; init; }
    public decimal? Veces { get; init; }
    public decimal? MinutosPorVez { get; init; }
    public decimal? Personas { get; init; }
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public string? Control { get; init; }
    public string? ControlLabel { get; init; }
    public string? CaminoSugerido { get; init; }
    public string? CaminoSugeridoLabel { get; init; }
    public string? CaminoDecidido { get; init; }
    public string? CaminoDecididoLabel { get; init; }
    public string? Proceso { get; init; }
    public string? ProcesoLabel { get; init; }
    public string? Criticidad { get; init; }
    public string? CriticidadLabel { get; init; }
    public string? IdeaMejora { get; init; }

    /// <summary>Identificador del responsable en el catálogo <c>persona_rol</c>.</summary>
    public long? ResponsableId { get; init; }

    /// <summary>Nombre legible del responsable (miembro del Comité).</summary>
    public string? Responsable { get; init; }

    public string EstadoPropuesta { get; init; } = string.Empty;
    public string EstadoPropuestaLabel { get; init; } = string.Empty;
    public long? OlaId { get; init; }
    public string? OlaNombre { get; init; }
    public string? OlaEstado { get; init; }
    public string? OlaEstadoLabel { get; init; }
    public bool RequiereAprobacion { get; init; }
    public DateTime FechaCreacion { get; init; }
    public IReadOnlyList<string> Herramientas { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> HerramientasLabel { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> Afectaciones { get; init; } = Array.Empty<string>();
    public IReadOnlyList<string> AfectacionesLabel { get; init; } = Array.Empty<string>();

    /// <summary>Siempre "Autor anónimo": el jefe no conoce quién creó la propuesta.</summary>
    public string Autor => "Autor anonimo";
}

/// <summary>Evento de la línea de tiempo.</summary>
public class EventoPropuestaResponse
{
    public long IdEvento { get; init; }
    public string TipoEvento { get; init; } = string.Empty;
    public string TipoEventoLabel { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public string? EstadoResultante { get; init; }
    public string? EstadoResultanteLabel { get; init; }
    public string? Actor { get; init; }
    public DateTime Fecha { get; init; }
}

/// <summary>Decisión del jefe inmediato visible para el autor y el Comité.</summary>
public class DecisionJefeResponse
{
    public long IdDecision { get; init; }
    public string Decision { get; init; } = string.Empty;
    public string DecisionLabel { get; init; } = string.Empty;
    public string Justificacion { get; init; } = string.Empty;
    public string? NombreJefe { get; init; }
    public DateTime FechaDecision { get; init; }
}
