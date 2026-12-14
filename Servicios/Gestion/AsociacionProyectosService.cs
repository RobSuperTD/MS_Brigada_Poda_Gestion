using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>
/// Asociación de proyectos a una propuesta (tanda 3 §2.6, R-PRY-01 a R-PRY-04). Es un reemplazo del conjunto
/// completo: lo que falta se desasocia y lo nuevo se asocia. Al asociar un proyecto <b>organizacional</b> con
/// líder, ese líder pasa a ser el de la propuesta (R-PRY-02); con cualquier otro tipo el líder no cambia (R-PRY-03).
/// </summary>
public class AsociacionProyectosService
{
    private readonly AppDbContext _db;
    private readonly GestionPropuestaService _gestion;
    private readonly IPersonaActivaService _personas;
    private readonly IRegistradorEventos _eventos;
    private readonly ICurrentUser _usuario;

    public AsociacionProyectosService(
        AppDbContext db,
        GestionPropuestaService gestion,
        IPersonaActivaService personas,
        IRegistradorEventos eventos,
        ICurrentUser usuario)
    {
        _db = db;
        _gestion = gestion;
        _personas = personas;
        _eventos = eventos;
        _usuario = usuario;
    }

    /// <summary>
    /// Agrega proyectos a los que la propuesta ya tiene (acción en bloque «asociar proyecto»): nunca desasocia
    /// los existentes. Las reglas R-PRY-02 a R-PRY-04 son las mismas que al reemplazar.
    /// </summary>
    public async Task AgregarAsync(long id, IReadOnlyCollection<long> idsProyecto, CancellationToken ct = default)
    {
        var actuales = await _db.PropuestaProyecto.AsNoTracking()
            .Where(x => x.PprEstado && x.PprPrePropuesta!.PreIdRespuestaFormulario == id)
            .Select(x => x.PprPryIdProyecto)
            .ToListAsync(ct);

        await ReemplazarAsync(id, actuales.Concat(idsProyecto ?? Array.Empty<long>()).Distinct().ToList(), ct);
    }

    public Task ReemplazarAsync(long id, IReadOnlyCollection<long> idsProyecto, CancellationToken ct = default)
        => _gestion.EjecutarAsync(async (op, avisos) =>
        {
            var deseados = (idsProyecto ?? Array.Empty<long>()).Distinct().ToList();
            var proyectos = await _db.Proyecto
                .Include(p => p.PryTipTipoProyecto)
                .Where(p => deseados.Contains(p.PryIdProyecto))
                .ToDictionaryAsync(p => p.PryIdProyecto, ct);

            var faltantes = deseados.Where(d => !proyectos.ContainsKey(d)).ToList();
            if (faltantes.Count > 0)
            {
                throw new ErrorNegocioException(
                    "PROYECTO_INVALIDO", $"Los proyectos {string.Join(", ", faltantes)} no existen.", 422);
            }

            var ctx = await _gestion.CargarContextoAsync(id, ct);
            var actuales = ctx.Ficha is null
                ? new List<PropuestaProyecto>()
                : await _db.PropuestaProyecto
                    .Include(x => x.PprPryProyecto).ThenInclude(p => p!.PryTipTipoProyecto)
                    .Where(x => x.PprPrePropuestaId == ctx.Ficha.PreIdPropuesta)
                    .ToListAsync(ct);

            var vigentes = actuales.Where(x => x.PprEstado).ToDictionary(x => x.PprPryIdProyecto);
            var aAsociar = deseados.Where(d => !vigentes.ContainsKey(d)).ToList();
            var aDesasociar = vigentes.Keys.Where(k => !deseados.Contains(k)).ToList();
            if (aAsociar.Count == 0 && aDesasociar.Count == 0)
            {
                return;
            }

            var inactivos = aAsociar.Where(d => !proyectos[d].PryEstado).ToList();
            if (inactivos.Count > 0)
            {
                throw new ErrorNegocioException(
                    "PROYECTO_INVALIDO", "No se puede asociar un proyecto inactivo.", 422);
            }

            // R-PRY-02: el último proyecto organizacional con líder, de los que se agregan, fija el líder.
            var origenLider = aAsociar
                .Select(d => proyectos[d])
                .LastOrDefault(p => p.PryTipTipoProyecto?.TipTipoProyecto == TipoProyecto.Organizacional
                                    && !string.IsNullOrWhiteSpace(p.PryIdDocumentoLider));

            PersonaActiva? liderNuevo = null;
            if (origenLider is not null)
            {
                liderNuevo = await _personas.ObtenerPorDocumentoAsync(origenLider.PryIdDocumentoLider!, ct);
            }

            var ficha = await _gestion.AsegurarFichaAsync(
                ctx, op, avisos,
                new GestionPropuestaService.OpcionesFicha { LiderFijo = liderNuevo is not null }, ct);

            var cambioLider = liderNuevo is not null && ficha.PreIdDocumentoLider != liderNuevo.Documento;
            var estado = ficha.PreEstadoPropuesta;
            var ahora = _gestion.Ahora();
            var actor = GestionPropuestaService.NuloSiVacio(_usuario.Documento) ?? "sistema";

            foreach (var idProyecto in aDesasociar)
            {
                var relacion = vigentes[idProyecto];
                relacion.PprEstado = false;
                relacion.PprUsuarioModificacion = actor;
                relacion.PprFechaModificacion = ahora;

                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, TipoEventoPropuesta.ProyectoDesasociado,
                    $"Proyecto desasociado: {relacion.PprPryProyecto!.PryProyecto}.", estado, estado,
                    DatosProyecto(relacion.PprPryProyecto, false), op), ct);
            }

            foreach (var idProyecto in aAsociar)
            {
                var proyecto = proyectos[idProyecto];
                var previa = actuales.FirstOrDefault(x => x.PprPryIdProyecto == idProyecto);
                if (previa is not null)
                {
                    previa.PprEstado = true;
                    previa.PprUsuarioModificacion = actor;
                    previa.PprFechaModificacion = ahora;
                }
                else
                {
                    _db.PropuestaProyecto.Add(new PropuestaProyecto
                    {
                        PprPrePropuesta = ficha,
                        PprPryProyecto = proyecto,
                        PprUsuarioCreacion = actor,
                        PprFechaCreacion = ahora
                    });
                }

                var cambia = cambioLider && ReferenceEquals(proyecto, origenLider);
                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, TipoEventoPropuesta.ProyectoAsociado,
                    $"Proyecto asociado: {proyecto.PryProyecto}.", estado, estado,
                    DatosProyecto(proyecto, cambia), op), ct);
            }

            if (cambioLider)
            {
                await _gestion.CambiarLiderAsync(
                    ctx, ficha, liderNuevo!, OrigenLider.Proyecto, origenLider!.PryIdProyecto, op, avisos, ct);
            }
        }, ct);

    private static object DatosProyecto(Proyecto proyecto, bool cambioLider) => new
    {
        idProyecto = proyecto.PryIdProyecto,
        proyecto = proyecto.PryProyecto,
        tipoProyecto = proyecto.PryTipTipoProyecto?.TipTipoProyecto,
        cambioLider
    };
}
