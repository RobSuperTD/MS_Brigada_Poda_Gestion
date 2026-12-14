using Npgsql;

namespace BrigadaDePoda.Api.Servicios.Externos.Personas;

/// <summary>
/// Personas activas de <c>talento_transformacion_aprendizaje_organizacional.tta_tabla_colaborador</c>
/// (PostgreSQL <c>db_productivo</c>). La tabla es un <b>histórico diario</b>: se toma solo la última foto y
/// los de estado laboral <c>ACTIVO</c> (tanda 3 §3.4). Solo lectura.
/// </summary>
public sealed class PostgresPersonasActivasFuente : IPersonasActivasFuente
{
    private const string Sql = @"
SELECT clb_identificacion, clb_nombrecompleto, clb_rol, clb_area, clb_subarea, clb_correoorganizacional
FROM   talento_transformacion_aprendizaje_organizacional.tta_tabla_colaborador
WHERE  clb_fechainsercion = (SELECT MAX(clb_fechainsercion)
                             FROM talento_transformacion_aprendizaje_organizacional.tta_tabla_colaborador)
  AND  clb_estadolaboral = 'ACTIVO'";

    private readonly string _cadena;

    public PostgresPersonasActivasFuente(IConfiguration configuracion)
    {
        _cadena = configuracion.GetConnectionString("PersonasActivas")
                  ?? throw new InvalidOperationException("Falta ConnectionStrings:PersonasActivas.");
    }

    public async Task<IReadOnlyList<PersonaActivaFuente>> CargarAsync(CancellationToken cancellationToken = default)
    {
        await using var conexion = new NpgsqlConnection(_cadena);
        await conexion.OpenAsync(cancellationToken);
        await using var comando = new NpgsqlCommand(Sql, conexion);
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);

        var personas = new List<PersonaActivaFuente>();
        while (await lector.ReadAsync(cancellationToken))
        {
            personas.Add(new PersonaActivaFuente(
                lector.GetString(0),
                lector.IsDBNull(1) ? string.Empty : lector.GetString(1),
                lector.IsDBNull(2) ? null : lector.GetString(2),
                lector.IsDBNull(3) ? null : lector.GetString(3),
                lector.IsDBNull(4) ? null : lector.GetString(4),
                lector.IsDBNull(5) ? null : lector.GetString(5)));
        }

        return personas;
    }
}
