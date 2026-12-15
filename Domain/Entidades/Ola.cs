using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>Ola: convocatoria de recolección de propuestas.</summary>
[Table("bpg_ola")]
[Index(nameof(OlaEstadoOla), Name = "ix_ola_estado")]
public class Ola
{
    [Key]
    [Column("ola_id_ola")]
    public long OlaIdOla { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("ola_ola")]
    public string OlaOla { get; set; } = string.Empty;

    [Column("ola_descripcion_ola")]
    public string? OlaDescripcion { get; set; }

    [Column("ola_fecha_inicio")]
    public DateOnly OlaFechaInicio { get; set; }

    [Column("ola_fecha_fin")]
    public DateOnly OlaFechaFin { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("ola_estado_ola")]
    public string OlaEstadoOla { get; set; } = EstadoOla.Programada;

    [Column("ola_fecha_cierre")]
    public DateTime? OlaFechaCierre { get; set; }

    [MaxLength(200)]
    [Column("ola_usuario_cierre")]
    public string? OlaCerradaPor { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("ola_usuario_creacion")]
    public string OlaUsuarioCreacion { get; set; } = string.Empty;

    [Column("ola_fecha_creacion")]
    public DateTime OlaFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("ola_usuario_modificacion")]
    public string? OlaUsuarioModificacion { get; set; }

    [Column("ola_fecha_modificacion")]
    public DateTime? OlaFechaModificacion { get; set; }

    [Column("ola_estado")]
    public bool OlaEstado { get; set; } = true;

    [Column("ola_fecha_insercion")]
    public DateTime OlaFechaInsercion { get; set; } = DateTime.UtcNow;

    public ICollection<OlaPoblacion> OlaPoblaciones { get; set; } = new List<OlaPoblacion>();
}

/// <summary>Filtro de población foco de una ola.</summary>
[Table("bpg_ola_poblacion")]
[Index(nameof(OpoOlaIdOla), Name = "ix_ola_poblacion_ola")]
public class OlaPoblacion
{
    [Key]
    [Column("opo_id_ola_poblacion")]
    public long OpoIdOlaPoblacion { get; set; }

    [Column("opo_ola_id_ola")]
    public long OpoOlaIdOla { get; set; }

    [ForeignKey("OpoOlaIdOla")]
    public Ola? OpoOlaOla { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("opo_tipo_filtro")]
    public string OpoTipoFiltro { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    [Column("opo_valor_filtro")]
    public string OpoValorFiltro { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    [Column("opo_usuario_creacion")]
    public string OpoUsuarioCreacion { get; set; } = string.Empty;

    [Column("opo_fecha_creacion")]
    public DateTime OpoFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("opo_usuario_modificacion")]
    public string? OpoUsuarioModificacion { get; set; }

    [Column("opo_fecha_modificacion")]
    public DateTime? OpoFechaModificacion { get; set; }

    [Column("opo_estado")]
    public bool OpoEstado { get; set; } = true;

    [Column("opo_fecha_insercion")]
    public DateTime OpoFechaInsercion { get; set; } = DateTime.UtcNow;
}
