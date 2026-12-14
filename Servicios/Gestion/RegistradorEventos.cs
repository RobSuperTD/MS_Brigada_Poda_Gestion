using System.Text.Json;
using BrigadaDePoda.Api.Data;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Seguridad;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Servicios.Gestion;

/// <summary>Un evento de la línea de tiempo por registrar (tanda 3 §2.10).</summary>
/// <param name="Ficha">Ficha de gestión (puede ser nueva y aún sin id: el evento se ata por navegación).</param>
/// <param name="Tipo">Código del tipo de evento (<c>TipoEventoPropuesta</c>).</param>
/// <param name="Datos">Objeto con el valor anterior y el nuevo y los datos de la regla. Nunca identifica al autor.</param>
/// <param name="Sistema"><c>true</c> para las reglas automáticas (actor «Sistema»).</param>
/// <param name="FechaEvento">Cuándo ocurrió el hecho; por defecto, ahora.</param>
public sealed record RegistroEvento(
    Propuesta Ficha,
    string Tipo,
    string Descripcion,
    string? EstadoAnterior,
    string? EstadoResultante,
    object? Datos,
    Guid Operacion,
    bool Sistema = false,
    DateTime? FechaEvento = null);

/// <summary>
/// Único punto que escribe eventos (R-EVT): agrega el evento al contexto <b>sin guardar</b>, de modo que
/// se confirme junto con el cambio que lo origina, en la misma transacción (R-EVT-02).
/// </summary>
public interface IRegistradorEventos
{
    /// <summary>Identificador común de los eventos de una operación (R-EVT-09).</summary>
    Guid IniciarOperacion();

    Task RegistrarAsync(RegistroEvento evento, CancellationToken cancellationToken = default);
}

public sealed class RegistradorEventos : IRegistradorEventos
{
    private static readonly JsonSerializerOptions OpcionesJson = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    private readonly AppDbContext _db;
    private readonly ICurrentUser _usuario;
    private readonly TimeProvider _reloj;
    private readonly Dictionary<string, TipoEvento> _tipos = new();

    public RegistradorEventos(AppDbContext db, ICurrentUser usuario, TimeProvider reloj)
    {
        _db = db;
        _usuario = usuario;
        _reloj = reloj;
    }

    public Guid IniciarOperacion() => Guid.NewGuid();

    public async Task RegistrarAsync(RegistroEvento e, CancellationToken cancellationToken = default)
    {
        var ahora = _reloj.GetUtcNow().UtcDateTime;
        var tipo = await ResolverTipoAsync(e.Tipo, cancellationToken);

        _db.EventoPropuesta.Add(new EventoPropuesta
        {
            EvtPrePropuesta = e.Ficha,
            EvtTieTipoEvento = tipo,
            EvtDescripcion = e.Descripcion,
            EvtEstadoAnterior = e.EstadoAnterior,
            EvtEstadoResultante = e.EstadoResultante,
            EvtDatos = e.Datos is null ? null : JsonSerializer.Serialize(e.Datos, OpcionesJson),
            EvtIdDocumentoActor = e.Sistema ? null : NuloSiVacio(_usuario.Documento),
            EvtNombreActor = e.Sistema ? "Sistema" : NuloSiVacio(_usuario.Nombre),
            EvtOrigen = e.Sistema ? "sistema" : "usuario",
            EvtVisibleParaJefe = false,
            EvtVisibleParaLider = CatalogoEventos.VisibleParaLider(e.Tipo),
            EvtIdOperacion = e.Operacion,
            EvtFechaEvento = EnUtc(e.FechaEvento ?? ahora),
            EvtUsuarioCreacion = e.Sistema ? "sistema" : (NuloSiVacio(_usuario.Documento) ?? "sistema"),
            EvtFechaCreacion = ahora
        });
    }

    /// <summary>
    /// Tipo de evento del catálogo. Si falta (base nueva sin semilla) se agrega desde la definición del
    /// dominio <b>sin guardar</b>: se confirma con la operación, para no romper su atomicidad.
    /// </summary>
    private async Task<TipoEvento> ResolverTipoAsync(string codigo, CancellationToken cancellationToken)
    {
        // Las acciones en bloque limpian el rastreador tras un fallo: un tipo que ya no está rastreado no se
        // reutiliza (al agregar el evento se insertaría de nuevo) y se vuelve a leer.
        if (_tipos.TryGetValue(codigo, out var tipo) && _db.Entry(tipo).State != EntityState.Detached)
        {
            return tipo;
        }

        tipo = await _db.TipoEvento.FirstOrDefaultAsync(t => t.TieTipoEvento == codigo, cancellationToken);
        if (tipo is null)
        {
            var definicion = CatalogoEventos.Nuevos.FirstOrDefault(d => d.Codigo == codigo);
            tipo = new TipoEvento
            {
                TieTipoEvento = codigo,
                TieLabel = definicion?.Etiqueta ?? codigo,
                TieDescripcionTipoEvento = definicion?.Descripcion,
                TieVisibleParaLider = definicion?.VisibleParaLider ?? false,
                TieUsuarioCreacion = "sistema",
                TieFechaCreacion = _reloj.GetUtcNow().UtcDateTime
            };
            _db.TipoEvento.Add(tipo);
        }

        _tipos[codigo] = tipo;
        return tipo;
    }

    /// <summary>PostgreSQL (<c>timestamptz</c>) solo acepta UTC: una fecha sin zona se toma como UTC.</summary>
    internal static DateTime EnUtc(DateTime fecha)
        => fecha.Kind switch
        {
            DateTimeKind.Utc => fecha,
            DateTimeKind.Local => fecha.ToUniversalTime(),
            _ => DateTime.SpecifyKind(fecha, DateTimeKind.Utc)
        };

    private static string? NuloSiVacio(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto;
}
