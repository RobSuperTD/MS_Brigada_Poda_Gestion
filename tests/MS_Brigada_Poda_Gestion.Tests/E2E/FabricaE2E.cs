using BrigadaDePoda.Api.Domain.Formulario;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Personas;
using BrigadaDePoda.Api.Servicios.Externos.Slack;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using MS_Brigada_Poda_Gestion.Tests.Integracion;
using MS_Brigada_Poda_Gestion.Tests.Servicios;
using MS_Brigada_Poda_Gestion.Tests.Soporte;

namespace MS_Brigada_Poda_Gestion.Tests.E2E;

/// <summary>
/// Elenco sintético de los casos e2e (ninguna persona real). Los mismos roles se describen en
/// <c>docs/casos_de_prueba_e2e.md</c>.
/// </summary>
public static class Elenco
{
    // Miembros de la brigada (rol «Miembro de brigada»: permisos 923 y 924).
    public const string Brigada1 = "7000001";
    public const string Brigada2 = "7000002";
    public const string Brigada3 = "7000003";

    // Líderes: colaboradores comunes (permiso 924) que son jefes de algunos autores.
    public const string Lider1 = "8000001";
    public const string Lider2 = "8000002";   // sin correo organizacional: no recibe avisos de Slack
    public const string Lider3 = "8000003";   // líder sin autores a cargo (sirve de líder asignado a mano)

    // Autores del formulario: no entran a la aplicación.
    public const string Autor1 = "9000001";   // su jefe es Lider1
    public const string Autor2 = "9000002";   // su jefe es Lider1
    public const string Autor3 = "9000003";   // su jefe es Lider2
    public const string AutorSinJefe = "9000004";

    // Un colaborador que no es brigada ni líder de nada.
    public const string Colaborador = "9000099";

    /// <summary>Nombre del autor 1: nunca debe aparecer en lo que ve el líder ni en los eventos.</summary>
    public const string NombreAutor1 = "Autora Reservada Uno";
}

/// <summary>
/// Fuente de respuestas de la prueba con modos de falla: <see cref="Caida"/> (Snowflake no responde y no hay caché:
/// <c>503 FUENTE_NO_DISPONIBLE</c>) y <see cref="Desactualizada"/> (se sirve el último corte, marcado como desactualizado).
/// </summary>
public sealed class RespuestasControladas : IRespuestaFormularioRepository
{
    private readonly RespuestasFalsas _datos;

    public RespuestasControladas(RespuestasFalsas datos)
    {
        _datos = datos;
    }

    public bool Caida { get; set; }

    public bool Desactualizada { get; set; }

    public Task<InstantaneaRespuestas> ObtenerTodasAsync(CancellationToken cancellationToken = default)
    {
        Revisar();
        return Task.FromResult(new InstantaneaRespuestas(_datos.Respuestas.Values.ToList(), DateTime.UtcNow, Desactualizada));
    }

    public Task<RespuestaFormulario?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default)
    {
        Revisar();
        return Task.FromResult(_datos.Respuestas.GetValueOrDefault(id));
    }

    public void Invalidar() => RefrescosPedidos++;

    public int RefrescosPedidos { get; private set; }

    private void Revisar()
    {
        if (Caida)
        {
            throw new ErrorNegocioException("FUENTE_NO_DISPONIBLE", "No se pudo leer el formulario.", 503);
        }
    }
}

/// <summary>Slack capturado: guarda cada DM (correo y texto) y puede fallar para correos concretos.</summary>
public sealed class SlackCaptura : ISlackNotifier
{
    private readonly object _candado = new();
    private readonly List<(string Correo, string Texto)> _mensajes = new();

    public HashSet<string> CorreosQueFallan { get; } = new(StringComparer.OrdinalIgnoreCase);

    public bool EsReal => true;

    public IReadOnlyList<(string Correo, string Texto)> Mensajes
    {
        get { lock (_candado) { return _mensajes.ToList(); } }
    }

    public void Limpiar()
    {
        lock (_candado) { _mensajes.Clear(); }
    }

    public Task<ResultadoEnvioSlack> EnviarDmAsync(string correo, string mensaje, CancellationToken cancellationToken = default)
    {
        lock (_candado)
        {
            _mensajes.Add((correo, mensaje));
        }

        return Task.FromResult(CorreosQueFallan.Contains(correo)
            ? new ResultadoEnvioSlack(false, "HTTP_500")
            : new ResultadoEnvioSlack(true));
    }
}

/// <summary>
/// Aplicación completa en memoria para las pruebas e2e: modo nuevo (funcionalidades heredadas apagadas), autenticación
/// simulada con el <see cref="Elenco"/>, y todas las fuentes externas controladas por la prueba (respuestas del
/// formulario, personas con correo, jerarquía, miembros de la brigada y Slack).
/// </summary>
public sealed class FabricaE2E : ApiFactory
{
    internal PersonasFuenteFalsa Personas { get; } = new();
    public RespuestasFalsas Respuestas { get; } = new();
    public RespuestasControladas Fuente { get; }
    public OrganizacionFalsa Organizacion { get; } = new();
    public MiembrosFalsos Miembros { get; } = new();
    public SlackCaptura Slack { get; } = new();

    protected override bool FuncionalidadesHabilitadas => false;

    public FabricaE2E()
    {
        Fuente = new RespuestasControladas(Respuestas);
        Organizacion.Jefes[Elenco.Autor1] = Elenco.Lider1;
        Organizacion.Jefes[Elenco.Autor2] = Elenco.Lider1;
        Organizacion.Jefes[Elenco.Autor3] = Elenco.Lider2;
        // Lider3 figura en la estructura (con subordinados que no son autores): sirve de líder asignado a mano.
        Organizacion.LideresAdicionales.Add(Elenco.Lider3);

        Miembros.Miembros.Add(new MiembroBrigada(Elenco.Brigada1, "Brigada Uno", "ANALISTA", "PLANEACION", null));
        Miembros.Miembros.Add(new MiembroBrigada(Elenco.Brigada2, "Brigada Dos", "ANALISTA", "PLANEACION", null));
        Miembros.Miembros.Add(new MiembroBrigada(Elenco.Brigada3, "Brigada Tres", "JEFE", "PLANEACION", null));

        Personas.Personas.AddRange(new[]
        {
            new PersonaActivaFuente(Elenco.Brigada1, "Brigada Uno", "ANALISTA", "PLANEACION", "PLANEACION SUPER", "brigada1@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.Brigada2, "Brigada Dos", "ANALISTA", "PLANEACION", "PLANEACION SUPER", "brigada2@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.Brigada3, "Brigada Tres", "JEFE", "PLANEACION", "PLANEACION SUPER", "brigada3@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.Lider1, "Lider Uno", "JEFE DE PRODUCCION", "PRODUCCION", "PRODUCCION SUPER", "lider1@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.Lider2, "Lider Dos", "COORDINADOR", "MERCADEO", "CONFITERIA", null),
            new PersonaActivaFuente(Elenco.Lider3, "Lider Tres", "SUPERVISOR", "LOGISTICA", "DESPACHOS", "lider3@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.Autor1, Elenco.NombreAutor1, "OPERARIO", "PRODUCCION", "PRODUCCION SUPER", "autor1@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.Autor2, "Autor Reservado Dos", "OPERARIO", "PRODUCCION", "PRODUCCION SUPER", "autor2@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.Autor3, "Autor Reservado Tres", "ANALISTA", "MERCADEO", "CONFITERIA", "autor3@ejemplo.invalid"),
            new PersonaActivaFuente(Elenco.AutorSinJefe, "Autor Sin Jefe", "ANALISTA", "MERCADEO", "CONFITERIA", null)
        });
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        var usuarios = new (string Documento, string Nombre, string Rol, bool Brigada)[]
        {
            (Elenco.Brigada1, "Brigada Uno", "COMITE", true),
            (Elenco.Brigada2, "Brigada Dos", "COMITE", true),
            (Elenco.Brigada3, "Brigada Tres", "COMITE", true),
            (Elenco.Lider1, "Lider Uno", "COLABORADOR", false),
            (Elenco.Lider2, "Lider Dos", "COLABORADOR", false),
            (Elenco.Lider3, "Lider Tres", "COLABORADOR", false),
            (Elenco.Colaborador, "Colaborador Comun", "COLABORADOR", false)
        };

        var configuracion = new Dictionary<string, string?>();
        for (var i = 0; i < usuarios.Length; i++)
        {
            var (documento, nombre, rol, brigada) = usuarios[i];
            var clave = $"Auth:Fake:Usuarios:{4 + i}";
            configuracion[$"{clave}:Documento"] = documento;
            configuracion[$"{clave}:Nombre"] = nombre;
            configuracion[$"{clave}:Rol"] = rol;
            configuracion[$"{clave}:EsMiembroComite"] = brigada.ToString().ToLowerInvariant();
        }

        builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(configuracion));

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IRespuestaFormularioRepository>();
            services.AddSingleton<IRespuestaFormularioRepository>(Fuente);

            services.RemoveAll<IPersonasActivasFuente>();
            services.AddSingleton<IPersonasActivasFuente>(Personas);

            services.RemoveAll<IOrganizacionService>();
            services.AddSingleton<IOrganizacionService>(Organizacion);

            services.RemoveAll<IMiembrosBrigadaService>();
            services.AddSingleton<IMiembrosBrigadaService>(Miembros);

            services.RemoveAll<ISlackNotifier>();
            services.AddSingleton<ISlackNotifier>(Slack);
        });
    }
}
