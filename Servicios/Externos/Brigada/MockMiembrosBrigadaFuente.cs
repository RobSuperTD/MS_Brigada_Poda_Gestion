using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios.Externos.Brigada;

/// <summary>
/// Miembros de la brigada para desarrollo y pruebas: las personas del catálogo <c>persona_rol</c>
/// (rol de miembro del comité o de la brigada) que la semilla de desarrollo deja cargadas.
/// </summary>
public sealed class MockMiembrosBrigadaService : IMiembrosBrigadaService
{
    private readonly AppDbContext _db;

    public MockMiembrosBrigadaService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<MiembroBrigada>> ObtenerAsync(CancellationToken cancellationToken = default)
        => await _db.PersonaRol.AsNoTracking()
            .Where(p => p.PerEstado
                        && (p.PerRol!.RolRol == RolComite.MiembroComite || p.PerRol.RolRol == RolComite.MiembroBrigada))
            .OrderBy(p => p.PerNombrePersona)
            .Select(p => new MiembroBrigada(p.PerIdDocumentoPersona, p.PerNombrePersona, p.PerCargoPersona, p.PerAreaPersona, null))
            .ToListAsync(cancellationToken);
}
