using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>Resultado de validar el cierre de una propuesta (R-CIERRE).</summary>
/// <param name="Permitido">Si la propuesta se puede cerrar.</param>
/// <param name="Codigo">Código de error de la API cuando no se puede cerrar.</param>
/// <param name="Mensaje">Mensaje para el usuario cuando no se puede cerrar.</param>
public sealed record ResultadoCierre(bool Permitido, string? Codigo = null, string? Mensaje = null)
{
    public static ResultadoCierre Ok { get; } = new(true);
}

/// <summary>
/// Reglas de cierre (tanda 4, R-IMP-01 y R-IMP-02). Puro: sin base de datos. Impacto y cierre es un solo paso de la brigada, solo desde
/// <c>en_seguimiento</c>, y <b>siempre</b> exige personas y horas/mes por persona, también con <c>mantener</c>.
/// </summary>
public static class ReglasCierre
{
    public const string TransicionInvalida = "TRANSICION_INVALIDA";
    public const string ImpactoRequerido = "IMPACTO_REQUERIDO";

    /// <summary>
    /// Valida el cierre por la brigada: solo desde <c>en_seguimiento</c>, con decisión final y con personas (entero &gt; 0) y horas/mes por
    /// persona (decimal &gt; 0), cualquiera que sea la decisión final.
    /// </summary>
    public static ResultadoCierre ValidarCierre(
        string estado,
        string? decisionFinal,
        int? personas,
        decimal? horasMes)
    {
        if (estado != EstadoPropuesta.EnSeguimiento)
        {
            return new ResultadoCierre(false, TransicionInvalida,
                $"Solo se puede cerrar una propuesta en seguimiento (estado actual: {estado}).");
        }

        if (decisionFinal is null)
        {
            return new ResultadoCierre(false, TransicionInvalida,
                "La propuesta no tiene decisión final: falta la confirmación de la brigada.");
        }

        if (!ImpactoValido(personas, horasMes))
        {
            return new ResultadoCierre(false, ImpactoRequerido,
                "Registre la cantidad de personas y las horas/mes por persona antes de cerrar.");
        }

        return ResultadoCierre.Ok;
    }

    /// <summary>Personas entero &gt; 0 y horas/mes decimal &gt; 0.</summary>
    public static bool ImpactoValido(int? personas, decimal? horasMes)
        => personas is > 0 && horasMes is > 0m;
}
