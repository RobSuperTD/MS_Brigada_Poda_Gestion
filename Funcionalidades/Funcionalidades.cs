using BrigadaDePoda.Api.Servicios;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.ActionConstraints;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Funcionalidades;

/// <summary>
/// Nombres de las funcionalidades que se pueden deshabilitar (R-DESH, tanda 3 §1.1). La funcionalidad
/// no se elimina: queda detrás de un flag en <c>appsettings</c> (<c>Funcionalidades:&lt;Nombre&gt;</c>),
/// apagado por defecto.
/// </summary>
public static class Funcionalidad
{
    /// <summary>Formulario de poda dentro de la app (ÉPICA B, `POST /api/propuestas`, borradores).</summary>
    public const string FormularioPoda = "FormularioPoda";

    /// <summary>Edición o complemento de la propuesta por el autor (US-CO-04).</summary>
    public const string EdicionAutor = "EdicionAutor";

    /// <summary>Olas (ÉPICA F).</summary>
    public const string Olas = "Olas";

    /// <summary>Aprobación del jefe inmediato (ÉPICA E, R-APROB, `alcance=equipo`).</summary>
    public const string AprobacionJefe = "AprobacionJefe";

    /// <summary>Vista «Mis propuestas» del colaborador (ÉPICA C).</summary>
    public const string MisPropuestas = "MisPropuestas";

    /// <summary>Derivación automática del camino sugerido por palabras clave (R-REG).</summary>
    public const string DerivacionCamino = "DerivacionCamino";

    /// <summary>Cambio manual de estado (individual y en bloque).</summary>
    public const string CambioEstadoManual = "CambioEstadoManual";

    /// <summary>Camino decidido en la clasificación (lo sustituyen las decisiones de brigada y líder).</summary>
    public const string CaminoDecidido = "CaminoDecidido";

    /// <summary>
    /// Seguimientos de proyectos (tanda 3 R-SEG-02): en la tanda 4 los seguimientos son siempre de una propuesta (R-SEG-07). Apagada por defecto:
    /// la API rechaza <c>idProyecto</c> y la UI no lo ofrece; los datos existentes se conservan.
    /// </summary>
    public const string SeguimientosProyecto = "SeguimientosProyecto";

    /// <summary>Todas las funcionalidades, en el orden en que se exponen.</summary>
    public static readonly IReadOnlyList<string> Todas = new[]
    {
        FormularioPoda, EdicionAutor, Olas, AprobacionJefe, MisPropuestas,
        DerivacionCamino, CambioEstadoManual, CaminoDecidido, SeguimientosProyecto
    };
}

/// <summary>Sección <c>Funcionalidades</c> de la configuración. Todo apagado por defecto.</summary>
public class OpcionesFuncionalidades
{
    public const string Seccion = "Funcionalidades";

    public bool FormularioPoda { get; set; }
    public bool EdicionAutor { get; set; }
    public bool Olas { get; set; }
    public bool AprobacionJefe { get; set; }
    public bool MisPropuestas { get; set; }
    public bool DerivacionCamino { get; set; }
    public bool CambioEstadoManual { get; set; }
    public bool CaminoDecidido { get; set; }
    public bool SeguimientosProyecto { get; set; }
}

/// <summary>Consulta de las funcionalidades habilitadas.</summary>
public interface IFuncionalidades
{
    /// <summary>Indica si la funcionalidad está habilitada. Un nombre desconocido cuenta como apagado.</summary>
    bool EstaHabilitada(string nombre);

    /// <summary>Estado de todas las funcionalidades (nombre → habilitada).</summary>
    IReadOnlyDictionary<string, bool> Todas();

    /// <summary>
    /// Lanza <c>404 FUNCIONALIDAD_DESHABILITADA</c> si la funcionalidad está apagada.
    /// </summary>
    void Exigir(string nombre);
}

/// <summary>Implementación sobre <see cref="IOptionsMonitor{TOptions}"/> (recarga en caliente).</summary>
public class FuncionalidadesConfiguradas : IFuncionalidades
{
    private readonly IOptionsMonitor<OpcionesFuncionalidades> _opciones;

    public FuncionalidadesConfiguradas(IOptionsMonitor<OpcionesFuncionalidades> opciones)
    {
        _opciones = opciones;
    }

    public bool EstaHabilitada(string nombre)
    {
        var o = _opciones.CurrentValue;
        return nombre switch
        {
            Funcionalidad.FormularioPoda => o.FormularioPoda,
            Funcionalidad.EdicionAutor => o.EdicionAutor,
            Funcionalidad.Olas => o.Olas,
            Funcionalidad.AprobacionJefe => o.AprobacionJefe,
            Funcionalidad.MisPropuestas => o.MisPropuestas,
            Funcionalidad.DerivacionCamino => o.DerivacionCamino,
            Funcionalidad.CambioEstadoManual => o.CambioEstadoManual,
            Funcionalidad.CaminoDecidido => o.CaminoDecidido,
            Funcionalidad.SeguimientosProyecto => o.SeguimientosProyecto,
            _ => false
        };
    }

    public IReadOnlyDictionary<string, bool> Todas()
        => Funcionalidad.Todas.ToDictionary(n => n, EstaHabilitada);

    public void Exigir(string nombre)
    {
        if (!EstaHabilitada(nombre))
        {
            throw ErrorDeshabilitada(nombre);
        }
    }

    internal static ErrorNegocioException ErrorDeshabilitada(string nombre)
        => new("FUNCIONALIDAD_DESHABILITADA",
            $"La funcionalidad «{nombre}» está deshabilitada.",
            StatusCodes.Status404NotFound);
}

/// <summary>
/// Con la funcionalidad apagada, el endpoint responde <c>404 FUNCIONALIDAD_DESHABILITADA</c> y su
/// lógica no se ejecuta. Es un filtro de autorización para evaluarse <b>antes</b> de la validación
/// del modelo (si no, un cuerpo incompleto respondería 400 en lugar de 404).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public sealed class RequiereFuncionalidadAttribute : Attribute, IAsyncAuthorizationFilter
{
    public RequiereFuncionalidadAttribute(string nombre)
    {
        Nombre = nombre;
    }

    public string Nombre { get; }

    public Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        var funcionalidades = context.HttpContext.RequestServices.GetRequiredService<IFuncionalidades>();
        funcionalidades.Exigir(Nombre);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Selecciona entre dos acciones con la misma ruta según una funcionalidad: la acción heredada
/// (modo «formulario dentro de la app») y la nueva (gestión de propuestas leídas de Snowflake).
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class SoloSiFuncionalidadAttribute : ActionMethodSelectorAttribute
{
    public SoloSiFuncionalidadAttribute(string nombre, bool habilitada = true)
    {
        Nombre = nombre;
        Habilitada = habilitada;
    }

    public string Nombre { get; }

    public bool Habilitada { get; }

    public override bool IsValidForRequest(RouteContext routeContext, ActionDescriptor action)
    {
        var funcionalidades = routeContext.HttpContext.RequestServices.GetRequiredService<IFuncionalidades>();
        return funcionalidades.EstaHabilitada(Nombre) == Habilitada;
    }
}
