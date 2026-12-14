namespace BrigadaDePoda.Api.Servicios.Externos.Personas;

/// <summary>
/// Personas sintéticas para desarrollo y pruebas: los autores del mock de respuestas del formulario
/// (cédulas <c>1000000001</c> a <c>1000000016</c>) y cinco líderes. <b>No son personas reales.</b>
/// </summary>
public sealed class MockPersonasActivasFuente : IPersonasActivasFuente
{
    public static readonly IReadOnlyList<PersonaActivaFuente> Personas = Construir();

    public Task<IReadOnlyList<PersonaActivaFuente>> CargarAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(Personas);

    private static IReadOnlyList<PersonaActivaFuente> Construir()
    {
        var lista = new List<PersonaActivaFuente>();

        for (var i = 1; i <= 16; i++)
        {
            // La mitad sin correo, como en la realidad (solo ~15 % de los activos lo tiene).
            lista.Add(new PersonaActivaFuente(
                $"10000000{i:00}",
                $"Persona Sintética {i:00}",
                i % 3 == 0 ? "ANALISTA DE PROCESOS" : "COLABORADOR DE PLANTA",
                i % 2 == 0 ? "PRODUCCION" : "CADENA DE SUMINISTROS",
                i % 2 == 0 ? "PRODUCCION SUPER" : "LOGISTICA DE ALMACENAMIENTO",
                i % 2 == 0 ? $"persona{i:00}@ejemplo.invalid" : null));
        }

        for (var i = 1; i <= 5; i++)
        {
            lista.Add(new PersonaActivaFuente(
                $"10000001{i:00}",
                $"Líder Sintético {i}",
                i % 2 == 0 ? "JEFE DE PRODUCCION" : "COORDINADOR DE PLANEACION",
                i % 2 == 0 ? "PRODUCCION" : "GESTION ESTRATEGICA",
                i % 2 == 0 ? "PRODUCCION SUPER" : "PLANEACION ESTRATEGICA",
                $"lider{i}@ejemplo.invalid"));
        }

        return lista;
    }
}
