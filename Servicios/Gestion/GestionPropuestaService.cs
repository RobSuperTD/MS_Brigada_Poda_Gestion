using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>Propuesta que se está gestionando: el contenido (Snowflake) y su ficha de gestión (PostgreSQL), si ya existe.</summary>
public sealed class ContextoGestion
{
    public required PropuestaContenido Contenido { get; init; }
    public Propuesta? Ficha { get; set; }
}

/// <summary>
/// Operaciones de gestión de una propuesta (tanda 3 §2.3 a §2.6 y §3.3). La <b>ficha</b> se crea con la
/// primera actualización; cada operación dispara sus reglas automáticas (líder por jerarquía, decisión final…) y
/// registra sus eventos en la misma transacción (R-EVT-02). El responsable <b>nunca</b> se asigna solo: solo la brigada
/// lo asigna, de forma explícita. Los avisos de Slack se envían después de confirmar el cambio.
/// </summary>
public class GestionPropuestaService
{
    private readonly AppDbContext _db;
    private readonly IRespuestaFormularioRepository _formulario;
    private readonly MapeadorFormulario _mapeador;
    private readonly ICatalogosFormularioProvider _catalogos;
    private readonly ResolutorLider _resolutorLider;
    private readonly ILideresService _lideres;
    private readonly IMiembrosBrigadaService _brigada;
    private readonly IRegistradorEventos _eventos;
    private readonly INotificadorPropuestas _notificador;
    private readonly ICurrentUser _usuario;
    private readonly TimeProvider _reloj;
    private readonly OpcionesSeguimiento _seguimiento;

    private Dictionary<string, Camino>? _caminos;

    /// <summary>Avisos acumulados mientras corre una acción en bloque (<c>null</c> fuera de ella).</summary>
    private List<AvisoPropuesta>? _avisosEnBloque;

    public GestionPropuestaService(
        AppDbContext db,
        IRespuestaFormularioRepository formulario,
        MapeadorFormulario mapeador,
        ICatalogosFormularioProvider catalogos,
        ResolutorLider resolutorLider,
        ILideresService lideres,
        IMiembrosBrigadaService brigada,
        IRegistradorEventos eventos,
        INotificadorPropuestas notificador,
        ICurrentUser usuario,
        TimeProvider reloj,
        Microsoft.Extensions.Options.IOptions<OpcionesSeguimiento> seguimiento)
    {
        _db = db;
        _formulario = formulario;
        _mapeador = mapeador;
        _catalogos = catalogos;
        _resolutorLider = resolutorLider;
        _lideres = lideres;
        _brigada = brigada;
        _eventos = eventos;
        _notificador = notificador;
        _usuario = usuario;
        _reloj = reloj;
        _seguimiento = seguimiento.Value;
    }

    // ======================================================================================
    // Decisiones (R-DEC)
    // ======================================================================================

    /// <summary>Registra o cambia la decisión de la brigada (cualquier miembro). R-DEC-05 y R-DEC-07.</summary>
    public Task RegistrarDecisionBrigadaAsync(long id, string camino, CancellationToken ct = default)
    {
        ValidarDecision(camino);
        return EjecutarAsync(async (op, avisos) =>
        {
            var ctx = await CargarContextoAsync(id, ct);
            var ficha = await AsegurarFichaAsync(ctx, op, avisos, new OpcionesFicha(), ct);
            ExigirSinDecisionFinal(ficha);

            var anterior = CodigoDe(ficha.PreCamCaminoBrigada);
            ficha.PreCamCaminoBrigada = await ObtenerCaminoAsync(camino, ct);
            ficha.PreIdDocumentoDecisorBrigada = _usuario.Documento;
            ficha.PreFechaDecisionBrigada = Ahora();

            await AplicarMotorAsync(
                ctx, ficha, op, avisos, TipoEventoPropuesta.DecisionBrigada,
                $"La brigada decidió «{camino}».", anterior, camino, ct);

            // Al pedir aclarar el procedimiento se avisa al líder y al responsable. Queda una confirmación pendiente que
            // bloquea cambiar la decisión, así que el aviso sale una sola vez.
            if (camino == CaminoCodigo.AclararProcedimiento)
            {
                avisos.Add(ConstruirAviso(TipoAviso.AclararProcedimiento, ctx, ficha, op, null, null, false));
            }
        }, ct);
    }

    /// <summary>
    /// Registra o cambia la decisión del líder. Solo el líder de la propuesta, guardado o derivado por jerarquía; sobre una
    /// propuesta sin ficha, esta primera acción la crea con ese líder (§3.3). Tanda 4: la <b>justificación</b> (R-DEC-11) y la
    /// <b>estimación de coste laboral</b> (R-DEC-12, personas y horas/mes por persona) son obligatorias con cualquier decisión.
    /// </summary>
    public Task RegistrarDecisionLiderAsync(
        long id, string camino, string? justificacion, int? personas, decimal? horasMes, CancellationToken ct = default)
    {
        ValidarDecision(camino);
        var texto = ValidarJustificacion(justificacion);
        if (!ReglasCierre.ImpactoValido(personas, horasMes))
        {
            throw new ErrorNegocioException(
                "ESTIMACION_REQUERIDA",
                "Indique la estimación de coste laboral: personas afectadas (un entero mayor que 0) y horas al mes por persona (mayor que 0).",
                422,
                new[] { new Dtos.Comunes.ErrorCampo { Field = "estimacion", Message = "Personas y horas/mes son obligatorias y mayores que 0." } });
        }

        return EjecutarAsync(async (op, avisos) =>
        {
            var ctx = await CargarContextoAsync(id, ct);
            var lider = await ExigirLiderAsync(ctx, ct);

            var ficha = await AsegurarFichaAsync(ctx, op, avisos, new OpcionesFicha { LiderPrefijado = lider }, ct);
            ExigirSinDecisionFinal(ficha, soloFinal: true);

            var anterior = CodigoDe(ficha.PreCamCaminoLider);
            var datos = new Dictionary<string, object?>
            {
                ["justificacion"] = texto,
                ["personas"] = personas,
                ["horasMes"] = horasMes,
                ["personasAnterior"] = ficha.PreCantidadPersonasEstimacion,
                ["horasMesAnterior"] = ficha.PreValorHorasMesEstimacion
            };

            ficha.PreCamCaminoLider = await ObtenerCaminoAsync(camino, ct);
            ficha.PreFechaDecisionLider = Ahora();
            ficha.PreJustificacionLider = texto;
            ficha.PreCantidadPersonasEstimacion = personas;
            ficha.PreValorHorasMesEstimacion = horasMes;
            ficha.PreFechaEstimacion = Ahora();

            await AplicarMotorAsync(
                ctx, ficha, op, avisos, TipoEventoPropuesta.DecisionLider,
                $"El líder decidió «{camino}».", anterior, camino, ct, datos);
        }, ct);
    }

    /// <summary>El líder (guardado o derivado) de la propuesta; <c>403</c> si el usuario no lo es, <c>503</c> si la estructura no responde.</summary>
    private async Task<LiderEfectivo> ExigirLiderAsync(ContextoGestion ctx, CancellationToken ct)
    {
        var lider = await ResolverLiderAsync(ctx, ct);
        if (lider.NoDisponible)
        {
            throw FuenteNoDisponible("la estructura organizacional");
        }

        if (!lider.TieneLider || lider.Documento != _usuario.Documento)
        {
            throw new ErrorNegocioException("FORBIDDEN", "Solo el líder de la propuesta puede registrar esta decisión.", 403);
        }

        return lider;
    }

    private const int JustificacionMinima = 10;
    private const int JustificacionMaxima = 2000;

    /// <summary>R-DEC-11: texto de 10 a 2 000 caracteres (sin contar los espacios de los extremos).</summary>
    private static string ValidarJustificacion(string? justificacion)
    {
        var texto = justificacion?.Trim() ?? string.Empty;
        if (texto.Length < JustificacionMinima || texto.Length > JustificacionMaxima)
        {
            var mensaje = $"La justificación es obligatoria: de {JustificacionMinima} a {JustificacionMaxima} caracteres.";
            throw new ErrorNegocioException(
                "JUSTIFICACION_REQUERIDA", mensaje, 422,
                new[] { new Dtos.Comunes.ErrorCampo { Field = "justificacion", Message = mensaje } });
        }

        return texto;
    }

    // ======================================================================================
    // Rechazar la asignación como líder (tanda 4, R-DEC-13 y R-DEC-14)
    // ======================================================================================

    /// <summary>
    /// El líder rechaza la asignación. Si llegó por jerarquía o lo asignó la brigada (R-DEC-13) elige a un nuevo líder de la lista; si llegó por un
    /// proyecto (R-DEC-14) la propuesta vuelve a la brigada: sin proyecto, sin líder y con la marca «asignación rechazada». Siempre con
    /// justificación, y solo mientras no haya decisión final.
    /// </summary>
    public Task RechazarAsignacionAsync(long id, string? justificacion, string? documentoNuevoLider, CancellationToken ct = default)
    {
        var texto = ValidarJustificacion(justificacion);
        return EjecutarAsync(async (op, avisos) =>
        {
            var ctx = await CargarContextoAsync(id, ct);
            var lider = await ExigirLiderAsync(ctx, ct);
            var porProyecto = ctx.Ficha?.PreOrigenLider == OrigenLider.Proyecto && !string.IsNullOrWhiteSpace(ctx.Ficha.PreIdDocumentoLider);

            PersonaActiva? nuevo = null;
            if (!porProyecto)
            {
                if (string.IsNullOrWhiteSpace(documentoNuevoLider))
                {
                    throw ValidacionInvalida("documentoNuevoLider", "Elija al nuevo líder de la propuesta.");
                }

                nuevo = await ObtenerLiderValidoAsync(documentoNuevoLider, ctx, ct);
                if (nuevo.Documento == lider.Documento)
                {
                    throw new ErrorNegocioException(
                        "LIDER_INVALIDO", "Elija a una persona distinta de usted como nuevo líder.", 422);
                }
            }

            // El líder derivado por jerarquía aún no tiene ficha: se crea con él antes de rechazar. A quien rechaza no se le avisa «eres el líder».
            var avisosFicha = new List<AvisoPropuesta>();
            var ficha = await AsegurarFichaAsync(ctx, op, avisosFicha, new OpcionesFicha { LiderPrefijado = lider }, ct);
            avisos.AddRange(avisosFicha.Where(a => a.Tipo != TipoAviso.LiderAsignado));
            ExigirSinDecisionFinal(ficha, soloFinal: true);

            if (porProyecto)
            {
                await RechazarPorProyectoAsync(ctx, ficha, lider, texto, op, avisos, ct);
            }
            else
            {
                await RechazarConReasignacionAsync(ctx, ficha, lider, nuevo!, texto, op, avisos, ct);
            }
        }, ct);
    }

    /// <summary>R-DEC-13: el líder elige a otro; el nuevo líder queda con origen <c>rechazo</c> y se descarta lo que había decidido el anterior.</summary>
    private async Task RechazarConReasignacionAsync(
        ContextoGestion ctx, Propuesta ficha, LiderEfectivo lider, PersonaActiva nuevo, string justificacion,
        Guid op, List<AvisoPropuesta> avisos, CancellationToken ct)
    {
        var estadoAnterior = ficha.PreEstadoPropuesta;
        await _eventos.RegistrarAsync(new RegistroEvento(
            ficha, TipoEventoPropuesta.AsignacionRechazada, "El líder rechazó la asignación de la propuesta.",
            estadoAnterior, estadoAnterior,
            new { origen = ficha.PreOrigenLider, liderAnterior = lider.Documento, liderNuevo = nuevo.Documento, justificacion },
            op), ct);

        await CambiarLiderAsync(ctx, ficha, nuevo, OrigenLider.Rechazo, null, op, avisos, ct);

        avisos.Add(ConstruirAviso(TipoAviso.RechazoAsignacion, ctx, ficha, op, null, null, false) with
        {
            Justificacion = justificacion,
            NombreLiderNuevo = nuevo.Nombre
        });
    }

    /// <summary>R-DEC-14: la propuesta vuelve a la brigada. Sin proyecto, sin líder y con la marca; el estado se recalcula con «líder sin decidir».</summary>
    private async Task RechazarPorProyectoAsync(
        ContextoGestion ctx, Propuesta ficha, LiderEfectivo lider, string justificacion,
        Guid op, List<AvisoPropuesta> avisos, CancellationToken ct)
    {
        var estadoAnterior = ficha.PreEstadoPropuesta;
        var relacion = await _db.PropuestaProyecto
            .Include(x => x.PprPryProyecto).ThenInclude(p => p!.PryTipTipoProyecto)
            .FirstOrDefaultAsync(x => x.PprPrePropuestaId == ficha.PreIdPropuesta && x.PprEstado, ct);
        var proyecto = relacion?.PprPryProyecto;

        var resultado = MotorDecision.Evaluar(ctx.Contenido.DecisionUsuario, CodigoDe(ficha.PreCamCaminoBrigada), null);
        await _eventos.RegistrarAsync(new RegistroEvento(
            ficha, TipoEventoPropuesta.AsignacionRechazada, "El líder del proyecto rechazó la asignación: la propuesta vuelve a la brigada.",
            estadoAnterior, resultado.Estado,
            new
            {
                origen = OrigenLider.Proyecto,
                liderAnterior = lider.Documento,
                liderNuevo = (string?)null,
                idProyecto = proyecto?.PryIdProyecto,
                proyecto = proyecto?.PryProyecto,
                justificacion
            },
            op), ct);

        if (ficha.PreCamCaminoLider is not null || ficha.PreCamIdCaminoLider is not null)
        {
            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.DecisionLiderDescartada,
                "Se descartó la decisión del líder al devolver la propuesta a la brigada.",
                estadoAnterior, estadoAnterior,
                new { liderAnterior = lider.Documento, decisionDescartada = CodigoDe(ficha.PreCamCaminoLider) }, op, Sistema: true), ct);
        }

        if (relacion is not null)
        {
            relacion.PprEstado = false;
            relacion.PprUsuarioModificacion = NuloSiVacio(_usuario.Documento) ?? "sistema";
            relacion.PprFechaModificacion = Ahora();
            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.ProyectoDesasociado, $"Proyecto desasociado: {proyecto!.PryProyecto}.",
                estadoAnterior, resultado.Estado,
                new
                {
                    idProyecto = proyecto.PryIdProyecto,
                    proyecto = proyecto.PryProyecto,
                    tipoProyecto = proyecto.PryTipTipoProyecto?.TipTipoProyecto,
                    cambioLider = false,
                    motivo = "rechazo_lider"
                },
                op), ct);
        }

        LimpiarDecisionDelLider(ficha);
        ficha.PreIdDocumentoLider = null;
        ficha.PreNombreLider = null;
        ficha.PreOrigenLider = null;
        ficha.PreRechazoPendiente = true;
        ficha.PreEstadoPropuesta = resultado.Estado;
        ficha.PreConfirmacionPendiente = resultado.ConfirmacionPendiente;
        Auditar(ficha);

        // El responsable; si la propuesta no lo tiene, toda la brigada: alguien tiene que reasignarla.
        IReadOnlyList<string> brigada = string.IsNullOrWhiteSpace(ficha.PreDocumentoResponsable)
            ? (await _brigada.ObtenerAsync(ct)).Select(m => m.Documento).ToList()
            : Array.Empty<string>();
        avisos.Add(ConstruirAviso(TipoAviso.RechazoProyecto, ctx, ficha, op, null, null, false) with
        {
            Justificacion = justificacion,
            NombreProyecto = proyecto?.PryProyecto,
            DocumentosBrigada = brigada
        });
    }

    /// <summary>Descarta la decisión del líder con su justificación y su estimación (se cambia o se rechaza al líder).</summary>
    private static void LimpiarDecisionDelLider(Propuesta ficha)
    {
        ficha.PreCamCaminoLider = null;
        ficha.PreCamIdCaminoLider = null;
        ficha.PreFechaDecisionLider = null;
        ficha.PreJustificacionLider = null;
        ficha.PreCantidadPersonasEstimacion = null;
        ficha.PreValorHorasMesEstimacion = null;
        ficha.PreFechaEstimacion = null;
    }

    /// <summary>Confirmación de otro miembro de la brigada tras <c>aclarar_procedimiento</c> (R-DEC-05).</summary>
    public Task ConfirmarAsync(long id, string camino, CancellationToken ct = default)
        => EjecutarAsync(async (op, avisos) =>
        {
            var ctx = await CargarContextoAsync(id, ct);
            var ficha = ctx.Ficha;
            if (ficha is null || !ficha.PreConfirmacionPendiente)
            {
                throw new ErrorNegocioException("CONFIRMACION_NO_PENDIENTE", "La propuesta no tiene una confirmación pendiente.", 409);
            }

            if (ficha.PreIdDocumentoDecisorBrigada == _usuario.Documento)
            {
                throw new ErrorNegocioException(
                    "CONFIRMACION_MISMO_DECISOR",
                    "La confirmación debe hacerla otro miembro de la brigada, distinto de quien pidió aclarar el procedimiento.",
                    403);
            }

            if (string.IsNullOrWhiteSpace(ficha.PreIdDocumentoLider))
            {
                throw new ErrorNegocioException("LIDER_REQUERIDO", "La propuesta necesita un líder asignado antes de confirmar.", 422);
            }

            if (!CaminoCodigo.Confirmaciones.Contains(camino))
            {
                throw ValidacionInvalida("camino", $"La confirmación debe ser una de: {string.Join(", ", CaminoCodigo.Confirmaciones)}.");
            }

            var estadoAnterior = ficha.PreEstadoPropuesta;
            var resultado = MotorDecision.Confirmar(camino);
            var ahora = Ahora();

            ficha.PreConfirmacionPendiente = false;
            ficha.PreIdDocumentoConfirmador = _usuario.Documento;
            ficha.PreFechaConfirmacion = ahora;
            ficha.PreCamCaminoFinal = await ObtenerCaminoAsync(resultado.DecisionFinal!, ct);
            ficha.PreFechaDecisionFinal = ahora;
            ficha.PreEstadoPropuesta = resultado.Estado;
            Auditar(ficha);

            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.ConfirmacionFinal,
                $"Decisión final confirmada: «{camino}».", estadoAnterior, resultado.Estado,
                new { decisionFinal = camino, documentoQuienAclaro = ficha.PreIdDocumentoDecisorBrigada },
                op), ct);

            var primerSeguimiento = await ProgramarSiEntraASeguimientoAsync(ficha, resultado, op, ct);
            avisos.Add(ConstruirAviso(
                TipoAviso.DecisionFinal, ctx, ficha, op, resultado.DecisionFinal, resultado.Concordancia, false, primerSeguimiento));
        }, ct);

    // ======================================================================================
    // Impacto y cierre (tanda 4, R-IMP)
    // ======================================================================================

    /// <summary>
    /// Impacto y cierre en un solo paso (R-IMP-01 y R-IMP-02): la brigada registra personas y horas/mes por persona (siempre, también con
    /// «mantener») y la propuesta se cierra. Solo desde <c>en_seguimiento</c>. Los seguimientos que sigan <c>programado</c> se cancelan
    /// (R-SEG-11).
    /// </summary>
    public Task CerrarAsync(long id, int? personas, decimal? horasMes, CancellationToken ct = default)
        => EjecutarAsync(async (op, avisos) =>
        {
            var ctx = await CargarContextoAsync(id, ct);
            var ficha = ctx.Ficha;
            var estado = ficha?.PreEstadoPropuesta ?? EstadoPropuesta.Nueva;
            var validacion = ReglasCierre.ValidarCierre(estado, CodigoDe(ficha?.PreCamCaminoFinal), personas, horasMes);

            if (!validacion.Permitido || ficha is null)
            {
                throw new ErrorNegocioException(
                    validacion.Codigo ?? ReglasCierre.TransicionInvalida, validacion.Mensaje ?? "No se puede cerrar la propuesta.", 422);
            }

            var personasAnterior = ficha.PreCantidadPersonasImpacto;
            var horasAnterior = ficha.PreValorHorasMesImpacto;
            ficha.PreCantidadPersonasImpacto = personas;
            ficha.PreValorHorasMesImpacto = horasMes;
            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.ImpactoRegistrado,
                $"Se registró el impacto: {personas} persona(s) y {horasMes:0.##} horas/mes por persona.",
                estado, estado,
                new { personasAnterior, personasNueva = personas, horasMesAnterior = horasAnterior, horasMesNueva = horasMes },
                op), ct);

            await CancelarSeguimientosPendientesAsync(ficha, op, ct);

            var ahora = Ahora();
            ficha.PreEstadoPropuesta = EstadoPropuesta.Cerrada;
            ficha.PreFechaCierre = ahora;
            Auditar(ficha);

            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.Cerrada, "La brigada cerró la propuesta.",
                estado, EstadoPropuesta.Cerrada,
                new { modo = "manual", decisionFinal = CodigoDe(ficha.PreCamCaminoFinal), personas, horasMes },
                op), ct);

            avisos.Add(ConstruirAviso(TipoAviso.Cierre, ctx, ficha, op, CodigoDe(ficha.PreCamCaminoFinal), null, true));
        }, ct);

    /// <summary>R-SEG-11: al cerrar, los seguimientos que siguen <c>programado</c> pasan a <c>cancelado</c> con el resultado «Propuesta cerrada».</summary>
    private async Task CancelarSeguimientosPendientesAsync(Propuesta ficha, Guid op, CancellationToken ct)
    {
        var pendientes = await _db.Seguimiento
            .Where(s => s.SegPrePropuestaId == ficha.PreIdPropuesta && s.SegEstado && s.SegEstadoSeguimiento == EstadoSeguimiento.Programado)
            .OrderBy(s => s.SegFechaProgramada).ThenBy(s => s.SegIdSeguimiento)
            .ToListAsync(ct);

        foreach (var seguimiento in pendientes)
        {
            seguimiento.SegEstadoSeguimiento = EstadoSeguimiento.Cancelado;
            seguimiento.SegResultado = "Propuesta cerrada";
            seguimiento.SegUsuarioModificacion = NuloSiVacio(_usuario.Documento) ?? "sistema";
            seguimiento.SegFechaModificacion = Ahora();

            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.SeguimientoCancelado, $"Seguimiento cancelado: {seguimiento.SegTitulo}.",
                ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
                new
                {
                    idSeguimiento = seguimiento.SegIdSeguimiento,
                    titulo = seguimiento.SegTitulo,
                    fechaProgramada = seguimiento.SegFechaProgramada,
                    motivo = "cierre"
                },
                op, Sistema: true), ct);
        }
    }

    // ======================================================================================
    // Responsable y líder (R-RESP, R-LID, R-PRY-04)
    // ======================================================================================

    /// <summary>Asigna o reasigna el responsable: cualquier miembro de la brigada, a otro miembro activo (R-RESP-06).</summary>
    public Task AsignarResponsableAsync(long id, string documento, CancellationToken ct = default)
        => EjecutarAsync(async (op, avisos) =>
        {
            var miembros = await _brigada.ObtenerAsync(ct);
            var miembro = miembros.FirstOrDefault(m => m.Documento == documento?.Trim());
            if (miembro is null)
            {
                throw new ErrorNegocioException(
                    "RESPONSABLE_INVALIDO", "El responsable debe ser un miembro activo de la brigada.", 422);
            }

            var ctx = await CargarContextoAsync(id, ct);
            var ficha = await AsegurarFichaAsync(ctx, op, avisos, new OpcionesFicha(), ct);
            if (DocumentoResponsable(ficha) == miembro.Documento)
            {
                return;
            }

            await FijarResponsableAsync(ctx, ficha, miembro, op, avisos, ct);
        }, ct);

    /// <summary>La brigada asigna directamente un líder, elegido de la lista de líderes (R-LID-02 y R-LID-05).</summary>
    public Task AsignarLiderAsync(long id, string documento, CancellationToken ct = default)
        => EjecutarAsync(async (op, avisos) =>
        {
            var ctx = await CargarContextoAsync(id, ct);
            var persona = await ObtenerLiderValidoAsync(documento, ctx, ct);
            var ficha = await AsegurarFichaAsync(ctx, op, avisos, new OpcionesFicha { LiderFijo = true }, ct);
            await CambiarLiderAsync(ctx, ficha, persona, OrigenLider.Brigada, null, op, avisos, ct);
        }, ct);

    /// <summary>
    /// R-LID-05: un líder nuevo debe estar en la lista de líderes y no puede ser el autor de la propuesta. Los dos casos dan
    /// el mismo error y sin explicar el motivo, para no revelar al autor (anonimato).
    /// </summary>
    internal async Task<PersonaActiva> ObtenerLiderValidoAsync(
        string? documento, ContextoGestion ctx, CancellationToken ct)
    {
        var persona = await _lideres.ObtenerAsync(documento, ct);
        var autor = ctx.Contenido.Autor.Documento?.Trim();
        if (persona is null || (!string.IsNullOrEmpty(autor) && persona.Documento == autor))
        {
            throw new ErrorNegocioException(
                "LIDER_INVALIDO", "La persona elegida no está disponible como líder de esta propuesta.", 422);
        }

        return persona;
    }

    /// <summary>
    /// Cambia el líder (R-LID-02, R-PRY-02, R-PRY-04): sin decisión final; descarta la decisión del líder
    /// anterior y vuelve a evaluar el estado. Reutilizado por la asociación de proyectos.
    /// </summary>
    internal async Task CambiarLiderAsync(
        ContextoGestion ctx,
        Propuesta ficha,
        PersonaActiva persona,
        string origen,
        long? idProyecto,
        Guid op,
        List<AvisoPropuesta> avisos,
        CancellationToken ct)
    {
        if (ficha.PreIdDocumentoLider == persona.Documento)
        {
            return;
        }

        ExigirSinDecisionFinal(ficha, soloFinal: true);

        var estadoAnterior = ficha.PreEstadoPropuesta;
        var liderAnterior = ficha.PreIdDocumentoLider;
        var decisionDescartada = CodigoDe(ficha.PreCamCaminoLider);

        if (ficha.PreCamCaminoLider is not null || ficha.PreCamIdCaminoLider is not null)
        {
            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.DecisionLiderDescartada,
                "Se descartó la decisión del líder anterior al cambiar de líder.",
                estadoAnterior, estadoAnterior,
                new { liderAnterior, decisionDescartada }, op, Sistema: true), ct);
        }

        // También se descartan la justificación y la estimación del líder anterior (R-DEC-13); asignar un líder apaga la marca de R-DEC-14.
        LimpiarDecisionDelLider(ficha);
        ficha.PreRechazoPendiente = false;

        ficha.PreIdDocumentoLider = persona.Documento;
        ficha.PreNombreLider = persona.Nombre;
        ficha.PreOrigenLider = origen;
        Auditar(ficha);

        // Sin la decisión del líder el estado se vuelve a evaluar (la confirmación pendiente se conserva).
        var resultado = MotorDecision.Evaluar(ctx.Contenido.DecisionUsuario, CodigoDe(ficha.PreCamCaminoBrigada), null);
        ficha.PreEstadoPropuesta = resultado.Estado;
        ficha.PreConfirmacionPendiente = resultado.ConfirmacionPendiente;

        await _eventos.RegistrarAsync(new RegistroEvento(
            ficha, TipoEventoPropuesta.LiderAsignado,
            $"Líder asignado: {persona.Nombre}.", estadoAnterior, ficha.PreEstadoPropuesta,
            new { liderAnterior, liderNuevo = persona.Documento, nombreLider = persona.Nombre, motivo = origen, idProyecto },
            op, Sistema: origen == OrigenLider.Jerarquia), ct);

        avisos.Add(ConstruirAviso(TipoAviso.LiderAsignado, ctx, ficha, op, null, null, false));
    }

    // ======================================================================================
    // Clasificación interna y comentarios
    // ======================================================================================

    private static readonly string[] TiposProceso = { "critico", "soporte", "estrategico" };

    /// <summary>Clasificación interna de la brigada: solo cambia los campos informados (proceso, criticidad, duplicado, análisis).</summary>
    public Task ClasificarAsync(long id, Dtos.Gestion.ClasificacionGestionRequest solicitud, CancellationToken ct = default)
        => EjecutarAsync(async (op, avisos) =>
        {
            if (solicitud.TipoProceso is not null && !TiposProceso.Contains(solicitud.TipoProceso))
            {
                throw ValidacionInvalida("tipoProceso", $"El tipo de proceso debe ser uno de: {string.Join(", ", TiposProceso)}.");
            }

            var ctx = await CargarContextoAsync(id, ct);
            var ficha = await AsegurarFichaAsync(ctx, op, avisos, new OpcionesFicha(), ct);
            var cambios = new Dictionary<string, object?>();

            if (solicitud.ProcesoId is { } procesoId && procesoId != ficha.PreProIdProceso)
            {
                var proceso = await _db.Proceso.FirstOrDefaultAsync(p => p.ProIdProceso == procesoId && p.ProEstado, ct)
                              ?? throw ValidacionInvalida("procesoId", "El proceso no existe.");
                cambios["proceso"] = new { anterior = ficha.PreProIdProceso, nuevo = procesoId };
                ficha.PreProProceso = proceso;
            }

            if (solicitud.TipoProceso is not null && solicitud.TipoProceso != ficha.PreTipoProceso)
            {
                cambios["tipoProceso"] = new { anterior = ficha.PreTipoProceso, nuevo = solicitud.TipoProceso };
                ficha.PreTipoProceso = solicitud.TipoProceso;
            }

            if (solicitud.CriticidadId is { } criticidadId && criticidadId != ficha.PreCriIdCriticidad)
            {
                var criticidad = await _db.Criticidad.FirstOrDefaultAsync(c => c.CriIdCriticidad == criticidadId && c.CriEstado, ct)
                                 ?? throw ValidacionInvalida("criticidadId", "La criticidad no existe.");
                cambios["criticidad"] = new { anterior = ficha.PreCriIdCriticidad, nuevo = criticidadId };
                ficha.PreCriCriticidad = criticidad;
            }

            if (solicitud.GrupoDuplicadoId is { } grupoId && grupoId != ficha.PreGruIdGrupoDuplicado)
            {
                var grupo = await _db.GrupoDuplicado.FirstOrDefaultAsync(g => g.GruIdGrupoDuplicado == grupoId && g.GruEstado, ct)
                            ?? throw ValidacionInvalida("grupoDuplicadoId", "El grupo de duplicados no existe.");
                cambios["grupoDuplicado"] = new { anterior = ficha.PreGruIdGrupoDuplicado, nuevo = grupoId };
                ficha.PreGruGrupoDuplicado = grupo;
            }

            if (solicitud.CaminoDecididoId is { } caminoId && caminoId != ficha.PreCamIdCaminoDecidido)
            {
                // Columna heredada (el flujo nuevo no la usa): solo se llega aquí con el flag encendido.
                cambios["caminoDecidido"] = new { anterior = ficha.PreCamIdCaminoDecidido, nuevo = caminoId };
                ficha.PreCamIdCaminoDecidido = caminoId;
            }

            if (solicitud.AnalisisInformacion is not null && solicitud.AnalisisInformacion != ficha.PreAnalisisInformacion)
            {
                cambios["analisisInformacion"] = new { cambio = true };
                ficha.PreAnalisisInformacion = solicitud.AnalisisInformacion;
            }

            if (cambios.Count == 0)
            {
                return;
            }

            Auditar(ficha);
            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.Clasificacion, "La brigada actualizó la clasificación.",
                ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta, new { cambios }, op), ct);
        }, ct);

    /// <summary>Comentario interno de la brigada en la línea de tiempo (no lo ve el líder).</summary>
    public Task ComentarAsync(long id, string comentario, CancellationToken ct = default)
        => EjecutarAsync(async (op, avisos) =>
        {
            if (string.IsNullOrWhiteSpace(comentario))
            {
                throw ValidacionInvalida("comentario", "El comentario no puede estar vacío.");
            }

            var ctx = await CargarContextoAsync(id, ct);
            var ficha = await AsegurarFichaAsync(ctx, op, avisos, new OpcionesFicha(), ct);
            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.Comentario, comentario.Trim(),
                ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta, new { texto = comentario.Trim() }, op), ct);
        }, ct);

    // ======================================================================================
    // Acciones en bloque
    // ======================================================================================

    /// <summary>
    /// Aplica una acción a varias propuestas. Cada una va en su propia transacción: si una falla las demás
    /// siguen, y el resultado dice cuáles salieron bien.
    /// </summary>
    public async Task<IReadOnlyList<Dtos.Gestion.ResultadoEnBloque>> EnBloqueAsync(
        IReadOnlyList<long> ids, Func<long, Task> accion, CancellationToken ct = default)
    {
        var resultados = new List<Dtos.Gestion.ResultadoEnBloque>();
        _avisosEnBloque = new List<AvisoPropuesta>();
        try
        {
            foreach (var id in ids.Distinct())
            {
                try
                {
                    await accion(id);
                    resultados.Add(new Dtos.Gestion.ResultadoEnBloque(id, true, null, null));
                }
                catch (ErrorNegocioException ex)
                {
                    _db.ChangeTracker.Clear();
                    _caminos = null;
                    resultados.Add(new Dtos.Gestion.ResultadoEnBloque(id, false, ex.Codigo, ex.Message));
                }
            }
        }
        finally
        {
            var avisos = _avisosEnBloque;
            _avisosEnBloque = null;
            await _notificador.NotificarAsync(avisos, ct);
        }

        return resultados;
    }

    // ======================================================================================
    // Ficha de gestión y reglas que se disparan con la primera actualización (§3.3)
    // ======================================================================================

    /// <summary>Qué fija ya la propia acción, para no aplicar encima la regla automática (solo el líder: el responsable nunca es automático).</summary>
    internal sealed class OpcionesFicha
    {
        public bool LiderFijo { get; init; }

        /// <summary>Líder ya resuelto (el derivado que está actuando), para guardarlo tal cual.</summary>
        public LiderEfectivo? LiderPrefijado { get; init; }
    }

    internal async Task<Propuesta> AsegurarFichaAsync(
        ContextoGestion ctx,
        Guid op,
        List<AvisoPropuesta> avisos,
        OpcionesFicha opciones,
        CancellationToken ct)
    {
        var contenido = ctx.Contenido;
        var ficha = ctx.Ficha;

        if (ficha is null)
        {
            ficha = new Propuesta
            {
                PreIdRespuestaFormulario = contenido.IdRespuestaFormulario,
                PreEstadoPropuesta = EstadoPropuesta.Nueva,
                PreHashContenido = contenido.HashContenido,
                PreUsuarioCreacion = NuloSiVacio(_usuario.Documento) ?? "sistema",
                PreFechaCreacion = Ahora()
            };
            _db.Propuesta.Add(ficha);
            ctx.Ficha = ficha;

            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.IngresadaFormulario,
                "La respuesta del formulario entró a la gestión.", null, EstadoPropuesta.Nueva,
                new
                {
                    idRespuestaFormulario = contenido.IdRespuestaFormulario,
                    decisionUsuario = contenido.DecisionUsuario,
                    fechaFormulario = contenido.FechaFormulario
                },
                op, Sistema: true, FechaEvento: contenido.FechaFormulario), ct);
        }
        else if (ficha.PreHashContenido != contenido.HashContenido)
        {
            if (ficha.PreHashContenido is not null)
            {
                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, TipoEventoPropuesta.ContenidoModificado,
                    "El contenido de la respuesta cambió en el formulario.", ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
                    new { hashAnterior = ficha.PreHashContenido, hashNuevo = contenido.HashContenido },
                    op, Sistema: true), ct);
            }

            ficha.PreHashContenido = contenido.HashContenido;
        }

        // R-LID-01: líder por jerarquía, si falta y la acción no lo fija. Se reintenta en cada actualización.
        if (string.IsNullOrWhiteSpace(ficha.PreIdDocumentoLider) && !opciones.LiderFijo)
        {
            var derivado = opciones.LiderPrefijado ?? await ResolverLiderAsync(ctx, ct);
            if (derivado.TieneLider && !derivado.Confirmado)
            {
                ficha.PreIdDocumentoLider = derivado.Documento;
                ficha.PreNombreLider = derivado.Nombre;
                ficha.PreOrigenLider = OrigenLider.Jerarquia;
                Auditar(ficha);

                await _eventos.RegistrarAsync(new RegistroEvento(
                    ficha, TipoEventoPropuesta.LiderAsignado,
                    $"Líder asignado por jerarquía: {derivado.Nombre}.", ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
                    new { liderAnterior = (string?)null, liderNuevo = derivado.Documento, nombreLider = derivado.Nombre, motivo = OrigenLider.Jerarquia },
                    op, Sistema: true), ct);

                avisos.Add(ConstruirAviso(TipoAviso.LiderAsignado, ctx, ficha, op, null, null, false));
            }
        }

        return ficha;
    }

    private async Task FijarResponsableAsync(
        ContextoGestion ctx,
        Propuesta ficha,
        MiembroBrigada miembro,
        Guid op,
        List<AvisoPropuesta> avisos,
        CancellationToken ct)
    {
        var anteriorDocumento = DocumentoResponsable(ficha);
        var anteriorNombre = ficha.PreResponsable;
        var motivo = anteriorDocumento is null ? "asignacion" : "reasignacion";

        ficha.PreDocumentoResponsable = miembro.Documento;
        ficha.PreResponsable = miembro.Nombre;
        Auditar(ficha);

        await _eventos.RegistrarAsync(new RegistroEvento(
            ficha, TipoEventoPropuesta.ResponsableAsignado,
            $"Responsable asignado: {miembro.Nombre}.", ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
            new
            {
                responsableAnterior = anteriorDocumento,
                nombreAnterior = anteriorNombre,
                responsableNuevo = miembro.Documento,
                nombreNuevo = miembro.Nombre,
                motivo
            },
            op), ct);

        avisos.Add(ConstruirAviso(TipoAviso.ResponsableAsignado, ctx, ficha, op, null, null, false));
    }

    // ======================================================================================
    // Motor de decisión aplicado a la ficha
    // ======================================================================================

    private async Task AplicarMotorAsync(
        ContextoGestion ctx,
        Propuesta ficha,
        Guid op,
        List<AvisoPropuesta> avisos,
        string tipoEventoDecision,
        string descripcion,
        string? anterior,
        string nueva,
        CancellationToken ct,
        IDictionary<string, object?>? datosExtra = null)
    {
        var estadoAnterior = ficha.PreEstadoPropuesta;
        var usuario = ctx.Contenido.DecisionUsuario;
        var brigada = CodigoDe(ficha.PreCamCaminoBrigada);
        var lider = CodigoDe(ficha.PreCamCaminoLider);
        var resultado = MotorDecision.Evaluar(usuario, brigada, lider);

        ficha.PreEstadoPropuesta = resultado.Estado;
        ficha.PreConfirmacionPendiente = resultado.ConfirmacionPendiente;
        Auditar(ficha);

        var datosDecision = new Dictionary<string, object?>
        {
            ["anterior"] = anterior,
            ["nueva"] = nueva,
            ["confirmacionPendiente"] = resultado.ConfirmacionPendiente
        };
        foreach (var (clave, valor) in datosExtra ?? new Dictionary<string, object?>())
        {
            datosDecision[clave] = valor;
        }

        await _eventos.RegistrarAsync(new RegistroEvento(
            ficha, tipoEventoDecision, descripcion, estadoAnterior, resultado.Estado, datosDecision, op), ct);

        if (!resultado.TieneDecisionFinal)
        {
            return;
        }

        var ahora = Ahora();
        ficha.PreCamCaminoFinal = await ObtenerCaminoAsync(resultado.DecisionFinal!, ct);
        ficha.PreFechaDecisionFinal = ahora;

        await _eventos.RegistrarAsync(new RegistroEvento(
            ficha, TipoEventoPropuesta.DecisionFinal,
            $"Decisión final: «{resultado.DecisionFinal}» ({DescribirConcordancia(resultado.Concordancia)}).",
            estadoAnterior, resultado.Estado,
            new { decisionFinal = resultado.DecisionFinal, regla = resultado.Regla, concordancia = resultado.Concordancia, usuario, brigada, lider },
            op, Sistema: true), ct);

        var primerSeguimiento = await ProgramarSiEntraASeguimientoAsync(ficha, resultado, op, ct);
        avisos.Add(ConstruirAviso(
            TipoAviso.DecisionFinal, ctx, ficha, op, resultado.DecisionFinal, resultado.Concordancia, false, primerSeguimiento));
    }

    // ======================================================================================
    // En seguimiento (tanda 4 §5)
    // ======================================================================================

    /// <summary>Fecha y hora (UTC) que se propone hoy para un seguimiento a 30 días (primer día hábil igual o posterior).</summary>
    internal DateTime FechaSeguimientoSugerida() => _seguimiento.FechaPropuesta(Ahora());

    /// <summary>
    /// Pasa la propuesta de <c>en_proceso</c> con decisión final a <c>en_seguimiento</c> y programa su seguimiento (la brigada).
    /// <paramref name="fecha"/> es opcional: si falta, la calcula §5.3; si viene, solo debe ser futura.
    /// </summary>
    public Task PasarASeguimientoAsync(long id, DateTime? fecha, CancellationToken ct = default)
        => EjecutarAsync(async (op, avisos) =>
        {
            var ctx = await CargarContextoAsync(id, ct);
            var ficha = ctx.Ficha;
            var decisionFinal = CodigoDe(ficha?.PreCamCaminoFinal);
            if (ficha is null || ficha.PreEstadoPropuesta != EstadoPropuesta.EnProceso || decisionFinal is null || ficha.PreConfirmacionPendiente)
            {
                throw new ErrorNegocioException(
                    ReglasCierre.TransicionInvalida, "Solo se pasa a seguimiento una propuesta en proceso con decisión final.", 422);
            }

            var programada = fecha is null ? FechaSeguimientoSugerida() : RegistradorEventos.EnUtc(fecha.Value);
            if (programada <= Ahora())
            {
                throw ValidacionInvalida("fechaSeguimiento", "La fecha y la hora del seguimiento deben ser futuras.");
            }

            var estadoAnterior = ficha.PreEstadoPropuesta;
            ficha.PreEstadoPropuesta = EstadoPropuesta.EnSeguimiento;
            Auditar(ficha);

            await _eventos.RegistrarAsync(new RegistroEvento(
                ficha, TipoEventoPropuesta.PasadaASeguimiento, "La brigada pasó la propuesta a seguimiento.",
                estadoAnterior, EstadoPropuesta.EnSeguimiento,
                new { decisionFinal, fechaSeguimiento = programada }, op), ct);

            await ProgramarSeguimientoAutomaticoAsync(ficha, programada, op, ct);
            avisos.Add(ConstruirAviso(TipoAviso.PasoSeguimiento, ctx, ficha, op, decisionFinal, null, false, programada));
        }, ct);

    /// <summary>Si la decisión final deja la propuesta en <c>en_seguimiento</c>, programa su seguimiento automático (§5.3).</summary>
    private async Task<DateTime?> ProgramarSiEntraASeguimientoAsync(
        Propuesta ficha, ResultadoDecision resultado, Guid op, CancellationToken ct)
    {
        if (resultado.Estado != EstadoPropuesta.EnSeguimiento)
        {
            return null;
        }

        var fecha = FechaSeguimientoSugerida();
        await ProgramarSeguimientoAutomaticoAsync(ficha, fecha, op, ct);
        return fecha;
    }

    /// <summary>Crea el seguimiento que genera el sistema: con el responsable de la propuesta (si lo hay) y el líder involucrado.</summary>
    private async Task ProgramarSeguimientoAutomaticoAsync(Propuesta ficha, DateTime fecha, Guid op, CancellationToken ct)
    {
        var titulo = $"Seguimiento a {Math.Max(1, _seguimiento.Dias)} días";
        _db.Seguimiento.Add(new Seguimiento
        {
            SegPrePropuesta = ficha,
            SegTitulo = titulo,
            SegFechaProgramada = fecha,
            SegIncluyeLider = true,
            SegOrigen = OrigenSeguimiento.Automatico,
            SegUsuarioCreacion = NuloSiVacio(_usuario.Documento) ?? "sistema",
            SegFechaCreacion = Ahora()
        });

        await _eventos.RegistrarAsync(new RegistroEvento(
            ficha, TipoEventoPropuesta.SeguimientoProgramado, $"Seguimiento programado: {titulo}.",
            ficha.PreEstadoPropuesta, ficha.PreEstadoPropuesta,
            new { idSeguimiento = (long?)null, titulo, fechaProgramada = fecha, origen = OrigenSeguimiento.Automatico },
            op, Sistema: true), ct);
    }

    // ======================================================================================
    // Contexto, líder y utilidades
    // ======================================================================================

    internal async Task<ContextoGestion> CargarContextoAsync(long id, CancellationToken ct)
    {
        var respuesta = await _formulario.ObtenerPorIdAsync(id, ct)
                        ?? throw new ErrorNegocioException("NOT_FOUND", "La propuesta no existe.", 404);
        var catalogos = await _catalogos.ObtenerAsync(ct);
        var contenido = _mapeador.Mapear(respuesta, catalogos);

        var ficha = await _db.Propuesta
            .Include(p => p.PreCamCaminoBrigada)
            .Include(p => p.PreCamCaminoLider)
            .Include(p => p.PreCamCaminoFinal)
            .FirstOrDefaultAsync(p => p.PreIdRespuestaFormulario == id && p.PreEstado, ct);

        return new ContextoGestion { Contenido = contenido, Ficha = ficha };
    }

    internal Task<LiderEfectivo> ResolverLiderAsync(ContextoGestion ctx, CancellationToken ct)
        => _resolutorLider.ResolverAsync(
            ctx.Contenido.Autor.Documento,
            ctx.Ficha?.PreIdDocumentoLider,
            ctx.Ficha?.PreNombreLider,
            ctx.Ficha?.PreOrigenLider,
            ct,
            ctx.Ficha?.PreRechazoPendiente == true);

    /// <summary>Ejecuta una operación: una sola transacción con cambios y eventos, y avisos después del commit.</summary>
    internal async Task EjecutarAsync(Func<Guid, List<AvisoPropuesta>, Task> operacion, CancellationToken ct)
    {
        for (var intento = 0; ; intento++)
        {
            var op = _eventos.IniciarOperacion();
            var avisos = new List<AvisoPropuesta>();
            try
            {
                await operacion(op, avisos);
                await _db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException ex) when (intento == 0 && EsViolacionUnica(ex))
            {
                // Otra persona creó la ficha de esta misma respuesta al mismo tiempo: se relee y se repite.
                _db.ChangeTracker.Clear();
                _caminos = null;
                continue;
            }

            // En una acción en bloque los avisos se juntan para enviar un solo mensaje por destinatario.
            if (_avisosEnBloque is not null)
            {
                _avisosEnBloque.AddRange(avisos);
            }
            else
            {
                await _notificador.NotificarAsync(avisos, ct);
            }

            return;
        }
    }

    private static bool EsViolacionUnica(DbUpdateException ex)
        => ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };

    private async Task<Camino> ObtenerCaminoAsync(string codigo, CancellationToken ct)
    {
        _caminos ??= await _db.Camino
            .Where(c => c.CamTipoCamino == "decidido" && c.CamEstado)
            .ToDictionaryAsync(c => c.CamCamino, ct);

        if (_caminos.TryGetValue(codigo, out var camino))
        {
            return camino;
        }

        // Base sin semilla (producción nueva): se agrega el camino del catálogo con la operación.
        camino = new Camino
        {
            CamCamino = codigo,
            CamLabel = char.ToUpperInvariant(codigo[0]) + codigo[1..].Replace('_', ' '),
            CamTipoCamino = "decidido",
            CamUsuarioCreacion = "sistema",
            CamFechaCreacion = Ahora()
        };
        _db.Camino.Add(camino);
        _caminos[codigo] = camino;
        return camino;
    }

    /// <summary>Código de la decisión guardada; un «automatizar» anterior a la tanda 4 se lee como «simplificar» (R-DEC-10).</summary>
    internal static string? CodigoDe(Camino? camino) => CaminoCodigo.Normalizar(camino?.CamCamino);

    internal static string? DocumentoResponsable(Propuesta ficha) => ficha.PreDocumentoResponsable;

    private static void ValidarDecision(string? camino)
    {
        if (!MotorDecision.EsDecisionValida(camino))
        {
            throw ValidacionInvalida("camino", $"La decisión debe ser una de: {string.Join(", ", CaminoCodigo.DecisionesDeGestion)}.");
        }
    }

    /// <summary>R-DEC-07: después de la decisión final (o con confirmación pendiente) las decisiones quedan bloqueadas.</summary>
    internal static void ExigirSinDecisionFinal(Propuesta ficha, bool soloFinal = false)
    {
        var final = ficha.PreCamCaminoFinal is not null || ficha.PreCamIdCaminoFinal is not null
                    || ficha.PreEstadoPropuesta == EstadoPropuesta.Cerrada;
        if (final || (!soloFinal && ficha.PreConfirmacionPendiente))
        {
            throw new ErrorNegocioException(
                "DECISION_FINAL_EXISTENTE", "La propuesta ya tiene decisión final o una confirmación pendiente.", 409);
        }
    }

    internal AvisoPropuesta ConstruirAviso(
        string tipo, ContextoGestion ctx, Propuesta ficha, Guid op, string? decisionFinal, string? concordancia, bool cerrada,
        DateTime? fechaSeguimiento = null)
        => new()
        {
            FechaSeguimiento = fechaSeguimiento,
            Tipo = tipo,
            IdRespuestaFormulario = ctx.Contenido.IdRespuestaFormulario,
            Operacion = op,
            Actividad = ctx.Contenido.Actividad,
            DecisionFinal = decisionFinal,
            Concordancia = concordancia,
            Cerrada = cerrada,
            Personas = ficha.PreCantidadPersonasImpacto,
            HorasMes = ficha.PreValorHorasMesImpacto,
            DocumentoLider = ficha.PreIdDocumentoLider,
            NombreLider = ficha.PreNombreLider,
            DocumentoResponsable = DocumentoResponsable(ficha),
            NombreResponsable = ficha.PreResponsable,
            DocumentoAutor = ctx.Contenido.Autor.Documento
        };

    internal void Auditar(Propuesta ficha)
    {
        ficha.PreUsuarioModificacion = NuloSiVacio(_usuario.Documento) ?? "sistema";
        ficha.PreFechaModificacion = Ahora();
    }

    private static string DescribirConcordancia(string? concordancia) => concordancia switch
    {
        Concordancia.BrigadaYLider => "brigada y líder coinciden",
        Concordancia.UsuarioYLider => "líder y usuario coinciden",
        Concordancia.Confirmacion => "confirmación de la brigada",
        _ => "concordancia"
    };

    internal static ErrorNegocioException FuenteNoDisponible(string fuente)
        => new("FUENTE_NO_DISPONIBLE", $"No se pudo consultar {fuente}. Intente de nuevo en unos minutos.", 503);

    internal static ErrorNegocioException ValidacionInvalida(string campo, string mensaje)
        => new("VALIDATION_ERROR", mensaje, 400, new[] { new Dtos.Comunes.ErrorCampo { Field = campo, Message = mensaje } });

    internal DateTime Ahora() => _reloj.GetUtcNow().UtcDateTime;

    internal static string? NuloSiVacio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto;
}
