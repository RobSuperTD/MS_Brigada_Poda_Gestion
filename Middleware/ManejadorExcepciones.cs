using System.Text.Json;
using BrigadaDePoda.Api.Dtos.Comunes;
using BrigadaDePoda.Api.Servicios;

namespace BrigadaDePoda.Api.Middleware;

/// <summary>
/// Manejo global de excepciones: produce el envelope de error único de la API
/// (specificación §9.2) e incluye el CorrelationId en la respuesta y en los logs.
/// </summary>
public class ManejadorExcepciones
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ManejadorExcepciones> _logger;

    public ManejadorExcepciones(RequestDelegate next, ILogger<ManejadorExcepciones> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception exception)
        {
            var correlationId = context.TraceIdentifier;
            context.Response.ContentType = "application/json; charset=utf-8";

            var (statusCode, codigo, mensaje, detalles) = exception switch
            {
                ErrorNegocioException error =>
                    (error.StatusCode, error.Codigo, error.Message, (IReadOnlyList<ErrorCampo>)Array.Empty<ErrorCampo>()),
                ArgumentException => (StatusCodes.Status400BadRequest, "VALIDATION_ERROR", exception.Message,
                    (IReadOnlyList<ErrorCampo>)Array.Empty<ErrorCampo>()),
                _ => (StatusCodes.Status500InternalServerError, "INTERNAL_ERROR",
                    "Ocurrio un error inesperado. Intente nuevamente.", (IReadOnlyList<ErrorCampo>)Array.Empty<ErrorCampo>())
            };

            context.Response.StatusCode = statusCode;

            if (statusCode >= 500)
            {
                _logger.LogError(exception, "Error no controlado. CorrelationId: {CorrelationId}", correlationId);
            }
            else
            {
                _logger.LogWarning(exception, "Error de negocio. CorrelationId: {CorrelationId}", correlationId);
            }

            var respuesta = new RespuestaError
            {
                Error = new ErrorDetalle
                {
                    Code = codigo,
                    Message = mensaje,
                    Details = detalles,
                    CorrelationId = correlationId
                }
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(respuesta, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
        }
    }
}
