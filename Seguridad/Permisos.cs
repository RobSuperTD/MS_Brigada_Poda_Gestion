namespace BrigadaDePoda.Api.Seguridad;

/// <summary>Permisos de la aplicación (fuente única de la autorización).</summary>
public static class Permisos
{
    public const string PropuestaCrear = "propuesta.crear";
    public const string PropuestaLeerPropia = "propuesta.leer.propia";
    public const string PropuestaEditarPropia = "propuesta.editar.propia";
    public const string PropuestaLeerTodas = "propuesta.leer.todas";
    public const string PropuestaGestionar = "propuesta.gestionar";

    /// <summary>Líder de propuestas (permiso 924): lo que ve y decide un líder sobre las suyas.</summary>
    public const string PropuestaGestionarLider = "propuesta.gestionar_lider";
    public const string PropuestaLeerEquipo = "propuesta.leer.equipo";
    public const string PropuestaAprobar = "propuesta.aprobar";
    public const string OlaGestionar = "ola.gestionar";
    public const string EstadisticaLeerPropia = "estadistica.leer.propia";
    public const string EstadisticaLeerBacklog = "estadistica.leer.backlog";
    public const string CatalogoLeer = "catalogo.leer";
    public const string CatalogoGestionar = "catalogo.gestionar";
}

/// <summary>
/// Permisos de SuperIdentity, aplicación 58, por su <b>código</b> (tanda 3 §2.1). Llegan en el claim
/// <c>permisos</c> y al frontend en <c>GET /api/me</c>; el backend autoriza solo por permisos, nunca por el
/// nombre del rol.
/// </summary>
public static class CodigosPermiso
{
    /// <summary>#923: gestión completa de propuestas (brigada y administrador).</summary>
    public const string GestionarPropuestasPoda = "GESTIONAR_PROPUESTAS_PODA";

    /// <summary>#924: gestión limitada, como líder (todos los roles de la aplicación).</summary>
    public const string GestionarPropuestasPodaLider = "GESTIONAR_PROPUESTAS_PODA_LIDER";

    /// <summary>
    /// El token de SuperIdentity trae los permisos como <b>ids numéricos</b> (<c>"permisos":[890,924]</c>), no como
    /// códigos. Estos son los de esta aplicación (verificados en un token real el 2026-12-14).
    /// </summary>
    public const string IdGestionarPropuestasPoda = "923";
    public const string IdGestionarPropuestasPodaLider = "924";
}

/// <summary>Nombres de los roles de SuperIdentity (informativos: no se autoriza por ellos).</summary>
public static class NombresRol
{
    public const string Administrador = "Administrador";
    public const string MiembroBrigada = "Miembro de brigada";
    public const string Colaborador = "Colaborador";
}
