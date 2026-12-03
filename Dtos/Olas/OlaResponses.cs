namespace BrigadaDePoda.Api.Dtos.Olas;

public class OlaResponse
{
    public long IdOla { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public string? Descripcion { get; init; }
    public DateOnly FechaInicio { get; init; }
    public DateOnly FechaFin { get; init; }
    public string Estado { get; init; } = string.Empty;

    /// <summary>Etiqueta legible del estado de la ola (Activa, Programada, Cerrada).</summary>
    public string EstadoLabel { get; init; } = string.Empty;
    public DateTime? FechaCierre { get; init; }
    public int CantidadPropuestas { get; init; }
    public IReadOnlyList<PoblacionFocoResponse> PoblacionFoco { get; init; } = Array.Empty<PoblacionFocoResponse>();
}

public class PoblacionFocoResponse
{
    public string Tipo { get; init; } = string.Empty;

    /// <summary>Etiqueta legible del tipo de filtro (Área, Subárea, Nivel...).</summary>
    public string TipoLabel { get; init; } = string.Empty;

    public string Valor { get; init; } = string.Empty;

    /// <summary>Etiqueta legible del valor (p. ej. «Producción» en lugar de «PRODUCCION»).</summary>
    public string ValorLabel { get; init; } = string.Empty;
}
