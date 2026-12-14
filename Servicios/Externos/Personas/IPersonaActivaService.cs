namespace BrigadaDePoda.Api.Servicios.Externos.Personas;

/// <summary>Persona activa tal como la ve el frontend en los selectores: nunca incluye el correo.</summary>
/// <param name="TieneCorreo">Si tiene correo organizacional (las notificaciones dependen de él).</param>
public sealed record PersonaActiva(
    string Documento,
    string Nombre,
    string? Cargo,
    string? Area,
    string? Subarea,
    bool TieneCorreo);

/// <summary>Fila de la fuente de personas activas, con el correo para las notificaciones.</summary>
public sealed record PersonaActivaFuente(
    string Documento,
    string Nombre,
    string? Cargo,
    string? Area,
    string? Subarea,
    string? Correo);

/// <summary>Carga completa de las personas activas (última foto de la base de empleados).</summary>
public interface IPersonasActivasFuente
{
    Task<IReadOnlyList<PersonaActivaFuente>> CargarAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Base de empleados activos (tanda 3 §3.4): autocompletar líder, alta de miembros de brigada y datos del
/// autor. El correo organizacional es la única fuente de las notificaciones.
/// </summary>
public interface IPersonaActivaService
{
    /// <summary>Búsqueda por nombre o cédula, ordenada por nombre.</summary>
    Task<IReadOnlyList<PersonaActiva>> BuscarAsync(string? texto, int limite = 20, CancellationToken cancellationToken = default);

    Task<PersonaActiva?> ObtenerPorDocumentoAsync(string documento, CancellationToken cancellationToken = default);

    /// <summary><c>clb_correoorganizacional</c> de la persona, o <c>null</c> si no está activa o no tiene correo.</summary>
    Task<string?> ObtenerCorreoAsync(string documento, CancellationToken cancellationToken = default);

    /// <summary>Todas las personas activas (para derivar las áreas y subáreas).</summary>
    Task<IReadOnlyList<PersonaActiva>> ObtenerTodasAsync(CancellationToken cancellationToken = default);
}
