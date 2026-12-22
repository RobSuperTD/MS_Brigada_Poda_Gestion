using BrigadaDePoda.Api.Domain.Formulario;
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

/// <summary>Mover proyectos a otro tipo (tanda 4, R-PRY-06): los proyectos y el tipo de destino.</summary>
public sealed class MoverTipoRequest
{
    [Required]
    [MinLength(1)]
    public List<long> Ids { get; set; } = new();

    public long IdTipoProyecto { get; set; }
}

public sealed record ProyectoDetalleResponse(
    long Id, string Nombre, long IdTipoProyecto, string Tipo, string TipoEtiqueta,
    string? DocumentoLider, string? NombreLider, bool Activo, int Propuestas);

public sealed class SeguimientoRequest
{
    /// <summary>ID de respuesta (texto) de la propuesta (obligatorio). <c>idProyecto</c> solo vale con el flag <c>SeguimientosProyecto</c> encendido.</summary>
    public string? IdPropuesta
    {
        get => _idPropuesta;
        set => _idPropuesta = IdRespuesta.Normalizar(value);
    }

    private string? _idPropuesta;

    public long? IdProyecto { get; set; }

    /// <summary>Si el seguimiento involucra al líder de la propuesta (R-SEG-08): el líder lo ve, en solo lectura.</summary>
    public bool IncluyeLider { get; set; }

    [Required]
    [MaxLength(200)]
    public string Titulo { get; set; } = string.Empty;

    [MaxLength(4000)]
    public string? Descripcion { get; set; }

    public DateTime FechaProgramada { get; set; }

    /// <summary>Se ignora en los seguimientos de propuesta: el responsable es el de la propuesta (R-SEG-08).</summary>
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
    string? IdPropuesta,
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
