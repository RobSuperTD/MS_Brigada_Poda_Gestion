using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>
/// Catálogo de tipos de proyecto (tanda 3 §2.6). Los tipos semilla (<c>organizacional</c> y
/// <c>brigada</c>) tienen reglas asociadas y no se pueden inactivar.
/// </summary>
[Table("bpg_tipo_proyecto")]
[Index(nameof(TipTipoProyecto), Name = "ix_tipo_proyecto_codigo", IsUnique = true)]
public class TipoProyecto
{
    public const string Organizacional = "organizacional";
    public const string Brigada = "brigada";

    [Key]
    [Column("tip_id_tipo_proyecto")]
    public long TipIdTipoProyecto { get; set; }

    [Required]
    [MaxLength(40)]
    [Column("tip_tipo_proyecto")]
    public string TipTipoProyecto { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    [Column("tip_label")]
    public string TipLabel { get; set; } = string.Empty;

    [Column("tip_semilla")]
    public bool TipSemilla { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("tip_usuario_creacion")]
    public string TipUsuarioCreacion { get; set; } = string.Empty;

    [Column("tip_fecha_creacion")]
    public DateTime TipFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("tip_usuario_modificacion")]
    public string? TipUsuarioModificacion { get; set; }

    [Column("tip_fecha_modificacion")]
    public DateTime? TipFechaModificacion { get; set; }

    [Column("tip_estado")]
    public bool TipEstado { get; set; } = true;

    [Column("tip_fecha_insercion")]
    public DateTime TipFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Proyecto al que la brigada asocia propuestas. El líder responsable se elige de la base de empleados
/// activos; al asociar un proyecto organizacional con líder, ese pasa a ser el líder de la propuesta (R-PRY-02).
/// </summary>
[Table("bpg_proyecto")]
[Index(nameof(PryTipIdTipoProyecto), Name = "ix_proyecto_tipo")]
public class Proyecto
{
    [Key]
    [Column("pry_id_proyecto")]
    public long PryIdProyecto { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("pry_proyecto")]
    public string PryProyecto { get; set; } = string.Empty;

    [Column("pry_tip_id_tipo_proyecto")]
    public long PryTipIdTipoProyecto { get; set; }

    [ForeignKey("PryTipIdTipoProyecto")]
    public TipoProyecto? PryTipTipoProyecto { get; set; }

    /// <summary>Líder responsable (cédula). Obligatorio al crear; puede faltar en los proyectos de la semilla.</summary>
    [MaxLength(20)]
    [Column("pry_id_documento_lider")]
    public string? PryIdDocumentoLider { get; set; }

    [MaxLength(200)]
    [Column("pry_lider")]
    public string? PryNombreLider { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("pry_usuario_creacion")]
    public string PryUsuarioCreacion { get; set; } = string.Empty;

    [Column("pry_fecha_creacion")]
    public DateTime PryFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("pry_usuario_modificacion")]
    public string? PryUsuarioModificacion { get; set; }

    [Column("pry_fecha_modificacion")]
    public DateTime? PryFechaModificacion { get; set; }

    [Column("pry_estado")]
    public bool PryEstado { get; set; } = true;

    [Column("pry_fecha_insercion")]
    public DateTime PryFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Relación 0..N entre una propuesta y los proyectos asociados por la brigada (R-PRY-01).</summary>
[Table("bpg_propuesta_proyecto")]
[Index(nameof(PprPrePropuestaId), Name = "ix_propuesta_proyecto_propuesta")]
[Index(nameof(PprPryIdProyecto), Name = "ix_propuesta_proyecto_proyecto")]
public class PropuestaProyecto
{
    [Key]
    [Column("ppr_id_propuesta_proyecto")]
    public long PprIdPropuestaProyecto { get; set; }

    [Column("ppr_pre_id_propuesta")]
    public long PprPrePropuestaId { get; set; }

    [ForeignKey("PprPrePropuestaId")]
    public Propuesta? PprPrePropuesta { get; set; }

    [Column("ppr_pry_id_proyecto")]
    public long PprPryIdProyecto { get; set; }

    [ForeignKey("PprPryIdProyecto")]
    public Proyecto? PprPryProyecto { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("ppr_usuario_creacion")]
    public string PprUsuarioCreacion { get; set; } = string.Empty;

    [Column("ppr_fecha_creacion")]
    public DateTime PprFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("ppr_usuario_modificacion")]
    public string? PprUsuarioModificacion { get; set; }

    [Column("ppr_fecha_modificacion")]
    public DateTime? PprFechaModificacion { get; set; }

    [Column("ppr_estado")]
    public bool PprEstado { get; set; } = true;

    [Column("ppr_fecha_insercion")]
    public DateTime PprFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Cómo nació un seguimiento (tanda 4).</summary>
public static class OrigenSeguimiento
{
    public const string Manual = "manual";
    public const string Automatico = "automatico";
}

/// <summary>Estados de un seguimiento (R-SEG-03).</summary>
public static class EstadoSeguimiento
{
    public const string Programado = "programado";
    public const string Realizado = "realizado";
    public const string Cancelado = "cancelado";
}

/// <summary>
/// Seguimiento programado sobre una propuesta o sobre un proyecto (exactamente uno de los dos).
/// </summary>
[Table("bpg_seguimiento")]
[Index(nameof(SegFechaProgramada), Name = "ix_seguimiento_fecha")]
[Index(nameof(SegPrePropuestaId), Name = "ix_seguimiento_propuesta")]
[Index(nameof(SegPryProyectoId), Name = "ix_seguimiento_proyecto")]
public class Seguimiento
{
    [Key]
    [Column("seg_id_seguimiento")]
    public long SegIdSeguimiento { get; set; }

    [Column("seg_pre_id_propuesta")]
    public long? SegPrePropuestaId { get; set; }

    [ForeignKey("SegPrePropuestaId")]
    public Propuesta? SegPrePropuesta { get; set; }

    [Column("seg_pry_id_proyecto")]
    public long? SegPryProyectoId { get; set; }

    [ForeignKey("SegPryProyectoId")]
    public Proyecto? SegPryProyecto { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("seg_titulo")]
    public string SegTitulo { get; set; } = string.Empty;

    [Column("seg_descripcion_seguimiento")]
    public string? SegDescripcion { get; set; }

    /// <summary>Fecha y hora programadas, en UTC.</summary>
    [Column("seg_fecha_programada", TypeName = "timestamp with time zone")]
    public DateTime SegFechaProgramada { get; set; }

    /// <summary>Responsable (cédula). Desde la tanda 4 es el de la propuesta y puede faltar: la propuesta puede no tener responsable.</summary>
    [MaxLength(20)]
    [Column("seg_id_documento_responsable")]
    public string? SegIdDocumentoResponsable { get; set; }

    [MaxLength(200)]
    [Column("seg_responsable")]
    public string? SegNombreResponsable { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("seg_estado_seguimiento")]
    public string SegEstadoSeguimiento { get; set; } = EstadoSeguimiento.Programado;

    /// <summary>Si el seguimiento involucra al líder de la propuesta (tanda 4, R-SEG-08): el líder lo ve, en solo lectura.</summary>
    [Column("seg_incluye_lider")]
    public bool SegIncluyeLider { get; set; }

    /// <summary><c>manual</c> (lo programa la brigada) o <c>automatico</c> (lo crea el sistema al pasar a «En seguimiento»).</summary>
    [Required]
    [MaxLength(20)]
    [Column("seg_origen")]
    public string SegOrigen { get; set; } = OrigenSeguimiento.Manual;

    /// <summary>Nota de resultado, opcional, al marcarlo como realizado.</summary>
    [Column("seg_resultado")]
    public string? SegResultado { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("seg_usuario_creacion")]
    public string SegUsuarioCreacion { get; set; } = string.Empty;

    [Column("seg_fecha_creacion")]
    public DateTime SegFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("seg_usuario_modificacion")]
    public string? SegUsuarioModificacion { get; set; }

    [Column("seg_fecha_modificacion")]
    public DateTime? SegFechaModificacion { get; set; }

    [Column("seg_estado")]
    public bool SegEstado { get; set; } = true;

    [Column("seg_fecha_insercion")]
    public DateTime SegFechaInsercion { get; set; } = DateTime.UtcNow;
}
