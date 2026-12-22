using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using BrigadaDePoda.Api.Servicios.Gestion;
using MS_Brigada_Poda_Gestion.Tests.Servicios;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace MS_Brigada_Poda_Gestion.Tests.Soporte;

public sealed class UsuarioFalso : ICurrentUser
{
    public string Documento { get; set; } = "700001";
    public string Nombre { get; set; } = "Miembro Uno";
    public string? Rol { get; set; }
    public bool EsAutenticado => true;
    public IReadOnlyCollection<string> Permisos { get; set; } = Array.Empty<string>();
}

public sealed class OrganizacionFalsa : IOrganizacionService
{
    public Dictionary<string, string> Jefes { get; } = new();

    /// <summary>Líderes que figuran en la estructura con subordinados ajenos al escenario (no son jefe de ningún autor).</summary>
    public HashSet<string> LideresAdicionales { get; } = new();

    public bool Falla { get; set; }

    public Task<bool> EsJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
        => Task.FromResult(Jefes.ContainsValue(documento));

    public Task<string?> ResolverJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
    {
        if (Falla)
        {
            throw new InvalidOperationException("estructura caída");
        }

        return Task.FromResult(Jefes.GetValueOrDefault(documento));
    }

    public Task<IReadOnlyList<string>> ObtenerDocumentosColaboradoresAsync(string documentoJefe, CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>(Jefes.Where(p => p.Value == documentoJefe).Select(p => p.Key).ToList());

    public Task<IReadOnlyList<VinculoOrganizacional>> ObtenerEstructuraAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<VinculoOrganizacional>>(Array.Empty<VinculoOrganizacional>());

    public Task<IReadOnlyList<string>> ObtenerDocumentosLideresAsync(CancellationToken cancellationToken = default)
    {
        if (Falla)
        {
            throw new InvalidOperationException("estructura caída");
        }

        return Task.FromResult<IReadOnlyList<string>>(Jefes.Values.Concat(LideresAdicionales).Distinct().ToList());
    }

    public Task<IReadOnlyList<AreaOrganizacional>> ObtenerAreasAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AreaOrganizacional>>(Array.Empty<AreaOrganizacional>());
}

/// <summary>Funcionalidades de la prueba: todo apagado salvo lo que la prueba encienda.</summary>
public sealed class FuncionalidadesFalsas : BrigadaDePoda.Api.Funcionalidades.IFuncionalidades
{
    public bool SeguimientosProyecto { get; set; }

    public bool EstaHabilitada(string nombre) => nombre == BrigadaDePoda.Api.Funcionalidades.Funcionalidad.SeguimientosProyecto && SeguimientosProyecto;

    public IReadOnlyDictionary<string, bool> Todas()
        => BrigadaDePoda.Api.Funcionalidades.Funcionalidad.Todas.ToDictionary(n => n, EstaHabilitada);

    public void Exigir(string nombre)
    {
        if (!EstaHabilitada(nombre))
        {
            throw new ErrorNegocioException("FUNCIONALIDAD_DESHABILITADA", $"La funcionalidad «{nombre}» está deshabilitada.", 404);
        }
    }
}

public sealed class MiembrosFalsos : IMiembrosBrigadaService
{
    public List<MiembroBrigada> Miembros { get; } = new();

    public Task<IReadOnlyList<MiembroBrigada>> ObtenerAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MiembroBrigada>>(Miembros.ToList());
}

public sealed class NotificadorCaptura : INotificadorPropuestas
{
    public List<AvisoPropuesta> Avisos { get; } = new();

    public Task NotificarAsync(IReadOnlyList<AvisoPropuesta> avisos, CancellationToken cancellationToken = default)
    {
        Avisos.AddRange(avisos);
        return Task.CompletedTask;
    }
}

public sealed class RespuestasFalsas : IRespuestaFormularioRepository
{
    public Dictionary<string, RespuestaFormulario> Respuestas { get; } = new();

    public Task<InstantaneaRespuestas> ObtenerTodasAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new InstantaneaRespuestas(Respuestas.Values.ToList(), DateTime.UtcNow, false));

    public Task<RespuestaFormulario?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default)
        => Task.FromResult(Respuestas.GetValueOrDefault(id));

    public void Invalidar()
    {
    }
}

public sealed class CatalogosVacios : ICatalogosFormularioProvider
{
    public Task<CatalogosFormulario> ObtenerAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(CatalogosFormulario.Vacio);
}

/// <summary>
/// Arnés del flujo de gestión: base en memoria, fuentes externas falsas y un notificador que captura los
/// avisos. Escenario por defecto: líder <c>800001</c> (jefe del autor <c>900001</c>), miembros de la brigada
/// <c>700001</c> y <c>700002</c>, y una respuesta <c>1</c> cuyo autor sugirió <c>eliminar</c>.
/// </summary>
public sealed class GestionHarness : IDisposable
{
    private readonly ContextoEnMemoria _ctx = new();

    public GestionHarness()
    {
        Organizacion.Jefes["900001"] = "800001";
        Organizacion.Jefes["900002"] = "800001";
        Organizacion.LideresAdicionales.Add("800002");

        Miembros.Miembros.Add(new MiembroBrigada("700001", "Miembro Uno", "ANALISTA", "AREA A", null));
        Miembros.Miembros.Add(new MiembroBrigada("700002", "Miembro Dos", "JEFE", "AREA B", null));

        FuentePersonas.Personas.AddRange(new[]
        {
            new PersonaActivaFuente("800001", "Líder Uno", "JEFE DE PRODUCCION", "PRODUCCION", "PRODUCCION SUPER", "lider1@ejemplo.invalid"),
            new PersonaActivaFuente("800002", "Líder Dos", "COORDINADOR", "MERCADEO", "CONFITERIA", null),
            new PersonaActivaFuente("700001", "Miembro Uno", "ANALISTA", "AREA A", "x", "uno@ejemplo.invalid"),
            new PersonaActivaFuente("700002", "Miembro Dos", "JEFE", "AREA B", "x", "dos@ejemplo.invalid")
        });
        Personas = new PersonaActivaService(
            FuentePersonas, Options.Create(new OpcionesPersonas()), Reloj, NullLogger<PersonaActivaService>.Instance);

        Agregar(Respuesta(1));
        Servicio = CrearServicio();
    }

    internal PersonasFuenteFalsa FuentePersonas { get; } = new();
    public AppDbContext Db => _ctx.Db;
    public RelojManual Reloj { get; } = new();
    public UsuarioFalso Usuario { get; } = new();
    public OrganizacionFalsa Organizacion { get; } = new();
    public MiembrosFalsos Miembros { get; } = new();
    public NotificadorCaptura Notificador { get; } = new();
    public RespuestasFalsas Respuestas { get; } = new();
    public PersonaActivaService Personas { get; }
    public LideresService Lideres => new(Organizacion, Personas, NullLogger<LideresService>.Instance);
    public GestionPropuestaService Servicio { get; private set; }

    public static RespuestaFormulario Respuesta(long id, string autor = "900001", string camino = "Eliminar", string? actividad = null)
        => Respuesta(id.ToString(), autor, camino, actividad);

    /// <summary>Respuesta con ID de texto: «13» del formulario o «EI-114» del histórico.</summary>
    public static RespuestaFormulario Respuesta(string id, string autor = "900001", string camino = "Eliminar", string? actividad = null) => new()
    {
        Id = id,
        FechaFinalizacion = new DateTime(2026, 11, 20, 9, 30, 0),
        Colaborador = "Persona Sintética",
        IdColaborador = autor,
        Actividad = actividad ?? $"Actividad {id}",
        Frecuencia = "Cada mes",
        VecesMes = 2,
        MinutosVez = 60,
        Personas = 2,
        CaminoSugerido = camino
    };

    public void Agregar(RespuestaFormulario respuesta) => Respuestas.Respuestas[respuesta.Id] = respuesta;

    /// <summary>Servicio nuevo sobre la misma base (equivale a una solicitud HTTP distinta).</summary>
    public GestionPropuestaService CrearServicio(INotificadorPropuestas? notificador = null)
    {
        var eventos = new RegistradorEventos(Db, Usuario, Reloj);
        var resolutor = new ResolutorLider(Organizacion, Personas, NullLogger<ResolutorLider>.Instance);
        return new GestionPropuestaService(
            Db,
            Respuestas,
            new MapeadorFormulario(new CalculadoraHoras(new Dictionary<string, decimal>())),
            new CatalogosVacios(),
            resolutor,
            Lideres,
            Miembros,
            eventos,
            notificador ?? Notificador,
            Usuario,
            Reloj,
            Options.Create(new OpcionesSeguimiento()));
    }

    public NotificadorPropuestas CrearNotificadorReal(ISlackNotifier slack, string urlApp = "https://app.ejemplo.invalid/Brigada/")
        => new(Db, Personas, slack, new RegistradorEventos(Db, Usuario, Reloj),
            Options.Create(new OpcionesSlack { UrlApp = urlApp }), NullLogger<NotificadorPropuestas>.Instance);

    public ProyectoService CrearProyectos() => new(Db, Lideres, Usuario, Reloj);

    public AsociacionProyectosService CrearAsociacion(GestionPropuestaService? gestion = null)
        => new(Db, gestion ?? CrearServicio(), Personas, new RegistradorEventos(Db, Usuario, Reloj), Usuario);

    /// <param name="proyectos">Enciende el flag <c>SeguimientosProyecto</c> (apagado por defecto desde la tanda 4).</param>
    public SeguimientoService CrearSeguimientos(bool proyectos = false)
        => new(Db, CrearServicio(), Miembros, Personas, new RegistradorEventos(Db, Usuario, Reloj), Usuario,
            new FuncionalidadesFalsas { SeguimientosProyecto = proyectos });

    /// <summary>Los dos tipos semilla (organizacional y brigada), como los deja la migración.</summary>
    public async Task SembrarTiposAsync()
    {
        Db.TipoProyecto.AddRange(
            new BrigadaDePoda.Api.Domain.Entidades.TipoProyecto
            {
                TipTipoProyecto = "organizacional", TipLabel = "Organizacional", TipSemilla = true, TipUsuarioCreacion = "migracion"
            },
            new BrigadaDePoda.Api.Domain.Entidades.TipoProyecto
            {
                TipTipoProyecto = "brigada", TipLabel = "Brigada", TipSemilla = true, TipUsuarioCreacion = "migracion"
            });
        await Db.SaveChangesAsync();
    }

    public ConsultaPropuestasService CrearConsulta()
        => new(
            Db,
            Respuestas,
            new MapeadorFormulario(new CalculadoraHoras(new Dictionary<string, decimal>())),
            new CatalogosVacios(),
            new ResolutorLider(Organizacion, Personas, NullLogger<ResolutorLider>.Instance),
            Usuario,
            Reloj,
            Options.Create(new OpcionesSeguimiento()),
            Options.Create(new BrigadaDePoda.Api.Servicios.Externos.Formulario.OpcionesPropuestas()));

    public void ComoUsuario(string documento, string nombre = "Usuario")
    {
        Usuario.Documento = documento;
        Usuario.Nombre = nombre;
    }

    public void Dispose() => _ctx.Dispose();
}
