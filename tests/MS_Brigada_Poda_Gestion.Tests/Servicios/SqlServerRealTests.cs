using BrigadaDePoda.Api.Servicios.Externos.Brigada;
using BrigadaDePoda.Api.Servicios.Externos.Organizacion;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Xunit.Abstractions;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>
/// Prueba de humo <b>opcional</b> contra el SQL Server real (solo lectura): estructura de jefes y miembros de
/// la brigada. Solo corre si está definida <c>BDP_SQL_CONN</c>; en CI no hace nada. Imprime solo conteos.
/// </summary>
public class SqlServerRealTests
{
    private readonly ITestOutputHelper _salida;

    public SqlServerRealTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    private static IConfiguration? Configuracion()
    {
        var cadena = Environment.GetEnvironmentVariable("BDP_SQL_CONN");
        return string.IsNullOrEmpty(cadena)
            ? null
            : new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["ConnectionStrings:SqlServer"] = cadena }).Build();
    }

    [Fact]
    public async Task LaEstructuraDeJefes_SeLeeDeLaVistaReal()
    {
        var configuracion = Configuracion();
        if (configuracion is null)
        {
            return;
        }

        var vinculos = await new SqlServerEstructuraFuente(configuracion).CargarAsync();

        _salida.WriteLine($"vinculos: {vinculos.Count}, lideres distintos: {vinculos.Select(v => v.DocumentoLider).Distinct().Count()}");
        vinculos.Should().NotBeEmpty();
        vinculos.Select(v => v.DocumentoColaborador).Should().OnlyHaveUniqueItems("la vista devuelve una fila por colaborador");
        vinculos.Should().OnlyContain(v => v.DocumentoColaborador != v.DocumentoLider);
    }

    [Fact]
    public async Task LosMiembrosDeLaBrigada_SeLeenDeSuperIdentity()
    {
        var configuracion = Configuracion();
        if (configuracion is null)
        {
            return;
        }

        var fuente = new SqlServerMiembrosBrigadaFuente(configuracion, NullLogger<SqlServerMiembrosBrigadaFuente>.Instance);

        var miembros = await fuente.CargarAsync();

        _salida.WriteLine($"miembros de la brigada: {miembros.Count}");
        miembros.Should().NotBeEmpty("el rol 303 ya tiene personas asignadas");
        miembros.Should().OnlyContain(m => m.Documento.All(char.IsDigit) && m.Nombre.Length > 0);
    }
}
