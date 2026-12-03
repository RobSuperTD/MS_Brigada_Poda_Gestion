namespace BrigadaDePoda.Api.Domain.Enumeraciones;

/// <summary>Estados del flujo de una propuesta de poda.</summary>
public static class EstadoPropuesta
{
    public const string Nueva = "nueva";
    public const string Revisada = "revisada";
    public const string EnProgreso = "en_progreso";
    public const string Ejecutada = "ejecutada";
    public const string Cerrada = "cerrada";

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
}

/// <summary>Alcances de consulta del listado de propuestas.</summary>
public static class AlcancePropuesta
{
    public const string Mio = "mio";
    public const string Equipo = "equipo";
    public const string Backlog = "backlog";
}
