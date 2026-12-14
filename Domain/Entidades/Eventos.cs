using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>Línea de tiempo de una propuesta: todo evento deja rastro auditable.</summary>
[Table("bpg_evento_propuesta")]
[Index(nameof(EvtPreIdPropuesta), Name = "ix_evento_propuesta_propuesta")]
public class EventoPropuesta
{
    [Key]
    [Column("evt_id_evento_propuesta")]
    public long EvtIdEvento { get; set; }

    [Column("evt_pre_id_propuesta")]
    public long EvtPreIdPropuesta { get; set; }

    [ForeignKey("EvtPreIdPropuesta")]
    public Propuesta? EvtPrePropuesta { get; set; }

    [Column("evt_tie_id_tipo_evento")]
    public long? EvtTieIdTipoEvento { get; set; }

    [ForeignKey("EvtTieIdTipoEvento")]
    public TipoEvento? EvtTieTipoEvento { get; set; }

    [Column("evt_descripcion_evento")]
    public string? EvtDescripcion { get; set; }

    [MaxLength(30)]
    /// <summary>
    /// Texto histórico de la acción a tomar. La funcionalidad se retiró (RF-08): la columna se
    /// conserva por trazabilidad, pero ya no se escribe ni se expone en la API.
    /// </summary>
    [Column("evt_accion_tomar")]
    public string? EvtAccionATomar { get; set; }

    [Column("evt_estado_resultante")]
    public string? EvtEstadoResultante { get; set; }

    [MaxLength(20)]
    [Column("evt_id_documento_actor")]
    public string? EvtIdDocumentoActor { get; set; }

    [Column("evt_visible_jefe")]
    public bool EvtVisibleParaJefe { get; set; } = true;

    // ---------- Línea de tiempo del flujo nuevo (tanda 3 §2.10, R-EVT) ----------

    /// <summary>Cuándo ocurrió el hecho. La línea de tiempo se ordena por esta fecha.</summary>
    [Column("evt_fecha_evento")]
    public DateTime EvtFechaEvento { get; set; }

    /// <summary><c>usuario</c> o <c>sistema</c> (reglas automáticas).</summary>
    [Required]
    [MaxLength(20)]
    [Column("evt_origen")]
    public string EvtOrigen { get; set; } = "usuario";

    /// <summary>Nombre del actor al registrar: quien se retira deja de aparecer entre los activos.</summary>
    [MaxLength(200)]
    [Column("evt_actor")]
    public string? EvtNombreActor { get; set; }

    [MaxLength(30)]
    [Column("evt_estado_anterior")]
    public string? EvtEstadoAnterior { get; set; }

    /// <summary>JSON con el valor anterior y el nuevo y los datos de la regla. Nunca identifica al autor.</summary>
    [Column("evt_dato", TypeName = "jsonb")]
    public string? EvtDatos { get; set; }

    [Column("evt_visible_lider")]
    public bool EvtVisibleParaLider { get; set; }

    /// <summary>Agrupa los eventos generados por una misma operación (R-EVT-09).</summary>
    [Column("evt_id_operacion")]
    public Guid? EvtIdOperacion { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("evt_usuario_creacion")]
    public string EvtUsuarioCreacion { get; set; } = string.Empty;

    [Column("evt_fecha_creacion")]
    public DateTime EvtFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("evt_usuario_modificacion")]
    public string? EvtUsuarioModificacion { get; set; }

    [Column("evt_fecha_modificacion")]
    public DateTime? EvtFechaModificacion { get; set; }

    [Column("evt_estado")]
    public bool EvtEstado { get; set; } = true;

    [Column("evt_fecha_insercion")]
    public DateTime EvtFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Solicitud del Comité para que el jefe inmediato approve o rechace.</summary>
[Table("bpg_solicitud_aprobacion")]
[Index(nameof(SolPreIdPropuesta), Name = "ix_solicitud_aprobacion_propuesta")]
public class SolicitudAprobacion
{
    [Key]
    [Column("sol_id_solicitud_aprobacion")]
    public long SolIdSolicitudAprobacion { get; set; }

    [Column("sol_pre_id_propuesta")]
    public long SolPreIdPropuesta { get; set; }

    [ForeignKey("SolPreIdPropuesta")]
    public Propuesta? SolPrePropuesta { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("sol_id_documento_solicitante")]
    public string SolIdDocumentoSolicitante { get; set; } = string.Empty;

    [MaxLength(20)]
    [Column("sol_id_documento_destinatario")]
    public string? SolIdDocumentoDestinatario { get; set; }

    [Column("sol_comentario")]
    public string? SolComentario { get; set; }

    [Column("sol_fecha_solicitud")]
    public DateTime SolFechaSolicitud { get; set; }

    [Column("sol_est_id_estado_solicitud_aprobacion")]
    public long? SolEstIdEstadoSolicitudAprobacion { get; set; }

    [ForeignKey("SolEstIdEstadoSolicitudAprobacion")]
    public EstadoSolicitudAprobacion? SolEstEstadoSolicitudAprobacion { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("sol_usuario_creacion")]
    public string SolUsuarioCreacion { get; set; } = string.Empty;

    [Column("sol_fecha_creacion")]
    public DateTime SolFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("sol_usuario_modificacion")]
    public string? SolUsuarioModificacion { get; set; }

    [Column("sol_fecha_modificacion")]
    public DateTime? SolFechaModificacion { get; set; }

    [Column("sol_estado")]
    public bool SolEstado { get; set; } = true;

    [Column("sol_fecha_insercion")]
    public DateTime SolFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Decisión del jefe inmediato (aprobación o rechazo) con justificación obligatoria.</summary>
[Table("bpg_decision_jefe")]
[Index(nameof(DecPreIdPropuesta), Name = "ix_decision_jefe_propuesta")]
public class DecisionJefe
{
    [Key]
    [Column("dec_id_decision_jefe")]
    public long DecIdDecisionJefe { get; set; }

    [Column("dec_sol_id_solicitud_aprobacion")]
    public long? DecSolIdSolicitudAprobacion { get; set; }

    [ForeignKey("DecSolIdSolicitudAprobacion")]
    public SolicitudAprobacion? DecSolSolicitudAprobacion { get; set; }

    [Column("dec_pre_id_propuesta")]
    public long DecPreIdPropuesta { get; set; }

    [ForeignKey("DecPreIdPropuesta")]
    public Propuesta? DecPrePropuesta { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("dec_id_documento_jefe")]
    public string DecIdDocumentoJefe { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    [Column("dec_decision")]
    public string DecDecision { get; set; } = string.Empty;

    [Required]
    [Column("dec_justificacion")]
    public string DecJustificacion { get; set; } = string.Empty;

    [Column("dec_fecha_decision")]
    public DateTime DecFechaDecision { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("dec_usuario_creacion")]
    public string DecUsuarioCreacion { get; set; } = string.Empty;

    [Column("dec_fecha_creacion")]
    public DateTime DecFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("dec_usuario_modificacion")]
    public string? DecUsuarioModificacion { get; set; }

    [Column("dec_fecha_modificacion")]
    public DateTime? DecFechaModificacion { get; set; }

    [Column("dec_estado")]
    public bool DecEstado { get; set; } = true;

    [Column("dec_fecha_insercion")]
    public DateTime DecFechaInsercion { get; set; } = DateTime.UtcNow;
}
