namespace BrigadaDePoda.Api.Dtos.Comunes;

/// <summary>Respuesta paginada estándar de la API.</summary>
public class RespuestaPaginada<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int Total { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
}

/// <summary>Error estándar de la API.</summary>
public class RespuestaError
{
    public ErrorDetalle Error { get; init; } = new();
}

public class ErrorDetalle
{
    public string Code { get; init; } = "ERROR";
    public string Message { get; init; } = string.Empty;
    public IReadOnlyList<ErrorCampo> Details { get; init; } = Array.Empty<ErrorCampo>();
    public string? CorrelationId { get; init; }
}

public class ErrorCampo
{
    public string Field { get; init; } = string.Empty;
    public string Message { get; init; } = string.Empty;
}
