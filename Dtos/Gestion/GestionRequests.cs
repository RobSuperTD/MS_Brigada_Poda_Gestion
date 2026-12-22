using System.ComponentModel.DataAnnotations;

namespace BrigadaDePoda.Api.Dtos.Gestion;

/// <summary>Decisión de la brigada o del líder: <c>{ "camino": "simplificar" }</c>.</summary>
public sealed class DecisionGestionRequest
{
    [Required]
    public string Camino { get; set; } = string.Empty;
}

/// <summary>
/// Decisión del líder (tanda 4): la justificación y la estimación de coste laboral son obligatorias con cualquier decisión
/// (R-DEC-11 y R-DEC-12); las horas son <b>por persona</b>.
/// </summary>
public sealed class DecisionLiderRequest
{
    [Required]
    public string Camino { get; set; } = string.Empty;

    public string? Justificacion { get; set; }
    public int? CantidadPersonas { get; set; }
    public decimal? HorasMes { get; set; }
}

/// <summary>
/// Rechazar la asignación como líder (R-DEC-13 y R-DEC-14): la justificación es obligatoria; el nuevo líder, salvo si el líder llegó por un
/// proyecto (entonces la propuesta vuelve a la brigada y no se envía).
/// </summary>
public sealed class RechazarAsignacionRequest
{
    public string? Justificacion { get; set; }
    public string? DocumentoNuevoLider { get; set; }
}

/// <summary>«Pasar a seguimiento»: fecha y hora del seguimiento (opcional; si falta la calcula el backend).</summary>
public sealed class PasarSeguimientoRequest
{
    public DateTime? FechaSeguimiento { get; set; }
}

/// <summary>
/// Impacto y cierre (tanda 4, R-IMP-01): personas afectadas y horas al mes <b>por persona</b>, obligatorias siempre (incluida la decisión
/// final «mantener»). Se registran y la propuesta se cierra en un solo paso.
/// </summary>
public sealed class CerrarGestionRequest
{
    public int? CantidadPersonas { get; set; }
    public decimal? HorasMes { get; set; }
}

/// <summary>Persona elegida por documento (líder o responsable).</summary>
public sealed class PersonaGestionRequest
{
    [Required]
    public string Documento { get; set; } = string.Empty;
}

public sealed class ComentarioGestionRequest
{
    [Required]
    [MaxLength(2000)]
    public string Comentario { get; set; } = string.Empty;
}

/// <summary>Clasificación interna de la brigada: solo se cambian los campos informados.</summary>
public sealed class ClasificacionGestionRequest
{
    public long? ProcesoId { get; set; }

    [MaxLength(20)]
    public string? TipoProceso { get; set; }

    public long? CriticidadId { get; set; }
    public long? GrupoDuplicadoId { get; set; }

    /// <summary>
    /// Camino decidido heredado: solo se acepta con la funcionalidad <c>CaminoDecidido</c> encendida (lo
    /// sustituyen las decisiones de brigada y líder).
    /// </summary>
    public long? CaminoDecididoId { get; set; }

    [MaxLength(4000)]
    public string? AnalisisInformacion { get; set; }
}

/// <summary>Proyecto de una propuesta: uno solo; <c>null</c> la deja sin proyecto.</summary>
public sealed class ProyectoGestionRequest
{
    public long? IdProyecto { get; set; }
}

/// <summary>Acción en bloque: <c>responsable</c> (documento), <c>proyecto</c> (idProyecto) o <c>decision-brigada</c> (camino).</summary>
public sealed class AccionEnBloqueRequest
{
    [Required]
    [MinLength(1)]
    public List<string> Ids { get; set; } = new();

    public string? Documento { get; set; }
    public string? Camino { get; set; }
    public long? IdProyecto { get; set; }
}

public sealed record ResultadoEnBloque(long Id, bool Ok, string? Codigo, string? Mensaje);

/// <summary>Resultado de una acción en bloque sobre propuestas; <paramref name="Id"/> es el ID de respuesta (texto).</summary>
public sealed record ResultadoEnBloquePropuesta(string Id, bool Ok, string? Codigo, string? Mensaje);
