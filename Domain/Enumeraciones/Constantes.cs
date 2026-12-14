namespace BrigadaDePoda.Api.Domain.Enumeraciones;

/// <summary>Estados del flujo de una propuesta de poda.</summary>
public static class EstadoPropuesta
{
    public const string Nueva = "nueva";
    public const string Revisada = "revisada";
    public const string EnProgreso = "en_progreso";
    public const string Ejecutada = "ejecutada";
    public const string Cerrada = "cerrada";

    // Flujo nuevo (tanda 3 §2.2): las reglas de decisión determinan el estado.
    public const string EnRevision = "en_revision";
    public const string EnProceso = "en_proceso";

    /// <summary>Estados que produce el flujo nuevo (los demás se conservan solo por compatibilidad).</summary>
    public static readonly IReadOnlyList<string> FlujoNuevo = new[] { Nueva, EnRevision, EnProceso, Cerrada };

    /// <summary>Transiciones permitidas (estado origen -> estados destino).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Transiciones = new Dictionary<string, string[]>
    {
        [Nueva] = new[] { Revisada, EnProgreso, Cerrada },
        [Revisada] = new[] { EnProgreso, Cerrada },
        [EnProgreso] = new[] { Ejecutada, Revisada, Cerrada },
        [Ejecutada] = new[] { EnProgreso, Cerrada },
        [Cerrada] = Array.Empty<string>(),
    };
}

/// <summary>Tipos de evento de la línea de tiempo de una propuesta.</summary>
public static class TipoEventoPropuesta
{
    public const string Creacion = "creacion";
    public const string Lectura = "lectura";
    public const string EdicionColaborador = "edicion_colaborador";
    public const string CambioEstado = "cambio_estado";
    public const string SolicitudAprobacion = "solicitud_aprobacion";
    public const string Aprobacion = "aprobacion";
    public const string Rechazo = "rechazo";
    public const string Ejecucion = "ejecucion";
    public const string Clasificacion = "clasificacion";
    public const string Comentario = "comentario";

    // Flujo nuevo (tanda 3 §2.10): una entrada por cada cambio de gestión.
    public const string IngresadaFormulario = "ingresada_formulario";
    public const string ContenidoModificado = "contenido_modificado";
    public const string ResponsableAsignado = "responsable_asignado";
    public const string LiderAsignado = "lider_asignado";
    public const string DecisionLiderDescartada = "decision_lider_descartada";
    public const string DecisionBrigada = "decision_brigada";
    public const string DecisionLider = "decision_lider";
    public const string DecisionFinal = "decision_final";
    public const string ConfirmacionFinal = "confirmacion_final";
    public const string ImpactoRegistrado = "impacto_registrado";
    public const string Cerrada = "cerrada";
    public const string ProyectoAsociado = "proyecto_asociado";
    public const string ProyectoDesasociado = "proyecto_desasociado";
    public const string SeguimientoProgramado = "seguimiento_programado";
    public const string SeguimientoReprogramado = "seguimiento_reprogramado";
    public const string SeguimientoRealizado = "seguimiento_realizado";
    public const string SeguimientoCancelado = "seguimiento_cancelado";
    public const string NotificacionSlack = "notificacion_slack";
}

/// <summary>Códigos de los caminos (decisiones) de una propuesta.</summary>
public static class CaminoCodigo
{
    public const string Eliminar = "eliminar";
    public const string Simplificar = "simplificar";
    public const string Automatizar = "automatizar";
    public const string AclararProcedimiento = "aclarar_procedimiento";
    public const string Mantener = "mantener";
    public const string NoSe = "no_se";

    /// <summary>Acciones que se tratan igual: concuerdan y exigen impacto para cerrar (R-DEC-04).</summary>
    public static readonly IReadOnlyList<string> Acciones = new[] { Eliminar, Simplificar, Automatizar };

    public static bool EsAccion(string? codigo) => codigo is not null && Acciones.Contains(codigo);

    /// <summary>Valores que puede registrar la brigada o el líder.</summary>
    public static readonly IReadOnlyList<string> DecisionesDeGestion =
        new[] { Eliminar, Simplificar, Automatizar, AclararProcedimiento, Mantener };

    /// <summary>Valores válidos de la confirmación (R-DEC-05).</summary>
    public static readonly IReadOnlyList<string> Confirmaciones =
        new[] { Eliminar, Simplificar, Automatizar, Mantener };
}

/// <summary>Decisiones del jefe inmediato sobre una propuesta.</summary>
public static class DecisionJefeTipo
{
    public const string Aprobada = "aprobada";
    public const string Rechazada = "rechazada";
}

/// <summary>Estados de una solicitud de aprobación al jefe inmediato.</summary>
public static class EstadoSolicitudAprobacionTipo
{
    public const string Pendiente = "pendiente";
    public const string Aprobada = "aprobada";
    public const string Rechazada = "rechazada";
    public const string Cancelada = "cancelada";
}

/// <summary>Estados de una ola.</summary>
public static class EstadoOla
{
    public const string Programada = "programada";
    public const string Activa = "activa";
    public const string Cerrada = "cerrada";
}

/// <summary>Tipos de filtro de la población foco de una ola.</summary>
public static class TipoFiltroPoblacion
{
    public const string Area = "area";
    public const string Subarea = "subarea";
    public const string Nivel = "nivel";
    public const string MiembroComite = "miembro_comite";
}

/// <summary>Tipos de regla del motor de clasificación.</summary>
public static class TipoRegla
{
    public const string CaminoSugerido = "camino_sugerido";
    public const string Criticidad = "criticidad";
    public const string ClasificacionArea = "clasificacion_area";
}

/// <summary>
/// Roles de negocio del catálogo <c>rol</c>. No son permisos: la autorización la maneja
/// SuperIdentity; estas entradas alimentan las listas desplegables.
/// </summary>
public static class RolComite
{
    /// <summary>Código del rol de miembro del Comité de Poda.</summary>
    public const string MiembroComite = "miembro_comite";

    /// <summary>Etiqueta legible del rol.</summary>
    public const string MiembroComiteLabel = "Miembro del Comité de Poda";

    /// <summary>Código del rol de miembro de la brigada (sinónimo de <see cref="MiembroComite"/>).</summary>
    public const string MiembroBrigada = "miembro_brigada";

    /// <summary>Etiqueta legible del rol de miembro de la brigada.</summary>
    public const string MiembroBrigadaLabel = "Miembro de la Brigada de Poda";
}

/// <summary>Alcances de consulta del listado de propuestas.</summary>
public static class AlcancePropuesta
{
    public const string Mio = "mio";
    public const string Equipo = "equipo";
    public const string Backlog = "backlog";

    /// <summary>Propuestas donde el usuario es líder, guardado o derivado por jerarquía (tanda 3 §3.3).</summary>
    public const string Lider = "lider";
}
