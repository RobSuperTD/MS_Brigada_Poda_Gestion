using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Domain.Entidades;

// Catálogos maestros de la Brigada de Poda.
// Nomenclatura conforme al Gobierno de Datos: prefijo de 3 letras derivado del nombre de la tabla,
// PK <PREFIJO>_id_<TABLA>, descriptor sin NOMBRE_ y bloque de auditoría de 6 campos.

/// <summary>Catálogo de áreas de la organización.</summary>
[Table("area")]
[Index(nameof(AreArea), Name = "ix_area_nombre", IsUnique = true)]
public class Area
{
    [Key]
    [Column("are_id_area")]
    public long AreIdArea { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("are_area")]
    public string AreArea { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("are_descripcion_area")]
    public string? AreDescripcionArea { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("are_usuario_creacion")]
    public string AreUsuarioCreacion { get; set; } = string.Empty;

    [Column("are_fecha_creacion")]
    public DateTime AreFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("are_usuario_modificacion")]
    public string? AreUsuarioModificacion { get; set; }

    [Column("are_fecha_modificacion")]
    public DateTime? AreFechaModificacion { get; set; }

    [Column("are_estado")]
    public bool AreEstado { get; set; } = true;

    [Column("are_fecha_insercion")]
    public DateTime AreFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Catálogo de subáreas; depende del área.</summary>
[Table("subarea")]
[Index(nameof(SubSubarea), Name = "ix_subarea_nombre", IsUnique = true)]
public class Subarea
{
    [Key]
    [Column("sub_id_subarea")]
    public long SubIdSubarea { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("sub_subarea")]
    public string SubSubarea { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("sub_descripcion_subarea")]
    public string? SubDescripcionSubarea { get; set; }

    [ForeignKey("SubAreIdArea")]
    [Column("sub_are_id_area")]
    public long? SubAreIdArea { get; set; }

    [NotMapped]
    public Area? SubAre { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("sub_usuario_creacion")]
    public string SubUsuarioCreacion { get; set; } = string.Empty;

    [Column("sub_fecha_creacion")]
    public DateTime SubFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("sub_usuario_modificacion")]
    public string? SubUsuarioModificacion { get; set; }

    [Column("sub_fecha_modificacion")]
    public DateTime? SubFechaModificacion { get; set; }

    [Column("sub_estado")]
    public bool SubEstado { get; set; } = true;

    [Column("sub_fecha_insercion")]
    public DateTime SubFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Nivel jerárquico del colaborador en el formulario.</summary>
[Table("nivel")]
[Index(nameof(NivNivel), Name = "ix_nivel_nombre", IsUnique = true)]
public class Nivel
{
    [Key]
    [Column("niv_id_nivel")]
    public long NivIdNivel { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("niv_nivel")]
    public string NivNivel { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("niv_descripcion_nivel")]
    public string? NivDescripcionNivel { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("niv_usuario_creacion")]
    public string NivUsuarioCreacion { get; set; } = string.Empty;

    [Column("niv_fecha_creacion")]
    public DateTime NivFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("niv_usuario_modificacion")]
    public string? NivUsuarioModificacion { get; set; }

    [Column("niv_fecha_modificacion")]
    public DateTime? NivFechaModificacion { get; set; }

    [Column("niv_estado")]
    public bool NivEstado { get; set; } = true;

    [Column("niv_fecha_insercion")]
    public DateTime NivFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Catálogo de procesos organizacionales y su tipo (crítico, soporte, estratégico).</summary>
[Table("proceso")]
[Index(nameof(ProProceso), Name = "ix_proceso_nombre", IsUnique = true)]
public class Proceso
{
    [Key]
    [Column("pro_id_proceso")]
    public long ProIdProceso { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("pro_proceso")]
    public string ProProceso { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("pro_descripcion_proceso")]
    public string? ProDescripcionProceso { get; set; }

    [MaxLength(20)]
    [Column("pro_tipo_proceso")]
    public string? ProTipoProceso { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("pro_usuario_creacion")]
    public string ProUsuarioCreacion { get; set; } = string.Empty;

    [Column("pro_fecha_creacion")]
    public DateTime ProFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("pro_usuario_modificacion")]
    public string? ProUsuarioModificacion { get; set; }

    [Column("pro_fecha_modificacion")]
    public DateTime? ProFechaModificacion { get; set; }

    [Column("pro_estado")]
    public bool ProEstado { get; set; } = true;

    [Column("pro_fecha_insercion")]
    public DateTime ProFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Catálogo de herramientas usadas en los procesos.</summary>
[Table("herramienta")]
[Index(nameof(HerHerramienta), Name = "ix_herramienta_nombre", IsUnique = true)]
public class Herramienta
{
    [Key]
    [Column("her_id_herramienta")]
    public long HerIdHerramienta { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("her_herramienta")]
    public string HerHerramienta { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("her_descripcion_herramienta")]
    public string? HerDescripcionHerramienta { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("her_usuario_creacion")]
    public string HerUsuarioCreacion { get; set; } = string.Empty;

    [Column("her_fecha_creacion")]
    public DateTime HerFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("her_usuario_modificacion")]
    public string? HerUsuarioModificacion { get; set; }

    [Column("her_fecha_modificacion")]
    public DateTime? HerFechaModificacion { get; set; }

    [Column("her_estado")]
    public bool HerEstado { get; set; } = true;

    [Column("her_fecha_insercion")]
    public DateTime HerFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Caminos sugeridos y caminos decididos por el Comité.</summary>
[Table("camino")]
[Index(nameof(CamTipoCamino), nameof(CamCamino), Name = "ix_camino_nombre", IsUnique = true)]
public class Camino
{
    [Key]
    [Column("cam_id_camino")]
    public long CamIdCamino { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("cam_camino")]
    public string CamCamino { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("cam_descripcion_camino")]
    public string? CamDescripcionCamino { get; set; }

    [Required]
    [MaxLength(20)]
    [Column("cam_tipo_camino")]
    public string CamTipoCamino { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    [Column("cam_usuario_creacion")]
    public string CamUsuarioCreacion { get; set; } = string.Empty;

    [Column("cam_fecha_creacion")]
    public DateTime CamFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("cam_usuario_modificacion")]
    public string? CamUsuarioModificacion { get; set; }

    [Column("cam_fecha_modificacion")]
    public DateTime? CamFechaModificacion { get; set; }

    [Column("cam_estado")]
    public bool CamEstado { get; set; } = true;

    [Column("cam_fecha_insercion")]
    public DateTime CamFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Macroproyectos, proyectos organizacionales y grupos de actividad.</summary>
[Table("categoria")]
[Index(nameof(CatCategoria), Name = "ix_categoria_nombre", IsUnique = true)]
public class Categoria
{
    [Key]
    [Column("cat_id_categoria")]
    public long CatIdCategoria { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("cat_categoria")]
    public string CatCategoria { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("cat_descripcion_categoria")]
    public string? CatDescripcionCategoria { get; set; }

    [Required]
    [MaxLength(40)]
    [Column("cat_tipo_categoria")]
    public string CatTipoCategoria { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    [Column("cat_usuario_creacion")]
    public string CatUsuarioCreacion { get; set; } = string.Empty;

    [Column("cat_fecha_creacion")]
    public DateTime CatFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("cat_usuario_modificacion")]
    public string? CatUsuarioModificacion { get; set; }

    [Column("cat_fecha_modificacion")]
    public DateTime? CatFechaModificacion { get; set; }

    [Column("cat_estado")]
    public bool CatEstado { get; set; } = true;

    [Column("cat_fecha_insercion")]
    public DateTime CatFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Catálogo del tipo de situación reportada por el colaborador.</summary>
[Table("tipo_situacion")]
[Index(nameof(SitTipoSituacion), Name = "ix_tipo_situacion_nombre", IsUnique = true)]
public class TipoSituacion
{
    [Key]
    [Column("sit_id_tipo_situacion")]
    public long SitIdTipoSituacion { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("sit_tipo_situacion")]
    public string SitTipoSituacion { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("sit_descripcion_tipo_situacion")]
    public string? SitDescripcionTipoSituacion { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("sit_usuario_creacion")]
    public string SitUsuarioCreacion { get; set; } = string.Empty;

    [Column("sit_fecha_creacion")]
    public DateTime SitFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("sit_usuario_modificacion")]
    public string? SitUsuarioModificacion { get; set; }

    [Column("sit_fecha_modificacion")]
    public DateTime? SitFechaModificacion { get; set; }

    [Column("sit_estado")]
    public bool SitEstado { get; set; } = true;

    [Column("sit_fecha_insercion")]
    public DateTime SitFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Catálogo de frecuencias; define el factor mensual (parámetros).</summary>
[Table("frecuencia")]
[Index(nameof(FreFrecuencia), Name = "ix_frecuencia_nombre", IsUnique = true)]
public class Frecuencia
{
    [Key]
    [Column("fre_id_frecuencia")]
    public long FreIdFrecuencia { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("fre_frecuencia")]
    public string FreFrecuencia { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("fre_descripcion_frecuencia")]
    public string? FreDescripcionFrecuencia { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("fre_usuario_creacion")]
    public string FreUsuarioCreacion { get; set; } = string.Empty;

    [Column("fre_fecha_creacion")]
    public DateTime FreFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("fre_usuario_modificacion")]
    public string? FreUsuarioModificacion { get; set; }

    [Column("fre_fecha_modificacion")]
    public DateTime? FreFechaModificacion { get; set; }

    [Column("fre_estado")]
    public bool FreEstado { get; set; } = true;

    [Column("fre_fecha_insercion")]
    public DateTime FreFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Control legal, de calidad o seguridad (sí / no / no sé).</summary>
[Table("control")]
[Index(nameof(ConControl), Name = "ix_control_nombre", IsUnique = true)]
public class Control
{
    [Key]
    [Column("con_id_control")]
    public long ConIdControl { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("con_control")]
    public string ConControl { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("con_descripcion_control")]
    public string? ConDescripcionControl { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("con_usuario_creacion")]
    public string ConUsuarioCreacion { get; set; } = string.Empty;

    [Column("con_fecha_creacion")]
    public DateTime ConFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("con_usuario_modificacion")]
    public string? ConUsuarioModificacion { get; set; }

    [Column("con_fecha_modificacion")]
    public DateTime? ConFechaModificacion { get; set; }

    [Column("con_estado")]
    public bool ConEstado { get; set; } = true;

    [Column("con_fecha_insercion")]
    public DateTime ConFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>A quién afecta la propuesta.</summary>
[Table("afectacion")]
[Index(nameof(AfeAfectacion), Name = "ix_afectacion_nombre", IsUnique = true)]
public class Afectacion
{
    [Key]
    [Column("afe_id_afectacion")]
    public long AfeIdAfectacion { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("afe_afectacion")]
    public string AfeAfectacion { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("afe_descripcion_afectacion")]
    public string? AfeDescripcionAfectacion { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("afe_usuario_creacion")]
    public string AfeUsuarioCreacion { get; set; } = string.Empty;

    [Column("afe_fecha_creacion")]
    public DateTime AfeFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("afe_usuario_modificacion")]
    public string? AfeUsuarioModificacion { get; set; }

    [Column("afe_fecha_modificacion")]
    public DateTime? AfeFechaModificacion { get; set; }

    [Column("afe_estado")]
    public bool AfeEstado { get; set; } = true;

    [Column("afe_fecha_insercion")]
    public DateTime AfeFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Criticidad (baja, media, alta) con el puntaje mínimo que la define.</summary>
[Table("criticidad")]
[Index(nameof(CriCriticidad), Name = "ix_criticidad_nombre", IsUnique = true)]
public class Criticidad
{
    [Key]
    [Column("cri_id_criticidad")]
    public long CriIdCriticidad { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("cri_criticidad")]
    public string CriCriticidad { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("cri_descripcion_criticidad")]
    public string? CriDescripcionCriticidad { get; set; }

    [Column("cri_valor_puntaje_minimo", TypeName = "numeric(6,2)")]
    public decimal CriValorPuntajeMinimo { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("cri_usuario_creacion")]
    public string CriUsuarioCreacion { get; set; } = string.Empty;

    [Column("cri_fecha_creacion")]
    public DateTime CriFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("cri_usuario_modificacion")]
    public string? CriUsuarioModificacion { get; set; }

    [Column("cri_fecha_modificacion")]
    public DateTime? CriFechaModificacion { get; set; }

    [Column("cri_estado")]
    public bool CriEstado { get; set; } = true;

    [Column("cri_fecha_insercion")]
    public DateTime CriFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Grupos de actividades para la deteccion de duplicados.</summary>
[Table("grupo_duplicado")]
[Index(nameof(GruGrupoDuplicado), Name = "ix_grupo_duplicado_nombre", IsUnique = true)]
public class GrupoDuplicado
{
    [Key]
    [Column("gru_id_grupo_duplicado")]
    public long GruIdGrupoDuplicado { get; set; }

    [Required]
    [MaxLength(150)]
    [Column("gru_grupo_duplicado")]
    public string GruGrupoDuplicado { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("gru_descripcion_grupo_duplicado")]
    public string? GruDescripcionGrupoDuplicado { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("gru_usuario_creacion")]
    public string GruUsuarioCreacion { get; set; } = string.Empty;

    [Column("gru_fecha_creacion")]
    public DateTime GruFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("gru_usuario_modificacion")]
    public string? GruUsuarioModificacion { get; set; }

    [Column("gru_fecha_modificacion")]
    public DateTime? GruFechaModificacion { get; set; }

    [Column("gru_estado")]
    public bool GruEstado { get; set; } = true;

    [Column("gru_fecha_insercion")]
    public DateTime GruFechaInsercion { get; set; } = DateTime.UtcNow;
}
