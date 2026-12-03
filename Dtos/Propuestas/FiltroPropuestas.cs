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
    public string? Busqueda { get; init; }

    /// <summary>Orden: <c>fecha</c> (defecto), <c>horas</c> o <c>criticidad</c>.</summary>
    public string Orden { get; init; } = OrdenPropuesta.Fecha;

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 25;
}

/// <summary>Órdenes de listado soportados.</summary>
public static class OrdenPropuesta
{
    public const string Fecha = "fecha";
    public const string Horas = "horas";
    public const string Criticidad = "criticidad";
}
