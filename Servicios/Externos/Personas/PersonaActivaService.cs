using BrigadaDePoda.Api.Domain.Servicios;
using Microsoft.Extensions.Options;

namespace BrigadaDePoda.Api.Servicios.Externos.Personas;

public class OpcionesPersonas
{
    public const string Seccion = "Personas";

    /// <summary>Vigencia del caché de la lista de activos, en minutos (por defecto 10).</summary>
    public int CacheMinutos { get; set; } = 10;
}

/// <summary>
/// Servicio de personas activas sobre cualquier fuente: carga la lista completa (unas 3 500 filas), la
/// guarda en memoria y busca ahí (§3.4).
/// </summary>
public sealed class PersonaActivaService : IPersonaActivaService
{
    private readonly CacheDeCarga<Indice> _cache;

    public PersonaActivaService(
        IPersonasActivasFuente fuente,
        IOptions<OpcionesPersonas> opciones,
        TimeProvider reloj,
        ILogger<PersonaActivaService> log)
    {
        _cache = new CacheDeCarga<Indice>(
            async ct => new Indice(await fuente.CargarAsync(ct)),
            TimeSpan.FromMinutes(Math.Max(1, opciones.Value.CacheMinutos)),
            reloj,
            log);
    }

    public async Task<IReadOnlyList<PersonaActiva>> BuscarAsync(
        string? texto, int limite = 20, CancellationToken cancellationToken = default)
    {
        var indice = await _cache.ObtenerAsync(cancellationToken);
        var consulta = NormalizadorTexto.Normalizar(texto);
        limite = Math.Clamp(limite, 1, 100);

        if (consulta.Length == 0)
        {
            return indice.Personas.Take(limite).ToList();
        }

        var palabras = consulta.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return indice.Filas
            .Where(f => f.Documento.StartsWith(consulta, StringComparison.Ordinal)
                        || palabras.All(p => f.NombreNormalizado.Contains(p, StringComparison.Ordinal)))
            .Select(f => f.Persona)
            .Take(limite)
            .ToList();
    }

    public async Task<PersonaActiva?> ObtenerPorDocumentoAsync(string documento, CancellationToken cancellationToken = default)
    {
        var indice = await _cache.ObtenerAsync(cancellationToken);
        return indice.PorDocumento.TryGetValue(documento.Trim(), out var fila) ? fila.Persona : null;
    }

    public async Task<string?> ObtenerCorreoAsync(string documento, CancellationToken cancellationToken = default)
    {
        var indice = await _cache.ObtenerAsync(cancellationToken);
        return indice.PorDocumento.TryGetValue(documento.Trim(), out var fila) ? fila.Correo : null;
    }

    public async Task<IReadOnlyList<PersonaActiva>> ObtenerTodasAsync(CancellationToken cancellationToken = default)
        => (await _cache.ObtenerAsync(cancellationToken)).Personas;

    private sealed record Fila(string Documento, string NombreNormalizado, PersonaActiva Persona, string? Correo);

    private sealed class Indice
    {
        public Indice(IReadOnlyList<PersonaActivaFuente> fuente)
        {
            Filas = fuente
                .Where(p => !string.IsNullOrWhiteSpace(p.Documento))
                .GroupBy(p => p.Documento.Trim())
                .Select(g => g.First())
                .Select(p =>
                {
                    var correo = string.IsNullOrWhiteSpace(p.Correo) || !p.Correo.Contains('@') ? null : p.Correo.Trim();
                    var persona = new PersonaActiva(
                        p.Documento.Trim(), p.Nombre.Trim(), Limpiar(p.Cargo), Limpiar(p.Area), Limpiar(p.Subarea), correo is not null);
                    return new Fila(persona.Documento, NormalizadorTexto.Normalizar(persona.Nombre), persona, correo);
                })
                .OrderBy(f => f.Persona.Nombre, StringComparer.OrdinalIgnoreCase)
                .ToList();
            Personas = Filas.Select(f => f.Persona).ToList();
            PorDocumento = Filas.ToDictionary(f => f.Documento);
        }

        public IReadOnlyList<Fila> Filas { get; }
        public IReadOnlyList<PersonaActiva> Personas { get; }
        public IReadOnlyDictionary<string, Fila> PorDocumento { get; }

        private static string? Limpiar(string? texto) => string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
    }
}
