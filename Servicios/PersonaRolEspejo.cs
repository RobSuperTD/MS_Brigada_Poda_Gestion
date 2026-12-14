using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios;

/// <summary>
/// <c>persona_rol</c> como <b>espejo</b> del rol «Miembro de brigada» de SuperIdentity (tanda 3 §3.5): la
/// FK <c>pre_per_id_persona_rol</c> del responsable debe seguir resolviendo. Quien pierde el rol se inactiva,
/// <b>nunca se borra</b>.
/// </summary>
public class PersonaRolEspejo
{
    private readonly AppDbContext _db;
    private readonly TimeProvider _reloj;

    public PersonaRolEspejo(AppDbContext db, TimeProvider reloj)
    {
        _db = db;
        _reloj = reloj;
    }

    /// <summary>
    /// Garantiza que el miembro exista y esté activo en <c>persona_rol</c>. Con <paramref name="guardar"/> en
    /// <c>false</c> no guarda: el cambio se confirma con la operación que lo usa (misma transacción).
    /// </summary>
    public async Task<PersonaRol> AsegurarAsync(
        MiembroBrigada miembro, CancellationToken cancellationToken = default, bool guardar = true)
    {
        var existente = await _db.PersonaRol
            .Include(p => p.PerRol)
            .Where(p => p.PerIdDocumentoPersona == miembro.Documento)
            .OrderByDescending(p => p.PerEstado)
            .FirstOrDefaultAsync(cancellationToken);

        if (existente is not null)
        {
            Actualizar(existente, miembro);
            if (guardar)
            {
                await _db.SaveChangesAsync(cancellationToken);
            }

            return existente;
        }

        var rol = await ObtenerRolAsync(cancellationToken);
        var nuevo = new PersonaRol
        {
            PerRol = rol,
            PerIdDocumentoPersona = miembro.Documento,
            PerNombrePersona = miembro.Nombre,
            PerCargoPersona = miembro.Cargo,
            PerAreaPersona = miembro.Area,
            PerUsuarioCreacion = "sistema",
            PerFechaCreacion = _reloj.GetUtcNow().UtcDateTime
        };
        _db.PersonaRol.Add(nuevo);
        if (guardar)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }

        return nuevo;
    }

    /// <summary>Sincroniza el espejo con el catálogo vigente: alta o reactivación de los miembros e inactivación de quienes salieron.</summary>
    public async Task SincronizarAsync(IReadOnlyList<MiembroBrigada> miembros, CancellationToken cancellationToken = default)
    {
        foreach (var miembro in miembros)
        {
            await AsegurarAsync(miembro, cancellationToken);
        }

        var documentos = miembros.Select(m => m.Documento).ToHashSet();
        var rol = await ObtenerRolAsync(cancellationToken);
        var salieron = await _db.PersonaRol
            .Where(p => p.PerRolIdRol == rol.RolIdRol && p.PerEstado && !documentos.Contains(p.PerIdDocumentoPersona))
            .ToListAsync(cancellationToken);

        foreach (var persona in salieron)
        {
            persona.PerEstado = false;
            persona.PerUsuarioModificacion = "sistema";
            persona.PerFechaModificacion = _reloj.GetUtcNow().UtcDateTime;
        }

        if (salieron.Count > 0)
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
    }

    private void Actualizar(PersonaRol persona, MiembroBrigada miembro)
    {
        var cambio = !persona.PerEstado
                     || persona.PerNombrePersona != miembro.Nombre
                     || persona.PerCargoPersona != miembro.Cargo
                     || persona.PerAreaPersona != miembro.Area;
        if (!cambio)
        {
            return;
        }

        persona.PerEstado = true;
        persona.PerNombrePersona = miembro.Nombre;
        persona.PerCargoPersona = miembro.Cargo;
        persona.PerAreaPersona = miembro.Area;
        persona.PerUsuarioModificacion = "sistema";
        persona.PerFechaModificacion = _reloj.GetUtcNow().UtcDateTime;
    }

    private async Task<Rol> ObtenerRolAsync(CancellationToken cancellationToken)
    {
        var rol = await _db.Rol.FirstOrDefaultAsync(r => r.RolRol == RolComite.MiembroBrigada, cancellationToken);
        if (rol is not null)
        {
            return rol;
        }

        rol = new Rol
        {
            RolRol = RolComite.MiembroBrigada,
            RolLabel = RolComite.MiembroBrigadaLabel,
            RolUsuarioCreacion = "sistema",
            RolFechaCreacion = _reloj.GetUtcNow().UtcDateTime
        };
        _db.Rol.Add(rol);
        await _db.SaveChangesAsync(cancellationToken);
        return rol;
    }
}
