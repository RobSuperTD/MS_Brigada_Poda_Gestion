namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>
/// Calcula el puntaje de criticidad y la criticidad derivada, segun las reglas R-CRIT
/// (especificacion §4.3, conservadas del Excel).
/// </summary>
public class CalculadoraCriticidad
{
    /// <summary>Puntaje por tipo de proceso.</summary>
    private static readonly Dictionary<string, int> PuntosTipoProceso = new(StringComparer.OrdinalIgnoreCase)
    {
        ["critico"] = 3,
        ["estrategico"] = 2,
        ["soporte"] = 1
    };

    /// <summary>Puntaje por control legal / calidad / seguridad.</summary>
    private static readonly Dictionary<string, int> PuntosControl = new(StringComparer.OrdinalIgnoreCase)
    {
        ["no"] = 1,
        ["no_se"] = 2,
        ["si"] = 3
    };

    /// <summary>Resultado del calculo de criticidad.</summary>
    public class ResultadoCriticidad
    {
        public decimal Puntaje { get; init; }
        public string Criticidad { get; init; } = CriticidadValor.Baja;

        /// <summary>El puntaje se compuso solo con los datos disponibles (sin productividad/calidad).</summary>
        public bool DatosIncompletos { get; init; }
    }

    /// <summary>Nombres de la criticidad (catálogo `criticidad`).</summary>
    public static class CriticidadValor
    {
        public const string Baja = "baja";
        public const string Media = "media";
        public const string Alta = "alta";
    }

    /// <summary>
    /// Calcula el puntaje: puntos_tipo_proceso + puntos_horas_ano + puntos_productividad
    /// + puntos_control_legal + puntos_calidad.
    /// </summary>
    /// <param name="tipoProceso">Tipo del proceso (critico / estrategico / soporte).</param>
    /// <param name="horasAno">Horas al mes afectadas por la propuesta.</param>
    /// <param name="control">Control legal: si / no / no_se.</param>
    /// <param name="puntosProductividad">Puntos de productividad (0 / 6 / 8 del Excel).</param>
    /// <param name="puntosCalidad">Puntos de calidad (0 / 6 / 8 del Excel).</param>
    public ResultadoCriticidad Calcular(
        string? tipoProceso,
        decimal horasAno,
        string? control,
        int? puntosProductividad = null,
        int? puntosCalidad = null)
    {
        var incompletos = puntosProductividad is null || puntosCalidad is null;

        var puntosProceso = tipoProceso is not null && PuntosTipoProceso.TryGetValue(tipoProceso.Trim(), out var pp)
            ? pp
            : 1;

        var puntosHoras = PuntosPorHoras(horasAno);
        var puntosControl = control is not null && PuntosControl.TryGetValue(control.Trim(), out var pc) ? pc : 1;

        // Productividad y calidad no se capturan en el formulario de poda: se usa el valor minimo
        // (1 punto) hasta que exista su fuente (spec §13, D-04).
        var puntosProd = puntosProductividad ?? 1;
        var puntosCal = puntosCalidad ?? 1;

        var puntaje = puntosProceso + puntosHoras + puntosProd + puntosControl + puntosCal;

        return new ResultadoCriticidad
        {
            Puntaje = puntaje,
            Criticidad = CriticidadDesdePuntaje(puntaje),
            DatosIncompletos = incompletos
        };
    }

    /// <summary>Deriva la criticidad desde el puntaje: baja &lt; 6, media 6-7, alta &ge; 8.</summary>
    public static string CriticidadDesdePuntaje(decimal puntaje)
    {
        if (puntaje >= 8) return CriticidadValor.Alta;
        if (puntaje >= 6) return CriticidadValor.Media;
        return CriticidadValor.Baja;
    }

    /// <summary>Puntaje por horas al ano: 0 -&gt; 1, 50 -&gt; 2, 200 -&gt; 3.</summary>
    private static int PuntosPorHoras(decimal horasAno)
    {
        if (horasAno >= 200) return 3;
        if (horasAno >= 50) return 2;
        return 1;
    }
}
