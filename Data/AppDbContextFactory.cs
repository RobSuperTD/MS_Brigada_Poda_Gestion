using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BrigadaDePoda.Api.Data;

/// <summary>
/// Fábrica de contexto para design-time (migraciones). Evita depender de la ejecución completa
/// de Program.cs al crear migraciones con `dotnet ef`.
/// </summary>
public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? "Host=localhost;Port=5432;Database=brigada_de_poda;Username=postgres;Password=postgres";

        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
        optionsBuilder.UseNpgsql(
            connectionString,
            npgsql => npgsql.MigrationsHistoryTable(HistorialMigracionBpg.Tabla, AppDbContext.Esquema));
        optionsBuilder.ReplaceService<Microsoft.EntityFrameworkCore.Migrations.IHistoryRepository, HistorialMigracionBpg>();

        return new AppDbContext(optionsBuilder.Options);
    }
}
