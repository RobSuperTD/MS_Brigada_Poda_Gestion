using BrigadaDePoda.Api.Domain.Servicios;
using FluentAssertions;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Dominio;

/// <summary>Calendario laboral de Colombia y fecha del seguimiento (tanda 4 §5.3).</summary>
public class CalendarioLaboralTests
{
    private static DateOnly D(int a, int m, int d) => new(a, m, d);

    [Theory]
    [InlineData(2026, 4, 5)]
    [InlineData(2027, 3, 28)]
    [InlineData(2028, 4, 16)]
    public void DomingoDePascua_CoincideConElCalendario(int anio, int mes, int dia)
        => CalendarioLaboral.DomingoDePascua(anio).Should().Be(D(anio, mes, dia));

    [Fact]
    public void Festivos2026_SonLosOficialesDeColombia()
    {
        var esperados = new[]
        {
            D(2026, 1, 1), D(2026, 1, 12), D(2026, 3, 23), D(2026, 4, 2), D(2026, 4, 3), D(2026, 5, 1), D(2026, 5, 18),
            D(2026, 6, 8), D(2026, 6, 15), D(2026, 6, 29), D(2026, 7, 20), D(2026, 8, 7), D(2026, 8, 17), D(2026, 10, 12),
            D(2026, 11, 2), D(2026, 11, 16), D(2026, 12, 8), D(2026, 12, 25)
        };

        CalendarioLaboral.Festivos(2026).Should().BeEquivalentTo(esperados);
    }

    [Fact]
    public void Festivos2027_SonLosOficialesDeColombia()
    {
        var esperados = new[]
        {
            D(2027, 1, 1), D(2027, 1, 11), D(2027, 3, 22), D(2027, 3, 25), D(2027, 3, 26), D(2027, 5, 1), D(2027, 5, 10),
            D(2027, 5, 31), D(2027, 6, 7), D(2027, 7, 5), D(2027, 7, 20), D(2027, 8, 7), D(2027, 8, 16), D(2027, 10, 18),
            D(2027, 11, 1), D(2027, 11, 15), D(2027, 12, 8), D(2027, 12, 25)
        };

        CalendarioLaboral.Festivos(2027).Should().BeEquivalentTo(esperados);
    }

    [Theory]
    [InlineData(2026, 12, 14, true)]    // lunes
    [InlineData(2026, 12, 12, false)]   // sábado
    [InlineData(2026, 12, 13, false)]   // domingo
    [InlineData(2026, 12, 8, false)]    // festivo entre semana
    [InlineData(2027, 3, 25, false)]    // Jueves Santo
    [InlineData(2027, 1, 13, true)]
    public void EsDiaHabil_LunesAViernesQueNoSeaFestivo(int a, int m, int d, bool esperado)
        => CalendarioLaboral.EsDiaHabil(D(a, m, d)).Should().Be(esperado);

    [Theory]
    [InlineData(2027, 1, 13, 2027, 1, 13)]   // hábil: el mismo día
    [InlineData(2027, 1, 9, 2027, 1, 12)]    // sábado → lunes 11 es festivo (Reyes) → martes 12
    [InlineData(2027, 1, 10, 2027, 1, 12)]   // domingo → igual
    [InlineData(2026, 12, 19, 2026, 12, 21)] // sábado → lunes
    [InlineData(2026, 12, 20, 2026, 12, 21)] // domingo → lunes
    [InlineData(2026, 12, 25, 2026, 12, 28)] // viernes festivo → lunes
    [InlineData(2027, 3, 25, 2027, 3, 29)]   // Jueves Santo → Viernes Santo, fin de semana → lunes 29
    public void PrimerDiaHabilDesde_NuncaVaHaciaAtras(int a, int m, int d, int ea, int em, int ed)
        => CalendarioLaboral.PrimerDiaHabilDesde(D(a, m, d)).Should().Be(D(ea, em, ed));

    [Fact]
    public void FechaDeSeguimiento_EsHoyMas30DiasEnElPrimerDiaHabil_A9DeBogotaEnUtc()
    {
        // Lunes 2026-12-14 07:00 en Bogotá: +30 = miércoles 2027-01-13, hábil. 09:00 de Bogotá = 14:00 UTC.
        var fecha = CalendarioLaboral.FechaDeSeguimiento(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc), 30, new TimeOnly(9, 0));

        fecha.Should().Be(new DateTime(2027, 1, 13, 14, 0, 0, DateTimeKind.Utc));
        fecha.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void FechaDeSeguimiento_ElDiaDeHoyEsElDeBogota_NoElDeUtc()
    {
        // 2026-12-15 02:00 UTC todavía es 2026-12-14 21:00 en Bogotá: +30 = 2027-01-13.
        var fecha = CalendarioLaboral.FechaDeSeguimiento(new DateTime(2026, 12, 15, 2, 0, 0, DateTimeKind.Utc), 30, new TimeOnly(9, 0));

        fecha.Should().Be(new DateTime(2027, 1, 13, 14, 0, 0, DateTimeKind.Utc));
    }

    [Theory]
    [InlineData(2026, 11, 9, 2026, 12, 9)]    // +30 = miércoles 9 dic: hábil
    [InlineData(2026, 11, 28, 2026, 12, 28)]  // +30 = lunes 28 dic: hábil
    [InlineData(2026, 11, 25, 2026, 12, 28)]  // +30 = viernes 25 dic (festivo) → lunes 28
    [InlineData(2026, 11, 22, 2026, 12, 22)]  // +30 = martes 22 dic: hábil
    public void FechaDeSeguimiento_SiemprePasaDeLos30Dias(int a, int m, int d, int ea, int em, int ed)
    {
        var fecha = CalendarioLaboral.FechaDeSeguimiento(new DateTime(a, m, d, 17, 0, 0, DateTimeKind.Utc), 30, new TimeOnly(9, 0));

        CalendarioLaboral.FechaEnBogota(fecha).Should().Be(D(ea, em, ed));
        CalendarioLaboral.FechaEnBogota(fecha).Should().BeOnOrAfter(D(a, m, d).AddDays(30));
    }
}
