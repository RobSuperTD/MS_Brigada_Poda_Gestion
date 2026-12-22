using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>
/// Lectura de propuestas (tanda 3 §3.3): une el <b>contenido</b> (Snowflake, con caché) con la <b>ficha de
/// gestión</b> (PostgreSQL) en memoria, y aplica filtros, orden y paginación. Una consulta <b>nunca escribe</b>:
/// ni crea la ficha ni genera eventos. Una respuesta sin ficha se lista como <c>nueva</c> sin gestionar.
/// </summary>
public class ConsultaPropuestasService
{
    private const string NombreBrigada = "Brigada de Poda";

    /// <summary>Valor especial del filtro de líder: las propuestas con la marca «Asignación rechazada».</summary>
    public const string FiltroRechazada = "__rechazada";

    /// <summary>Tipos de evento que no cuentan para el indicador de reproceso: no cambian nada de la gestión.</summary>
    private static readonly string[] EventosQueNoCuentan =
    {
        TipoEventoPropuesta.Lectura, TipoEventoPropuesta.NotificacionSlack, TipoEventoPropuesta.Comentario
    };

    private readonly AppDbContext _db;
    private readonly IRespuestaFormularioRepository _formulario;
    private readonly MapeadorFormulario _mapeador;
    private readonly ICatalogosFormularioProvider _catalogos;
    private readonly ResolutorLider _resolutorLider;
    private readonly ICurrentUser _usuario;
    private readonly TimeProvider _reloj;
    private readonly OpcionesSeguimiento _seguimiento;
    private readonly int _umbralEventos;

    public ConsultaPropuestasService(
        AppDbContext db,
        IRespuestaFormularioRepository formulario,
        MapeadorFormulario mapeador,
        ICatalogosFormularioProvider catalogos,
        ResolutorLider resolutorLider,
        ICurrentUser usuario,
        TimeProvider reloj,
        Microsoft.Extensions.Options.IOptions<OpcionesSeguimiento> seguimiento,
        Microsoft.Extensions.Options.IOptions<OpcionesPropuestas> propuestas)
    {
        _umbralEventos = Math.Max(1, propuestas.Value.UmbralEventosAlerta);
        _db = db;
        _formulario = formulario;
        _mapeador = mapeador;
        _catalogos = catalogos;
        _resolutorLider = resolutorLider;
        _usuario = usuario;
        _reloj = reloj;
        _seguimiento = seguimiento.Value;
    }

    // ======================================================================================
    // Listado
    // ======================================================================================

    /// <param name="paraLider"><c>true</c> para la vista del líder (solo las suyas, sin autor ni responsable).</param>
    public async Task<ListaGestionResponse> ListarAsync(FiltroGestion filtro, bool paraLider, CancellationToken ct = default)
    {
        var (vistas, fuente) = await CargarVistasAsync(paraLider, ct);

        IEnumerable<Vista> consulta = vistas;
        if (paraLider)
        {
            consulta = consulta.Where(v => v.Lider.Documento == _usuario.Documento && v.Lider.TieneLider);
        }

        if (paraLider)
        {
            filtro = SaneadoParaLider(filtro);
        }

        consulta = Filtrar(consulta, filtro, paraLider);
        var ordenada = Ordenar(consulta, filtro).ToList();

        var pageSize = filtro.PageSize is <= 0 or > 500 ? 25 : filtro.PageSize;
        var page = filtro.Page <= 0 ? 1 : filtro.Page;

        return new ListaGestionResponse
        {
            Items = ordenada.Skip((page - 1) * pageSize).Take(pageSize).Select(v => Mapear(v, paraLider)).ToList(),
            Total = ordenada.Count,
            Page = page,
            PageSize = pageSize,
            Fuente = fuente
        };
    }

    /// <summary>
    /// Resumen de las tarjetas de estadísticas: se calcula sobre el mismo conjunto que el listado (incluidos los
    /// filtros), sin paginar.
    /// </summary>
    public async Task<ResumenGestionResponse> ResumenAsync(FiltroGestion filtro, bool paraLider, CancellationToken ct = default)
    {
        var (vistas, fuente) = await CargarVistasAsync(paraLider, ct);

        IEnumerable<Vista> consulta = vistas;
        if (paraLider)
        {
            consulta = consulta.Where(v => v.Lider.Documento == _usuario.Documento && v.Lider.TieneLider);
        }

        var filas = Filtrar(consulta, paraLider ? SaneadoParaLider(filtro) : filtro, paraLider).ToList();
        string Estado(Vista v) => v.Ficha?.PreEstadoPropuesta ?? EstadoPropuesta.Nueva;

        var porEstado = EstadoPropuesta.FlujoNuevo.ToDictionary(e => e, e => filas.Count(v => Estado(v) == e));

        return new ResumenGestionResponse
        {
            Total = filas.Count,
            PorEstado = porEstado,
            ConDecisionFinal = filas.Count(v => v.Ficha?.PreCamCaminoFinal is not null),
            PendientesDeLider = filas.Count(v => v.Ficha?.PreCamCaminoFinal is null
                                                  && v.Ficha?.PreCamCaminoLider is null
                                                  && Estado(v) != EstadoPropuesta.Cerrada),
            PorReasignar = paraLider ? 0 : filas.Count(v => v.Ficha?.PreRechazoPendiente == true),
            ConProyecto = filas.Count(v => v.Ficha?.PrePropuestaProyectos.Any(x => x.PprEstado) == true),
            HorasMesTotal = filas.Sum(v => v.Contenido.HorasMes),
            HorasAnoTotal = filas.Sum(v => v.Contenido.HorasAno),
            Fuente = fuente
        };
    }

    /// <summary>Opciones de los filtros de columna que dependen de los datos (solo la brigada: el líder no filtra por líder).</summary>
    public async Task<OpcionesFiltroGestionResponse> OpcionesFiltroAsync(CancellationToken ct = default)
    {
        var (vistas, _) = await CargarVistasAsync(false, ct);

        var lideres = vistas
            .Where(v => v.Lider.TieneLider && !string.IsNullOrWhiteSpace(v.Lider.Documento))
            .GroupBy(v => v.Lider.Documento!)
            .Select(g => new OpcionFiltroResponse(g.Key, g.First().Lider.Nombre ?? g.Key))
            .OrderBy(o => o.Etiqueta, StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        // «Asignación rechazada» (R-DEC-14) va primero: las propuestas devueltas a la brigada no tienen líder y no aparecen en ninguna otra opción.
        lideres.Insert(0, new OpcionFiltroResponse(FiltroRechazada, "Asignación rechazada"));
        return new OpcionesFiltroGestionResponse { Lideres = lideres };
    }

    // ======================================================================================
    // Detalle y línea de tiempo
    // ======================================================================================

    /// <summary>Detalle de una propuesta, o <c>null</c> si no existe o no es visible para el usuario.</summary>
    public async Task<PropuestaDetalleGestionResponse?> ObtenerAsync(string id, bool paraLider, CancellationToken ct = default)
    {
        var (vista, fuente) = await CargarUnaAsync(id, ct);
        if (paraLider && vista is not null && vista.Lider.NoDisponible)
        {
            throw GestionPropuestaService.FuenteNoDisponible("la estructura organizacional");
        }

        if (vista is null || (paraLider && !(vista.Lider.TieneLider && vista.Lider.Documento == _usuario.Documento)))
        {
            return null;
        }

        var c = vista.Contenido;
        var fila = Mapear(vista, paraLider);
        return new PropuestaDetalleGestionResponse
        {
            Id = fila.Id, Fecha = fila.Fecha, Actividad = fila.Actividad, TipoSituacion = fila.TipoSituacion,
            Frecuencia = fila.Frecuencia, HorasMes = fila.HorasMes, HorasAno = fila.HorasAno,
            DatosIncompletos = fila.DatosIncompletos, Autor = fila.Autor, Estado = fila.Estado,
            DecisionUsuario = fila.DecisionUsuario,
            DecisionBrigada = fila.DecisionBrigada, DecisionLider = fila.DecisionLider,
            DecisionFinal = fila.DecisionFinal,
            DocumentoDecisorBrigada = fila.DocumentoDecisorBrigada, Lider = fila.Lider,
            LiderNoDisponible = fila.LiderNoDisponible, Responsable = fila.Responsable,
            Proyecto = fila.Proyecto, Impacto = fila.Impacto, FechaCierre = fila.FechaCierre,
            EstimacionLider = fila.EstimacionLider, JustificacionLider = vista.Ficha?.PreJustificacionLider,
            AsignacionRechazada = fila.AsignacionRechazada,
            AsignacionRechazadaDetalle = fila.AsignacionRechazada ? await LeerRechazoAsync(vista.Ficha!, ct) : null,
            CantidadEventos = await ContarEventosAsync(vista.Ficha, paraLider, ct),
            UmbralEventosAlerta = _umbralEventos,
            QuePasa = c.QuePasa, Veces = c.Veces, EventosAlMes = c.EventosAlMes, MinutosPorVez = c.MinutosPorVez,
            Personas = c.Personas, FactorMensual = c.FactorMensual, Afectacion = c.Afectacion,
            OtrasAreas = c.OtrasAreas, Herramientas = c.Herramientas, Control = c.Control, IdeaMejora = c.IdeaMejora,
            Clasificacion = paraLider ? null : MapearClasificacion(vista.Ficha),
            // Lo que propone el modal de «Pasar a seguimiento» (solo la brigada, §5.3); la hora es editable.
            FechaSeguimientoSugerida = !paraLider && fila.Estado == EstadoPropuesta.EnProceso && fila.DecisionFinal is not null
                ? _seguimiento.FechaPropuesta(_reloj.GetUtcNow().UtcDateTime)
                : null,
            Fuente = fuente
        };
    }

    /// <summary>Eventos que ve el usuario, sin los que no cambian la gestión (R-EVT-08 aplicado al contador).</summary>
    private async Task<int> ContarEventosAsync(Propuesta? ficha, bool paraLider, CancellationToken ct)
    {
        if (ficha is null)
        {
            return 0;
        }

        var consulta = _db.EventoPropuesta.AsNoTracking()
            .Where(e => e.EvtPreIdPropuesta == ficha.PreIdPropuesta && e.EvtEstado
                        && !EventosQueNoCuentan.Contains(e.EvtTieTipoEvento!.TieTipoEvento));
        if (paraLider)
        {
            consulta = consulta.Where(e => e.EvtVisibleParaLider);
        }

        return await consulta.CountAsync(ct);
    }

    /// <summary>El último evento <c>asignacion_rechazada</c>: quién, en qué proyecto y con qué justificación (solo la brigada lo ve).</summary>
    private async Task<AsignacionRechazadaResponse?> LeerRechazoAsync(Propuesta ficha, CancellationToken ct)
    {
        var evento = await _db.EventoPropuesta.AsNoTracking()
            .Where(e => e.EvtPreIdPropuesta == ficha.PreIdPropuesta && e.EvtEstado
                        && e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.AsignacionRechazada)
            .OrderByDescending(e => e.EvtFechaEvento).ThenByDescending(e => e.EvtIdEvento)
            .FirstOrDefaultAsync(ct);
        if (evento is null)
        {
            return null;
        }

        string? proyecto = null;
        string? justificacion = null;
        if (!string.IsNullOrWhiteSpace(evento.EvtDatos))
        {
            using var documento = JsonDocument.Parse(evento.EvtDatos);
            if (documento.RootElement.TryGetProperty("proyecto", out var p) && p.ValueKind == JsonValueKind.String)
            {
                proyecto = p.GetString();
            }

            if (documento.RootElement.TryGetProperty("justificacion", out var j) && j.ValueKind == JsonValueKind.String)
            {
                justificacion = j.GetString();
            }
        }

        return new AsignacionRechazadaResponse(
            evento.EvtFechaEvento, new PersonaResponse(evento.EvtIdDocumentoActor, evento.EvtNombreActor ?? evento.EvtIdDocumentoActor), proyecto, justificacion);
    }

    /// <summary>
    /// Línea de tiempo (tanda 3 §2.10) ordenada por <c>fecha_evento</c> y luego por id. La brigada ve todo; el
    /// líder solo los eventos marcados para él y los nombres de la brigada salen como «Brigada de Poda».
    /// </summary>
    public async Task<IReadOnlyList<EventoGestionResponse>?> ObtenerEventosAsync(
        string id, bool paraLider, DateTime? desde, DateTime? hasta, string[]? tipos, CancellationToken ct = default)
    {
        var (vista, _) = await CargarUnaAsync(id, ct);
        if (vista is null || (paraLider && !(vista.Lider.TieneLider && vista.Lider.Documento == _usuario.Documento)))
        {
            return null;
        }

        if (vista.Ficha is null)
        {
            return Array.Empty<EventoGestionResponse>();
        }

        var consulta = _db.EventoPropuesta.AsNoTracking()
            .Include(e => e.EvtTieTipoEvento)
            .Where(e => e.EvtPreIdPropuesta == vista.Ficha.PreIdPropuesta && e.EvtEstado);

        if (paraLider)
        {
            consulta = consulta.Where(e => e.EvtVisibleParaLider);
        }

        if (desde is not null)
        {
            consulta = consulta.Where(e => e.EvtFechaEvento >= desde);
        }

        if (hasta is not null)
        {
            consulta = consulta.Where(e => e.EvtFechaEvento <= hasta);
        }

        if (tipos is { Length: > 0 })
        {
            consulta = consulta.Where(e => tipos.Contains(e.EvtTieTipoEvento!.TieTipoEvento));
        }

        var eventos = await consulta.ToListAsync(ct);
        return eventos
            .OrderBy(e => e.EvtFechaEvento).ThenBy(e => e.EvtIdEvento)
            .Select(e => MapearEvento(e, paraLider))
            .ToList();
    }

    // ======================================================================================
    // Carga y unión
    // ======================================================================================

    private sealed class Vista
    {
        public required PropuestaContenido Contenido { get; init; }
        public Propuesta? Ficha { get; init; }
        public required LiderEfectivo Lider { get; set; }
    }

    private async Task<(List<Vista> Vistas, FuenteResponse Fuente)> CargarVistasAsync(bool derivarLider, CancellationToken ct)
    {
        var instantanea = await _formulario.ObtenerTodasAsync(ct);
        var catalogos = await _catalogos.ObtenerAsync(ct);
        var fichas = await ConsultaFichas().Where(p => p.PreIdRespuestaFormulario != null).ToListAsync(ct);
        var porId = fichas.GroupBy(f => f.PreIdRespuestaFormulario!, IdRespuesta.Comparador)
            .ToDictionary(g => g.Key, g => g.First(), IdRespuesta.Comparador);

        var vistas = new List<Vista>(instantanea.Respuestas.Count);
        var estructuraCaida = false;
        foreach (var respuesta in instantanea.Respuestas)
        {
            var contenido = _mapeador.Mapear(respuesta, catalogos);
            porId.TryGetValue(respuesta.Id, out var ficha);

            LiderEfectivo lider;
            if (ficha is not null && !string.IsNullOrWhiteSpace(ficha.PreIdDocumentoLider))
            {
                lider = await _resolutorLider.ResolverAsync(
                    contenido.Autor.Documento, ficha.PreIdDocumentoLider, ficha.PreNombreLider, ficha.PreOrigenLider, ct);
            }
            else if (ficha?.PreRechazoPendiente == true)
            {
                lider = LiderEfectivo.Ninguno;   // R-DEC-14: devuelta a la brigada, sin líder hasta que se asigne uno
            }
            else if (estructuraCaida)
            {
                lider = LiderEfectivo.Ninguno with { NoDisponible = true };
            }
            else
            {
                lider = await _resolutorLider.ResolverAsync(contenido.Autor.Documento, null, null, null, ct);
                estructuraCaida = lider.NoDisponible;
            }

            vistas.Add(new Vista { Contenido = contenido, Ficha = ficha, Lider = lider });
        }

        // Para el líder, sin la estructura no se puede saber de quién es líder: se avisa en lugar de mostrar una lista
        // vacía que parecería «no tengo pendientes» (§3.3). La brigada sí sigue viendo la lista, con el líder «no disponible».
        if (derivarLider && estructuraCaida)
        {
            throw GestionPropuestaService.FuenteNoDisponible("la estructura organizacional");
        }

        return (vistas, new FuenteResponse(instantanea.ActualizadoEnUtc, instantanea.Desactualizada));
    }

    private async Task<(Vista? Vista, FuenteResponse Fuente)> CargarUnaAsync(string id, CancellationToken ct)
    {
        var instantanea = await _formulario.ObtenerTodasAsync(ct);
        var fuente = new FuenteResponse(instantanea.ActualizadoEnUtc, instantanea.Desactualizada);
        id = IdRespuesta.Normalizar(id) ?? string.Empty;
        if (!instantanea.PorId.TryGetValue(id, out var respuesta))
        {
            return (null, fuente);
        }

        var catalogos = await _catalogos.ObtenerAsync(ct);
        var contenido = _mapeador.Mapear(respuesta, catalogos);
        var ficha = await ConsultaFichas().FirstOrDefaultAsync(p => p.PreIdRespuestaFormulario == id, ct);
        var lider = await _resolutorLider.ResolverAsync(
            contenido.Autor.Documento, ficha?.PreIdDocumentoLider, ficha?.PreNombreLider, ficha?.PreOrigenLider, ct,
            ficha?.PreRechazoPendiente == true);

        return (new Vista { Contenido = contenido, Ficha = ficha, Lider = lider }, fuente);
    }

    private IQueryable<Propuesta> ConsultaFichas()
        => _db.Propuesta.AsNoTracking()
            .Where(p => p.PreEstado)
            .Include(p => p.PreCamCaminoBrigada)
            .Include(p => p.PreCamCaminoLider)
            .Include(p => p.PreCamCaminoFinal)
            .Include(p => p.PreProProceso)
            .Include(p => p.PreCriCriticidad)
            .Include(p => p.PreGruGrupoDuplicado)
            .Include(p => p.PrePropuestaProyectos.Where(x => x.PprEstado))
                .ThenInclude(x => x.PprPryProyecto!).ThenInclude(x => x.PryTipTipoProyecto);

    // ======================================================================================
    // Mapeo a DTO
    // ======================================================================================

    private static PropuestaGestionResponse Mapear(Vista v, bool paraLider)
    {
        var c = v.Contenido;
        var f = v.Ficha;
        var final = Cod(f?.PreCamCaminoFinal);
        var brigada = Cod(f?.PreCamCaminoBrigada);

        return new PropuestaGestionResponse
        {
            Id = c.IdRespuestaFormulario,
            Fecha = c.FechaFormulario,
            Actividad = c.Actividad,
            TipoSituacion = c.TipoSituacion,
            Frecuencia = c.Frecuencia,
            HorasMes = c.HorasMes,
            HorasAno = c.HorasAno,
            DatosIncompletos = c.DatosIncompletos,
            Autor = paraLider ? null : c.Autor,
            Estado = f?.PreEstadoPropuesta ?? EstadoPropuesta.Nueva,
            DecisionUsuario = c.DecisionUsuario,
            // El líder decide sin condicionarse: no ve la decisión de la brigada hasta que hay decisión final.
            DecisionBrigada = paraLider && final is null ? null : brigada,
            DecisionLider = Cod(f?.PreCamCaminoLider),
            DecisionFinal = final,
            DocumentoDecisorBrigada = paraLider ? null : f?.PreIdDocumentoDecisorBrigada,
            Lider = v.Lider.TieneLider
                ? new LiderResponse(v.Lider.Documento, v.Lider.Nombre, v.Lider.Cargo, v.Lider.Origen, v.Lider.Confirmado)
                : null,
            LiderNoDisponible = v.Lider.NoDisponible,
            Responsable = paraLider || string.IsNullOrEmpty(f?.PreDocumentoResponsable)
                ? null
                : new PersonaResponse(f.PreDocumentoResponsable, f.PreResponsable ?? f.PreDocumentoResponsable, null),
            Proyecto = f?.PrePropuestaProyectos
                .Where(x => x.PprPryProyecto is not null)
                .Select(x => new ProyectoResponse(
                    x.PprPryProyecto!.PryIdProyecto, x.PprPryProyecto.PryProyecto,
                    x.PprPryProyecto.PryTipTipoProyecto?.TipTipoProyecto ?? string.Empty))
                .FirstOrDefault(),
            Impacto = paraLider || f?.PreCantidadPersonasImpacto is null && f?.PreValorHorasMesImpacto is null
                ? null
                : new ImpactoResponse(f!.PreCantidadPersonasImpacto, f.PreValorHorasMesImpacto),
            AsignacionRechazada = !paraLider && f?.PreRechazoPendiente == true,
            EstimacionLider = f?.PreCantidadPersonasEstimacion is null && f?.PreValorHorasMesEstimacion is null
                ? null
                : new EstimacionResponse(f!.PreCantidadPersonasEstimacion, f.PreValorHorasMesEstimacion),
            FechaCierre = f?.PreFechaCierre
        };
    }

    private static ClasificacionResponse? MapearClasificacion(Propuesta? f)
        => f is null
            ? null
            : new ClasificacionResponse(
                f.PreProIdProceso, f.PreProProceso?.ProLabel, f.PreTipoProceso,
                f.PreCriIdCriticidad, f.PreCriCriticidad?.CriLabel,
                f.PreGruIdGrupoDuplicado, f.PreGruGrupoDuplicado?.GruLabel,
                f.PreAnalisisInformacion);

    private EventoGestionResponse MapearEvento(EventoPropuesta e, bool paraLider)
    {
        PersonaResponse actor;
        if (e.EvtOrigen == "sistema")
        {
            actor = new PersonaResponse(null, "Sistema");
        }
        else if (paraLider && e.EvtIdDocumentoActor != _usuario.Documento)
        {
            actor = new PersonaResponse(null, NombreBrigada);
        }
        else
        {
            actor = new PersonaResponse(e.EvtIdDocumentoActor, e.EvtNombreActor ?? e.EvtIdDocumentoActor);
        }

        JsonElement? datos = null;
        if (!string.IsNullOrWhiteSpace(e.EvtDatos))
        {
            using var documento = JsonDocument.Parse(e.EvtDatos);
            datos = documento.RootElement.Clone();
        }

        return new EventoGestionResponse(
            e.EvtIdEvento, e.EvtTieTipoEvento?.TieTipoEvento ?? string.Empty, e.EvtTieTipoEvento?.TieLabel ?? string.Empty,
            e.EvtFechaEvento, e.EvtFechaCreacion, actor, e.EvtOrigen, e.EvtDescripcion,
            e.EvtEstadoAnterior, e.EvtEstadoResultante, datos);
    }

    // ======================================================================================
    // Filtros y orden (en memoria)
    // ======================================================================================

    /// <summary>
    /// El líder no puede deducir lo que no ve: ni filtrar ni ordenar por el autor, el responsable o la decisión de la brigada (el orden
    /// o un filtro revelarían esos datos aunque la respuesta no los incluya).
    /// </summary>
    private static FiltroGestion SaneadoParaLider(FiltroGestion f)
    {
        f.DecisionBrigada = Array.Empty<string>();
        f.Responsable = Array.Empty<string>();
        if (f.Orden is not null && OrdenesOcultosParaLider.Contains(f.Orden.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            f.Orden = null;
        }

        return f;
    }

    private static readonly string[] OrdenesOcultosParaLider = { "autor", "responsable", "decisionbrigada", "impactopersonas", "impactohoras" };

    private static IEnumerable<Vista> Filtrar(IEnumerable<Vista> consulta, FiltroGestion f, bool paraLider)
    {
        static bool Coincide(string[] valores, string? valor)
            => valores.Length == 0 || (valor is not null && valores.Contains(valor, StringComparer.OrdinalIgnoreCase));

        // Búsqueda tipo «ilike %xxx%» (sin distinguir mayúsculas ni tildes) por ID de Forms, actividad, proyecto y, solo para la
        // brigada, también por autor, líder y responsable. El líder nunca encuentra una propuesta por su autor ni por su responsable.
        if (!string.IsNullOrWhiteSpace(f.Busqueda))
        {
            var texto = NormalizadorTexto.Normalizar(f.Busqueda);
            var crudo = f.Busqueda.Trim();
            bool Contiene(string? campo) => NormalizadorTexto.Normalizar(campo).Contains(texto, StringComparison.Ordinal);

            consulta = consulta.Where(v =>
                v.Contenido.IdRespuestaFormulario.Contains(crudo, StringComparison.OrdinalIgnoreCase)
                || Contiene(v.Contenido.Actividad)
                || (v.Ficha?.PrePropuestaProyectos.Any(x => x.PprEstado && Contiene(x.PprPryProyecto?.PryProyecto)) ?? false)
                || (!paraLider
                    && (Contiene(v.Contenido.Autor.Nombre)
                        || (v.Lider.TieneLider && Contiene(v.Lider.Nombre))
                        || Contiene(v.Ficha?.PreResponsable))));
        }

        if (f.Estado.Length > 0)
        {
            consulta = consulta.Where(v => Coincide(f.Estado, v.Ficha?.PreEstadoPropuesta ?? EstadoPropuesta.Nueva));
        }

        consulta = consulta
            .Where(v => Coincide(f.DecisionUsuario, v.Contenido.DecisionUsuario))
            .Where(v => Coincide(f.DecisionBrigada, Cod(v.Ficha?.PreCamCaminoBrigada)))
            .Where(v => Coincide(f.DecisionLider, Cod(v.Ficha?.PreCamCaminoLider)))
            .Where(v => Coincide(f.DecisionFinal, Cod(v.Ficha?.PreCamCaminoFinal)))
            .Where(v => f.Lider.Length == 0
                        || Coincide(f.Lider, v.Lider.Documento)
                        || (f.Lider.Contains(FiltroRechazada) && v.Ficha?.PreRechazoPendiente == true))
            .Where(v => Coincide(f.Responsable, v.Ficha?.PreDocumentoResponsable));

        if (f.Proyecto.Length > 0)
        {
            consulta = consulta.Where(v => v.Ficha is not null
                && v.Ficha.PrePropuestaProyectos.Any(x => x.PprEstado && f.Proyecto.Contains(x.PprPryIdProyecto)));
        }

        if (f.Desde is not null)
        {
            consulta = consulta.Where(v => v.Contenido.FechaFormulario >= f.Desde);
        }

        if (f.Hasta is not null)
        {
            var hasta = f.Hasta.Value.TimeOfDay == TimeSpan.Zero ? f.Hasta.Value.AddDays(1) : f.Hasta.Value;
            consulta = consulta.Where(v => v.Contenido.FechaFormulario < hasta);
        }

        if (f.HorasMesMin is not null)
        {
            consulta = consulta.Where(v => v.Contenido.HorasMes >= f.HorasMesMin);
        }

        if (f.HorasMesMax is not null)
        {
            consulta = consulta.Where(v => v.Contenido.HorasMes <= f.HorasMesMax);
        }

        return consulta;
    }

    /// <summary>Clave de orden del ID de respuesta: natural (13 antes que 100, EI-9 antes que EI-114).</summary>
    private readonly record struct ClaveId(string Id) : IComparable
    {
        public int CompareTo(object? obj)
            => obj is ClaveId otra ? IdRespuesta.OrdenNatural.Compare(Id, otra.Id) : 1;
    }

    private static IEnumerable<Vista> Ordenar(IEnumerable<Vista> consulta, FiltroGestion f)
    {
        var descendente = !string.Equals(f.Direccion, "asc", StringComparison.OrdinalIgnoreCase);
        var clave = (f.Orden ?? "fecha").Trim().ToLowerInvariant();

        Func<Vista, IComparable?> selector = clave switch
        {
            "id" => v => new ClaveId(v.Contenido.IdRespuestaFormulario),
            "autor" => v => Clave(v.Contenido.Autor.Nombre),
            "actividad" => v => Clave(v.Contenido.Actividad),
            "estado" => v => v.Ficha?.PreEstadoPropuesta ?? EstadoPropuesta.Nueva,
            "horasmes" => v => v.Contenido.HorasMes,
            "lider" => v => Clave(v.Lider.Nombre),
            "responsable" => v => Clave(v.Ficha?.PreResponsable),
            "decisionusuario" => v => v.Contenido.DecisionUsuario,
            "decisionbrigada" => v => Cod(v.Ficha?.PreCamCaminoBrigada),
            "decisionlider" => v => Cod(v.Ficha?.PreCamCaminoLider),
            "decisionfinal" => v => Cod(v.Ficha?.PreCamCaminoFinal),
            // Columnas de la tanda 4: estimación del líder e impacto y cierre (horas/mes por persona).
            "estimacionpersonas" => v => v.Ficha?.PreCantidadPersonasEstimacion,
            "estimacionhoras" => v => v.Ficha?.PreValorHorasMesEstimacion,
            "impactopersonas" => v => v.Ficha?.PreCantidadPersonasImpacto,
            "impactohoras" => v => v.Ficha?.PreValorHorasMesImpacto,
            _ => v => v.Contenido.FechaFormulario
        };

        // Los valores vacíos van siempre al final, sin importar la dirección.
        var ordenada = consulta.OrderBy(v => selector(v) is null);
        ordenada = descendente ? ordenada.ThenByDescending(selector) : ordenada.ThenBy(selector);
        return ordenada.ThenBy(v => v.Contenido.IdRespuestaFormulario, IdRespuesta.OrdenNatural);
    }

    /// <summary>Código de una decisión guardada; «automatizar» (anterior a la tanda 4) se lee como «simplificar».</summary>
    private static string? Cod(Camino? camino) => CaminoCodigo.Normalizar(camino?.CamCamino);

    /// <summary>Clave de orden de un texto: normalizado, o <c>null</c> si no hay valor (va siempre al final).</summary>
    private static IComparable? Clave(string? texto)
    {
        var normalizado = NormalizadorTexto.Normalizar(texto);
        return normalizado.Length == 0 ? null : normalizado;
    }
}
