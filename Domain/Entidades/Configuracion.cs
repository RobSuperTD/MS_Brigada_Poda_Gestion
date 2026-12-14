using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>Parámetro de cálculo (días hábiles, semanas por mes, horas por jornada).</summary>
[Table("bpg_parametro")]
[Index(nameof(ParParametro), Name = "ix_parametro_nombre", IsUnique = true)]
public class Parametro
{
    [Key]
    [Column("par_id_parametro")]
    public long ParIdParametro { get; set; }

    [Required]
    [MaxLength(80)]
    [Column("par_parametro")]
    public string ParParametro { get; set; } = string.Empty;

    [Column("par_valor_parametro", TypeName = "numeric(12,4)")]
    public decimal ParValorParametro { get; set; }

    [MaxLength(300)]
    [Column("par_descripcion_parametro")]
    public string? ParDescripcionParametro { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("par_usuario_creacion")]
    public string ParUsuarioCreacion { get; set; } = string.Empty;

    [Column("par_fecha_creacion")]
    public DateTime ParFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("par_usuario_modificacion")]
    public string? ParUsuarioModificacion { get; set; }

    [Column("par_fecha_modificacion")]
    public DateTime? ParFechaModificacion { get; set; }

    [Column("par_estado")]
    public bool ParEstado { get; set; } = true;

    [Column("par_fecha_insercion")]
    public DateTime ParFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Regla del motor de clasificación (camino por palabras clave, criticidad, etc.).</summary>
[Table("bpg_regla")]
[Index(nameof(RegTipoRegla), Name = "ix_regla_tipo")]
public class Regla
{
    [Key]
    [Column("reg_id_regla")]
    public long RegIdRegla { get; set; }

    [Required]
    [MaxLength(40)]
    [Column("reg_tipo_regla")]
    public string RegTipoRegla { get; set; } = string.Empty;

    [MaxLength(150)]
    [Column("reg_valor_resultado")]
    public string? RegValorResultado { get; set; }

    [MaxLength(100)]
    [Column("reg_palabra")]
    public string? RegPalabraClave { get; set; }

    [Column("reg_cantidad_prioridad")]
    public int RegCantidadPrioridad { get; set; }

    [Column("reg_activa")]
    public bool RegActiva { get; set; } = true;

    [Required]
    [MaxLength(200)]
    [Column("reg_usuario_creacion")]
    public string RegUsuarioCreacion { get; set; } = string.Empty;

    [Column("reg_fecha_creacion")]
    public DateTime RegFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("reg_usuario_modificacion")]
    public string? RegUsuarioModificacion { get; set; }

    [Column("reg_fecha_modificacion")]
    public DateTime? RegFechaModificacion { get; set; }

    [Column("reg_estado")]
    public bool RegEstado { get; set; } = true;

    [Column("reg_fecha_insercion")]
    public DateTime RegFechaInsercion { get; set; } = DateTime.UtcNow;
}
