using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>Quiénes concordaron en la decisión final (R-DEC-01).</summary>
public static class Concordancia
{
    public const string BrigadaYLider = "brigada+lider";
    public const string UsuarioYLider = "usuario+lider";
    public const string Confirmacion = "confirmacion";
}

/// <summary>Regla de la tanda 3 que produjo el resultado (para el evento y los registros).</summary>
public static class ReglaDecision
{
    public const string SinLider = "R-DEC-01";
    public const string Mantener = "R-DEC-02";
    public const string Accion = "R-DEC-03/04";
    public const string Aclarar = "R-DEC-05";
    public const string SinConcordancia = "R-DEC-07";
    public const string Confirmacion = "R-DEC-05";
}

/// <summary>Estado de gestión resultante de evaluar las tres decisiones.</summary>
/// <param name="Estado"><c>nueva</c>, <c>en_revision</c>, <c>en_proceso</c> o <c>en_seguimiento</c> (el cierre es siempre manual).</param>
/// <param name="DecisionFinal">Decisión final calculada, o <c>null</c> si todavía no existe.</param>
/// <param name="ConfirmacionPendiente"><c>true</c> si la brigada pidió aclarar el procedimiento (R-DEC-05).</param>
/// <param name="Regla">Regla que determinó el resultado.</param>
/// <param name="Concordancia">Quiénes concordaron, cuando hay decisión final automática.</param>
public sealed record ResultadoDecision(
    string Estado,
    string? DecisionFinal,
    bool ConfirmacionPendiente,
    string Regla,
    string? Concordancia = null)
{
    public bool TieneDecisionFinal => DecisionFinal is not null;
}

/// <summary>
/// Motor de decisión (R-DEC-01 a R-DEC-08 de la tanda 3, sin «automatizar» desde la tanda 4). Es <b>puro</b>: sin base de datos, sin
/// reloj ni servicios externos, para poder probarse por completo. Su oráculo es la matriz de las
/// 100 combinaciones de <c>docs/anexo_matriz_decision.md</c>.
/// </summary>
public static class MotorDecision
{
    /// <summary>
    /// Evalúa las tres decisiones vigentes de una propuesta que todavía no tiene decisión final.
    /// </summary>
    /// <param name="usuario">Camino sugerido por el autor (lo lee de Snowflake); <c>null</c> si no se pudo mapear.</param>
    /// <param name="brigada">Decisión de la brigada, o <c>null</c> si no ha decidido.</param>
    /// <param name="lider">Decisión del líder, o <c>null</c> si no ha decidido (o no hay líder).</param>
    public static ResultadoDecision Evaluar(string? usuario, string? brigada, string? lider)
    {
        // Las decisiones guardadas antes de la tanda 4 pueden ser «automatizar»: se tratan como «simplificar» (R-DEC-10).
        usuario = CaminoCodigo.Normalizar(usuario);
        brigada = CaminoCodigo.Normalizar(brigada);
        lider = CaminoCodigo.Normalizar(lider);

        // R-DEC-05: la decisión de brigada «aclarar procedimiento» manda sobre cualquier concordancia.
        if (brigada == CaminoCodigo.AclararProcedimiento)
        {
            return new ResultadoDecision(EstadoPropuesta.EnProceso, null, true, ReglaDecision.Aclarar);
        }

        // R-DEC-01: sin la decisión del líder no hay decisión final automática.
        if (lider is null)
        {
            var estado = brigada is null ? EstadoPropuesta.Nueva : EstadoPropuesta.EnRevision;
            return new ResultadoDecision(estado, null, false, ReglaDecision.SinLider);
        }

        // Brigada = líder.
        if (brigada is not null && brigada == lider)
        {
            return Final(lider, Concordancia.BrigadaYLider);
        }

        // Usuario = líder, solo para las acciones (el usuario nunca sugiere `mantener` y `no_se` no concuerda).
        if (CaminoCodigo.EsAccion(lider) && usuario == lider)
        {
            return Final(lider, Concordancia.UsuarioYLider);
        }

        return new ResultadoDecision(EstadoPropuesta.EnRevision, null, false, ReglaDecision.SinConcordancia);
    }

    /// <summary>Resultado de la confirmación posterior a <c>aclarar_procedimiento</c> (R-DEC-05).</summary>
    public static ResultadoDecision Confirmar(string decision)
    {
        if (!CaminoCodigo.Confirmaciones.Contains(decision))
        {
            throw new ArgumentException(
                $"La confirmación debe ser una de: {string.Join(", ", CaminoCodigo.Confirmaciones)}.",
                nameof(decision));
        }

        return ConDecisionFinal(decision, Concordancia.Confirmacion);
    }

    /// <summary>Indica si un valor puede registrarse como decisión de brigada o de líder.</summary>
    public static bool EsDecisionValida(string? valor)
        => valor is not null && CaminoCodigo.DecisionesDeGestion.Contains(valor);

    private static ResultadoDecision Final(string decision, string concordancia) => ConDecisionFinal(decision, concordancia);

    /// <summary>
    /// Estado con decisión final (tanda 4 §3.4): «eliminar» y «mantener» pasan a <c>en_seguimiento</c>; «simplificar» queda en
    /// <c>en_proceso</c> hasta que la brigada lo pase a seguimiento. Ninguna decisión cierra sola.
    /// </summary>
    private static ResultadoDecision ConDecisionFinal(string decision, string concordancia)
        => decision == CaminoCodigo.Mantener
            ? new ResultadoDecision(EstadoPropuesta.EnSeguimiento, decision, false, ReglaDecision.Mantener, concordancia)
            : new ResultadoDecision(
                decision == CaminoCodigo.Simplificar ? EstadoPropuesta.EnProceso : EstadoPropuesta.EnSeguimiento,
                decision, false, ReglaDecision.Accion, concordancia);
}
