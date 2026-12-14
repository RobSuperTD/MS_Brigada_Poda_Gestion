using BrigadaDePoda.Api.Domain.Entidades;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Data;

public class AppDbContext : DbContext
{
    /// <summary>
    /// Schema de PostgreSQL de la aplicación (incluida la tabla de historial de migraciones). Es propio de esta
    /// app para no chocar con otros schemas de la misma base; todo el SQL a mano de las migraciones lo califica.
    /// </summary>
    public const string Esquema = "brigada_poda_gestion";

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
    public DbSet<TipoProyecto> TipoProyecto => Set<TipoProyecto>();
    public DbSet<Proyecto> Proyecto => Set<Proyecto>();
    public DbSet<PropuestaProyecto> PropuestaProyecto => Set<PropuestaProyecto>();
    public DbSet<Seguimiento> Seguimiento => Set<Seguimiento>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema(Esquema);

        // El borrado físico está prohibido por el Gobierno de Datos: toda entidad
        // se da de baja con *_estado = false.

        // ---- Ficha de gestión (tanda 3 §3.5) ----
        // Una ficha por respuesta de Forms. Parcial: las filas heredadas de la v1 no tienen ID de Forms.
        modelBuilder.Entity<Propuesta>()
            .HasIndex(p => p.PreIdRespuestaFormulario)
            .IsUnique()
            .HasFilter("pre_id_respuesta_formulario IS NOT NULL")
            .HasDatabaseName("ux_propuesta_respuesta_formulario");

        // Se amplía el CHECK de estados: los anteriores siguen siendo válidos.
        modelBuilder.Entity<Propuesta>().ToTable(t => t.HasCheckConstraint(
            "ck_propuesta_estado_propuesta",
            "pre_estado_propuesta IN ('nueva','revisada','en_progreso','ejecutada','en_revision','en_proceso','cerrada')"));

        // Una propuesta tiene a lo sumo UN proyecto activo (las relaciones desasociadas quedan inactivas).
        modelBuilder.Entity<PropuestaProyecto>()
            .HasIndex(x => x.PprPrePropuestaId)
            .IsUnique()
            .HasFilter("ppr_estado")
            .HasDatabaseName("ux_propuesta_proyecto_unico_activo");

        // Un seguimiento es de una propuesta o de un proyecto, nunca de ambos ni de ninguno.
        modelBuilder.Entity<Seguimiento>().ToTable(t =>
        {
            t.HasCheckConstraint("ck_seguimiento_origen",
                "(seg_pre_id_propuesta IS NOT NULL) <> (seg_pry_id_proyecto IS NOT NULL)");
            t.HasCheckConstraint("ck_seguimiento_estado",
                "seg_estado_seguimiento IN ('programado','realizado','cancelado')");
        });

        // El índice único de nombre de proyecto activo (case-insensitive) es una expresión; lo crea la
        // migración con SQL, porque EF Core no modela índices de expresión.
    }
}
