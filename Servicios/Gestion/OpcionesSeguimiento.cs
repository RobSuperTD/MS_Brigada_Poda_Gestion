using BrigadaDePoda.Api.Domain.Servicios;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>Sección <c>Seguimiento</c> de la configuración (tanda 4 §5.3): cuándo se programa el seguimiento al entrar a «En seguimiento».</summary>
public class OpcionesSeguimiento
{
    public const string Seccion = "Seguimiento";

    /// <summary>Días después de hoy en los que se programa el seguimiento (30 por defecto).</summary>
    public int Dias { get; set; } = 30;

    /// <summary>Hora de Bogotá del seguimiento, <c>HH:mm</c> (09:00 por defecto). La brigada puede editarla en cada seguimiento.</summary>
    public string Hora { get; set; } = "09:00";

    public TimeOnly HoraLocal => TimeOnly.TryParse(Hora, out var h) ? h : new TimeOnly(9, 0);

    /// <summary>Fecha y hora (UTC) del seguimiento que se propone hoy: el primer día hábil igual o posterior a hoy + <see cref="Dias"/>.</summary>
    public DateTime FechaPropuesta(DateTime ahoraUtc) => CalendarioLaboral.FechaDeSeguimiento(ahoraUtc, Math.Max(1, Dias), HoraLocal);
}
