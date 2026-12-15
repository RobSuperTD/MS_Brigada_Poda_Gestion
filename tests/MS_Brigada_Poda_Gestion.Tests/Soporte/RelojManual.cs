namespace MS_Brigada_Poda_Gestion.Tests.Soporte;

/// <summary>Reloj que solo avanza cuando la prueba lo pide.</summary>
public sealed class RelojManual : TimeProvider
{
    private DateTimeOffset _ahora = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => _ahora;

    public void Avanzar(TimeSpan tiempo) => _ahora += tiempo;
}
