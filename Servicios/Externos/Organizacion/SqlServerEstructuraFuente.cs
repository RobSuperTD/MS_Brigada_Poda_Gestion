using Microsoft.Data.SqlClient;

namespace BrigadaDePoda.Api.Servicios.Externos.Organizacion;

/// <summary>
/// Estructura de jefes: <c>DB_TalentoHumano.UsrTalentoHumanoWebApp.VW_ESTRUCTURA_FILTRADA</c> (SQL Server).
/// Una fila por colaborador con su jefe vigente más cercano. Solo lectura (tanda 3 §3.4).
/// </summary>
public sealed class SqlServerEstructuraFuente : IEstructuraFuente
{
    private const string Sql = @"
SELECT ESO_DOCUMENTOCOLABORADOR, ESO_DOCUMENTOLIDER
FROM   DB_TalentoHumano.UsrTalentoHumanoWebApp.VW_ESTRUCTURA_FILTRADA
WHERE  ESO_DOCUMENTOCOLABORADOR IS NOT NULL AND ESO_DOCUMENTOLIDER IS NOT NULL";

    private readonly string _cadena;

    public SqlServerEstructuraFuente(IConfiguration configuracion)
    {
        _cadena = configuracion.GetConnectionString("SqlServer")
                  ?? throw new InvalidOperationException("Falta ConnectionStrings:SqlServer.");
    }

    public async Task<IReadOnlyList<VinculoEstructura>> CargarAsync(CancellationToken cancellationToken = default)
    {
        await using var conexion = new SqlConnection(_cadena);
        await conexion.OpenAsync(cancellationToken);
        await using var comando = new SqlCommand(Sql, conexion);
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);

        var vinculos = new List<VinculoEstructura>();
        while (await lector.ReadAsync(cancellationToken))
        {
            vinculos.Add(new VinculoEstructura(lector.GetString(0).Trim(), lector.GetString(1).Trim()));
        }

        return vinculos;
    }
}
