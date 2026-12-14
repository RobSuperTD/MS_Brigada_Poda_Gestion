using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>
/// Propuesta (idea) de poda postulada por un colaborador.
/// La persona se referencia únicamente por su número de documento (identidad vive fuera de este dominio).
/// </summary>
[Table("propuesta")]
[Index(nameof(PreIdDocumentoCreador), Name = "ix_propuesta_documento_creador")]
[Index(nameof(PreOlaIdOla), Name = "ix_propuesta_ola")]
[Index(nameof(PreEstadoPropuesta), Name = "ix_propuesta_estado_propuesta")]
[Index(nameof(PreValorHorasMesTotal), Name = "ix_propuesta_horas")]
[Index(nameof(PreRequiereAprobacion), Name = "ix_propuesta_requiere_aprobacion")]
[Index(nameof(PreIdDocumentoLider), Name = "ix_propuesta_lider")]
[Index(nameof(PreCamIdCaminoFinal), Name = "ix_propuesta_camino_final")]
public class Propuesta
{
    [Key]
    [Column("pre_id_propuesta")]
    public long PreIdPropuesta { get; set; }

    // ---------- Identidad (referencia lógica a la fuente de identidad) ----------
    /// <summary>
    /// Documento del autor. Solo lo llenan las filas heredadas de la v1; en el flujo nuevo el autor se
    /// lee de Snowflake y no se guarda (tanda 3 §3.5), por eso admite <c>null</c>.
    /// </summary>
    [MaxLength(20)]
    [Column("pre_id_documento_creador")]
    public string? PreIdDocumentoCreador { get; set; }

    [MaxLength(200)]
    [Column("pre_nombre_creador")]
    public string? PreNombreCreador { get; set; }

    // ---------- Clasificación del formulario ----------
    [MaxLength(400)]
    [Column("pre_actividad_proceso")]
    public string? PreActividadProceso { get; set; }

    [Column("pre_sit_id_tipo_situacion")]
    public long? PreSitIdTipoSituacion { get; set; }

    [ForeignKey("PreSitIdTipoSituacion")]
    public TipoSituacion? PreSitTipoSituacion { get; set; }

    [Column("pre_que_pasa")]
    public string? PreQuePasa { get; set; }

    [Column("pre_fre_id_frecuencia")]
    public long? PreFreIdFrecuencia { get; set; }

    [ForeignKey("PreFreIdFrecuencia")]
    public Frecuencia? PreFreFrecuencia { get; set; }

    [Column("pre_cantidad_veces", TypeName = "numeric(10,2)")]
    public decimal? PreCantidadVeces { get; set; }

    [Column("pre_valor_minutos_por_vez", TypeName = "numeric(10,2)")]
    public decimal? PreValorMinutosPorVez { get; set; }

    [Column("pre_cantidad_eventos_al_mes", TypeName = "numeric(10,2)")]
    public decimal? PreCantidadEventosAlMes { get; set; }

    [Column("pre_cantidad_personas", TypeName = "numeric(10,2)")]
    public decimal? PreCantidadPersonas { get; set; }

    [Column("pre_valor_factor_mensual", TypeName = "numeric(10,4)")]
    public decimal? PreValorFactorMensual { get; set; }

    [Column("pre_valor_horas_mes_total", TypeName = "numeric(14,2)")]
    public decimal PreValorHorasMesTotal { get; set; }

    [Column("pre_valor_horas_ano_total", TypeName = "numeric(14,2)")]
    public decimal PreValorHorasAnoTotal { get; set; }

    [Column("pre_con_id_control")]
    public long? PreConIdControl { get; set; }

    [ForeignKey("PreConIdControl")]
    public Control? PreConControl { get; set; }

    [MaxLength(400)]
    [Column("pre_otras_areas_involucradas")]
    public string? PreOtrasAreasInvolucradas { get; set; }

    [Column("pre_cam_id_camino_sugerido")]
    public long? PreCamIdCaminoSugerido { get; set; }

    [ForeignKey("PreCamIdCaminoSugerido")]
    public Camino? PreCamCaminoSugerido { get; set; }

    [Column("pre_cam_id_camino_decidido")]
    public long? PreCamIdCaminoDecidido { get; set; }

    [ForeignKey("PreCamIdCaminoDecidido")]
    public Camino? PreCamCaminoDecidido { get; set; }

    [Column("pre_pro_id_proceso")]
    public long? PreProIdProceso { get; set; }

    [ForeignKey("PreProIdProceso")]
    public Proceso? PreProProceso { get; set; }

    [MaxLength(20)]
    [Column("pre_tipo_proceso")]
    public string? PreTipoProceso { get; set; }

    [Column("pre_valor_puntaje_criticidad", TypeName = "numeric(6,2)")]
    public decimal? PreValorPuntajeCriticidad { get; set; }

    [Column("pre_cri_id_criticidad")]
    public long? PreCriIdCriticidad { get; set; }

    [ForeignKey("PreCriIdCriticidad")]
    public Criticidad? PreCriCriticidad { get; set; }

    [Column("pre_gru_id_grupo_duplicado")]
    public long? PreGruIdGrupoDuplicado { get; set; }

    [ForeignKey("PreGruIdGrupoDuplicado")]
    public GrupoDuplicado? PreGruGrupoDuplicado { get; set; }

    [MaxLength(400)]
    [Column("pre_idea_mejora")]
    public string? PreIdeaMejora { get; set; }

    [Column("pre_analisis_informacion")]
    public string? PreAnalisisInformacion { get; set; }

    /// <summary>
    /// Responsable de la propuesta: un miembro del Comité de Poda (catálogo <c>persona_rol</c>).
    /// Se asigna automáticamente al crear la propuesta con el método de balanceo.
    /// </summary>
    [Column("pre_per_id_persona_rol")]
    public long? PrePerIdPersonaRol { get; set; }

    [ForeignKey("PrePerIdPersonaRol")]
    public PersonaRol? PrePerPersonaRol { get; set; }

    /// <summary>
    /// Texto histórico de la acción a tomar. La funcionalidad se retiró (RF-08): la columna se
    /// conserva por trazabilidad (Gobierno de Datos: nunca se borra), pero ya no se escribe
    /// ni se expone en la API.
    /// </summary>
    [Column("pre_accion_a_tomar")]
    public string? PreAccionATomar { get; set; }

    /// <summary>
    /// Nombre legible del responsable (desnormalizado para reportes y búsquedas). La referencia
    /// que manda es <see cref="PrePerIdPersonaRol"/>.
    /// </summary>
    [MaxLength(200)]
    [Column("pre_responsable")]
    public string? PreResponsable { get; set; }

    // ---------- Flujo ----------
    [Required]
    [MaxLength(30)]
    [Column("pre_estado_propuesta")]
    public string PreEstadoPropuesta { get; set; } = EstadoPropuesta.Nueva;

    [Column("pre_ola_id_ola")]
    public long? PreOlaIdOla { get; set; }

    [ForeignKey("PreOlaIdOla")]
    public Ola? PreOla { get; set; }

    [Column("pre_requiere_aprobacion")]
    public bool PreRequiereAprobacion { get; set; }

    [Column("pre_clasificacion_automatica")]
    public bool PreClasificacionAutomatica { get; set; }

    [Column("pre_datos_incompletos")]
    public bool PreDatosIncompletos { get; set; }

    [Column("pre_fecha_creacion_formulario")]
    public DateTime? PreFechaCreacionFormulario { get; set; }

    [MaxLength(40)]
    [Column("pre_origen")]
    public string? PreOrigen { get; set; }

    // ---------- Gestión (tanda 3 §3.5): la ficha de gestión de una respuesta del formulario ----------

    /// <summary>ID de respuesta de Forms (<c>RES_ID_RESPUESTA</c>): llave de la ficha con Snowflake.</summary>
    [Column("pre_id_respuesta_formulario")]
    public long? PreIdRespuestaFormulario { get; set; }

    /// <summary>SHA-256 del contenido de la respuesta, para detectar <c>contenido_modificado</c>.</summary>
    [MaxLength(64)]
    [Column("pre_hash_contenido")]
    public string? PreHashContenido { get; set; }

    [Column("pre_cam_id_camino_brigada")]
    public long? PreCamIdCaminoBrigada { get; set; }

    [ForeignKey("PreCamIdCaminoBrigada")]
    public Camino? PreCamCaminoBrigada { get; set; }

    [MaxLength(20)]
    [Column("pre_id_documento_decisor_brigada")]
    public string? PreIdDocumentoDecisorBrigada { get; set; }

    [Column("pre_fecha_decision_brigada")]
    public DateTime? PreFechaDecisionBrigada { get; set; }

    [MaxLength(20)]
    [Column("pre_id_documento_lider")]
    public string? PreIdDocumentoLider { get; set; }

    [MaxLength(200)]
    [Column("pre_nombre_lider")]
    public string? PreNombreLider { get; set; }

    /// <summary>Cómo se asignó el líder guardado: <c>jerarquia</c>, <c>proyecto</c> o <c>brigada</c>.</summary>
    [MaxLength(20)]
    [Column("pre_origen_lider")]
    public string? PreOrigenLider { get; set; }

    [Column("pre_cam_id_camino_lider")]
    public long? PreCamIdCaminoLider { get; set; }

    [ForeignKey("PreCamIdCaminoLider")]
    public Camino? PreCamCaminoLider { get; set; }

    [Column("pre_fecha_decision_lider")]
    public DateTime? PreFechaDecisionLider { get; set; }

    /// <summary>Decisión final: la calcula el backend (R-DEC) o la fija la confirmación; nunca se edita.</summary>
    [Column("pre_cam_id_camino_final")]
    public long? PreCamIdCaminoFinal { get; set; }

    [ForeignKey("PreCamIdCaminoFinal")]
    public Camino? PreCamCaminoFinal { get; set; }

    [Column("pre_fecha_decision_final")]
    public DateTime? PreFechaDecisionFinal { get; set; }

    /// <summary><c>true</c> cuando la brigada pidió aclarar el procedimiento y falta la confirmación (R-DEC-05).</summary>
    [Column("pre_confirmacion_pendiente")]
    public bool PreConfirmacionPendiente { get; set; }

    [MaxLength(20)]
    [Column("pre_id_documento_confirmador")]
    public string? PreIdDocumentoConfirmador { get; set; }

    [Column("pre_fecha_confirmacion")]
    public DateTime? PreFechaConfirmacion { get; set; }

    [Column("pre_cantidad_personas_impacto")]
    public int? PreCantidadPersonasImpacto { get; set; }

    [Column("pre_valor_horas_mes_impacto", TypeName = "numeric(10,2)")]
    public decimal? PreValorHorasMesImpacto { get; set; }

    [Column("pre_fecha_cierre")]
    public DateTime? PreFechaCierre { get; set; }

    // ---------- Auditoría ----------
    [Required]
    [MaxLength(200)]
    [Column("pre_usuario_creacion")]
    public string PreUsuarioCreacion { get; set; } = string.Empty;

    [Column("pre_fecha_creacion")]
    public DateTime PreFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("pre_usuario_modificacion")]
    public string? PreUsuarioModificacion { get; set; }

    [Column("pre_fecha_modificacion")]
    public DateTime? PreFechaModificacion { get; set; }

    [Column("pre_estado")]
    public bool PreEstado { get; set; } = true;

    [Column("pre_fecha_insercion")]
    public DateTime PreFechaInsercion { get; set; } = DateTime.UtcNow;

    // ---------- Colecciones ----------
    public ICollection<PropuestaHerramienta> PrePropuestaHerramientas { get; set; } = new List<PropuestaHerramienta>();
    public ICollection<PropuestaAfectacion> PrePropuestaAfectaciones { get; set; } = new List<PropuestaAfectacion>();
    public ICollection<PropuestaCategoria> PrePropuestaCategorias { get; set; } = new List<PropuestaCategoria>();
    public ICollection<EventoPropuesta> PreEventos { get; set; } = new List<EventoPropuesta>();
    public ICollection<PropuestaProyecto> PrePropuestaProyectos { get; set; } = new List<PropuestaProyecto>();
}

/// <summary>Herramienta utilizada en una propuesta (relación muchos a muchos).</summary>
[Table("propuesta_herramienta")]
[Index(nameof(PrePreIdPropuesta), Name = "ix_propuesta_herramienta_propuesta")]
public class PropuestaHerramienta
{
    [Key]
    [Column("pre_id_propuesta_herramienta")]
    public long PreIdPropuestaHerramienta { get; set; }

    [Column("pre_pre_id_propuesta")]
    public long PrePreIdPropuesta { get; set; }

    [ForeignKey("PrePreIdPropuesta")]
    public Propuesta? PrePrePropuesta { get; set; }

    [Column("pre_her_id_herramienta")]
    public long PreHerIdHerramienta { get; set; }

    [ForeignKey("PreHerIdHerramienta")]
    public Herramienta? PreHerHerramienta { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("pre_usuario_creacion")]
    public string PreUsuarioCreacion { get; set; } = string.Empty;

    [Column("pre_fecha_creacion")]
    public DateTime PreFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("pre_usuario_modificacion")]
    public string? PreUsuarioModificacion { get; set; }

    [Column("pre_fecha_modificacion")]
    public DateTime? PreFechaModificacion { get; set; }

    [Column("pre_estado")]
    public bool PreEstado { get; set; } = true;

    [Column("pre_fecha_insercion")]
    public DateTime PreFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>A quién afecta la propuesta (relación muchos a muchos).</summary>
[Table("propuesta_afectacion")]
[Index(nameof(PrePreIdPropuesta), Name = "ix_propuesta_afectacion_propuesta")]
public class PropuestaAfectacion
{
    [Key]
    [Column("pre_id_propuesta_afectacion")]
    public long PreIdPropuestaAfectacion { get; set; }

    [Column("pre_pre_id_propuesta")]
    public long PrePreIdPropuesta { get; set; }

    [ForeignKey("PrePreIdPropuesta")]
    public Propuesta? PrePrePropuesta { get; set; }

    [Column("pre_afe_id_afectacion")]
    public long PreAfeIdAfectacion { get; set; }

    [ForeignKey("PreAfeIdAfectacion")]
    public Afectacion? PreAfeAfectacion { get; set; }

    [MaxLength(150)]
    [Column("pre_otra_area")]
    public string? PreOtraArea { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("pre_usuario_creacion")]
    public string PreUsuarioCreacion { get; set; } = string.Empty;

    [Column("pre_fecha_creacion")]
    public DateTime PreFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("pre_usuario_modificacion")]
    public string? PreUsuarioModificacion { get; set; }

    [Column("pre_fecha_modificacion")]
    public DateTime? PreFechaModificacion { get; set; }

    [Column("pre_estado")]
    public bool PreEstado { get; set; } = true;

    [Column("pre_fecha_insercion")]
    public DateTime PreFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Clasificación adicional de la propuesta (macroproyecto, proyecto, grupo).</summary>
[Table("propuesta_categoria")]
[Index(nameof(PrePreIdPropuesta), Name = "ix_propuesta_categoria_propuesta")]
public class PropuestaCategoria
{
    [Key]
    [Column("pre_id_propuesta_categoria")]
    public long PreIdPropuestaCategoria { get; set; }

    [Column("pre_pre_id_propuesta")]
    public long PrePreIdPropuesta { get; set; }

    [ForeignKey("PrePreIdPropuesta")]
    public Propuesta? PrePrePropuesta { get; set; }

    [Column("pre_cat_id_categoria")]
    public long PreCatIdCategoria { get; set; }

    [ForeignKey("PreCatIdCategoria")]
    public Categoria? PreCatCategoria { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("pre_usuario_creacion")]
    public string PreUsuarioCreacion { get; set; } = string.Empty;

    [Column("pre_fecha_creacion")]
    public DateTime PreFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("pre_usuario_modificacion")]
    public string? PreUsuarioModificacion { get; set; }

    [Column("pre_fecha_modificacion")]
    public DateTime? PreFechaModificacion { get; set; }

    [Column("pre_estado")]
    public bool PreEstado { get; set; } = true;

    [Column("pre_fecha_insercion")]
    public DateTime PreFechaInsercion { get; set; } = DateTime.UtcNow;
}
