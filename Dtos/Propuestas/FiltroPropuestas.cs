using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Dtos.Propuestas;

/// <summary>
/// Parámetros de consulta del listado de propuestas.
/// Los filtros son combinables entre sí (US-CM-01).
/// </summary>
public class FiltroPropuestas
{
    public string Alcance { get; init; } = AlcancePropuesta.Mio;
    public string? Estado { get; init; }
    public string? CaminoDecidido { get; init; }
    public string? CaminoSugerido { get; init; }
    public string? Criticidad { get; init; }
    public string? Proceso { get; init; }
    public string? Area { get; init; }
    public string? Subarea { get; init; }
    public long? GrupoDuplicadoId { get; init; }
    public long? OlaId { get; init; }
    public bool? RequiereAprobacion { get; init; }
    public decimal? HorasMesMin { get; init; }
    public decimal? HorasMesMax { get; init; }
    public DateTime? Desde { get; init; }
    public DateTime? Hasta { get; init; }

    /// <summary>
    /// Búsqueda libre. Cubre varios campos de texto: actividad, descripción, autor,
    /// documento, acción a tomar, responsable e idea de mejora.
    /// </summary>
    public string? Busqueda { get; init; }

    /// <summary>Columna por la que se ordena: <c>fecha</c>, <c>horas</c>, <c>criticidad</c>, ...</summary>
    public string Orden { get; init; } = OrdenPropuesta.Fecha;

    /// <summary>
    /// Dirección del orden: <c>asc</c>, <c>desc</c> o vacío (sin orden explícito).
    /// </summary>
    public string? Direccion { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
}

/// <summary>Órdenes de listado soportados (columnas ordenables de la tabla).</summary>
public static class OrdenPropuesta
{
    public const string Fecha = "fecha";
    public const string Horas = "horas";
    public const string Criticidad = "criticidad";
    public const string Actividad = "actividad";
    public const string Autor = "autor";
    public const string Estado = "estado";
    public const string Camino = "camino";
    public const string Proceso = "proceso";
    public const string Ola = "ola";

    /// <summary>Columnas que se pueden ordenar desde el encabezado de la tabla.</summary>
    public static readonly IReadOnlyList<string> Columnas = new[]
    {
        Fecha, Horas, Criticidad, Actividad, Autor, Estado, Camino, Proceso, Ola
    };
}

/// <summary>Direcciones de orden soportadas.</summary>
public static class DireccionOrden
{
    public const string Asc = "asc";
    public const string Desc = "desc";
}
