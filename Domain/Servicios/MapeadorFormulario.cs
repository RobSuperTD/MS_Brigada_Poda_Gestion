using System.Text.RegularExpressions;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Formulario;

namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>
/// Catálogos contra los que se normalizan los valores del formulario. Las claves son el texto
/// <see cref="NormalizadorTexto.Normalizar">normalizado</see> del código y de la etiqueta.
/// </summary>
public sealed class CatalogosFormulario
{
    // Orden importa: `Vacio` usa `Vacios` al construirse (inicialización estática en orden textual).
    private static readonly IReadOnlyDictionary<string, OpcionCatalogo> Vacios = new Dictionary<string, OpcionCatalogo>();

    public static CatalogosFormulario Vacio { get; } = new();

    public IReadOnlyDictionary<string, OpcionCatalogo> TiposSituacion { get; init; } = Vacios;
    public IReadOnlyDictionary<string, OpcionCatalogo> Afectaciones { get; init; } = Vacios;
    public IReadOnlyDictionary<string, OpcionCatalogo> Herramientas { get; init; } = Vacios;
    public IReadOnlyDictionary<string, OpcionCatalogo> Controles { get; init; } = Vacios;
    public IReadOnlyDictionary<string, OpcionCatalogo> Areas { get; init; } = Vacios;

    /// <summary>Construye un diccionario de búsqueda a partir de pares (código, etiqueta).</summary>
    public static IReadOnlyDictionary<string, OpcionCatalogo> Indexar(IEnumerable<(string Codigo, string Etiqueta)> items)
    {
        var mapa = new Dictionary<string, OpcionCatalogo>();
        foreach (var (codigo, etiqueta) in items)
        {
            var opcion = new OpcionCatalogo(codigo, etiqueta);
            foreach (var clave in new[]
                     {
                         NormalizadorTexto.Normalizar(codigo),
                         NormalizadorTexto.Normalizar(codigo.Replace('_', ' ')),
                         NormalizadorTexto.Normalizar(etiqueta)
                     })
            {
                if (clave.Length > 0)
                {
                    mapa.TryAdd(clave, opcion);
                }
            }
        }

        return mapa;
    }
}

/// <summary>
/// Adapta una <see cref="RespuestaFormulario"/> de Snowflake al contrato de negocio de la app
/// (<see cref="PropuestaContenido"/>), tanda 3 §3.3. Es <b>puro</b>: sin base de datos; recibe los
/// catálogos ya cargados. Nada se pierde: lo que no coincide con un catálogo queda como texto libre.
/// </summary>
public sealed partial class MapeadorFormulario
{
    private readonly CalculadoraHoras _calculadora;

    public MapeadorFormulario(CalculadoraHoras calculadora)
    {
        _calculadora = calculadora;
    }

    public PropuestaContenido Mapear(RespuestaFormulario r, CatalogosFormulario catalogos)
    {
        var incompletos = false;

        // Autor: el documento solo vale si es una cédula (hoy 2 de 155 respuestas traen texto libre).
        var documento = r.IdColaborador?.Trim();
        if (documento is null || !Cedula().IsMatch(documento))
        {
            documento = null;
            incompletos = true;
        }

        var frecuencia = MapearFrecuencia(r.Frecuencia);
        if (frecuencia is null)
        {
            incompletos = true;
        }

        var decision = MapearDecisionUsuario(r.CaminoSugerido);
        if (decision is null)
        {
            incompletos = true;
        }

        // `veces` y `eventos al mes` según la frecuencia (el formulario trae cuatro contadores).
        decimal? veces = frecuencia switch
        {
            "diaria" => r.VecesDia,
            "semanal" => r.VecesSemana,
            "mensual" => r.VecesMes,
            "por_eventos" => 1m,
            _ => null
        };
        decimal? eventosAlMes = frecuencia == "por_eventos" && r.VecesAnio is > 0
            ? Math.Round(r.VecesAnio.Value / 12m, 4)
            : null;

        var vecesValidas = frecuencia == "por_eventos" ? eventosAlMes is > 0 : veces is > 0;
        if (frecuencia is not null && !vecesValidas)
        {
            incompletos = true;
        }

        var calculo = _calculadora.Calcular(frecuencia, veces, r.MinutosVez, r.Personas, eventosAlMes);
        if (calculo.DatosIncompletos)
        {
            incompletos = true;
        }

        var horasMes = vecesValidas ? calculo.HorasMesTotal : 0m;
        var horasAno = vecesValidas ? calculo.HorasAnoTotal : 0m;

        return new PropuestaContenido
        {
            IdRespuestaFormulario = r.Id,
            FechaFormulario = r.FechaFinalizacion,
            Autor = new AutorFormulario(documento, Limpiar(r.Colaborador)),
            Actividad = Limpiar(r.Actividad),
            TipoSituacion = MapearTipoSituacion(r.TipoSituacion, catalogos),
            QuePasa = Limpiar(r.DescripcionSituacion),
            Frecuencia = frecuencia,
            Veces = veces,
            EventosAlMes = eventosAlMes,
            MinutosPorVez = r.MinutosVez,
            Personas = r.Personas,
            FactorMensual = calculo.FactorMensual,
            HorasMes = horasMes,
            HorasAno = horasAno,
            Afectacion = MapearLista(r.Afectado, catalogos.Afectaciones),
            OtrasAreas = MapearLista(r.OtraAreaInvolucrada, catalogos.Areas),
            Herramientas = MapearLista(r.Herramienta, catalogos.Herramientas),
            Control = MapearControl(r.ControlLegal, catalogos),
            DecisionUsuario = decision,
            IdeaMejora = Limpiar(r.IdeaMejora),
            DatosIncompletos = incompletos,
            HashContenido = r.CalcularHash()
        };
    }

    /// <summary>
    /// <c>Todos los días</c> → <c>diaria</c>; <c>Cada Semana</c> → <c>semanal</c>; <c>Cada mes</c> →
    /// <c>mensual</c>; «Solo cuando pasa algo puntual…» → <c>por_eventos</c>. Otro valor → <c>null</c>.
    /// </summary>
    public static string? MapearFrecuencia(string? texto)
    {
        var n = NormalizadorTexto.Normalizar(texto);
        if (n.StartsWith("todos los dias", StringComparison.Ordinal)) return "diaria";
        if (n.StartsWith("cada semana", StringComparison.Ordinal)) return "semanal";
        if (n.StartsWith("cada mes", StringComparison.Ordinal)) return "mensual";
        if (n.StartsWith("solo cuan", StringComparison.Ordinal) || n.Contains("pasa algo puntual", StringComparison.Ordinal))
        {
            return "por_eventos";
        }

        return null;
    }

    /// <summary>
    /// <c>Simplificar - Optimizar</c> → <c>simplificar</c>; <c>Aclarar procedimiento</c> →
    /// <c>aclarar_procedimiento</c>; <c>Eliminar</c> → <c>eliminar</c>; <c>No sé</c> → <c>no_se</c>;
    /// <c>Automatizar</c> → <c>simplificar</c> (tanda 4, R-DEC-10). El usuario no puede sugerir <c>mantener</c>.
    /// </summary>
    public static string? MapearDecisionUsuario(string? texto)
    {
        var n = NormalizadorTexto.Normalizar(texto);
        if (n.StartsWith("simplificar", StringComparison.Ordinal)) return CaminoCodigo.Simplificar;
        if (n.StartsWith("eliminar", StringComparison.Ordinal)) return CaminoCodigo.Eliminar;
        if (n.StartsWith("automatizar", StringComparison.Ordinal)) return CaminoCodigo.Simplificar;
        if (n.StartsWith("aclarar", StringComparison.Ordinal)) return CaminoCodigo.AclararProcedimiento;
        if (n == "no se") return CaminoCodigo.NoSe;
        return null;
    }

    private static OpcionCatalogo? MapearTipoSituacion(string? texto, CatalogosFormulario catalogos)
    {
        var original = Limpiar(texto);
        if (original is null)
        {
            return null;
        }

        // El formulario agrega una explicación entre paréntesis a cada opción del catálogo.
        var clave = NormalizadorTexto.Normalizar(NormalizadorTexto.SinParentesis(original));
        return catalogos.TiposSituacion.TryGetValue(clave, out var opcion)
            ? opcion
            : new OpcionCatalogo(null, original);
    }

    private static OpcionCatalogo? MapearControl(string? texto, CatalogosFormulario catalogos)
    {
        var original = Limpiar(texto);
        if (original is null)
        {
            return null;
        }

        return catalogos.Controles.TryGetValue(NormalizadorTexto.Normalizar(original), out var opcion)
            ? opcion
            : new OpcionCatalogo(null, original);
    }

    private static IReadOnlyList<OpcionCatalogo> MapearLista(string? texto, IReadOnlyDictionary<string, OpcionCatalogo> catalogo)
        => NormalizadorTexto.SepararSeleccion(texto)
            .Select(valor => catalogo.TryGetValue(NormalizadorTexto.Normalizar(valor), out var opcion)
                ? opcion
                : new OpcionCatalogo(null, valor))
            .ToList();

    private static string? Limpiar(string? texto)
        => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

    [GeneratedRegex(@"^\d{5,12}$")]
    private static partial Regex Cedula();
}
