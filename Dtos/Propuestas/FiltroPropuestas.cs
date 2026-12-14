using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Dtos.Propuestas;

/// <summary>
/// Parámetros de consulta del listado de propuestas.
/// Los filtros son combinables entre sí (US-CM-01). Los filtros de catálogo aceptan **varios**
/// valores simultáneos (se envían como parámetros repetidos: <c>?estado=nueva&amp;estado=revisada</c>).
/// </summary>
public class FiltroPropuestas
{
    public string Alcance { get; init; } = AlcancePropuesta.Mio;

    /// <summary>Estados de la propuesta (filtro de catálogo múltiple).</summary>
    public IReadOnlyList<string>? Estados { get; init; }

    /// <summary>Caminos sugeridos (filtro de catálogo múltiple).</summary>
    public IReadOnlyList<string>? CaminosSugeridos { get; init; }

    /// <summary>Caminos decididos (filtro de catálogo múltiple).</summary>
    public IReadOnlyList<string>? CaminosDecididos { get; init; }

    /// <summary>Procesos (filtro de catálogo múltiple).</summary>
    public IReadOnlyList<string>? Procesos { get; init; }

    /// <summary>Olas (filtro de catálogo múltiple).</summary>
    public IReadOnlyList<long>? OlaIds { get; init; }

    /// <summary>Responsables de Comité (filtro de catálogo múltiple, ids de <c>persona_rol</c>).</summary>
    public IReadOnlyList<string>? ResponsableDocumentos { get; init; }

    /// <summary>Grupos de duplicados (filtro de catálogo múltiple).</summary>
    public IReadOnlyList<long>? GrupoDuplicadoIds { get; init; }

    /// <summary>
    /// Deja solo las propuestas cuyo responsable es el usuario en sesión
    /// (comparado por documento contra <c>persona_rol</c>).
    /// </summary>
    public bool SoloMiResponsable { get; init; }

    public string? Criticidad { get; init; }
    public string? Area { get; init; }
    public string? Subarea { get; init; }
    public bool? RequiereAprobacion { get; init; }
    public decimal? HorasMesMin { get; init; }
    public decimal? HorasMesMax { get; init; }
    public DateTime? Desde { get; init; }
    public DateTime? Hasta { get; init; }

    /// <summary>
    /// Búsqueda libre. Cubre varios campos de texto: actividad, descripción, autor,
    /// documento, responsable e idea de mejora.
    /// </summary>
    public string? Busqueda { get; init; }

    /// <summary>Columna por la que se ordena: <c>fecha</c>, <c>horas</c>, <c>criticidad</c>, ...</summary>
    public string Orden { get; init; } = OrdenPropuesta.Fecha;

    /// <summary>
    /// Dirección del orden: <c>asc</c>, <c>desc</c> o vacío (sin orden explícito).
    /// </summary>
    public string? Direccion { get; init; }

    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 15;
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
    public const string CaminoSugerido = "caminosugerido";
    public const string CaminoDecidido = "caminodecidido";
    public const string Proceso = "proceso";
    public const string Ola = "ola";
    public const string Responsable = "responsable";
    public const string GrupoDuplicado = "grupoduplicado";

    /// <summary>Columnas que se pueden ordenar desde el encabezado de la tabla.</summary>
    public static readonly IReadOnlyList<string> Columnas = new[]
    {
        Fecha, Horas, Criticidad, Actividad, Autor, Estado, CaminoSugerido, CaminoDecidido, Proceso, Ola,
        Responsable, GrupoDuplicado
    };
}

/// <summary>
/// Campos por los que se puede agrupar el backlog. La agrupación se aplica sobre los
/// registros de la página actual, en el cliente.
/// </summary>
public static class AgrupacionPropuesta
{
    public const string Autor = "autor";
    public const string Estado = "estado";
    public const string Ola = "ola";
    public const string CaminoSugerido = "caminosugerido";
    public const string CaminoDecidido = "caminodecidido";
    public const string Criticidad = "criticidad";
    public const string Proceso = "proceso";
    public const string Responsable = "responsable";

    public static readonly IReadOnlyList<string> Campos = new[]
    {
        Autor, Estado, Ola, CaminoSugerido, CaminoDecidido, Criticidad, Proceso, Responsable
    };
}

/// <summary>Direcciones de orden soportadas.</summary>
public static class DireccionOrden
{
    public const string Asc = "asc";
    public const string Desc = "desc";
}
