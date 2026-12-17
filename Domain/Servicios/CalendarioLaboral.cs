namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>
/// Calendario laboral de Colombia (tanda 4 §5.3). <b>Puro</b>: sin base de datos ni reloj. Día hábil = de lunes a viernes
/// que no sea festivo (Ley 51 de 1983: festivos fijos, los trasladados al lunes siguiente por la Ley Emiliani y los que
/// dependen de la Pascua). Los sábados no son laborables.
/// </summary>
public static class CalendarioLaboral
{
    /// <summary>Colombia no tiene horario de verano: Bogotá es siempre UTC−5.</summary>
    public static readonly TimeSpan DesfaseBogota = TimeSpan.FromHours(-5);

    public static bool EsFestivo(DateOnly fecha) => Festivos(fecha.Year).Contains(fecha);

    public static bool EsDiaHabil(DateOnly fecha)
        => fecha.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !EsFestivo(fecha);

    /// <summary>La misma fecha si es hábil; si no, el primer día hábil posterior (nunca uno anterior).</summary>
    public static DateOnly PrimerDiaHabilDesde(DateOnly fecha)
    {
        while (!EsDiaHabil(fecha))
        {
            fecha = fecha.AddDays(1);
        }

        return fecha;
    }

    /// <summary>La fecha del día en Bogotá para un instante UTC.</summary>
    public static DateOnly FechaEnBogota(DateTime instanteUtc)
        => DateOnly.FromDateTime(DateTime.SpecifyKind(instanteUtc, DateTimeKind.Utc).Add(DesfaseBogota));

    /// <summary>
    /// Fecha del seguimiento: el primer día hábil igual o posterior a «hoy + <paramref name="dias"/>» (hoy = el día en Bogotá), a la
    /// <paramref name="hora"/> de Bogotá, devuelta en UTC.
    /// </summary>
    public static DateTime FechaDeSeguimiento(DateTime ahoraUtc, int dias, TimeOnly hora)
    {
        var dia = PrimerDiaHabilDesde(FechaEnBogota(ahoraUtc).AddDays(dias));
        var local = dia.ToDateTime(hora);
        return DateTime.SpecifyKind(local - DesfaseBogota, DateTimeKind.Utc);
    }

    /// <summary>Los festivos de un año: fijos, trasladados al lunes (Emiliani) y los de Semana Santa.</summary>
    public static IReadOnlyCollection<DateOnly> Festivos(int anio)
    {
        var pascua = DomingoDePascua(anio);
        var lista = new List<DateOnly>
        {
            // Fijos.
            new(anio, 1, 1), new(anio, 5, 1), new(anio, 7, 20), new(anio, 8, 7), new(anio, 12, 8), new(anio, 12, 25),
            // Semana Santa (no se trasladan).
            pascua.AddDays(-3), pascua.AddDays(-2),
            // Dependen de la Pascua y pasan al lunes siguiente: Ascensión, Corpus Christi y Sagrado Corazón.
            ALunes(pascua.AddDays(39)), ALunes(pascua.AddDays(60)), ALunes(pascua.AddDays(68))
        };

        // Ley Emiliani: si no caen en lunes, pasan al lunes siguiente.
        foreach (var (mes, dia) in new[] { (1, 6), (3, 19), (6, 29), (8, 15), (10, 12), (11, 1), (11, 11) })
        {
            lista.Add(ALunes(new DateOnly(anio, mes, dia)));
        }

        return lista;
    }

    /// <summary>El mismo día si es lunes; si no, el lunes siguiente.</summary>
    private static DateOnly ALunes(DateOnly fecha)
        => fecha.AddDays((8 - (int)fecha.DayOfWeek) % 7);

    /// <summary>Domingo de Pascua (calendario gregoriano, algoritmo de Meeus/Jones/Butcher).</summary>
    public static DateOnly DomingoDePascua(int anio)
    {
        var a = anio % 19;
        var b = anio / 100;
        var c = anio % 100;
        var d = b / 4;
        var e = b % 4;
        var f = (b + 8) / 25;
        var g = (b - f + 1) / 3;
        var h = (19 * a + b - d - g + 15) % 30;
        var i = c / 4;
        var k = c % 4;
        var l = (32 + 2 * e + 2 * i - h - k) % 7;
        var m = (a + 11 * h + 22 * l) / 451;
        var mes = (h + l - 7 * m + 114) / 31;
        var dia = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(anio, mes, dia);
    }
}
