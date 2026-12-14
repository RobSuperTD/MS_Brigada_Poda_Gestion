namespace BrigadaDePoda.Api.Dtos.Gestion;

/// <summary>
/// Filtros del listado de propuestas leídas de Snowflake (tanda 3 §2.9). Se aplican en memoria sobre la
/// unión «contenido + ficha de gestión».
/// </summary>
public sealed class FiltroGestion
{
    /// <summary><c>backlog</c> (brigada) o <c>lider</c> (propuestas donde el usuario es líder).</summary>
    public string Alcance { get; set; } = "backlog";

    public string? Busqueda { get; set; }
    public string[] Estado { get; set; } = Array.Empty<string>();
    public string[] DecisionUsuario { get; set; } = Array.Empty<string>();
    public string[] DecisionBrigada { get; set; } = Array.Empty<string>();
    public string[] DecisionLider { get; set; } = Array.Empty<string>();
    public string[] DecisionFinal { get; set; } = Array.Empty<string>();
    public string[] Lider { get; set; } = Array.Empty<string>();
    public string[] Responsable { get; set; } = Array.Empty<string>();
    public long[] Proyecto { get; set; } = Array.Empty<long>();

    /// <summary>Solo las que nadie ha gestionado (sin ficha).</summary>
    public bool? SinGestionar { get; set; }

    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public decimal? HorasMesMin { get; set; }
    public decimal? HorasMesMax { get; set; }

    public string? Orden { get; set; }
    public string? Direccion { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 25;
}
