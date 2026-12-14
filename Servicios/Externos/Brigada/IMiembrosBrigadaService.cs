namespace BrigadaDePoda.Api.Servicios.Externos.Brigada;

/// <summary>Miembro de la brigada de poda (rol «Miembro de brigada» de SuperIdentity).</summary>
public sealed record MiembroBrigada(string Documento, string Nombre, string? Cargo, string? Area, string? Subarea);

/// <summary>Fuente de los miembros de la brigada.</summary>
public interface IMiembrosBrigadaFuente
{
    Task<IReadOnlyList<MiembroBrigada>> CargarAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Catálogo de miembros de la brigada, a partir de la relación rol–persona de SuperIdentity (tanda 3 §3.8).
/// Alimenta el desplegable de responsable, el reparto automático (R-RESP-01) y la validación de R-RESP-06.
/// </summary>
public interface IMiembrosBrigadaService
{
    Task<IReadOnlyList<MiembroBrigada>> ObtenerAsync(CancellationToken cancellationToken = default);
}
