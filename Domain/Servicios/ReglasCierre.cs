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
/// Reglas de cierre de la tanda 3 (R-CIERRE-01 a R-CIERRE-03). Puro: sin base de datos.
/// </summary>
public static class ReglasCierre
{
    public const string TransicionInvalida = "TRANSICION_INVALIDA";
    public const string ImpactoRequerido = "IMPACTO_REQUERIDO";

    /// <summary>Indica si la decisión final exige registrar personas y horas/mes antes de cerrar.</summary>
    public static bool ExigeImpacto(string? decisionFinal) => CaminoCodigo.EsAccion(decisionFinal);

    /// <summary>
    /// Valida el cierre manual por la brigada. Solo se cierra desde <c>en_seguimiento</c> y con decisión
    /// final; si es una acción (eliminar o simplificar) hacen falta personas (entero &gt; 0)
    /// y horas/mes (decimal &gt; 0).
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

        if (ExigeImpacto(decisionFinal) && !ImpactoValido(personas, horasMes))
        {
            return new ResultadoCierre(false, ImpactoRequerido,
                "Registre la cantidad de personas y las horas/mes antes de cerrar.");
        }

        return ResultadoCierre.Ok;
    }

    /// <summary>Personas entero &gt; 0 y horas/mes decimal &gt; 0.</summary>
    public static bool ImpactoValido(int? personas, decimal? horasMes)
        => personas is > 0 && horasMes is > 0m;
}
