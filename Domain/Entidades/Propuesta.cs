using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Domain.Entidades;

/// <summary>
/// Propuesta (idea) de poda postulada por un colaborador.
/// La persona se referencia únicamente por su número de documento (identidad vive fuera de este dominio).
/// </summary>
[Table("bpg_propuesta")]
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
    [Column("pre_creador")]
    public string? PreNombreCreador { get; set; }

    // ---------- Clasificación del formulario ----------
    [MaxLength(400)]
    [Column("pre_actividad_proceso")]
    public string? PreActividadProceso { get; set; }

    [Column("pre_sit_id_tipo_situacion")]
    public long? PreSitIdTipoSituacion { get; set; }

    [ForeignKey("PreSitIdTipoSituacion")]
    public TipoSituacion? PreSitTipoSituacion { get; set; }

    [Column("pre_descripcion_situacion")]
    public string? PreQuePasa { get; set; }

    [Column("pre_fre_id_frecuencia")]
    public long? PreFreIdFrecuencia { get; set; }

    [ForeignKey("PreFreIdFrecuencia")]
    public Frecuencia? PreFreFrecuencia { get; set; }

    [Column("pre_cantidad_vez", TypeName = "numeric(10,2)")]
    public decimal? PreCantidadVeces { get; set; }

    [Column("pre_valor_minuto_vez", TypeName = "numeric(10,2)")]
    public decimal? PreValorMinutosPorVez { get; set; }

    [Column("pre_cantidad_evento_mes", TypeName = "numeric(10,2)")]
    public decimal? PreCantidadEventosAlMes { get; set; }

    [Column("pre_cantidad_persona", TypeName = "numeric(10,2)")]
    public decimal? PreCantidadPersonas { get; set; }

    [Column("pre_valor_factor_mensual", TypeName = "numeric(10,4)")]
    public decimal? PreValorFactorMensual { get; set; }

    [Column("pre_valor_hora_mes_total", TypeName = "numeric(14,2)")]
    public decimal PreValorHorasMesTotal { get; set; }

    [Column("pre_valor_hora_ano_total", TypeName = "numeric(14,2)")]
    public decimal PreValorHorasAnoTotal { get; set; }

    [Column("pre_con_id_control")]
    public long? PreConIdControl { get; set; }

    [ForeignKey("PreConIdControl")]
    public Control? PreConControl { get; set; }

    [MaxLength(400)]
    [Column("pre_otra_area_involucrada")]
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
    /// Documento del responsable de la propuesta: un miembro de la brigada (SuperIdentity). Es una referencia
    /// lógica a la fuente de identidad, sin FK; el nombre se guarda en <see cref="PreResponsable"/>.
    /// </summary>
    [MaxLength(20)]
    [Column("pre_documento_responsable")]
    public string? PreDocumentoResponsable { get; set; }

    /// <summary>
    /// Texto histórico de la acción a tomar. La funcionalidad se retiró (RF-08): la columna se
    /// conserva por trazabilidad (Gobierno de Datos: nunca se borra), pero ya no se escribe
    /// ni se expone en la API.
    /// </summary>
    [Column("pre_accion_tomar")]
    public string? PreAccionATomar { get; set; }

    /// <summary>
    /// Nombre legible del responsable (desnormalizado para reportes y búsquedas). La referencia
    /// que manda es <see cref="PreDocumentoResponsable"/>.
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

    [Column("pre_dato_incompleto")]
    public bool PreDatosIncompletos { get; set; }

    [Column("pre_fecha_creacion_formulario")]
    public DateTime? PreFechaCreacionFormulario { get; set; }

    [MaxLength(40)]
    [Column("pre_origen")]
    public string? PreOrigen { get; set; }

    // ---------- Gestión (tanda 3 §3.5): la ficha de gestión de una respuesta del formulario ----------

    /// <summary>ID de respuesta (<c>RES_ID_RESPUESTA</c>, texto): llave de la ficha con Snowflake.</summary>
    [MaxLength(50)]
    [Column("pre_id_respuesta_formulario")]
    public string? PreIdRespuestaFormulario { get; set; }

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
    [Column("pre_lider")]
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

    /// <summary>Justificación obligatoria de la decisión del líder (tanda 4, R-DEC-11). Se descarta con la decisión.</summary>
    [Column("pre_justificacion_lider")]
    public string? PreJustificacionLider { get; set; }

    /// <summary>Estimación de coste laboral del líder (tanda 4, R-DEC-12): personas afectadas.</summary>
    [Column("pre_cantidad_persona_estimacion")]
    public int? PreCantidadPersonasEstimacion { get; set; }

    /// <summary>Estimación de coste laboral del líder: horas al mes <b>por persona</b>.</summary>
    [Column("pre_valor_hora_mes_estimacion", TypeName = "numeric(10,2)")]
    public decimal? PreValorHorasMesEstimacion { get; set; }

    [Column("pre_fecha_estimacion")]
    public DateTime? PreFechaEstimacion { get; set; }

    /// <summary>
    /// <c>true</c> cuando el líder de un proyecto rechazó la asignación y la propuesta volvió a la brigada (R-DEC-14): queda sin líder y no se vuelve a
    /// derivar por jerarquía hasta que la brigada asigne un líder o asocie un proyecto con líder.
    /// </summary>
    [Column("pre_rechazo_pendiente")]
    public bool PreRechazoPendiente { get; set; }

    /// <summary>Decisión final: la calcula el backend (R-DEC) o la fija la confirmación; nunca se edita.</summary>
    [Column("pre_cam_id_camino_final")]
    public long? PreCamIdCaminoFinal { get; set; }

    [ForeignKey("PreCamIdCaminoFinal")]
    public Camino? PreCamCaminoFinal { get; set; }

    [Column("pre_fecha_decision_final")]
    public DateTime? PreFechaDecisionFinal { get; set; }

    // Obsoletas desde la tanda 4 · E9: «aclarar procedimiento» ya no exige confirmación. La aplicación no las escribe ni las lee (la
    // migración AclararNeutral deja pendiente = false); las columnas se conservan por el historial y pueden eliminarse más adelante.
    [Column("pre_confirmacion_pendiente")]
    public bool PreConfirmacionPendiente { get; set; }

    [MaxLength(20)]
    [Column("pre_id_documento_confirmador")]
    public string? PreIdDocumentoConfirmador { get; set; }

    [Column("pre_fecha_confirmacion")]
    public DateTime? PreFechaConfirmacion { get; set; }

    [Column("pre_cantidad_persona_impacto")]
    public int? PreCantidadPersonasImpacto { get; set; }

    [Column("pre_valor_hora_mes_impacto", TypeName = "numeric(10,2)")]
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
[Table("bpg_propuesta_herramienta")]
[Index(nameof(PhePreIdPropuesta), Name = "ix_propuesta_herramienta_propuesta")]
public class PropuestaHerramienta
{
    [Key]
    [Column("phe_id_propuesta_herramienta")]
    public long PheIdPropuestaHerramienta { get; set; }

    [Column("phe_pre_id_propuesta")]
    public long PhePreIdPropuesta { get; set; }

    [ForeignKey("PhePreIdPropuesta")]
    public Propuesta? PhePrePropuesta { get; set; }

    [Column("phe_her_id_herramienta")]
    public long PheHerIdHerramienta { get; set; }

    [ForeignKey("PheHerIdHerramienta")]
    public Herramienta? PheHerHerramienta { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("phe_usuario_creacion")]
    public string PheUsuarioCreacion { get; set; } = string.Empty;

    [Column("phe_fecha_creacion")]
    public DateTime PheFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("phe_usuario_modificacion")]
    public string? PheUsuarioModificacion { get; set; }

    [Column("phe_fecha_modificacion")]
    public DateTime? PheFechaModificacion { get; set; }

    [Column("phe_estado")]
    public bool PheEstado { get; set; } = true;

    [Column("phe_fecha_insercion")]
    public DateTime PheFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>A quién afecta la propuesta (relación muchos a muchos).</summary>
[Table("bpg_propuesta_afectacion")]
[Index(nameof(PafPreIdPropuesta), Name = "ix_propuesta_afectacion_propuesta")]
public class PropuestaAfectacion
{
    [Key]
    [Column("paf_id_propuesta_afectacion")]
    public long PafIdPropuestaAfectacion { get; set; }

    [Column("paf_pre_id_propuesta")]
    public long PafPreIdPropuesta { get; set; }

    [ForeignKey("PafPreIdPropuesta")]
    public Propuesta? PafPrePropuesta { get; set; }

    [Column("paf_afe_id_afectacion")]
    public long PafAfeIdAfectacion { get; set; }

    [ForeignKey("PafAfeIdAfectacion")]
    public Afectacion? PafAfeAfectacion { get; set; }

    [MaxLength(150)]
    [Column("paf_otra_area")]
    public string? PafOtraArea { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("paf_usuario_creacion")]
    public string PafUsuarioCreacion { get; set; } = string.Empty;

    [Column("paf_fecha_creacion")]
    public DateTime PafFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("paf_usuario_modificacion")]
    public string? PafUsuarioModificacion { get; set; }

    [Column("paf_fecha_modificacion")]
    public DateTime? PafFechaModificacion { get; set; }

    [Column("paf_estado")]
    public bool PafEstado { get; set; } = true;

    [Column("paf_fecha_insercion")]
    public DateTime PafFechaInsercion { get; set; } = DateTime.UtcNow;
}

/// <summary>Clasificación adicional de la propuesta (macroproyecto, proyecto, grupo).</summary>
[Table("bpg_propuesta_categoria")]
[Index(nameof(PcaPreIdPropuesta), Name = "ix_propuesta_categoria_propuesta")]
public class PropuestaCategoria
{
    [Key]
    [Column("pca_id_propuesta_categoria")]
    public long PcaIdPropuestaCategoria { get; set; }

    [Column("pca_pre_id_propuesta")]
    public long PcaPreIdPropuesta { get; set; }

    [ForeignKey("PcaPreIdPropuesta")]
    public Propuesta? PcaPrePropuesta { get; set; }

    [Column("pca_cat_id_categoria")]
    public long PcaCatIdCategoria { get; set; }

    [ForeignKey("PcaCatIdCategoria")]
    public Categoria? PcaCatCategoria { get; set; }

    [Required]
    [MaxLength(200)]
    [Column("pca_usuario_creacion")]
    public string PcaUsuarioCreacion { get; set; } = string.Empty;

    [Column("pca_fecha_creacion")]
    public DateTime PcaFechaCreacion { get; set; }

    [MaxLength(200)]
    [Column("pca_usuario_modificacion")]
    public string? PcaUsuarioModificacion { get; set; }

    [Column("pca_fecha_modificacion")]
    public DateTime? PcaFechaModificacion { get; set; }

    [Column("pca_estado")]
    public bool PcaEstado { get; set; } = true;

    [Column("pca_fecha_insercion")]
    public DateTime PcaFechaInsercion { get; set; } = DateTime.UtcNow;
}
