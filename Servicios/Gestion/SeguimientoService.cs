using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Funcionalidades;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>
/// Seguimientos programados (tanda 4 §7, R-SEG). Son siempre de una propuesta y <b>solo la brigada</b> los gestiona; el responsable es el de la
/// propuesta y el líder es un participante opcional que los ve en solo lectura. Los seguimientos de proyecto (tanda 3) quedan detrás del flag
/// <c>SeguimientosProyecto</c>, apagado por defecto. Los de una propuesta dejan evento en su línea de tiempo (solo para la brigada).
/// </summary>
public class SeguimientoService
{
    private static readonly string[] EstadosFinales = { EstadoSeguimiento.Realizado, EstadoSeguimiento.Cancelado };

    private readonly AppDbContext _db;
    private readonly GestionPropuestaService _gestion;
    private readonly IMiembrosBrigadaService _brigada;
    private readonly IPersonaActivaService _personas;
    private readonly IRegistradorEventos _eventos;
    private readonly ICurrentUser _usuario;
    private readonly IFuncionalidades _funcionalidades;

    public SeguimientoService(
        AppDbContext db,
        GestionPropuestaService gestion,
        IMiembrosBrigadaService brigada,
        IPersonaActivaService personas,
        IRegistradorEventos eventos,
        ICurrentUser usuario,
        IFuncionalidades funcionalidades)
    {
        _funcionalidades = funcionalidades;
        _db = db;
        _gestion = gestion;
        _brigada = brigada;
        _personas = personas;
        _eventos = eventos;
        _usuario = usuario;
    }

    // ---------------------------------------------------------------- lectura (calendario)

    private bool ProyectosHabilitados => _funcionalidades.EstaHabilitada(Funcionalidad.SeguimientosProyecto);

    /// <summary>
    /// Brigada: todos. Líder: solo los de sus propuestas en los que está involucrado (<c>incluyeLider</c>), en solo lectura (R-SEG-09); con
    /// <c>SeguimientosProyecto</c> encendido, también los de los proyectos de tipo brigada que lidera.
    /// </summary>
    public async Task<IReadOnlyList<SeguimientoResponse>> ListarAsync(
        DateTime? desde, DateTime? hasta, string? idPropuesta, long? idProyecto, bool esBrigada, CancellationToken ct = default)
    {
        var consulta = Base().AsNoTracking().Where(s => s.SegEstado);
        var documento = _usuario.Documento;

        if (!esBrigada)
        {
            var proyectos = ProyectosHabilitados;
            consulta = consulta.Where(s =>
                (s.SegPrePropuestaId != null && s.SegIncluyeLider
                    && s.SegPrePropuesta!.PreIdDocumentoLider == documento)
                || (proyectos && s.SegPryProyectoId != null
                    && s.SegPryProyecto!.PryIdDocumentoLider == documento
                    && s.SegPryProyecto.PryTipTipoProyecto!.TipTipoProyecto == TipoProyecto.Brigada));
        }

        if (desde is not null)
        {
            var d = RegistradorEventos.EnUtc(desde.Value);
            consulta = consulta.Where(s => s.SegFechaProgramada >= d);
        }

        if (hasta is not null)
        {
            var h = RegistradorEventos.EnUtc(hasta.Value);
            consulta = consulta.Where(s => s.SegFechaProgramada <= h);
        }

        if (IdRespuesta.Normalizar(idPropuesta) is { } idFiltro)
        {
            consulta = consulta.Where(s => s.SegPrePropuesta!.PreIdRespuestaFormulario == idFiltro);
        }

        if (idProyecto is not null)
        {
            consulta = consulta.Where(s => s.SegPryProyectoId == idProyecto);
        }

        var filas = await consulta.OrderBy(s => s.SegFechaProgramada).ThenBy(s => s.SegIdSeguimiento).ToListAsync(ct);
        return filas.Select(Mapear).ToList();
    }

    // ---------------------------------------------------------------- escritura

    public async Task<SeguimientoResponse> CrearAsync(SeguimientoRequest solicitud, bool esBrigada, CancellationToken ct = default)
    {
        ValidarCampos(solicitud);
        if (solicitud.IdProyecto is not null && !ProyectosHabilitados)
        {
            throw GestionPropuestaService.ValidacionInvalida(
                "idProyecto", "Los seguimientos de proyecto están deshabilitados: programe el seguimiento sobre una propuesta.");
        }

        if ((solicitud.IdPropuesta is null) == (solicitud.IdProyecto is null))
        {
            throw GestionPropuestaService.ValidacionInvalida(
                "idPropuesta", ProyectosHabilitados
                    ? "Indique la propuesta o el proyecto del seguimiento (solo uno de los dos)."
                    : "Indique la propuesta del seguimiento.");
        }

        Seguimiento? creado = null;
        if (solicitud.IdPropuesta is not null)
        {
            ExigirBrigada(esBrigada);
            await _gestion.EjecutarAsync(async (op, avisos) =>
            {
                var ctx = await _gestion.CargarContextoAsync(solicitud.IdPropuesta, ct);
                if (ctx.Ficha?.PreEstadoPropuesta == EstadoPropuesta.Cerrada)
                {
                    throw new ErrorNegocioException("PROPUESTA_CERRADA", "La propuesta está cerrada: ya no admite seguimientos.", 409);
                }

                var ficha = await _gestion.AsegurarFichaAsync(ctx, op, avisos, new GestionPropuestaService.OpcionesFicha(), ct);

                // El responsable es el de la propuesta (R-SEG-08): no se captura ni se guarda aquí.
                creado = Nuevo(solicitud, (null, null));
                creado.SegPrePropuesta = ficha;
                _db.Seguimiento.Add(creado);

                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, TipoEventoPropuesta.SeguimientoProgramado,
                    $"Seguimiento programado: {creado.SegTitulo}.", ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
                    DatosEvento(creado, null), op), ct);
            }, ct);
        }
        else
        {
            var proyecto = await ObtenerProyectoAsync(solicitud.IdProyecto!.Value, ct);
            ExigirPuedeProyecto(proyecto, esBrigada);
            var responsable = await ResolverResponsableAsync(solicitud.DocumentoResponsable, esBrigada, proyecto, ct);

            creado = Nuevo(solicitud, responsable);
            creado.SegPryProyectoId = proyecto.PryIdProyecto;
            _db.Seguimiento.Add(creado);
            await _db.SaveChangesAsync(ct);
        }

        return await ObtenerAsync(creado!.SegIdSeguimiento, ct);
    }

    /// <summary>Reprograma o corrige un seguimiento mientras siga <c>programado</c> (R-SEG-03).</summary>
    public async Task<SeguimientoResponse> ActualizarAsync(long id, SeguimientoRequest solicitud, bool esBrigada, CancellationToken ct = default)
    {
        ValidarCampos(solicitud);
        var seg = await CargarAsync(id, ct);
        ExigirPuede(seg, esBrigada);
        ExigirProgramado(seg);

        var fechaNueva = RegistradorEventos.EnUtc(solicitud.FechaProgramada);
        var fechaAnterior = seg.SegFechaProgramada;
        var proyecto = seg.SegPryProyecto;
        // Los seguimientos de propuesta no tienen responsable propio: es el de la propuesta (R-SEG-08).
        var responsable = proyecto is null
            ? (Documento: (string?)null, Nombre: (string?)null)
            : await ResolverResponsableAsync(solicitud.DocumentoResponsable, esBrigada, proyecto, ct, seg.SegIdDocumentoResponsable);

        void Aplicar()
        {
            seg.SegTitulo = solicitud.Titulo.Trim();
            seg.SegDescripcion = GestionPropuestaService.NuloSiVacio(solicitud.Descripcion)?.Trim();
            seg.SegFechaProgramada = fechaNueva;
            if (proyecto is not null)
            {
                seg.SegIdDocumentoResponsable = responsable.Documento;
                seg.SegNombreResponsable = responsable.Nombre;
            }
            else
            {
                seg.SegIncluyeLider = solicitud.IncluyeLider;
            }

            Auditar(seg);
        }

        if (seg.SegPrePropuesta is null)
        {
            Aplicar();
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            await _gestion.EjecutarAsync(async (op, avisos) =>
            {
                Aplicar();
                var ficha = seg.SegPrePropuesta;
                var reprogramado = fechaAnterior != fechaNueva;
                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, reprogramado ? TipoEventoPropuesta.SeguimientoReprogramado : TipoEventoPropuesta.SeguimientoProgramado,
                    reprogramado ? $"Seguimiento reprogramado: {seg.SegTitulo}." : $"Seguimiento actualizado: {seg.SegTitulo}.",
                    ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
                    DatosEvento(seg, reprogramado ? fechaAnterior : null), op), ct);
            }, ct);
        }

        return await ObtenerAsync(id, ct);
    }

    /// <summary><c>realizado</c> (con nota de resultado opcional) o <c>cancelado</c> (R-SEG-03).</summary>
    public async Task<SeguimientoResponse> CambiarEstadoAsync(long id, SeguimientoEstadoRequest solicitud, bool esBrigada, CancellationToken ct = default)
    {
        var estado = (solicitud.Estado ?? string.Empty).Trim().ToLowerInvariant();
        if (!EstadosFinales.Contains(estado))
        {
            throw GestionPropuestaService.ValidacionInvalida("estado", "El estado debe ser realizado o cancelado.");
        }

        var seg = await CargarAsync(id, ct);
        ExigirPuede(seg, esBrigada);
        ExigirProgramado(seg);

        void Aplicar()
        {
            seg.SegEstadoSeguimiento = estado;
            seg.SegResultado = estado == EstadoSeguimiento.Realizado
                ? GestionPropuestaService.NuloSiVacio(solicitud.Resultado)?.Trim()
                : null;
            Auditar(seg);
        }

        if (seg.SegPrePropuesta is null)
        {
            Aplicar();
            await _db.SaveChangesAsync(ct);
        }
        else
        {
            await _gestion.EjecutarAsync(async (op, avisos) =>
            {
                Aplicar();
                var ficha = seg.SegPrePropuesta;
                var realizado = estado == EstadoSeguimiento.Realizado;
                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, realizado ? TipoEventoPropuesta.SeguimientoRealizado : TipoEventoPropuesta.SeguimientoCancelado,
                    realizado ? $"Seguimiento realizado: {seg.SegTitulo}." : $"Seguimiento cancelado: {seg.SegTitulo}.",
                    ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
                    DatosEvento(seg, null), op), ct);
            }, ct);
        }

        return await ObtenerAsync(id, ct);
    }

    // ---------------------------------------------------------------- reglas

    private static void ExigirBrigada(bool esBrigada)
    {
        if (!esBrigada)
        {
            throw new ErrorNegocioException(
                "SIN_PERMISO", "Solo la brigada gestiona los seguimientos: el líder solo los ve.", 403);
        }
    }

    /// <summary>R-SEG-02: la brigada, o el líder responsable de un proyecto de tipo brigada.</summary>
    private void ExigirPuedeProyecto(Proyecto proyecto, bool esBrigada)
    {
        if (esBrigada)
        {
            return;
        }

        var esLiderDeBrigada = proyecto.PryTipTipoProyecto?.TipTipoProyecto == TipoProyecto.Brigada
                               && !string.IsNullOrWhiteSpace(_usuario.Documento)
                               && proyecto.PryIdDocumentoLider == _usuario.Documento;
        if (!esLiderDeBrigada)
        {
            throw new ErrorNegocioException(
                "SIN_PERMISO", "Solo la brigada o el líder de un proyecto de tipo brigada pueden programar seguimientos del proyecto.", 403);
        }
    }

    private void ExigirPuede(Seguimiento seg, bool esBrigada)
    {
        if (seg.SegPryProyecto is not null)
        {
            // Con los seguimientos de proyecto apagados solo la brigada puede resolver los que ya existían.
            if (!ProyectosHabilitados)
            {
                ExigirBrigada(esBrigada);
                return;
            }

            ExigirPuedeProyecto(seg.SegPryProyecto, esBrigada);
        }
        else
        {
            ExigirBrigada(esBrigada);
        }
    }

    private static void ExigirProgramado(Seguimiento seg)
    {
        if (seg.SegEstadoSeguimiento != EstadoSeguimiento.Programado)
        {
            throw new ErrorNegocioException(
                "SEGUIMIENTO_CERRADO", "El seguimiento ya está realizado o cancelado y no se puede modificar.", 409);
        }
    }

    private static void ValidarCampos(SeguimientoRequest s)
    {
        if (string.IsNullOrWhiteSpace(s.Titulo))
        {
            throw GestionPropuestaService.ValidacionInvalida("titulo", "El título es obligatorio.");
        }

        if (s.FechaProgramada == default)
        {
            throw GestionPropuestaService.ValidacionInvalida("fechaProgramada", "La fecha y hora son obligatorias.");
        }
    }

    /// <summary>
    /// Responsable: un miembro de la brigada; por defecto quien lo crea. El líder de un proyecto de tipo brigada
    /// puede ser responsable de los seguimientos de su proyecto.
    /// </summary>
    private async Task<(string Documento, string? Nombre)> ResolverResponsableAsync(
        string? documento, bool esBrigada, Proyecto? proyecto, CancellationToken ct, string? porDefecto = null)
    {
        documento = GestionPropuestaService.NuloSiVacio(documento)?.Trim() ?? porDefecto ?? _usuario.Documento;
        if (string.IsNullOrWhiteSpace(documento))
        {
            throw GestionPropuestaService.ValidacionInvalida("documentoResponsable", "Indique el responsable del seguimiento.");
        }

        var miembro = (await _brigada.ObtenerAsync(ct)).FirstOrDefault(m => m.Documento == documento);
        if (miembro is not null)
        {
            return (miembro.Documento, miembro.Nombre);
        }

        if (proyecto is not null && proyecto.PryIdDocumentoLider == documento)
        {
            return (documento, proyecto.PryNombreLider);
        }

        // Quien programa siendo brigada pero aún sin aparecer en el catálogo (p. ej. catálogo vacío): se acepta a sí mismo.
        if (esBrigada && documento == _usuario.Documento)
        {
            return (documento, GestionPropuestaService.NuloSiVacio(_usuario.Nombre));
        }

        throw new ErrorNegocioException(
            "RESPONSABLE_INVALIDO", "El responsable del seguimiento debe ser un miembro de la brigada.", 422);
    }

    // ---------------------------------------------------------------- utilidades

    private IQueryable<Seguimiento> Base()
        => _db.Seguimiento
            .Include(s => s.SegPrePropuesta)
            .Include(s => s.SegPryProyecto).ThenInclude(p => p!.PryTipTipoProyecto);

    private async Task<Seguimiento> CargarAsync(long id, CancellationToken ct)
        => await Base().FirstOrDefaultAsync(s => s.SegIdSeguimiento == id && s.SegEstado, ct)
           ?? throw new ErrorNegocioException("NOT_FOUND", "El seguimiento no existe.", 404);

    private async Task<SeguimientoResponse> ObtenerAsync(long id, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        return Mapear(await CargarAsync(id, ct));
    }

    private async Task<Proyecto> ObtenerProyectoAsync(long id, CancellationToken ct)
        => await _db.Proyecto.Include(p => p.PryTipTipoProyecto).FirstOrDefaultAsync(p => p.PryIdProyecto == id, ct)
           ?? throw new ErrorNegocioException("NOT_FOUND", "El proyecto no existe.", 404);

    private Seguimiento Nuevo(SeguimientoRequest s, (string? Documento, string? Nombre) responsable) => new()
    {
        SegIncluyeLider = s.IncluyeLider,
        SegTitulo = s.Titulo.Trim(),
        SegDescripcion = GestionPropuestaService.NuloSiVacio(s.Descripcion)?.Trim(),
        SegFechaProgramada = RegistradorEventos.EnUtc(s.FechaProgramada),
        SegIdDocumentoResponsable = responsable.Documento,
        SegNombreResponsable = responsable.Nombre,
        SegUsuarioCreacion = GestionPropuestaService.NuloSiVacio(_usuario.Documento) ?? "sistema",
        SegFechaCreacion = _gestion.Ahora()
    };

    private void Auditar(Seguimiento seg)
    {
        seg.SegUsuarioModificacion = GestionPropuestaService.NuloSiVacio(_usuario.Documento) ?? "sistema";
        seg.SegFechaModificacion = _gestion.Ahora();
    }

    private static object DatosEvento(Seguimiento s, DateTime? fechaAnterior) => new
    {
        // Al programarlo aún no tiene id (el evento se confirma en la misma transacción que el seguimiento).
        idSeguimiento = s.SegIdSeguimiento == 0 ? (long?)null : s.SegIdSeguimiento,
        titulo = s.SegTitulo,
        fechaProgramada = s.SegFechaProgramada,
        fechaAnterior,
        resultado = s.SegResultado
    };

    private static SeguimientoResponse Mapear(Seguimiento s) => new(
        s.SegIdSeguimiento,
        s.SegPryProyectoId is not null ? "proyecto" : "propuesta",
        s.SegPrePropuesta?.PreIdRespuestaFormulario,
        s.SegPryProyectoId,
        s.SegPryProyecto?.PryProyecto,
        s.SegTitulo,
        s.SegDescripcion,
        s.SegFechaProgramada,
        s.SegEstadoSeguimiento,
        s.SegResultado,
        // R-SEG-08: el responsable de un seguimiento de propuesta es el de la propuesta (si se reasigna, el seguimiento lo sigue).
        s.SegPrePropuesta is not null ? s.SegPrePropuesta.PreDocumentoResponsable : s.SegIdDocumentoResponsable,
        s.SegPrePropuesta is not null ? s.SegPrePropuesta.PreResponsable : s.SegNombreResponsable,
        s.SegIncluyeLider,
        s.SegOrigen);
}
