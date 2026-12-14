namespace BrigadaDePoda.Api.Servicios.Externos;

/// <summary>
/// Caché en memoria de un valor que se carga completo de una fuente externa (personas activas, estructura
/// de jefes, miembros de la brigada). Un solo hilo carga a la vez; si la carga falla se sirve el último
/// valor y se reintenta después de <see cref="ReintentoTrasFallo"/>; sin valor previo, la excepción sube.
/// </summary>
public sealed class CacheDeCarga<T> where T : class
{
    public static readonly TimeSpan ReintentoTrasFallo = TimeSpan.FromSeconds(30);

    private readonly Func<CancellationToken, Task<T>> _cargar;
    private readonly TimeSpan _vigencia;
    private readonly TimeProvider _reloj;
    private readonly ILogger? _log;
    private readonly SemaphoreSlim _candado = new(1, 1);
    private (T Valor, DateTime Hasta)? _estado;

    public CacheDeCarga(Func<CancellationToken, Task<T>> cargar, TimeSpan vigencia, TimeProvider reloj, ILogger? log = null)
    {
        _cargar = cargar;
        _vigencia = vigencia;
        _reloj = reloj;
        _log = log;
    }

    /// <summary>Indica si el último valor entregado viene de un fallo de la fuente.</summary>
    public bool Desactualizado { get; private set; }

    public async Task<T> ObtenerAsync(CancellationToken cancellationToken = default)
    {
        var actual = _estado;
        if (actual is not null && Ahora() < actual.Value.Hasta)
        {
            return actual.Value.Valor;
        }

        await _candado.WaitAsync(cancellationToken);
        try
        {
            actual = _estado;
            if (actual is not null && Ahora() < actual.Value.Hasta)
            {
                return actual.Value.Valor;
            }

            try
            {
                var valor = await _cargar(cancellationToken);
                _estado = (valor, Ahora() + _vigencia);
                Desactualizado = false;
                return valor;
            }
            catch (Exception ex) when (ex is not OperationCanceledException && actual is not null)
            {
                _log?.LogError(ex, "No se pudo recargar la fuente externa; se usa el último valor.");
                _estado = (actual.Value.Valor, Ahora() + ReintentoTrasFallo);
                Desactualizado = true;
                return actual.Value.Valor;
            }
        }
        finally
        {
            _candado.Release();
        }
    }

    public void Invalidar()
    {
        var actual = _estado;
        if (actual is not null)
        {
            _estado = (actual.Value.Valor, DateTime.MinValue);
        }
    }

    private DateTime Ahora() => _reloj.GetUtcNow().UtcDateTime;
}
