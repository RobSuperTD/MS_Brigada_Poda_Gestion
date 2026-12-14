using Microsoft.AspNetCore.Authentication;

namespace BrigadaDePoda.Api.Seguridad.Proveedores;

/// <summary>Roles de negocio que puede tener un usuario simulado.</summary>
public static class RolUsuarioSimulado
{
    /// <summary>Colaborador sin responsabilidades adicionales.</summary>
    public const string Colaborador = "COLABORADOR";

    /// <summary>Miembro del Comité de Poda.</summary>
    public const string Comite = "COMITE";

    /// <summary>Jefe inmediato: puede revisar y decidir sobre las propuestas de su equipo.</summary>
    public const string Jefe = "JEFE";

    /// <summary>Jefe inmediato que además integra el Comité de Poda.</summary>
    public const string JefeYComite = "JEFE_COMITE";
}

/// <summary>
/// Usuario simulado del proveedor fake. Reúne **toda** la información que la app necesita
/// de una persona: identidad, rol, permisos y posición en la estructura organizacional.
/// </summary>
public class UsuarioSimulado
{
    /// <summary>Número de documento (identificador de la persona).</summary>
    public string Documento { get; set; } = string.Empty;

    /// <summary>Nombre completo.</summary>
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Correo corporativo.</summary>
    public string? Correo { get; set; }

    /// <summary>Cargo o rol en la organización.</summary>
    public string? Cargo { get; set; }

    /// <summary>Nivel jerárquico (contribuyente individual, líder de procesos, ...).</summary>
    public string? Nivel { get; set; }

    /// <summary>Área a la que pertenece.</summary>
    public string? Area { get; set; }

    /// <summary>Subárea a la que pertenece.</summary>
    public string? Subarea { get; set; }

    /// <summary>Rol de negocio (ver <see cref="RolUsuarioSimulado"/>).</summary>
    public string Rol { get; set; } = RolUsuarioSimulado.Colaborador;

    /// <summary>
    /// Indica que integra el Comité de Poda. Habilita las políticas de lectura y gestión
    /// del backlog, la clasificación y la administración de olas.
    /// </summary>
    public bool EsMiembroComite { get; set; }

    /// <summary>Documento del jefe inmediato (para colaboradores).</summary>
    public string? DocumentoJefe { get; set; }

    /// <summary>Documentos de los colaboradores a cargo (para jefes).</summary>
    public List<string> Colaboradores { get; set; } = new();

    /// <summary>Permisos effective de la persona (si se omiten, se derivan del rol).</summary>
    public List<string> Permisos { get; set; } = new();

    /// <summary>Indica si el usuario tiene colaboradores a cargo.</summary>
    public bool EsJefe => Colaboradores.Count > 0;
}

/// <summary>Configuración del proveedor de autenticación fake.</summary>
public class OpcionesAutenticacionFake : AuthenticationSchemeOptions
{
    /// <summary>Sección de configuración donde viven los usuarios simulados.</summary>
    public const string Seccion = "Auth:Fake";

    /// <summary>Documento del usuario con el que se entra por defecto.</summary>
    public string UsuarioPorDefecto { get; set; } = string.Empty;

    /// <summary>
    /// Permite cambiar de usuario simulado con la cabecera <c>X-Usuario-Fake</c>
    /// (solo en desarrollo).
    /// </summary>
    public bool PermitirCambioPorCabecera { get; set; } = true;

    /// <summary>Usuarios simulados disponibles.</summary>
    public List<UsuarioSimulado> Usuarios { get; set; } = new();

    /// <summary>
    /// Clave con la que se firma el token de sesion del proveedor fake (HMAC-SHA256).
    /// Es solo de desarrollo: no se usa ni se valida contra SuperIdentity.
    /// </summary>
    public string ClaveFirma { get; set; } = string.Empty;

    /// <summary>Horas de vigencia del token de sesion del proveedor fake.</summary>
    public int HorasVigencia { get; set; } = 8;

    /// <summary>Busca un usuario por documento.</summary>
    public UsuarioSimulado? Buscar(string documento)
        => Usuarios.FirstOrDefault(u => string.Equals(u.Documento, documento?.Trim(), StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Permisos efectivos del usuario: los declarados o, si no hay, los que se derivan
    /// de su rol de negocio.
    /// </summary>
    public IReadOnlyList<string> PermisosDe(UsuarioSimulado usuario)
    {
        if (usuario.Permisos.Count > 0)
        {
            return usuario.Permisos;
        }

        return usuario.Rol switch
        {
            RolUsuarioSimulado.Comite => PermisosPorDefecto.Comite,
            RolUsuarioSimulado.Jefe => PermisosPorDefecto.Jefe,
            RolUsuarioSimulado.JefeYComite => PermisosPorDefecto.JefeYComite,
            _ => PermisosPorDefecto.Colaborador
        };
    }
}

/// <summary>Permisos que se derivan del rol de negocio del usuario simulado.</summary>
public static class PermisosPorDefecto
{
    /// <summary>Permisos de un colaborador: radicar y seguir sus propias propuestas.</summary>
    public static readonly IReadOnlyList<string> Colaborador = new[]
    {
        Permisos.PropuestaCrear,
        Permisos.PropuestaLeerPropia,
        Permisos.PropuestaEditarPropia,
        Permisos.EstadisticaLeerPropia,
        Permisos.CatalogoLeer,
        CodigosPermiso.GestionarPropuestasPodaLider
    };

    /// <summary>Permisos de un jefe inmediato: revisar y decidir sobre su equipo.</summary>
    public static readonly IReadOnlyList<string> Jefe = new[]
    {
        Permisos.PropuestaCrear,
        Permisos.PropuestaLeerPropia,
        Permisos.PropuestaEditarPropia,
        Permisos.PropuestaLeerEquipo,
        Permisos.PropuestaAprobar,
        Permisos.EstadisticaLeerPropia,
        Permisos.CatalogoLeer,
        CodigosPermiso.GestionarPropuestasPodaLider
    };

    /// <summary>Permisos de un miembro del Comité de Poda.</summary>
    public static readonly IReadOnlyList<string> Comite = new[]
    {
        Permisos.PropuestaCrear,
        Permisos.PropuestaLeerPropia,
        Permisos.PropuestaEditarPropia,
        Permisos.PropuestaLeerTodas,
        Permisos.PropuestaGestionar,
        Permisos.EstadisticaLeerPropia,
        Permisos.EstadisticaLeerBacklog,
        Permisos.OlaGestionar,
        Permisos.CatalogoLeer,
        Permisos.CatalogoGestionar,
        CodigosPermiso.GestionarPropuestasPoda,
        CodigosPermiso.GestionarPropuestasPodaLider
    };

    /// <summary>
    /// Permisos de un jefe inmediato que además integra el Comité de Poda:
    /// la unión de ambos conjuntos.
    /// </summary>
    public static readonly IReadOnlyList<string> JefeYComite = Jefe
        .Concat(Comite)
        .Distinct()
        .ToArray();
}
