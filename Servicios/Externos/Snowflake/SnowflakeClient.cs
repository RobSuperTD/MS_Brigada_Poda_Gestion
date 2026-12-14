using Microsoft.Extensions.Options;
using global::Snowflake.Data.Client;

namespace BrigadaDePoda.Api.Servicios.Externos.Snowflake;

/// <summary>
/// Cliente de Snowflake con autenticación por llave (<c>SNOWFLAKE_JWT</c>). Abre una conexión por consulta
/// (el controlador administra el pool) y no escribe nunca.
/// </summary>
public sealed class SnowflakeClient : ISnowflakeClient
{
    private readonly OpcionesSnowflake _opciones;
    private readonly IHostEnvironment _entorno;

    public SnowflakeClient(IOptions<OpcionesSnowflake> opciones, IHostEnvironment entorno)
    {
        _opciones = opciones.Value;
        _entorno = entorno;
    }

    public async Task<IReadOnlyList<FilaSnowflake>> ConsultarAsync(string sql, CancellationToken cancellationToken = default)
    {
        await using var conexion = new SnowflakeDbConnection(ConstruirCadenaConexion());
        await conexion.OpenAsync(cancellationToken);

        await using var comando = conexion.CreateCommand();
        comando.CommandText = sql;

        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);
        var filas = new List<FilaSnowflake>();
        while (await lector.ReadAsync(cancellationToken))
        {
            var fila = new FilaSnowflake();
            for (var i = 0; i < lector.FieldCount; i++)
            {
                fila[lector.GetName(i)] = await lector.IsDBNullAsync(i, cancellationToken) ? null : lector.GetValue(i);
            }

            filas.Add(fila);
        }

        return filas;
    }

    private string ConstruirCadenaConexion()
    {
        if (string.IsNullOrWhiteSpace(_opciones.Account) || string.IsNullOrWhiteSpace(_opciones.PrivateKeyFile))
        {
            throw new InvalidOperationException("Falta configurar Snowflake:Account y Snowflake:PrivateKeyFile.");
        }

        var llave = Path.IsPathRooted(_opciones.PrivateKeyFile)
            ? _opciones.PrivateKeyFile
            : Path.Combine(_entorno.ContentRootPath, _opciones.PrivateKeyFile);

        var cadena =
            $"account={_opciones.Account};user={_opciones.User};authenticator=SNOWFLAKE_JWT;" +
            $"private_key_file={llave};role={_opciones.Role};warehouse={_opciones.Warehouse};" +
            $"db={_opciones.Database};schema={_opciones.Schema};";

        if (!string.IsNullOrEmpty(_opciones.PrivateKeyPassphrase))
        {
            cadena += $"private_key_pwd={_opciones.PrivateKeyPassphrase};";
        }

        return cadena;
    }
}
