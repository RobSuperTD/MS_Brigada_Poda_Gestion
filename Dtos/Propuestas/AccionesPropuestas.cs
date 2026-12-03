using System.ComponentModel.DataAnnotations;

namespace BrigadaDePoda.Api.Dtos.Propuestas;

/// <summary>Tipos de acción masiva soportados por el Comité.</summary>
public static class AccionMasivaTipo
{
    public const string Estado = "estado";
    public const string Accion = "accion";
    public const string Aprobacion = "aprobacion";
}

/// <summary>Acción aplicada en bloque a varias propuestas del backlog.</summary>
public class AccionMasivaRequest
{
    /// <summary>Identificadores de las propuestas seleccionadas.</summary>
    [Required]
    [MinLength(1, ErrorMessage = "Seleccione al menos una propuesta.")]
    public List<long> IdsPropuesta { get; set; } = new();

    /// <summary>Tipo de acción: <c>estado</c>, <c>accion</c> o <c>aprobacion</c>.</summary>
    [Required]
    public string Accion { get; set; } = string.Empty;

    /// <summary>Estado destino (obligatorio cuando la acción es <c>estado</c>).</summary>
    public string? Estado { get; set; }

    /// <summary>Acción a tomar (obligatorio cuando la acción es <c>accion</c>).</summary>
    [MaxLength(2000)]
    public string? AccionATomar { get; set; }

    [MaxLength(200)]
    public string? Responsable { get; set; }

    [MaxLength(400)]
    public string? Motivo { get; set; }
}

/// <summary>Resultado de aplicar la acción masiva a una propuesta.</summary>
public class ResultadoAccionMasiva
{
    public long IdPropuesta { get; init; }
    public bool Exitosa { get; init; }
    public string? Mensaje { get; init; }
}

/// <summary>Asignación de una propuesta a un grupo de duplicados (US-CM-06).</summary>
public class AsignarDuplicadoRequest
{
    [Required]
    public long GrupoDuplicadoId { get; set; }

    /// <summary>
    /// Confirmación explícita para agrupar propuestas de autores distintos
    /// (US-CM-06: no se puede asignar sin confirmación).
    /// </summary>
    public bool ConfirmarAutoresDistintos { get; init; }
}

/// <summary>Resumen de un grupo de duplicados con sus horas reportadas vs. sin duplicar (R-DUP).</summary>
public class GrupoDuplicadoResumen
{
    public long IdGrupoDuplicado { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public int CantidadPropuestas { get; init; }
    public decimal HorasMesReportadas { get; init; }
    public decimal HorasMesSinDuplicar { get; init; }
    public decimal HorasAnoReportadas { get; init; }
    public IReadOnlyList<long> IdsPropuesta { get; init; } = Array.Empty<long>();
}

/// <summary>
/// Alta o edición de un grupo de duplicados. Los grupos **no** se siembran: el Comité los crea
/// a medida que agrupa las propuestas que considera duplicadas.
/// </summary>
public class GrupoDuplicadoRequest
{
    /// <summary>
    /// Código técnico del grupo. Si se omite, la API genera el siguiente correlativo (D01, D02...).
    /// </summary>
    [MaxLength(150)]
    public string? Codigo { get; init; }

    /// <summary>Nombre legible del grupo (lo que ve el usuario).</summary>
    [Required]
    [MaxLength(150)]
    [MinLength(3, ErrorMessage = "El nombre del grupo debe tener al menos 3 caracteres.")]
    public string Nombre { get; init; } = string.Empty;

    [MaxLength(300)]
    public string? Descripcion { get; init; }
}

/// <summary>Grupo de duplicados devuelto por el CRUD.</summary>
public class GrupoDuplicadoResponse
{
    public long IdGrupoDuplicado { get; init; }
    public string Codigo { get; init; } = string.Empty;
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public int CantidadPropuestas { get; init; }
    public DateTime FechaCreacion { get; init; }
}

/// <summary>Resumen estadístico del alcance consultado (tarjetas del backlog y la analítica).</summary>
public class ResumenPropuestas
{
    public int Total { get; init; }
    public IReadOnlyDictionary<string, int> PorEstado { get; init; } = new Dictionary<string, int>();

    /// <summary>Etiqueta legible de cada estado (clave: código, valor: etiqueta).</summary>
    public IReadOnlyDictionary<string, string> EtiquetasEstado { get; init; } = new Dictionary<string, string>();
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public int RequierenAprobacion { get; init; }
    public int SinClasificar { get; init; }
    public int ConProceso { get; init; }
    public int ConDuplicado { get; init; }
    public int ConMacroproyecto { get; init; }
    public decimal PorcentajeMacroproyecto { get; init; }

    /// <summary>Cantidad de propuestas en un estado concreto.</summary>
    public int EnEstado(string estado) => PorEstado.TryGetValue(estado, out var valor) ? valor : 0;
}
