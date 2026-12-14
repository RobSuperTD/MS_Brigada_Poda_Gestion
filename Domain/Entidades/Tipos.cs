using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>
/// Catálogo de tipos de evento de la línea de tiempo de una propuesta.
/// El código (`tie_tipo_evento`) es el valor técnico que se persiste en los eventos;
/// el `label` es el texto que ve el usuario final.
/// </summary>
[Table("bpg_tipo_evento")]
[Index(nameof(TieTipoEvento), Name = "ix_tipo_evento_codigo", IsUnique = true)]
public class TipoEvento
{
    [Key]
    [Column("tie_id_tipo_evento")]
    public long TieIdTipoEvento { get; set; }

    [Required]
    [MaxLength(40)]
    [Column("tie_tipo_evento")]
    public string TieTipoEvento { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    [Column("tie_label")]
    public string TieLabel { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("tie_descripcion_tipo_evento")]
    public string? TieDescripcionTipoEvento { get; set; }

    /// <summary>Visibilidad por defecto del tipo de evento para el líder (R-EVT-08).</summary>
    [Column("tie_visible_lider")]
    public bool TieVisibleParaLider { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("tie_usuario_creacion")]
    public string TieUsuarioCreacion { get; set; } = string.Empty;

    [Column("tie_fecha_creacion")]
    public DateTime TieFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("tie_usuario_modificacion")]
    public string? TieUsuarioModificacion { get; set; }

    [Column("tie_fecha_modificacion")]
    public DateTime? TieFechaModificacion { get; set; }

    [Column("tie_estado")]
    public bool TieEstado { get; set; } = true;

    [Column("tie_fecha_insercion")]
    public DateTime TieFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Catálogo de tipos de categoría (macroproyecto, proyecto organizacional, grupo de actividad).
/// </summary>
[Table("bpg_tipo_categoria")]
[Index(nameof(TicTipoCategoria), Name = "ix_tipo_categoria_codigo", IsUnique = true)]
public class TipoCategoria
{
    [Key]
    [Column("tic_id_tipo_categoria")]
    public long TicIdTipoCategoria { get; set; }

    [Required]
    [MaxLength(40)]
    [Column("tic_tipo_categoria")]
    public string TicTipoCategoria { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    [Column("tic_label")]
    public string TicLabel { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("tic_descripcion_tipo_categoria")]
    public string? TicDescripcionTipoCategoria { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("tic_usuario_creacion")]
    public string TicUsuarioCreacion { get; set; } = string.Empty;

    [Column("tic_fecha_creacion")]
    public DateTime TicFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("tic_usuario_modificacion")]
    public string? TicUsuarioModificacion { get; set; }

    [Column("tic_fecha_modificacion")]
    public DateTime? TicFechaModificacion { get; set; }

    [Column("tic_estado")]
    public bool TicEstado { get; set; } = true;

    [Column("tic_fecha_insercion")]
    public DateTime TicFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Catálogo de estados de la solicitud de aprobación del jefe inmediato.
/// </summary>
[Table("bpg_estado_solicitud_aprobacion")]
[Index(nameof(EstEstadoSolicitudAprobacion), Name = "ix_estado_solicitud_aprobacion_codigo", IsUnique = true)]
public class EstadoSolicitudAprobacion
{
    [Key]
    [Column("est_id_estado_solicitud_aprobacion")]
    public long EstIdEstadoSolicitudAprobacion { get; set; }

    [Required]
    [MaxLength(30)]
    [Column("est_estado_solicitud_aprobacion")]
    public string EstEstadoSolicitudAprobacion { get; set; } = string.Empty;

    [Required]
    [MaxLength(120)]
    [Column("est_label")]
    public string EstLabel { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("est_descripcion_estado_solicitud_aprobacion")]
    public string? EstDescripcionEstadoSolicitudAprobacion { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("est_usuario_creacion")]
    public string EstUsuarioCreacion { get; set; } = string.Empty;

    [Column("est_fecha_creacion")]
    public DateTime EstFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("est_usuario_modificacion")]
    public string? EstUsuarioModificacion { get; set; }

    [Column("est_fecha_modificacion")]
    public DateTime? EstFechaModificacion { get; set; }

    [Column("est_estado")]
    public bool EstEstado { get; set; } = true;

    [Column("est_fecha_insercion")]
    public DateTime EstFechaInsercion { get; set; } = DateTime.UtcNow;
}
