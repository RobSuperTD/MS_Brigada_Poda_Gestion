using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Migrations.Internal;

namespace BrigadaDePoda.Api.Data;

/// <summary>
/// Tabla de historial de migraciones con la nomenclatura del Gobierno de Datos: <c>bpg_migracion</c> con columnas
/// <c>mig_id_migracion</c> y <c>mig_version_producto</c> (EF Core usa por defecto <c>"__EFMigrationsHistory"</c> con
/// <c>"MigrationId"</c> y <c>"ProductVersion"</c>, que obligan a usar comillas).
/// </summary>
#pragma warning disable EF1001 // el repositorio de historial de Npgsql es de uso interno; es el punto de extensión que documenta EF Core.
public sealed class HistorialMigracionBpg : NpgsqlHistoryRepository
{
    public const string Tabla = "bpg_migracion";

    public HistorialMigracionBpg(HistoryRepositoryDependencies dependencies)
        : base(dependencies)
    {
    }

    protected override void ConfigureTable(EntityTypeBuilder<HistoryRow> history)
    {
        base.ConfigureTable(history);
        history.HasKey(h => h.MigrationId).HasName("pk_bpg_migracion");
        history.Property(h => h.MigrationId).HasColumnName("mig_id_migracion");
        history.Property(h => h.ProductVersion).HasColumnName("mig_version_producto");
    }
}
#pragma warning restore EF1001
