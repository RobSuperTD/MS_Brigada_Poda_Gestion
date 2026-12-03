using BrigadaDePoda.Api.Domain.Entidades;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>
/// Solicitud de aprobación pendiente dirigida al jefe autenticado, con su propuesta asociada.
/// La propuesta viaja en su versión anónima (R-04).
/// </summary>
public class SolicitudPendienteAprobacion
{
    public long IdSolicitud { get; init; }
    public long IdPropuesta { get; init; }
    public string? Comentario { get; init; }
    public DateTime FechaSolicitud { get; init; }
    public Propuesta Propuesta { get; init; } = null!;
}
