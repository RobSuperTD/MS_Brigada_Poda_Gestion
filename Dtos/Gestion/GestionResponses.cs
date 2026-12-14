using BrigadaDePoda.Api.Domain.Formulario;

namespace BrigadaDePoda.Api.Dtos.Gestion;

/// <summary>Persona referida en una propuesta (responsable, actor de un evento).</summary>
public sealed record PersonaResponse(string? Documento, string? Nombre, string? Cargo = null);

/// <summary>
/// Líder de la propuesta (tanda 3 §3.3). <see cref="Confirmado"/> es <c>false</c> cuando es solo el jefe del
/// autor derivado por jerarquía y todavía no está guardado.
/// </summary>
public sealed record LiderResponse(string? Documento, string? Nombre, string? Cargo, string? Origen, bool Confirmado);

public sealed record ProyectoResponse(long Id, string Nombre, string Tipo);

public sealed record ImpactoResponse(int? Personas, decimal? HorasMes);

public sealed record FuenteResponse(DateTime ActualizadoEnUtc, bool Desactualizada);

/// <summary>
/// Fila del backlog y de «Mis decisiones». El <c>id</c> público es el ID de respuesta de Forms: existe antes
/// que la ficha de gestión. Para el líder se omiten el autor, el responsable y el impacto (anonimato).
/// </summary>
public record PropuestaGestionResponse
{
    public long Id { get; init; }
    public DateTime? Fecha { get; init; }
    public string? Actividad { get; init; }
    public OpcionCatalogo? TipoSituacion { get; init; }
    public string? Frecuencia { get; init; }
    public decimal HorasMes { get; init; }
    public decimal HorasAno { get; init; }
    public bool DatosIncompletos { get; init; }

    /// <summary>Solo para la brigada; el líder nunca recibe la identidad del autor.</summary>
    public AutorFormulario? Autor { get; init; }

    public string Estado { get; init; } = string.Empty;

    /// <summary><c>true</c> si todavía no tiene ficha de gestión (nadie la ha tocado).</summary>
    public bool SinGestionar { get; init; }

    public string? DecisionUsuario { get; init; }
    public string? DecisionBrigada { get; init; }
    public string? DecisionLider { get; init; }
    public string? DecisionFinal { get; init; }
    public bool ConfirmacionPendiente { get; init; }

    /// <summary>Quién pidió aclarar el procedimiento (la confirmación debe hacerla otra persona). Solo la brigada.</summary>
    public string? DocumentoDecisorBrigada { get; init; }

    public LiderResponse? Lider { get; init; }
    public bool LiderNoDisponible { get; init; }

    /// <summary>Solo para la brigada.</summary>
    public PersonaResponse? Responsable { get; init; }

    public IReadOnlyList<ProyectoResponse> Proyectos { get; init; } = Array.Empty<ProyectoResponse>();

    /// <summary>Solo para la brigada.</summary>
    public ImpactoResponse? Impacto { get; init; }

    public DateTime? FechaCierre { get; init; }
}

/// <summary>Clasificación interna de la brigada (proceso, criticidad, duplicado, análisis).</summary>
public sealed record ClasificacionResponse(
    long? ProcesoId, string? Proceso, string? TipoProceso,
    long? CriticidadId, string? Criticidad,
    long? GrupoDuplicadoId, string? GrupoDuplicado,
    string? AnalisisInformacion);

/// <summary>Detalle de una propuesta: la fila más el contenido completo del formulario.</summary>
public sealed record PropuestaDetalleGestionResponse : PropuestaGestionResponse
{
    public string? QuePasa { get; init; }
    public decimal? Veces { get; init; }
    public decimal? EventosAlMes { get; init; }
    public decimal? MinutosPorVez { get; init; }
    public decimal? Personas { get; init; }
    public decimal? FactorMensual { get; init; }
    public IReadOnlyList<OpcionCatalogo> Afectacion { get; init; } = Array.Empty<OpcionCatalogo>();
    public IReadOnlyList<OpcionCatalogo> OtrasAreas { get; init; } = Array.Empty<OpcionCatalogo>();
    public IReadOnlyList<OpcionCatalogo> Herramientas { get; init; } = Array.Empty<OpcionCatalogo>();
    public OpcionCatalogo? Control { get; init; }
    public string? IdeaMejora { get; init; }

    /// <summary>Solo para la brigada.</summary>
    public ClasificacionResponse? Clasificacion { get; init; }

    public FuenteResponse? Fuente { get; init; }
}

/// <summary>Respuesta de listas con el estado de la fuente (Snowflake).</summary>
public sealed class ListaGestionResponse
{
    public IReadOnlyList<PropuestaGestionResponse> Items { get; init; } = Array.Empty<PropuestaGestionResponse>();
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public FuenteResponse? Fuente { get; init; }
}

/// <summary>
/// Resumen para las tarjetas de estadísticas de las tablas (mismo corte que el listado: respeta los filtros).
/// Para el líder cuenta solo sus propuestas.
/// </summary>
public sealed class ResumenGestionResponse
{
    public int Total { get; init; }
    public int SinGestionar { get; init; }

    /// <summary>Cantidad por estado (<c>nueva</c>, <c>en_revision</c>, <c>en_proceso</c>, <c>cerrada</c>); siempre las cuatro claves.</summary>
    public IReadOnlyDictionary<string, int> PorEstado { get; init; } = new Dictionary<string, int>();

    /// <summary>Con decisión final registrada.</summary>
    public int ConDecisionFinal { get; init; }

    /// <summary>Aún sin decisión del líder y sin decisión final: lo que le falta decidir al líder.</summary>
    public int PendientesDeLider { get; init; }

    /// <summary>Esperan la confirmación de otro miembro de la brigada.</summary>
    public int ConfirmacionPendiente { get; init; }

    public int ConProyecto { get; init; }
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public FuenteResponse? Fuente { get; init; }
}

/// <summary>Opción de un filtro de columna que depende de los datos (p. ej. los líderes).</summary>
public sealed record OpcionFiltroResponse(string Valor, string Etiqueta);

public sealed class OpcionesFiltroGestionResponse
{
    public IReadOnlyList<OpcionFiltroResponse> Lideres { get; init; } = Array.Empty<OpcionFiltroResponse>();
}

/// <summary>Evento de la línea de tiempo (tanda 3 §2.10).</summary>
public sealed record EventoGestionResponse(
    long Id,
    string Tipo,
    string Etiqueta,
    DateTime FechaEvento,
    DateTime FechaRegistro,
    PersonaResponse Actor,
    string Origen,
    string? Descripcion,
    string? EstadoAnterior,
    string? EstadoResultante,
    System.Text.Json.JsonElement? Datos);
