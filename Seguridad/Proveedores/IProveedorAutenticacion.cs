using Microsoft.AspNetCore.Authentication;

namespace BrigadaDePoda.Api.Seguridad.Proveedores;

/// <summary>
/// Proveedor de autenticación de la aplicación.
/// <para>
/// El patrón permite cambiar el mecanismo de sesión sin tocar el resto del código: la API
/// consume siempre los mismos contratos (<c>ICurrentUser</c>, <c>IIdentityService</c> e
/// <c>IOrganizacionService</c>) y el proveedor decide quién los resuelve.
/// </para>
/// <para>
/// Proveedores disponibles:
/// <list type="bullet">
/// <item><description><see cref="ProveedorAutenticacionFake"/>: usuarios simulados para
/// desarrollo local (no depende de SuperIdentity).</description></item>
/// <item><description><see cref="ProveedorAutenticacionSuperIdentity"/>: la autenticación real
/// con tokens de SuperIdentity (JWT + JWKS).</description></item>
/// </list>
/// Se elige con la configuración <c>Auth:Proveedor</c>.
/// </para>
/// </summary>
public interface IProveedorAutenticacion
{
    /// <summary>Nombre del proveedor (<c>fake</c> o <c>superidentity</c>).</summary>
    string Nombre { get; }

    /// <summary>Esquema de autenticación por defecto que registra el proveedor.</summary>
    string Esquema { get; }

    /// <summary>
    /// Registra el esquema de autenticación del proveedor.
    /// </summary>
    void ConfigurarEsquema(AuthenticationBuilder builder, IConfiguration configuracion);

    /// <summary>
    /// Registra (o ajusta) los servicios que dependen del proveedor: la identidad y la
    /// estructura organizacional que alimentan las políticas de autorización.
    /// </summary>
    void ConfigurarServicios(IServiceCollection services, IConfiguration configuracion);
}

/// <summary>Selección del proveedor de autenticación a partir de la configuración.</summary>
public static class SeleccionProveedorAutenticacion
{
    public const string ClaveProveedor = "Auth:Proveedor";
    public const string ProveedorFake = "fake";
    public const string ProveedorSuperIdentity = "superidentity";

    /// <summary>
    /// Devuelve el proveedor configurado. Por defecto es SuperIdentity; el proveedor fake
    /// solo puede activarse en desarrollo (para no exponer usuarios simulados en producción).
    /// </summary>
    public static IProveedorAutenticacion Seleccionar(IConfiguration configuracion, bool esDesarrollo)
    {
        var nombre = configuracion.GetValue(ClaveProveedor, ProveedorSuperIdentity)?.Trim().ToLowerInvariant()
                     ?? ProveedorSuperIdentity;

        return nombre switch
        {
            ProveedorFake when esDesarrollo => new ProveedorAutenticacionFake(),
            ProveedorFake => throw new InvalidOperationException(
                "El proveedor de autenticación 'fake' solo puede activarse en ambientes de desarrollo."),
            _ => new ProveedorAutenticacionSuperIdentity()
        };
    }
}
