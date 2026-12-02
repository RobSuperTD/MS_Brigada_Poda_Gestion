using BrigadaDePoda.Api.Domain.Entidades;

namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>Resultado del cálculo de horas de una propuesta.</summary>
public class ResultadoCalculoHoras
{
    public decimal? FactorMensual { get; init; }
    public decimal HorasMesPorPersona { get; init; }
    public decimal HorasMesTotal { get; init; }
    public decimal HorasAnoTotal { get; init; }
    public bool DatosIncompletos { get; init; }
}

/// <summary>
/// Calcula el factor mensual y las horas en juego de una propuesta.
/// Regla (R-CALC): factor por frecuencia (diaria = dias hábiles, semanal = semanas por mes,
/// mensual = 1, por eventos = eventos al mes); horas/mes = minutos x veces x factor / 60 x personas.
/// </summary>
public class CalculadoraHoras
{
    public const string ParametroDiasHabiles = "dias_habiles_mes";
    public const string ParametroSemanasPorMes = "semanas_por_mes";

    private readonly Dictionary<string, decimal> _parametros;

    public CalculadoraHoras(Dictionary<string, decimal> parametros)
    {
        _parametros = parametros;
    }

    public ResultadoCalculoHoras Calcular(
        string? frecuencia,
        decimal? veces,
        decimal? minutosPorVez,
        decimal? personas,
        decimal? eventosAlMes)
    {
        var factor = ResolverFactor(frecuencia, eventosAlMes);

        var incompletos = minutosPorVez is null or <= 0 || personas is null or <= 0;

        var horasMesPorPersona = 0m;
        if (!incompletos)
        {
            var vecesEfectivas = veces ?? 1m;
            horasMesPorPersona = (minutosPorVez!.Value * vecesEfectivas * factor) / 60m;
        }

        var horasMesTotal = horasMesPorPersona * (personas ?? 0m);

        return new ResultadoCalculoHoras
        {
            FactorMensual = factor,
            HorasMesPorPersona = Math.Round(horasMesPorPersona, 4),
            HorasMesTotal = Math.Round(horasMesTotal, 2),
            HorasAnoTotal = Math.Round(horasMesTotal * 12m, 2),
            DatosIncompletos = incompletos
        };
    }

    public decimal ResolverFactor(string? frecuencia, decimal? eventosAlMes)
    {
        return frecuencia switch
        {
            "diaria" => _parametros.TryGetValue(ParametroDiasHabiles, out var dias) ? dias : 22m,
            "semanal" => _parametros.TryGetValue(ParametroSemanasPorMes, out var semanas) ? semanas : 4.33m,
            "mensual" => 1m,
            "por_eventos" => eventosAlMes ?? 1m,
            _ => 1m
        };
    }
}
