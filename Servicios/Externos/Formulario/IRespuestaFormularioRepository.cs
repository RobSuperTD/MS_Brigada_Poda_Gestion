using BrigadaDePoda.Api.Domain.Formulario;

namespace BrigadaDePoda.Api.Servicios.Externos.Formulario;

/// <summary>Lectura vigente de las respuestas del formulario.</summary>
/// <param name="Respuestas">Todas las respuestas (crudas, sin transformar).</param>
/// <param name="ActualizadoEnUtc">Cuándo se comprobó la fuente por última vez con éxito.</param>
/// <param name="Desactualizada"><c>true</c> si la última lectura falló y se sirve el caché anterior.</param>
public sealed record InstantaneaRespuestas(
    IReadOnlyList<RespuestaFormulario> Respuestas,
    DateTime ActualizadoEnUtc,
    bool Desactualizada)
{
    private IReadOnlyDictionary<long, RespuestaFormulario>? _porId;

    public IReadOnlyDictionary<long, RespuestaFormulario> PorId
        => _porId ??= Respuestas.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.First());
}

/// <summary>
/// Fuente de las respuestas del formulario (tanda 3 §3.3). La implementación real lee Snowflake con un
/// caché en memoria; la <i>mock</i> sirve datos sintéticos para desarrollo y pruebas.
/// </summary>
public interface IRespuestaFormularioRepository
{
    /// <summary>
    /// Todas las respuestas. Lanza <c>503 FUENTE_NO_DISPONIBLE</c> si nunca hubo una lectura exitosa.
    /// </summary>
    Task<InstantaneaRespuestas> ObtenerTodasAsync(CancellationToken cancellationToken = default);

    /// <summary>Una respuesta por su ID de Forms, o <c>null</c> si no existe.</summary>
    Task<RespuestaFormulario?> ObtenerPorIdAsync(long id, CancellationToken cancellationToken = default);

    /// <summary>Invalida el caché: la próxima lectura vuelve a consultar la fuente.</summary>
    void Invalidar();

    /// <summary>La última lectura en caché, sin consultar la fuente (para el health). <c>null</c> si aún no hay.</summary>
    InstantaneaRespuestas? UltimaLectura => null;
}
