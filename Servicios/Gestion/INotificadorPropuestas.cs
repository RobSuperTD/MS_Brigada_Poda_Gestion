namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>Tipos de aviso por Slack (tanda 3 §2.8).</summary>
public static class TipoAviso
{
    public const string LiderAsignado = "lider_asignado";
    public const string ResponsableAsignado = "responsable_asignado";
    public const string AclararProcedimiento = "aclarar_procedimiento";
    public const string DecisionFinal = "decision_final";
    public const string Cierre = "cierre";

    /// <summary>Tanda 4: la propuesta pasó a «En seguimiento» por decisión de la brigada.</summary>
    public const string PasoSeguimiento = "paso_seguimiento";
}

/// <summary>
/// Hecho de negocio que puede requerir un aviso. Lo arma el servicio de gestión durante la operación y se
/// entrega al notificador <b>después</b> de confirmar el cambio (envío síncrono, sin cola).
/// </summary>
public sealed record AvisoPropuesta
{
    public required string Tipo { get; init; }
    public required long IdRespuestaFormulario { get; init; }
    public required Guid Operacion { get; init; }
    public long IdFicha { get; init; }
    public string? Actividad { get; init; }
    public string? DecisionFinal { get; init; }
    public string? Concordancia { get; init; }
    public bool Cerrada { get; init; }
    /// <summary>Fecha (UTC) del primer seguimiento cuando el aviso corresponde a una propuesta que entra a «En seguimiento».</summary>
    public DateTime? FechaSeguimiento { get; init; }

    public int? Personas { get; init; }
    public decimal? HorasMes { get; init; }

    /// <summary>Documento y nombre del líder y del responsable vigentes al momento del aviso.</summary>
    public string? DocumentoLider { get; init; }
    public string? NombreLider { get; init; }
    public string? DocumentoResponsable { get; init; }
    public string? NombreResponsable { get; init; }

    /// <summary>Cédula del autor, leída de Snowflake: solo para resolver su correo; no se guarda.</summary>
    public string? DocumentoAutor { get; init; }
}

/// <summary>Envía los avisos de las operaciones de gestión.</summary>
public interface INotificadorPropuestas
{
    /// <summary>Envía los avisos y registra su resultado. Nunca lanza: un fallo de Slack no afecta a la operación.</summary>
    Task NotificarAsync(IReadOnlyList<AvisoPropuesta> avisos, CancellationToken cancellationToken = default);
}

/// <summary>Notificador que no hace nada (se usa hasta configurar el envío real).</summary>
public sealed class NotificadorNulo : INotificadorPropuestas
{
    public Task NotificarAsync(IReadOnlyList<AvisoPropuesta> avisos, CancellationToken cancellationToken = default)
        => Task.CompletedTask;
}
