using System.ComponentModel.DataAnnotations;

namespace BrigadaDePoda.Api.Dtos.Propuestas;

public class CrearPropuestaRequest
{
    [Required]
    [MaxLength(400)]
    public string ActividadProceso { get; set; } = string.Empty;

    public long? TipoSituacionId { get; set; }

    [Required]
    public string QuePasa { get; set; } = string.Empty;

    public long? FrecuenciaId { get; set; }

    [Range(0.0001, 100000)]
    public decimal? Veces { get; set; }

    [Range(0.0001, 100000)]
    public decimal? MinutosPorVez { get; set; }

    [Range(0, 100000)]
    public decimal? EventosAlMes { get; set; }

    [Range(0.0001, 100000)]
    public decimal? Personas { get; set; }

    public long? ControlId { get; set; }

    [MaxLength(400)]
    public string? OtrasAreasInvolucradas { get; set; }

    public long? CaminoSugeridoId { get; set; }

    [MaxLength(400)]
    public string? IdeaMejora { get; set; }

    public List<long> HerramientaIds { get; set; } = new();
    public List<long> AfectacionIds { get; set; } = new();

    public bool Borrador { get; set; }
}

public class EditarPropuestaRequest
{
    [MaxLength(400)]
    public string? ActividadProceso { get; set; }

    public string? QuePasa { get; set; }

    [Range(0.0001, 100000)]
    public decimal? Veces { get; set; }

    [Range(0.0001, 100000)]
    public decimal? MinutosPorVez { get; set; }

    [Range(0, 100000)]
    public decimal? EventosAlMes { get; set; }

    [Range(0.0001, 100000)]
    public decimal? Personas { get; set; }

    [MaxLength(400)]
    public string? IdeaMejora { get; set; }

    [MaxLength(400)]
    public string? OtrasAreasInvolucradas { get; set; }

    public long? ControlId { get; set; }

    public List<long>? HerramientaIds { get; set; }
    public List<long>? AfectacionIds { get; set; }

    public bool? Borrador { get; set; }
}

/// <summary>
/// Clasificación del Comité. El puntaje de criticidad **no** se recibe: es un valor calculado
/// (reglas R-CRIT) que pertenece al análisis de BI, no a la recolección de información (RF-04).
/// </summary>
public class ClasificarPropuestaRequest
{
    public long? ProcesoId { get; set; }
    public string? TipoProceso { get; set; }
    public long? CaminoDecididoId { get; set; }
    public long? CriticidadId { get; set; }
    public long? GrupoDuplicadoId { get; set; }
    public long? MacroproyectoId { get; set; }
    public long? ProyectoOrganizacionalId { get; set; }

    /// <summary>
    /// Documento del miembro de la brigada responsable de la propuesta.
    /// Si se omite, se conserva el responsable actual.
    /// </summary>
    public string? ResponsableDocumento { get; set; }

    public string? AnalisisInformacion { get; set; }
}

public class CambiarEstadoPropuestaRequest
{
    [Required]
    public string Estado { get; set; } = string.Empty;

    [MaxLength(400)]
    public string? Motivo { get; set; }
}

/// <summary>Asignación del responsable (miembro del Comité) de una propuesta.</summary>
public class AsignarResponsableRequest
{
    /// <summary>Documento del miembro de la brigada.</summary>
    [Required]
    [MaxLength(20)]
    public string ResponsableDocumento { get; set; } = string.Empty;
}

public class DecisionJefeRequest
{
    [Required]
    public string Decision { get; set; } = string.Empty;

    /// <summary>
    /// Justificacion obligatoria (minimo 10 caracteres). La longitud se valida en el servicio
    /// para responder 422 JUSTIFICACION_REQUERIDA (catalogo de errores §9.3).
    /// </summary>
    public string Justificacion { get; set; } = string.Empty;
}

public class ComentarioPropuestaRequest
{
    [Required]
    [MaxLength(2000)]
    public string Comentario { get; set; } = string.Empty;
}
