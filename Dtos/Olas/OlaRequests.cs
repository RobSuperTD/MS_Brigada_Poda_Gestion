using System.ComponentModel.DataAnnotations;

namespace BrigadaDePoda.Api.Dtos.Olas;

public class CrearOlaRequest
{
    [Required]
    [MaxLength(200)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Descripcion { get; set; }

    [Required]
    public DateOnly FechaInicio { get; set; }

    [Required]
    public DateOnly FechaFin { get; set; }

    public List<PoblacionFocoRequest> PoblacionFoco { get; set; } = new();

    /// <summary>Confirma el cierre de la ola en curso (reglas R-OLA-01..05).</summary>
    public bool ConfirmarCierre { get; set; }
}

public class EditarOlaRequest
{
    [MaxLength(200)]
    public string? Nombre { get; set; }

    [MaxLength(1000)]
    public string? Descripcion { get; set; }

    public DateOnly? FechaInicio { get; set; }

    public DateOnly? FechaFin { get; set; }

    public List<PoblacionFocoRequest>? PoblacionFoco { get; set; }
}

public class PoblacionFocoRequest
{
    [Required]
    public string Tipo { get; set; } = string.Empty;

    [Required]
    [MaxLength(150)]
    public string Valor { get; set; } = string.Empty;
}
