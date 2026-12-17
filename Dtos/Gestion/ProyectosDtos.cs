using System.ComponentModel.DataAnnotations;

namespace BrigadaDePoda.Api.Dtos.Gestion;

public sealed class TipoProyectoRequest
{
    [Required]
    [MaxLength(120)]
    public string Label { get; set; } = string.Empty;
}

public sealed record TipoProyectoResponse(long Id, string Codigo, string Label, bool Semilla, bool Activo);

public sealed class ProyectoRequest
{
    [Required]
    [MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    public long IdTipoProyecto { get; set; }

    /// <summary>Líder responsable: obligatorio, una persona del personal activo.</summary>
    [Required]
    public string DocumentoLider { get; set; } = string.Empty;
}

public sealed record ProyectoDetalleResponse(
    long Id, string Nombre, long IdTipoProyecto, string Tipo, string TipoEtiqueta,
    string? DocumentoLider, string? NombreLider, bool Activo, int Propuestas);

public sealed class SeguimientoRequest
{
    /// <summary>ID de Forms de la propuesta. Exactamente uno de <c>idPropuesta</c> o <c>idProyecto</c>.</summary>
    public long? IdPropuesta { get; set; }

    public long? IdProyecto { get; set; }

    [Required]
    [MaxLength(200)]
    public string Titulo { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Descripcion { get; set; }

    public DateTime FechaProgramada { get; set; }

    /// <summary>Responsable (miembro de la brigada); por defecto quien lo crea.</summary>
    public string? DocumentoResponsable { get; set; }
}

public sealed class SeguimientoEstadoRequest
{
    /// <summary><c>realizado</c> o <c>cancelado</c>.</summary>
    [Required]
    public string Estado { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Resultado { get; set; }
}

public sealed record SeguimientoResponse(
    long Id,
    string Tipo,
    long? IdPropuesta,
    long? IdProyecto,
    string? Proyecto,
    string Titulo,
    string? Descripcion,
    DateTime FechaProgramada,
    string Estado,
    string? Resultado,
    string? DocumentoResponsable,
    string? NombreResponsable,
    bool IncluyeLider,
    string Origen);
