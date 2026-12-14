using Microsoft.Data.SqlClient;

namespace BrigadaDePoda.Api.Servicios.Externos.Brigada;

/// <summary>
/// Miembros de la brigada en SQL Server: asignaciones activas del rol «Miembro de brigada» de la
/// aplicación en <c>DB_GestionRoles.dbo.GRO_APP_USUARIO_ROL</c>, con nombre y área de
/// <c>VW_ColaboradoresResumen</c>. El <c>JOIN</c> excluye a quien ya no está activo (tanda 3 §3.8).
/// </summary>
public sealed class SqlServerMiembrosBrigadaFuente : IMiembrosBrigadaFuente
{
    public const int IdAplicacionPorDefecto = 58;
    public const int IdRolMiembroBrigadaPorDefecto = 303;

    private const string Sql = @"
SELECT u.AUR_DOCUMENTO, c.Nombre, c.Rol, c.Area, c.SubArea
FROM   DB_GestionRoles.dbo.GRO_APP_USUARIO_ROL u
JOIN   DB_TalentoHumano.UsrTalentoHumanoWebApp.VW_ColaboradoresResumen c ON c.Cedula = u.AUR_DOCUMENTO
WHERE  u.AUR_APL_ID_APLICACION = @idAplicacion
  AND  u.AUR_ROL_ID_ROL        = @idRol
  AND  u.AUR_ESTADO            = 1
ORDER  BY c.Nombre";

    private readonly string _cadena;
    private readonly int _idAplicacion;
    private readonly int _idRol;
    private readonly ILogger<SqlServerMiembrosBrigadaFuente> _log;

    public SqlServerMiembrosBrigadaFuente(IConfiguration configuracion, ILogger<SqlServerMiembrosBrigadaFuente> log)
    {
        _cadena = configuracion.GetConnectionString("SqlServer")
                  ?? throw new InvalidOperationException("Falta ConnectionStrings:SqlServer.");
        _idAplicacion = configuracion.GetValue("SuperIdentity:IdAplicacion", IdAplicacionPorDefecto);
        _idRol = configuracion.GetValue("SuperIdentity:Roles:MiembroBrigada", IdRolMiembroBrigadaPorDefecto);
        _log = log;
    }

    public async Task<IReadOnlyList<MiembroBrigada>> CargarAsync(CancellationToken cancellationToken = default)
    {
        await using var conexion = new SqlConnection(_cadena);
        await conexion.OpenAsync(cancellationToken);
        await using var comando = new SqlCommand(Sql, conexion);
        comando.Parameters.AddWithValue("@idAplicacion", _idAplicacion);
        comando.Parameters.AddWithValue("@idRol", _idRol);
        await using var lector = await comando.ExecuteReaderAsync(cancellationToken);

        var miembros = new List<MiembroBrigada>();
        while (await lector.ReadAsync(cancellationToken))
        {
            miembros.Add(new MiembroBrigada(
                lector.GetString(0).Trim(),
                lector.GetString(1).Trim(),
                lector.IsDBNull(2) ? null : lector.GetString(2),
                lector.IsDBNull(3) ? null : lector.GetString(3),
                lector.IsDBNull(4) ? null : lector.GetString(4)));
        }

        if (miembros.Count == 0)
        {
            _log.LogWarning("El rol {Rol} de la aplicación {App} no tiene personas activas asignadas.", _idRol, _idAplicacion);
        }

        return miembros;
    }
}
