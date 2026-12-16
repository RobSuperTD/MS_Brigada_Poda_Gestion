using Microsoft.Extensions.Options;

using BrigadaDePoda.Api.Seguridad.Proveedores;

namespace BrigadaDePoda.Api.Servicios.Externos.Mocks;

/// <summary>
/// Identidad de los usuarios simulados. Los datos salen de la misma lista que usa el
/// proveedor de autenticación fake (<c>Auth:Fake:Usuarios</c>), de modo que el rol, el
/// Comité y los datos de la persona nunca se contradicen.
/// </summary>
public class IdentidadFakeService : IIdentityService
{
    private readonly OpcionesAutenticacionFake _opciones;

    public IdentidadFakeService(IOptions<OpcionesAutenticacionFake> opciones)
    {
        _opciones = opciones.Value;
    }

    public Task<PersonaIdentidad?> ObtenerPersonaAsync(string documento, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(documento))
        {
            return Task.FromResult<PersonaIdentidad?>(null);
        }

        var usuario = _opciones.Buscar(documento);
        if (usuario is not null)
        {
            return Task.FromResult<PersonaIdentidad?>(new PersonaIdentidad
            {
                Documento = usuario.Documento,
                Nombre = usuario.Nombre,
                Correo = usuario.Correo,
                Cargo = usuario.Cargo,
                Nivel = usuario.Nivel,
                Area = usuario.Area,
                Subarea = usuario.Subarea,
                EsMiembroComite = usuario.EsMiembroComite
            });
        }

        // Documento desconocido: identidad minima para no bloquear el flujo.
        return Task.FromResult<PersonaIdentidad?>(new PersonaIdentidad
        {
            Documento = documento,
            Nombre = $"Colaborador {documento}",
            EsMiembroComite = EsMiembroComite(documento)
        });
    }

    public Task<bool> EsMiembroComiteAsync(string documento, CancellationToken cancellationToken = default)
        => Task.FromResult(EsMiembroComite(documento));

    public Task<IReadOnlyList<string>> ObtenerDocumentosPorAreaAsync(
        string? area,
        string? subarea,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(area) && string.IsNullOrWhiteSpace(subarea))
        {
            return Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        }

        var documentos = _opciones.Usuarios
            .Where(usuario => (string.IsNullOrWhiteSpace(area)
                               || string.Equals(usuario.Area, area.Trim(), StringComparison.OrdinalIgnoreCase))
                           && (string.IsNullOrWhiteSpace(subarea)
                               || string.Equals(usuario.Subarea, subarea.Trim(), StringComparison.OrdinalIgnoreCase)))
            .Select(usuario => usuario.Documento)
            .ToList();

        return Task.FromResult<IReadOnlyList<string>>(documentos);
    }

    private bool EsMiembroComite(string documento)
        => _opciones.Usuarios.Any(u => u.EsMiembroComite
                                      && string.Equals(u.Documento, documento, StringComparison.OrdinalIgnoreCase));
}

/// <summary>
/// Estructura organizacional de los usuarios simulados: quién es jefe de quién.
/// Sale de la misma lista que usa el proveedor de autenticación fake.
/// </summary>
public class OrganizacionFakeService : IOrganizacionService
{
    private readonly OpcionesAutenticacionFake _opciones;

    public OrganizacionFakeService(IOptions<OpcionesAutenticacionFake> opciones)
    {
        _opciones = opciones.Value;
    }

    public Task<bool> EsJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
        => Task.FromResult(EsJefe(documento));

    public Task<string?> ResolverJefeInmediatoAsync(string documento, CancellationToken cancellationToken = default)
    {
        var jefe = _opciones.Usuarios
            .Where(usuario => usuario.Colaboradores.Contains(documento, StringComparer.OrdinalIgnoreCase))
            .Select(usuario => usuario.Documento)
            .FirstOrDefault();

        return Task.FromResult(jefe);
    }

    public Task<IReadOnlyList<string>> ObtenerDocumentosColaboradoresAsync(
        string documentoJefe,
        CancellationToken cancellationToken = default)
    {
        var jefe = _opciones.Buscar(documentoJefe);
        return Task.FromResult<IReadOnlyList<string>>(jefe?.Colaboradores ?? new List<string>());
    }

    public Task<IReadOnlyList<VinculoOrganizacional>> ObtenerEstructuraAsync(CancellationToken cancellationToken = default)
    {
        var vinculos = new List<VinculoOrganizacional>();

        foreach (var usuario in _opciones.Usuarios)
        {
            vinculos.Add(new VinculoOrganizacional
            {
                Documento = usuario.Documento,
                DocumentoJefeInmediato = usuario.DocumentoJefe,
                EsJefe = usuario.EsJefe
            });
        }

        return Task.FromResult<IReadOnlyList<VinculoOrganizacional>>(vinculos);
    }

    public Task<IReadOnlyList<string>> ObtenerDocumentosLideresAsync(CancellationToken cancellationToken = default)
        => Task.FromResult<IReadOnlyList<string>>(_opciones.Usuarios
            .Where(usuario => usuario.EsJefe)
            .Select(usuario => usuario.Documento)
            .Distinct()
            .ToList());

    public Task<IReadOnlyList<AreaOrganizacional>> ObtenerAreasAsync(CancellationToken cancellationToken = default)
    {
        var areas = EstructuraOrganizacionalMock.Areas
            .Select(area => new AreaOrganizacional
            {
                Area = area.Area,
                Label = area.Label,
                Subareas = area.Subareas
                    .Select(subarea => new SubareaOrganizacional
                    {
                        Subarea = subarea.Item1,
                        Label = subarea.Item2
                    })
                    .ToList()
            })
            .ToList();

        return Task.FromResult<IReadOnlyList<AreaOrganizacional>>(areas);
    }

    private bool EsJefe(string documento)
        => _opciones.Usuarios.Any(u => u.EsJefe
                                      && string.Equals(u.Documento, documento, StringComparison.OrdinalIgnoreCase));
}
