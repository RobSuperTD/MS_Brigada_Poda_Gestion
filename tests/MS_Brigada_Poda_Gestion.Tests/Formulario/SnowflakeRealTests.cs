using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Servicios.Externos.Formulario;
using BrigadaDePoda.Api.Servicios.Externos.Snowflake;
using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using Xunit.Abstractions;

namespace MS_Brigada_Poda_Gestion.Tests.Formulario;

/// <summary>
/// Prueba de humo <b>opcional</b> contra el Snowflake real (solo lectura). Solo corre si están definidas
/// <c>BDP_SF_ACCOUNT</c>, <c>BDP_SF_USER</c>, <c>BDP_SF_ROLE</c>, <c>BDP_SF_WAREHOUSE</c> y
/// <c>BDP_SF_KEYFILE</c>; en CI (sin variables) no hace nada. No imprime datos de personas.
/// </summary>
public class SnowflakeRealTests
{
    private readonly ITestOutputHelper _salida;

    public SnowflakeRealTests(ITestOutputHelper salida)
    {
        _salida = salida;
    }

    [Fact]
    public async Task LeeLaTablaRealYMapeaTodasLasRespuestas()
    {
        var cuenta = Environment.GetEnvironmentVariable("BDP_SF_ACCOUNT");
        if (string.IsNullOrEmpty(cuenta))
        {
            return; // prueba opcional
        }

        var opciones = new OpcionesSnowflake
        {
            Account = cuenta,
            User = Environment.GetEnvironmentVariable("BDP_SF_USER")!,
            Role = Environment.GetEnvironmentVariable("BDP_SF_ROLE")!,
            Warehouse = Environment.GetEnvironmentVariable("BDP_SF_WAREHOUSE")!,
            PrivateKeyFile = Environment.GetEnvironmentVariable("BDP_SF_KEYFILE")!
        };

        var cliente = new SnowflakeClient(Options.Create(opciones), new EntornoPrueba());
        var repositorio = new SnowflakeRespuestaFormularioRepository(
            cliente, Options.Create(opciones), Options.Create(new OpcionesPropuestas()),
            TimeProvider.System, NullLogger<SnowflakeRespuestaFormularioRepository>.Instance);

        var instantanea = await repositorio.ObtenerTodasAsync();

        instantanea.Desactualizada.Should().BeFalse();
        instantanea.Respuestas.Should().NotBeEmpty();
        instantanea.PorId.Count.Should().Be(instantanea.Respuestas.Count, "el ID de Forms es único");

        var mapeador = new MapeadorFormulario(new CalculadoraHoras(new Dictionary<string, decimal>()));
        var contenidos = instantanea.Respuestas.Select(r => mapeador.Mapear(r, CatalogosFormulario.Vacio)).ToList();

        _salida.WriteLine($"respuestas: {contenidos.Count}");
        _salida.WriteLine($"sin documento valido: {contenidos.Count(c => c.Autor.Documento is null)}");
        _salida.WriteLine($"datos incompletos: {contenidos.Count(c => c.DatosIncompletos)}");
        foreach (var grupo in contenidos.GroupBy(c => c.DecisionUsuario ?? "(sin mapear)").OrderBy(g => g.Key))
        {
            _salida.WriteLine($"decision usuario {grupo.Key}: {grupo.Count()}");
        }

        foreach (var grupo in contenidos.GroupBy(c => c.Frecuencia ?? "(sin mapear)").OrderBy(g => g.Key))
        {
            _salida.WriteLine($"frecuencia {grupo.Key}: {grupo.Count()}");
        }

        _salida.WriteLine($"horas/mes totales: {contenidos.Sum(c => c.HorasMes):0.##}");
        contenidos.Should().OnlyContain(c => c.Frecuencia != null, "las 4 frecuencias del formulario están mapeadas");
        contenidos.Should().OnlyContain(c => c.DecisionUsuario != null, "los 4 caminos sugeridos están mapeados");

        // Segunda lectura: debe salir del caché sin tocar Snowflake.
        var otra = await repositorio.ObtenerTodasAsync();
        otra.Should().BeSameAs(instantanea);
    }

    private sealed class EntornoPrueba : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Development";
        public string ApplicationName { get; set; } = "pruebas";
        public string ContentRootPath { get; set; } = Directory.GetCurrentDirectory();
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider { get; set; } = null!;
    }
}
