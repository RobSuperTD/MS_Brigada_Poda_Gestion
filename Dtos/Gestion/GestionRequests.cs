using System.ComponentModel.DataAnnotations;

namespace BrigadaDePoda.Api.Dtos.Gestion;

/// <summary>Decisión de la brigada, del líder o confirmación: <c>{ "camino": "simplificar" }</c>.</summary>
public sealed class DecisionGestionRequest
{
    [Required]
    public string Camino { get; set; } = string.Empty;
}

public sealed class ImpactoGestionRequest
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

public sealed class ProyectosGestionRequest
{
    public List<long> IdsProyecto { get; set; } = new();
}

/// <summary>Acción en bloque: <c>responsable</c> (documento), <c>proyectos</c> (idsProyecto) o <c>decision-brigada</c> (camino).</summary>
public sealed class AccionEnBloqueRequest
{
    [Required]
    [MinLength(1)]
    public List<long> Ids { get; set; } = new();

    public string? Documento { get; set; }
    public string? Camino { get; set; }
    public List<long>? IdsProyecto { get; set; }
}

public sealed record ResultadoEnBloque(long Id, bool Ok, string? Codigo, string? Mensaje);
