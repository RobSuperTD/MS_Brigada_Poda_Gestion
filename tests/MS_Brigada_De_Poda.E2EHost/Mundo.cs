using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Data.Seeds;
using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.E2EHost;

/// <summary>
/// Elenco sintético de las pruebas de interfaz (ninguna persona real). Los mismos documentos los usan las pruebas de
/// Playwright (<c>e2e/apoyo.ts</c>) y <c>docs/casos_de_prueba_e2e.md</c>.
/// </summary>
public static class Elenco
{
    public const string Brigada1 = "7000001";
    public const string Brigada2 = "7000002";
    public const string Brigada3 = "7000003";
    public const string Lider1 = "8000001";
    public const string Lider2 = "8000002";   // sin correo organizacional
    public const string Lider3 = "8000003";
    public const string Autor1 = "9000001";
    public const string Autor2 = "9000002";
    public const string Autor3 = "9000003";
    public const string AutorSinJefe = "9000004";
    public const string Colaborador = "9000099";

    public static readonly (string Documento, string Nombre, string? Cargo, string? Area, string? Correo)[] Personas =
    {
        (Brigada1, "Brigada Uno", "ANALISTA", "PLANEACION", "brigada1@ejemplo.invalid"),
        (Brigada2, "Brigada Dos", "ANALISTA", "PLANEACION", "brigada2@ejemplo.invalid"),
        (Brigada3, "Brigada Tres", "JEFE", "PLANEACION", "brigada3@ejemplo.invalid"),
        (Lider1, "Lider Uno", "JEFE DE PRODUCCION", "PRODUCCION", "lider1@ejemplo.invalid"),
        (Lider2, "Lider Dos", "COORDINADOR", "MERCADEO", null),
        (Lider3, "Lider Tres", "SUPERVISOR", "LOGISTICA", "lider3@ejemplo.invalid"),
        (Autor1, "Autora Reservada Uno", "OPERARIO", "PRODUCCION", "autor1@ejemplo.invalid"),
        (Autor2, "Autor Reservado Dos", "OPERARIO", "PRODUCCION", "autor2@ejemplo.invalid"),
        (Autor3, "Autor Reservado Tres", "ANALISTA", "MERCADEO", "autor3@ejemplo.invalid"),
        (AutorSinJefe, "Autor Sin Jefe", "ANALISTA", "MERCADEO", null)
    };
}

public sealed class SlackMundo : ISlackNotifier
{
    private readonly object _candado = new();
    private readonly List<(string Correo, string Texto)> _mensajes = new();

    public HashSet<string> Fallan { get; } = new(StringComparer.OrdinalIgnoreCase);
    public bool EsReal => true;

    public List<(string Correo, string Texto)> Mensajes { get { lock (_candado) { return _mensajes.ToList(); } } }

    public void Limpiar() { lock (_candado) { _mensajes.Clear(); Fallan.Clear(); } }

    public Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default)
    {
        lock (_candado) { _mensajes.Add((correo, mensaje)); }
        return Task.FromResult(Fallan.Contains(correo) ? new ResultadoEnvioSlack(false, "HTTP_500") : new ResultadoEnvioSlack(true));
    }
}

public sealed class RespuestasMundo : IRespuestaFormularioRepository
{
    private readonly object _candado = new();
    private Dictionary<long, RespuestaFormulario> _datos = new();

    public bool Caida { get; set; }
    public bool Desactualizada { get; set; }
    public int Refrescos { get; private set; }

    public void Reemplazar(IEnumerable<RespuestaFormulario> respuestas)
    {
        lock (_candado) { _datos = respuestas.ToDictionary(r => r.Id); }
    }

    public Task<InstantaneaRespuestas> ObtenerTodasAsync(CancellationToken cancellationToken = default)
    {
        Revisar();
        lock (_candado) { return Task.FromResult(new InstantaneaRespuestas(_datos.Values.ToList(), DateTime.UtcNow, Desactualizada)); }
    }

    public Task<RespuestaFormulario?> ObtenerPorIdAsync(long id, CancellationToken cancellationToken = default)
    {
        Revisar();
        lock (_candado) { return Task.FromResult(_datos.GetValueOrDefault(id)); }
    }

    public void Invalidar() => Refrescos++;

    private void Revisar()
    {
        if (Caida)
        {
            throw new ErrorNegocioException("FUENTE_NO_DISPONIBLE", "No se pudo leer el formulario.", 503);
        }
    }
}

public sealed class PersonasMundo : IPersonasActivasFuente
{
    public List<PersonaActivaFuente> Personas { get; } = new();

    public Task<IReadOnlyList<PersonaActivaFuente>> CargarAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<PersonaActivaFuente>>(Personas.ToList());
}

public sealed class OrganizacionMundo : IOrganizacionService
{
    public Dictionary<string, string> Jefes { get; } = new();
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

    public Task<IReadOnlyList<AreaOrganizacional>> ObtenerAreasAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<AreaOrganizacional>>(Array.Empty<AreaOrganizacional>());
}

public sealed class MiembrosMundo : IMiembrosBrigadaService
{
    public List<MiembroBrigada> Miembros { get; } = new();

    public Task<IReadOnlyList<MiembroBrigada>> ObtenerAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<MiembroBrigada>>(Miembros.ToList());
}

/// <summary>
/// El «mundo» de la prueba: todas las fuentes externas controladas desde afuera (<c>/__e2e/...</c>). <see cref="Reiniciar"/> lo deja en el
/// estado inicial: base vacía con los catálogos reales, el elenco completo y ninguna respuesta del formulario.
/// </summary>
public sealed class Mundo
{
    public RespuestasMundo Respuestas { get; } = new();
    public PersonasMundo Personas { get; } = new();
    public OrganizacionMundo Organizacion { get; } = new();
    public MiembrosMundo Miembros { get; } = new();
    public SlackMundo Slack { get; } = new();

    private readonly SemaphoreSlim _reinicio = new(1, 1);

    /// <summary>Es <c>true</c> cuando terminó el reinicio inicial: hasta entonces <c>/__e2e/salud</c> responde 503.</summary>
    public volatile bool Listo;

    public async Task ReiniciarAsync(IServiceProvider servicios)
    {
        // Un solo reinicio a la vez: dos semillas simultáneas sobre la misma base duplicarían los catálogos.
        await _reinicio.WaitAsync();
        try
        {
            await ReiniciarSinBloqueoAsync(servicios);
        }
        finally
        {
            _reinicio.Release();
        }
    }

    private async Task ReiniciarSinBloqueoAsync(IServiceProvider servicios)
    {
        Respuestas.Reemplazar(Array.Empty<RespuestaFormulario>());
        Respuestas.Caida = false;
        Respuestas.Desactualizada = false;

        Personas.Personas.Clear();
        foreach (var (documento, nombre, cargo, area, correo) in Elenco.Personas)
        {
            Personas.Personas.Add(new PersonaActivaFuente(documento, nombre, cargo, area, area, correo));
        }

        Organizacion.Falla = false;
        Organizacion.Jefes.Clear();
        Organizacion.Jefes[Elenco.Autor1] = Elenco.Lider1;
        Organizacion.Jefes[Elenco.Autor2] = Elenco.Lider1;
        Organizacion.Jefes[Elenco.Autor3] = Elenco.Lider2;

        Miembros.Miembros.Clear();
        Miembros.Miembros.Add(new MiembroBrigada(Elenco.Brigada1, "Brigada Uno", "ANALISTA", "PLANEACION", null));
        Miembros.Miembros.Add(new MiembroBrigada(Elenco.Brigada2, "Brigada Dos", "ANALISTA", "PLANEACION", null));
        Miembros.Miembros.Add(new MiembroBrigada(Elenco.Brigada3, "Brigada Tres", "JEFE", "PLANEACION", null));

        Slack.Limpiar();

        // Los cachés de personas y de miembros viven en servicios singleton: se reinician con el servicio.
        using var scope = servicios.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
        await SeedDatos.AplicarAsync(db, incluirDemo: false);
    }
}
