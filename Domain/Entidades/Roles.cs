using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>
/// Catálogo de roles de negocio. Sirve como fuente de las listas desplegables (por ejemplo,
/// los miembros del Comité de Poda) y **no** como mecanismo de autorización: la
/// autenticación y los permisos los maneja SuperIdentity.
/// </summary>
[Table("rol")]
[Index(nameof(RolRol), Name = "ix_rol_codigo", IsUnique = true)]
public class Rol
{
    [Key]
    [Column("rol_id_rol")]
    public long RolIdRol { get; set; }

    /// <summary>Código técnico del rol (por ejemplo <c>miembro_comite</c>).</summary>
    [Required]
    [MaxLength(40)]
    [Column("rol_rol")]
    public string RolRol { get; set; } = string.Empty;

    /// <summary>Texto legible que ve el usuario final.</summary>
    [Required]
    [MaxLength(120)]
    [Column("rol_label")]
    public string RolLabel { get; set; } = string.Empty;

    [MaxLength(300)]
    [Column("rol_descripcion_rol")]
    public string? RolDescripcionRol { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("rol_usuario_creacion")]
    public string RolUsuarioCreacion { get; set; } = string.Empty;

    [Column("rol_fecha_creacion")]
    public DateTime RolFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("rol_usuario_modificacion")]
    public string? RolUsuarioModificacion { get; set; }

    [Column("rol_fecha_modificacion")]
    public DateTime? RolFechaModificacion { get; set; }

    [Column("rol_estado")]
    public bool RolEstado { get; set; } = true;

    [Column("rol_fecha_insercion")]
    public DateTime RolFechaInsercion { get; set; } = DateTime.UtcNow;

    public ICollection<PersonaRol> PersonaRoles { get; set; } = new List<PersonaRol>();
}

/// <summary>
/// Persona con su rol de negocio. Es un catálogo de personas por rol: alimenta las listas
/// desplegables (responsable de la propuesta) y el balanceo de carga.
/// </summary>
[Table("persona_rol")]
[Index(nameof(PerRolIdRol), Name = "ix_persona_rol_rol")]
[Index(nameof(PerIdDocumentoPersona), Name = "ix_persona_rol_documento")]
public class PersonaRol
{
    [Key]
    [Column("per_id_persona_rol")]
    public long PerIdPersonaRol { get; set; }

    [Column("per_rol_id_rol")]
    public long PerRolIdRol { get; set; }

    [ForeignKey("PerRolIdRol")]
    public Rol? PerRol { get; set; }

    /// <summary>
    /// Documento de la persona (referencia lógica a la fuente de identidad; la información
    /// personal vive fuera de este esquema).
    /// </summary>
    [Required]
    [MaxLength(20)]
    [Column("per_id_documento_persona")]
    public string PerIdDocumentoPersona { get; set; } = string.Empty;

    /// <summary>Nombre legible de la persona (cache para las listas desplegables).</summary>
    [Required]
    [MaxLength(200)]
    [Column("per_nombre_persona")]
    public string PerNombrePersona { get; set; } = string.Empty;

    /// <summary>Cargo de la persona (cache para las listas desplegables).</summary>
    [MaxLength(150)]
    [Column("per_cargo_persona")]
    public string? PerCargoPersona { get; set; }

    /// <summary>Área de la persona (cache para las listas desplegables).</summary>
    [MaxLength(100)]
    [Column("per_area_persona")]
    public string? PerAreaPersona { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("per_usuario_creacion")]
    public string PerUsuarioCreacion { get; set; } = string.Empty;

    [Column("per_fecha_creacion")]
    public DateTime PerFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("per_usuario_modificacion")]
    public string? PerUsuarioModificacion { get; set; }

    [Column("per_fecha_modificacion")]
    public DateTime? PerFechaModificacion { get; set; }

    [Column("per_estado")]
    public bool PerEstado { get; set; } = true;

    [Column("per_fecha_insercion")]
    public DateTime PerFechaInsercion { get; set; } = DateTime.UtcNow;
}
