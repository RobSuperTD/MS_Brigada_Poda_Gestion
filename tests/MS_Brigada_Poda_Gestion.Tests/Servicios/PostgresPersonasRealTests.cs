using BrigadaDePoda.Api.Servicios.Externos.Personas;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;
using Xunit.Abstractions;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>
/// Prueba de humo <b>opcional</b> de la base de empleados real (PostgreSQL, solo lectura). Solo corre si está
/// definida <c>BDP_PG_PERSONAS</c> (cadena de conexión); en CI no hace nada. Imprime solo conteos, nunca datos personales.
/// </summary>
public class PostgresPersonasRealTests
{
    private readonly ITestOutputHelper _salida;

    public PostgresPersonasRealTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    [Fact]
    public async Task LaConsultaDeActivos_FuncionaContraLaTablaReal()
    {
        var cadena = Environment.GetEnvironmentVariable("BDP_PG_PERSONAS");
        if (string.IsNullOrEmpty(cadena))
        {
            return;
        }

        var configuracion = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:PersonasActivas"] = cadena })
            .Build();

        var personas = await new PostgresPersonasActivasFuente(configuracion).CargarAsync();

        _salida.WriteLine($"activos: {personas.Count}; con correo: {personas.Count(p => !string.IsNullOrWhiteSpace(p.Correo))}");
        personas.Should().NotBeEmpty();
        personas.Select(p => p.Documento).Should().OnlyHaveUniqueItems("es la última foto, una fila por persona");
        personas.Should().OnlyContain(p => !string.IsNullOrWhiteSpace(p.Documento) && !string.IsNullOrWhiteSpace(p.Nombre));
    }
}
