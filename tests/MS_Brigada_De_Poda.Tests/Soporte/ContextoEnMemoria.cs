using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using Microsoft.EntityFrameworkCore;

namespace MS_Brigada_De_Poda.Tests.Soporte;

/// <summary>
/// Contexto de pruebas en memoria. Usa el proveedor In-Memory de EF Core: es rapido y no
/// necesita PostgreSQL, por lo que el suite corre en cualquier agente de CI.
/// </summary>
public class ContextoEnMemoria : IDisposable
{
    public ContextoEnMemoria(string? nombre = null)
    {
        var opciones = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(nombre ?? Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;

        Db = new AppDbContext(opciones);
        Db.Database.EnsureCreated();
    }

    public AppDbContext Db { get; }

    /// <summary>Reloj fijo: las pruebas de olas dependen de la fecha actual.</summary>
    public TimeProvider Reloj { get; } = RelojFijo.Crear();

    public void Dispose() => Db.Dispose();

    /// <summary>Agrega una ola con el estado y la ventana indicados.</summary>
    public Ola AgregarOla(string nombre, DateOnly inicio, DateOnly fin, string estado = EstadoOla.Activa, params OlaPoblacion[] poblaciones)
    {
        var ola = new Ola
        {
            OlaOla = nombre,
            OlaFechaInicio = inicio,
            OlaFechaFin = fin,
            OlaEstadoOla = estado,
            OlaUsuarioCreacion = "test",
            OlaFechaCreacion = DateTime.UtcNow
        };

        foreach (var poblacion in poblaciones)
        {
            poblacion.OlaOlaIdOla = ola.OlaIdOla;
            ola.OlaPoblaciones.Add(poblacion);
        }

        Db.Ola.Add(ola);
        Db.SaveChanges();

        return ola;
    }

    /// <summary>Agrega un filtro de población foco a una ola ya persistida.</summary>
    public OlaPoblacion AgregarPoblacion(long idOla, string tipo, string valor)
    {
        var poblacion = new OlaPoblacion
        {
            OlaOlaIdOla = idOla,
            OlaTipoFiltro = tipo,
            OlaValorFiltro = valor,
            OlaUsuarioCreacion = "test",
            OlaFechaCreacion = DateTime.UtcNow
        };

        Db.OlaPoblacion.Add(poblacion);
        Db.SaveChanges();

        return poblacion;
    }
}

/// <summary>Reloj con fecha fija para que las pruebas no dependan del dia en que corren.</summary>
public class RelojFijo : TimeProvider
{
    private DateTimeOffset _ahora;

    private RelojFijo(DateTimeOffset ahora) => _ahora = ahora;

    public static RelojFijo Crear(DateOnly? hoy = null)
        => new(new DateTimeOffset((hoy ?? new DateOnly(2026, 12, 3)).ToDateTime(new TimeOnly(12, 0, 0)), TimeSpan.Zero));

    public override DateTimeOffset GetUtcNow() => _ahora;

    public void Avanzar(int dias) => _ahora = _ahora.AddDays(dias);
}
