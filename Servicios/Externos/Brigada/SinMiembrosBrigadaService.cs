namespace BrigadaDePoda.Api.Servicios.Externos.Brigada;

/// <summary>
/// Miembros de la brigada cuando la fuente real no está configurada (desarrollo y pruebas): ninguno. Sin
/// miembros no hay reparto automático de responsable ni lista de responsables; la brigada puede igualmente
/// gestionar las propuestas.
/// </summary>
public sealed class SinMiembrosBrigadaService : IMiembrosBrigadaService
{
    public Task<IReadOnlyList<MiembroBrigada>> ObtenerAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MiembroBrigada>>(Array.Empty<MiembroBrigada>());
}
