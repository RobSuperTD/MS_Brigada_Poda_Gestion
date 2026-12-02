namespace BrigadaDePoda.Api.Seguridad;

/// <summary>Permisos de la aplicación (fuente única de la autorización).</summary>
public static class Permisos
{
    public const string PropuestaCrear = "propuesta.crear";
    public const string PropuestaLeerPropia = "propuesta.leer.propia";
    public const string PropuestaEditarPropia = "propuesta.editar.propia";
    public const string PropuestaLeerTodas = "propuesta.leer.todas";
    public const string PropuestaGestionar = "propuesta.gestionar";
    public const string PropuestaLeerEquipo = "propuesta.leer.equipo";
    public const string PropuestaAprobar = "propuesta.aprobar";
    public const string OlaGestionar = "ola.gestionar";
    public const string EstadisticaLeerPropia = "estadistica.leer.propia";
    public const string EstadisticaLeerBacklog = "estadistica.leer.backlog";
    public const string CatalogoLeer = "catalogo.leer";
    public const string CatalogoGestionar = "catalogo.gestionar";
}
