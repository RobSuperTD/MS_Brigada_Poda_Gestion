using BrigadaDePoda.Api.Domain.Formulario;

namespace BrigadaDePoda.Api.Servicios.Externos.Formulario;

/// <summary>
/// Respuestas sintéticas para desarrollo y pruebas (tanda 3 §3.3): 20 filas con la forma real de
/// <c>MAN_BDP_RESPUESTA_FORMULARIO</c> y los casos borde observados (cédula con texto, tipo de situación
/// libre, herramientas libres, <c>veces = 0</c>, «No sé»). <b>No contienen datos de personas reales.</b>
/// </summary>
public sealed class MockRespuestaFormularioRepository : IRespuestaFormularioRepository
{
    private readonly TimeProvider _reloj;
    private readonly Lazy<IReadOnlyList<RespuestaFormulario>> _respuestas = new(Construir);

    public MockRespuestaFormularioRepository(TimeProvider reloj)
    {
        _reloj = reloj;
    }

    /// <summary>IDs de las respuestas sintéticas.</summary>
    public static IReadOnlyList<string> Ids => Construir().Select(r => r.Id).ToList();

    public Task<InstantaneaRespuestas> ObtenerTodasAsync(CancellationToken cancellationToken = default)
        => Task.FromResult(new InstantaneaRespuestas(_respuestas.Value, _reloj.GetUtcNow().UtcDateTime, false));

    public async Task<RespuestaFormulario?> ObtenerPorIdAsync(string id, CancellationToken cancellationToken = default)
        => IdRespuesta.Normalizar(id) is { } clave
            ? (await ObtenerTodasAsync(cancellationToken)).PorId.GetValueOrDefault(clave)
            : null;

    public void Invalidar()
    {
    }

    private static IReadOnlyList<RespuestaFormulario> Construir()
    {
        const string Diaria = "Todos los días";
        const string Semanal = "Cada Semana";
        const string Mensual = "Cada mes";
        const string Puntual = "Solo cuanto pasa algo puntual (Lanzamiento, cierre auditoria)";
        const string Mejora = "Una oportunidad de mejora (Funciona, Pero se podría hacer mejor)";
        const string Dificultad = "Una dificultad (Funciona, pero cuenta más tiempo o esfuerzo del necesario)";
        const string Problema = "Un problema  (algo falla, genera errores o reprocesos)";

        RespuestaFormulario R(
            long id, string cedula, string nombre, string actividad, string situacion, string frecuencia,
            decimal? dia, decimal? semana, decimal? mes, decimal? anio, decimal minutos, decimal personas,
            string afectado, string herramienta, string control, string camino, string? area = "PRODUCCION")
            => new()
            {
                Id = id.ToString(System.Globalization.CultureInfo.InvariantCulture),
                FechaInicio = new DateTime(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc).AddDays(id % 20),
                FechaFinalizacion = new DateTime(2026, 11, 10, 8, 12, 0, DateTimeKind.Utc).AddDays(id % 20),
                Colaborador = nombre,
                IdColaborador = cedula,
                Actividad = actividad,
                TipoSituacion = situacion,
                DescripcionSituacion = $"Descripción de ejemplo de «{actividad}».",
                Frecuencia = frecuencia,
                VecesDia = dia,
                VecesSemana = semana,
                VecesMes = mes,
                VecesAnio = anio,
                MinutosVez = minutos,
                Personas = personas,
                Afectado = afectado,
                OtraAreaInvolucrada = area,
                Herramienta = herramienta,
                ControlLegal = control,
                CaminoSugerido = camino,
                IdeaMejora = id % 3 == 0 ? "Automatizar el reporte." : null
            };

        return new[]
        {
            R(13, "1000000001", "Persona Sintética 01", "Consolidar ventas de las regionales", Mejora, Semanal, null, 2, null, null, 90, 3, "A mi área", "Excel;Correo", "No", "Simplificar - Optimizar"),
            R(14, "1000000001", "Persona Sintética 01", "Reporte diario de producción", Dificultad, Diaria, 1, null, null, null, 30, 4, "A mi;A mi área", "Excel;SAP o ERP", "No", "Simplificar - Optimizar"),
            R(15, "1000000002", "Persona Sintética 02", "Conciliar facturas con órdenes de compra", Problema, Mensual, null, null, 4, null, 240, 2, "A otra área", "SAP o ERP;Correo", "Si", "Aclarar procedimiento", "CADENA DE SUMINISTROS"),
            R(16, "1000000002", "Persona Sintética 02", "Firma física de actas", Mejora, Semanal, null, 5, null, null, 15, 1, "A mi", "Papel o Firma física", "No", "Eliminar"),
            R(17, "1000000003", "Persona Sintética 03", "Actualizar tablero de indicadores", Dificultad, Diaria, 1, null, null, null, 45, 2, "A mi área;A otra área", "Excel;Power BI o Informes", "No sé", "Simplificar - Optimizar", "GESTION ESTRATEGICA;COMERCIAL Y TRADE MARKETING"),
            R(18, "1000000003", "Persona Sintética 03", "Informe de cierre de auditoría", Mejora, Puntual, null, null, null, 4, 480, 6, "A mi área", "Excel;Correo;Word", "Si", "Aclarar procedimiento"),
            R(19, "1000000004", "Persona Sintética 04", "Aprobación de solicitudes por correo", Problema, Semanal, null, 10, null, null, 20, 5, "Al cliente externo", "Correo", "No", "Automatizar"),
            R(20, "1000000005", "Persona Sintética 05", "Copiar datos entre dos sistemas", Dificultad, Diaria, 3, null, null, null, 25, 2, "A mi área", "Excel;Python, tableau", "No", "Simplificar - Optimizar"),
            R(21, "1000000006", "Persona Sintética 06", "Validar inventarios en bodega", Mejora, Mensual, null, null, 1, null, 300, 8, "A mi área;A otra área", "SAP o ERP;Se realiza la tarea físicamente", "Si", "No sé", "CEDI"),
            R(22, "1000000007", "Persona Sintética 07", "Revisar pedidos duplicados", Problema, Diaria, 2, null, null, null, 35, 3, "A otra área", "SAP o ERP", "No", "Eliminar"),
            R(23, "1000000008", "Persona Sintética 08", "Reunión semanal de seguimiento", "Pocas veces funciona", Semanal, null, 1, null, null, 60, 12, "A mi área", "Teams o WhatsApp;Reunión", "No", "Eliminar"),
            R(24, "1000000009", "Persona Sintética 09", "Generar etiquetas manualmente", Dificultad, Diaria, 0, null, null, null, 10, 2, "A mi", "Excel", "No", "Simplificar - Optimizar"),
            R(25, "1000000010", "Persona Sintética 10", "Preparar presentación para gerencia", Mejora, Mensual, null, null, 2, null, 120, 1, "A mi", "Power Point;OneDrive", "No", "Simplificar - Optimizar"),
            R(26, "Se me olvidó escribir la cédula, perdón", "Persona Sintética 11", "Cargar notas de entrega", Dificultad, Semanal, null, 3, null, null, 40, 2, "A mi área", "SAP o ERP;Excel", "No", "Simplificar - Optimizar"),
            R(27, "1000000011", "Persona Sintética 12", "Archivar documentos de proveedores", Mejora, Mensual, null, null, 6, null, 50, 2, "A mi área", "OneDrive;Correo", "No sé", "Automatizar"),
            R(28, "1000000012", "Persona Sintética 13", "Registrar horas extra", Problema, Semanal, null, 1, null, null, 30, 15, "A otra área", "Excel;Papel o Firma física", "Si", "Simplificar - Optimizar", "DESARROLLO DEL TALENTO HUMANO"),
            R(29, "1000000013", "Persona Sintética 14", "Preparar el lanzamiento de un producto", Mejora, Puntual, null, null, null, 6, 600, 10, "Al cliente externo;A otra área", "Excel;Correo;SLACK", "Si", "Aclarar procedimiento", "MERCADEO;INVESTIGACION Y DESARROLLO"),
            R(30, "1000000014", "Persona Sintética 15", "Pasar datos de la báscula a Excel", Dificultad, Diaria, 4, null, null, null, 8, 1, "A mi", "Excel", "No", "Automatizar"),
            R(31, "1000000015", "Persona Sintética 16", "Responder solicitudes de certificados", Problema, Semanal, null, 8, null, null, 12, 2, "A otra área", "Correo;Power apps", "No", "Simplificar - Optimizar"),
            R(32, "1000000016", "Persona Sintética 17", "Llevar el control de visitas", Mejora, Mensual, null, null, 3, null, 90, 1, "A mi", "Excel", "No", "Valor desconocido")
        };
    }
}
