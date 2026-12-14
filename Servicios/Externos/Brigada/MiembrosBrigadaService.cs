using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Externos.Brigada;

public class OpcionesBrigada
{
    public const string Seccion = "Brigada";

    /// <summary>Vigencia del caché del catálogo de miembros, en minutos (por defecto 5).</summary>
    public int CacheMinutos { get; set; } = 5;
}

/// <summary>Catálogo de miembros de la brigada con caché en memoria (tanda 3 §3.8).</summary>
public sealed class MiembrosBrigadaService : IMiembrosBrigadaService
{
    private readonly CacheDeCarga<IReadOnlyList<MiembroBrigada>> _cache;

    public MiembrosBrigadaService(
        IMiembrosBrigadaFuente fuente,
        IOptions<OpcionesBrigada> opciones,
        TimeProvider reloj,
        ILogger<MiembrosBrigadaService> log)
    {
        _cache = new CacheDeCarga<IReadOnlyList<MiembroBrigada>>(
            async ct => (await fuente.CargarAsync(ct))
                .GroupBy(m => m.Documento).Select(g => g.First())
                .OrderBy(m => m.Nombre, StringComparer.OrdinalIgnoreCase).ToList(),
            TimeSpan.FromMinutes(Math.Max(1, opciones.Value.CacheMinutos)),
            reloj,
            log);
    }

    public Task<IReadOnlyList<MiembroBrigada>> ObtenerAsync(CancellationToken cancellationToken = default)
        => _cache.ObtenerAsync(cancellationToken);
}
