namespace BrigadaDePoda.Api.Servicios.Externos.Mocks;

/// <summary>
/// Estructura organizacional mock (áreas y subáreas). En producción esta información viene de
/// la fuente de Talento Humano / maestra organizacional (§13 de la especificación, D-02);
/// mientras tanto se sirve desde aquí para no persistirla en la base de datos de la app.
/// </summary>
public static class EstructuraOrganizacionalMock
{
    /// <summary>Áreas con sus subáreas y el texto legible de cada una.</summary>
    public static readonly IReadOnlyList<(string Area, string Label, (string Codigo, string Label)[] Subareas)> Areas =
        new List<(string, string, (string Codigo, string Label)[])>
        {
            ("INVENTIVA", "Inventiva", new[]
            {
                ("INGENIERIA", "Ingeniería"),
                ("MANTENIMIENTO", "Mantenimiento")
            }),
            ("GESTION ESTRATEGICA", "Gestión Estratégica", new[]
            {
                ("PLANEACION DE PRODUCCIÓN Y ABASTECIMIENTO", "Planeación de Producción y Abastecimiento"),
                ("PLANEACION DEMANDA", "Planeación Demanda"),
                ("PLANEACION ESTRATEGICA", "Planeación Estratégica"),
                ("PLANEACION FINANCIERA", "Planeación Financiera"),
                ("PLANEACION PORTAFOLIO", "Planeación Portafolio"),
                ("TECNOLOGIAS DE LA INFORMACION", "Tecnologías de la Información"),
                ("TRANSFORMACION DIGITAL", "Transformación Digital")
            }),
            ("DESARROLLO DEL TALENTO HUMANO", "Desarrollo del Talento Humano", new[]
            {
                ("ANALITICA DE DATOS", "Analítica de Datos"),
                ("DESARROLLO DEL TALENTO HUMANO", "Desarrollo del Talento Humano"),
                ("DESARROLLO DEL TALENTO Y CULTURA", "Desarrollo del Talento y Cultura"),
                ("EQUIPO MIG", "Equipo MIG"),
                ("GESTION DEL CONOCIMIENTO TECNICO Y TPM", "Gestión del Conocimiento Técnico y TPM"),
                ("GESTION LABORAL", "Gestión Laboral"),
                ("SEGURIDAD Y SALUD EN EL TRABAJO", "Seguridad y Salud en el Trabajo"),
                ("SELECCION", "Selección")
            }),
            ("GESTION ADMINISTRATIVA Y JURIDICA", "Gestión Administrativa y Jurídica", new[]
            {
                ("GESTION CONTABLE Y FISCAL", "Gestión Contable y Fiscal"),
                ("JURIDICA Y CONTROL INTERNO", "Jurídica y Control Interno"),
                ("TESORERIA Y CARTERA", "Tesorería y Cartera")
            }),
            ("COMERCIAL Y TRADE MARKETING", "Comercial y Trade Marketing", new[]
            {
                ("COMERCIAL INTERNACIONAL", "Comercial Internacional"),
                ("COMERCIAL NACIONAL", "Comercial Nacional"),
                ("TRADE MARKETING", "Trade Marketing")
            }),
            ("CADENA DE SUMINISTROS", "Cadena de Suministros", new[]
            {
                ("CADENA DE SUMINISTROS", "Cadena de Suministros"),
                ("COMERCIO EXTERIOR IMPORTACION", "Comercio Exterior Importación"),
                ("COMPRAS", "Compras"),
                ("EMPAQUES", "Empaques"),
                ("INGENIERIA DE EMPAQUES", "Ingeniería de Empaques"),
                ("LOGISTICA DE ALMACENAMIENTO", "Logística de Almacenamiento")
            }),
            ("DESARROLLO DE CLIENTES", "Desarrollo de Clientes", new[]
            {
                ("COMERCIO EXTERIOR EXPORTACION", "Comercio Exterior Exportación"),
                ("LOGISTICA DE DISTRIBUCION", "Logística de Distribución"),
                ("SERVICIO AL CLIENTE", "Servicio al Cliente")
            }),
            ("MERCADEO", "Mercadeo", new[]
            {
                ("CONFITERIA Y CHOCOLATES", "Confitería y Chocolates"),
                ("INVESTIGACION DEL CONSUMIDOR", "Investigación del Consumidor"),
                ("TRULULU Y NUEVOS MERCADOS", "Trululú y Nuevos Mercados")
            }),
            ("INVESTIGACION Y DESARROLLO", "Investigación y Desarrollo", new[]
            {
                ("ASEGURAMIENTO DE LA CALIDAD", "Aseguramiento de la Calidad"),
                ("INVESTIGACION Y DESARROLLO", "Investigación y Desarrollo"),
                ("PROYECTOS", "Proyectos")
            }),
            ("PRODUCCION", "Producción", new[]
            {
                ("PRODUCCION", "Producción"),
                ("PRODUCCION BIANCHI", "Producción Bianchi"),
                ("PRODUCCION SUPER", "Producción Super"),
                ("PRODUCCION TRULULU", "Producción Trululú"),
                ("TRANSFORMACION PRODUCTIVA", "Transformación Productiva")
            })
        };
}
