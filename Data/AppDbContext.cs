using BrigadaDePoda.Api.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Nivel> Nivel => Set<Nivel>();
    public DbSet<Proceso> Proceso => Set<Proceso>();
    public DbSet<Herramienta> Herramienta => Set<Herramienta>();
    public DbSet<Camino> Camino => Set<Camino>();
    public DbSet<Categoria> Categoria => Set<Categoria>();
    public DbSet<TipoCategoria> TipoCategoria => Set<TipoCategoria>();
    public DbSet<TipoEvento> TipoEvento => Set<TipoEvento>();
    public DbSet<EstadoSolicitudAprobacion> EstadoSolicitudAprobacion => Set<EstadoSolicitudAprobacion>();
    public DbSet<TipoSituacion> TipoSituacion => Set<TipoSituacion>();
    public DbSet<Frecuencia> Frecuencia => Set<Frecuencia>();
    public DbSet<Control> Control => Set<Control>();
    public DbSet<Afectacion> Afectacion => Set<Afectacion>();
    public DbSet<Criticidad> Criticidad => Set<Criticidad>();
    public DbSet<GrupoDuplicado> GrupoDuplicado => Set<GrupoDuplicado>();
    public DbSet<Propuesta> Propuesta => Set<Propuesta>();
    public DbSet<PropuestaHerramienta> PropuestaHerramienta => Set<PropuestaHerramienta>();
    public DbSet<PropuestaAfectacion> PropuestaAfectacion => Set<PropuestaAfectacion>();
    public DbSet<PropuestaCategoria> PropuestaCategoria => Set<PropuestaCategoria>();
    public DbSet<EventoPropuesta> EventoPropuesta => Set<EventoPropuesta>();
    public DbSet<SolicitudAprobacion> SolicitudAprobacion => Set<SolicitudAprobacion>();
    public DbSet<DecisionJefe> DecisionJefe => Set<DecisionJefe>();
    public DbSet<Ola> Ola => Set<Ola>();
    public DbSet<OlaPoblacion> OlaPoblacion => Set<OlaPoblacion>();
    public DbSet<Parametro> Parametro => Set<Parametro>();
    public DbSet<Regla> Regla => Set<Regla>();
    public DbSet<Rol> Rol => Set<Rol>();
    public DbSet<PersonaRol> PersonaRol => Set<PersonaRol>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // El borrado físico está prohibido por el Gobierno de Datos: toda entidad
        // se da de baja con *_estado = false.
    }
}
