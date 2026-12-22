namespace BrigadaDePoda.Api.Domain.Formulario;

/// <summary>
/// Opción de un catálogo. <see cref="Codigo"/> es <c>null</c> cuando el valor es <b>texto libre</b> que no
/// coincide con el catálogo: nada se pierde, se conserva la <see cref="Etiqueta"/> original.
/// </summary>
public sealed record OpcionCatalogo(string? Codigo, string Etiqueta);

/// <summary>Autor de la propuesta. Solo se entrega a la brigada; al líder se le omite (anonimato).</summary>
public sealed record AutorFormulario(string? Documento, string? Nombre);

/// <summary>
/// Contrato de negocio del contenido de una propuesta: lo que la app expone, adaptado desde las
/// columnas de Snowflake (tanda 3 §3.3). Lo produce <c>MapeadorFormulario</c>.
/// </summary>
public sealed record PropuestaContenido
{
    /// <summary>ID de la respuesta (texto): «13» en el formulario, «EI-114» en el histórico.</summary>
    public string IdRespuestaFormulario { get; init; } = string.Empty;
    public DateTime? FechaFormulario { get; init; }
    public AutorFormulario Autor { get; init; } = new(null, null);
    public string? Actividad { get; init; }
    public OpcionCatalogo? TipoSituacion { get; init; }
    public string? QuePasa { get; init; }

    /// <summary>Código de frecuencia: <c>diaria</c>, <c>semanal</c>, <c>mensual</c> o <c>por_eventos</c>.</summary>
    public string? Frecuencia { get; init; }

    public decimal? Veces { get; init; }
    public decimal? EventosAlMes { get; init; }
    public decimal? MinutosPorVez { get; init; }
    public decimal? Personas { get; init; }
    public decimal? FactorMensual { get; init; }

    /// <summary>R-CALC calculado al leer (ya no se persiste).</summary>
    public decimal HorasMes { get; init; }

    public decimal HorasAno { get; init; }

    public IReadOnlyList<OpcionCatalogo> Afectacion { get; init; } = Array.Empty<OpcionCatalogo>();
    public IReadOnlyList<OpcionCatalogo> OtrasAreas { get; init; } = Array.Empty<OpcionCatalogo>();
    public IReadOnlyList<OpcionCatalogo> Herramientas { get; init; } = Array.Empty<OpcionCatalogo>();
    public OpcionCatalogo? Control { get; init; }

    /// <summary>Camino sugerido por el autor: <c>eliminar</c>, <c>simplificar</c> (incluye lo que el autor sugirió como «automatizar»),
    /// <c>aclarar_procedimiento</c> o <c>no_se</c>; <c>null</c> si no se pudo mapear.</summary>
    public string? DecisionUsuario { get; init; }

    public string? IdeaMejora { get; init; }
    public bool DatosIncompletos { get; init; }

    /// <summary>Hash del contenido de la respuesta (para <c>contenido_modificado</c>).</summary>
    public string HashContenido { get; init; } = string.Empty;
}
