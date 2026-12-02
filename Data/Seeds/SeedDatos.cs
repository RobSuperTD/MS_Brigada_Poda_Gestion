using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Data.Seeds;

// Seeders de catálogos y parámetros de la Brigada de Poda.
// Los valores provienen del histórico de la hoja "Base" del Excel de la iniciativa
// (461 propuestas, 10 áreas, 44 subáreas, 11 procesos, 46 herramientas observadas).
// Los seeders son idempotentes: si el catálogo ya existe, no se duplica.
public static class SeedDatos
{
    public static async Task AplicarAsync(AppDbContext db, bool incluirDemo)
    {
        await CatalogoAsync(db);
        await ParametrosAsync(db);

        if (incluirDemo)
        {
            await DemoAsync(db);
        }
    }

    private static async Task CatalogoAsync(AppDbContext db)
    {
        if (!await db.Area.AnyAsync())
        {
            db.Area.AddRange(new[]
            {
                new Area { AreArea = "INVENTIVA" },
            new Area { AreArea = "GESTION ESTRATEGICA" },
            new Area { AreArea = "DESARROLLO DEL TALENTO HUMANO" },
            new Area { AreArea = "GESTION ADMINISTRATIVA Y JURIDICA" },
            new Area { AreArea = "COMERCIAL Y TRADE MARKETING" },
            new Area { AreArea = "CADENA DE SUMINISTROS" },
            new Area { AreArea = "DESARROLLO DE CLIENTES" },
            new Area { AreArea = "MERCADEO" },
            new Area { AreArea = "INVESTIGACION Y DESARROLLO" },
            new Area { AreArea = "PRODUCCION" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Subarea.AnyAsync())
        {
            var areas = await db.Area.ToDictionaryAsync(a => a.AreArea, a => a.AreIdArea);
            db.Subarea.AddRange(new[]
            {
                new Subarea { SubSubarea = "ANALITICA DE DATOS", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "ASEGURAMIENTO DE LA CALIDAD", SubAreIdArea = ObtenerIdArea(areas, "INVESTIGACION Y DESARROLLO") },
            new Subarea { SubSubarea = "CADENA DE SUMINISTROS", SubAreIdArea = ObtenerIdArea(areas, "CADENA DE SUMINISTROS") },
            new Subarea { SubSubarea = "COMERCIAL INTERNACIONAL", SubAreIdArea = ObtenerIdArea(areas, "COMERCIAL Y TRADE MARKETING") },
            new Subarea { SubSubarea = "COMERCIAL NACIONAL", SubAreIdArea = ObtenerIdArea(areas, "COMERCIAL Y TRADE MARKETING") },
            new Subarea { SubSubarea = "COMERCIO EXTERIOR EXPORTACION", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DE CLIENTES") },
            new Subarea { SubSubarea = "COMERCIO EXTERIOR IMPORTACION", SubAreIdArea = ObtenerIdArea(areas, "CADENA DE SUMINISTROS") },
            new Subarea { SubSubarea = "COMPRAS", SubAreIdArea = ObtenerIdArea(areas, "CADENA DE SUMINISTROS") },
            new Subarea { SubSubarea = "CONFITERIA Y CHOCOLATES", SubAreIdArea = ObtenerIdArea(areas, "MERCADEO") },
            new Subarea { SubSubarea = "DESARROLLO DEL TALENTO HUMANO", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "DESARROLLO DEL TALENTO Y CULTURA", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "EMPAQUES", SubAreIdArea = ObtenerIdArea(areas, "CADENA DE SUMINISTROS") },
            new Subarea { SubSubarea = "EQUIPO MIG", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "GESTION CONTABLE Y FISCAL", SubAreIdArea = ObtenerIdArea(areas, "GESTION ADMINISTRATIVA Y JURIDICA") },
            new Subarea { SubSubarea = "GESTION DEL CONOCIMIENTO TECNICO Y TPM", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "GESTION LABORAL", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "INGENIERIA", SubAreIdArea = ObtenerIdArea(areas, "INVENTIVA") },
            new Subarea { SubSubarea = "INGENIERIA DE EMPAQUES", SubAreIdArea = ObtenerIdArea(areas, "CADENA DE SUMINISTROS") },
            new Subarea { SubSubarea = "INVESTIGACION DEL CONSUMIDOR", SubAreIdArea = ObtenerIdArea(areas, "MERCADEO") },
            new Subarea { SubSubarea = "INVESTIGACION Y DESARROLLO", SubAreIdArea = ObtenerIdArea(areas, "INVESTIGACION Y DESARROLLO") },
            new Subarea { SubSubarea = "JURIDICA Y CONTROL INTERNO", SubAreIdArea = ObtenerIdArea(areas, "GESTION ADMINISTRATIVA Y JURIDICA") },
            new Subarea { SubSubarea = "LOGISTICA DE ALMACENAMIENTO", SubAreIdArea = ObtenerIdArea(areas, "CADENA DE SUMINISTROS") },
            new Subarea { SubSubarea = "LOGISTICA DE DISTRIBUCION", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DE CLIENTES") },
            new Subarea { SubSubarea = "MANTENIMIENTO", SubAreIdArea = ObtenerIdArea(areas, "INVENTIVA") },
            new Subarea { SubSubarea = "None", SubAreIdArea = ObtenerIdArea(areas, "COMERCIAL Y TRADE MARKETING") },
            new Subarea { SubSubarea = "PLANEACION DE PRODUCCIÓN Y ABASTECIMIENTO", SubAreIdArea = ObtenerIdArea(areas, "GESTION ESTRATEGICA") },
            new Subarea { SubSubarea = "PLANEACION DEMANDA", SubAreIdArea = ObtenerIdArea(areas, "GESTION ESTRATEGICA") },
            new Subarea { SubSubarea = "PLANEACION ESTRATEGICA", SubAreIdArea = ObtenerIdArea(areas, "GESTION ESTRATEGICA") },
            new Subarea { SubSubarea = "PLANEACION FINANCIERA", SubAreIdArea = ObtenerIdArea(areas, "GESTION ESTRATEGICA") },
            new Subarea { SubSubarea = "PLANEACION PORTAFOLIO", SubAreIdArea = ObtenerIdArea(areas, "GESTION ESTRATEGICA") },
            new Subarea { SubSubarea = "PRODUCCION", SubAreIdArea = ObtenerIdArea(areas, "PRODUCCION") },
            new Subarea { SubSubarea = "PRODUCCION BIANCHI", SubAreIdArea = ObtenerIdArea(areas, "PRODUCCION") },
            new Subarea { SubSubarea = "PRODUCCION SUPER", SubAreIdArea = ObtenerIdArea(areas, "PRODUCCION") },
            new Subarea { SubSubarea = "PRODUCCION TRULULU", SubAreIdArea = ObtenerIdArea(areas, "PRODUCCION") },
            new Subarea { SubSubarea = "PROYECTOS", SubAreIdArea = ObtenerIdArea(areas, "INVESTIGACION Y DESARROLLO") },
            new Subarea { SubSubarea = "SEGURIDAD Y SALUD EN EL TRABAJO", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "SELECCION", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DEL TALENTO HUMANO") },
            new Subarea { SubSubarea = "SERVICIO AL CLIENTE", SubAreIdArea = ObtenerIdArea(areas, "DESARROLLO DE CLIENTES") },
            new Subarea { SubSubarea = "TECNOLOGIAS DE LA INFORMACION", SubAreIdArea = ObtenerIdArea(areas, "GESTION ESTRATEGICA") },
            new Subarea { SubSubarea = "TESORERIA Y CARTERA", SubAreIdArea = ObtenerIdArea(areas, "GESTION ADMINISTRATIVA Y JURIDICA") },
            new Subarea { SubSubarea = "TRADE MARKETING", SubAreIdArea = ObtenerIdArea(areas, "COMERCIAL Y TRADE MARKETING") },
            new Subarea { SubSubarea = "TRANSFORMACION DIGITAL", SubAreIdArea = ObtenerIdArea(areas, "GESTION ESTRATEGICA") },
            new Subarea { SubSubarea = "TRANSFORMACION PRODUCTIVA", SubAreIdArea = ObtenerIdArea(areas, "PRODUCCION") },
            new Subarea { SubSubarea = "TRULULU Y NUEVOS MERCADOS", SubAreIdArea = ObtenerIdArea(areas, "MERCADEO") },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Nivel.AnyAsync())
        {
            db.Nivel.AddRange(new[]
            {
                new Nivel { NivNivel = "Operativo", NivDescripcionNivel = "Operativo o auxiliar" },
            new Nivel { NivNivel = "Contribuyente individual", NivDescripcionNivel = "Contribuyente individual" },
            new Nivel { NivNivel = "Lider de procesos", NivDescripcionNivel = "Lider de procesos" },
            new Nivel { NivNivel = "Lider tactico", NivDescripcionNivel = "Lider tactico" },
            new Nivel { NivNivel = "Lider tactico funcional", NivDescripcionNivel = "Lider tactico funcional" },
            new Nivel { NivNivel = "Gerencia funcional", NivDescripcionNivel = "Gerencia funcional" },
            new Nivel { NivNivel = "Gerencia estrategica", NivDescripcionNivel = "Gerencia estrategica" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Proceso.AnyAsync())
        {
            db.Proceso.AddRange(new[]
            {
                new Proceso { ProProceso = "Producir", ProTipoProceso = "critico" },
            new Proceso { ProProceso = "Desarrollar producto", ProTipoProceso = "critico" },
            new Proceso { ProProceso = "Vender y cobrar", ProTipoProceso = "critico" },
            new Proceso { ProProceso = "Abastecer", ProTipoProceso = "critico" },
            new Proceso { ProProceso = "Entregar", ProTipoProceso = "critico" },
            new Proceso { ProProceso = "Planear", ProTipoProceso = "critico" },
            new Proceso { ProProceso = "Transformación digital", ProTipoProceso = "estrategico" },
            new Proceso { ProProceso = "Planeación estratégica", ProTipoProceso = "estrategico" },
            new Proceso { ProProceso = "Talento humano", ProTipoProceso = "soporte" },
            new Proceso { ProProceso = "TI / SAP", ProTipoProceso = "soporte" },
            new Proceso { ProProceso = "Jurídica y financiera", ProTipoProceso = "soporte" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Herramienta.AnyAsync())
        {
            db.Herramienta.AddRange(new[]
            {
                new Herramienta { HerHerramienta = "Excel" },
            new Herramienta { HerHerramienta = "Correo" },
            new Herramienta { HerHerramienta = "SAP o ERP" },
            new Herramienta { HerHerramienta = "Papel o firma física" },
            new Herramienta { HerHerramienta = "Power BI o informes" },
            new Herramienta { HerHerramienta = "Teams o WhatsApp" },
            new Herramienta { HerHerramienta = "OneDrive" },
            new Herramienta { HerHerramienta = "Word" },
            new Herramienta { HerHerramienta = "Power Apps" },
            new Herramienta { HerHerramienta = "Tableau" },
            new Herramienta { HerHerramienta = "Slack" },
            new Herramienta { HerHerramienta = "Snowflake" },
            new Herramienta { HerHerramienta = "Python" },
            new Herramienta { HerHerramienta = "Easy" },
            new Herramienta { HerHerramienta = "Conecta" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Camino.AnyAsync())
        {
            db.Camino.AddRange(new[]
            {
                new Camino { CamCamino = "eliminar", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
            new Camino { CamCamino = "simplificar", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
            new Camino { CamCamino = "automatizar", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
            new Camino { CamCamino = "aclarar_procedimiento", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
            new Camino { CamCamino = "mantener", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
            new Camino { CamCamino = "no_se", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
            new Camino { CamCamino = "pendiente", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
            new Camino { CamCamino = "eliminar", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
            new Camino { CamCamino = "simplificar", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
            new Camino { CamCamino = "automatizar", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
            new Camino { CamCamino = "aclarar_procedimiento", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
            new Camino { CamCamino = "mantener", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
            new Camino { CamCamino = "obsoleto", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Categoria.AnyAsync())
        {
            db.Categoria.AddRange(new[]
            {
                new Categoria { CatCategoria = "Cultura", CatTipoCategoria = "macroproyecto" },
            new Categoria { CatCategoria = "Ciclo PVO", CatTipoCategoria = "macroproyecto" },
            new Categoria { CatCategoria = "Operaciones", CatTipoCategoria = "macroproyecto" },
            new Categoria { CatCategoria = "Compras", CatTipoCategoria = "macroproyecto" },
            new Categoria { CatCategoria = "Conecta PRO", CatTipoCategoria = "proyecto_organizacional" },
            new Categoria { CatCategoria = "Conecta PVO", CatTipoCategoria = "proyecto_organizacional" },
            new Categoria { CatCategoria = "Conecta Talento Humano", CatTipoCategoria = "proyecto_organizacional" },
            new Categoria { CatCategoria = "GPS", CatTipoCategoria = "proyecto_organizacional" },
            new Categoria { CatCategoria = "SST", CatTipoCategoria = "proyecto_organizacional" },
            new Categoria { CatCategoria = "Backlog", CatTipoCategoria = "proyecto_organizacional" },
            new Categoria { CatCategoria = "Sherlock 2.0", CatTipoCategoria = "proyecto_organizacional" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.TipoSituacion.AnyAsync())
        {
            db.TipoSituacion.AddRange(new[]
            {
                new TipoSituacion { SitTipoSituacion = "un problema", SitDescripcionTipoSituacion = "Algo falla, genera errores o reprocesos" },
            new TipoSituacion { SitTipoSituacion = "una dificultad", SitDescripcionTipoSituacion = "Funciona, pero consume más tiempo o esfuerzo del necesario" },
            new TipoSituacion { SitTipoSituacion = "una oportunidad de mejora", SitDescripcionTipoSituacion = "Funciona, pero se podría hacer mejor" },
            new TipoSituacion { SitTipoSituacion = "se repite con otro proceso", SitDescripcionTipoSituacion = "Se repite con otro proceso, reporte o sistema" },
            new TipoSituacion { SitTipoSituacion = "no agrega valor", SitDescripcionTipoSituacion = "No agrega valor al proceso, al cliente interno o al resultado del área" },
            new TipoSituacion { SitTipoSituacion = "es obsoleta", SitDescripcionTipoSituacion = "El proceso o actividad es obsoleta" },
            new TipoSituacion { SitTipoSituacion = "nadie lo valida", SitDescripcionTipoSituacion = "Lo hacen o lo entregan pero nadie lo valida ni lo usa" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Frecuencia.AnyAsync())
        {
            db.Frecuencia.AddRange(new[]
            {
                new Frecuencia { FreFrecuencia = "diaria", FreDescripcionFrecuencia = "Todos los días" },
            new Frecuencia { FreFrecuencia = "semanal", FreDescripcionFrecuencia = "Una vez a la semana" },
            new Frecuencia { FreFrecuencia = "mensual", FreDescripcionFrecuencia = "Una vez al mes" },
            new Frecuencia { FreFrecuencia = "por_eventos", FreDescripcionFrecuencia = "Por eventos puntuales" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Control.AnyAsync())
        {
            db.Control.AddRange(new[]
            {
                new Control { ConControl = "si", ConDescripcionControl = "Tiene control legal, de calidad o seguridad" },
            new Control { ConControl = "no", ConDescripcionControl = "No tiene control legal, de calidad o seguridad" },
            new Control { ConControl = "no_se", ConDescripcionControl = "No sabe si tiene control legal, de calidad o seguridad" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Afectacion.AnyAsync())
        {
            db.Afectacion.AddRange(new[]
            {
                new Afectacion { AfeAfectacion = "a_mi", AfeDescripcionAfectacion = "A mí" },
            new Afectacion { AfeAfectacion = "a_mi_area", AfeDescripcionAfectacion = "A mi área" },
            new Afectacion { AfeAfectacion = "a_otra_area", AfeDescripcionAfectacion = "A otra área" },
            new Afectacion { AfeAfectacion = "al_cliente_externo", AfeDescripcionAfectacion = "Al cliente externo" },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Criticidad.AnyAsync())
        {
            db.Criticidad.AddRange(new[]
            {
                new Criticidad { CriCriticidad = "baja", CriValorPuntajeMinimo = 0 },
            new Criticidad { CriCriticidad = "media", CriValorPuntajeMinimo = 6 },
            new Criticidad { CriCriticidad = "alta", CriValorPuntajeMinimo = 8 },
            });
            await db.SaveChangesAsync();
        }

        if (!await db.GrupoDuplicado.AnyAsync())
        {
            db.GrupoDuplicado.AddRange(new[]
            {
                new GrupoDuplicado { GruGrupoDuplicado = "Sin duplicado" },
            new GrupoDuplicado { GruGrupoDuplicado = "D01" },
            new GrupoDuplicado { GruGrupoDuplicado = "D02" },
            new GrupoDuplicado { GruGrupoDuplicado = "D03" },
            new GrupoDuplicado { GruGrupoDuplicado = "D04" },
            new GrupoDuplicado { GruGrupoDuplicado = "D05" },
            new GrupoDuplicado { GruGrupoDuplicado = "D06" },
            new GrupoDuplicado { GruGrupoDuplicado = "D07" },
            new GrupoDuplicado { GruGrupoDuplicado = "D08" },
            new GrupoDuplicado { GruGrupoDuplicado = "D09" },
            new GrupoDuplicado { GruGrupoDuplicado = "D10" },
            new GrupoDuplicado { GruGrupoDuplicado = "D11" },
            new GrupoDuplicado { GruGrupoDuplicado = "D12" },
            new GrupoDuplicado { GruGrupoDuplicado = "D13" },
            new GrupoDuplicado { GruGrupoDuplicado = "D14" },
            new GrupoDuplicado { GruGrupoDuplicado = "D15" },
            new GrupoDuplicado { GruGrupoDuplicado = "D16" },
            new GrupoDuplicado { GruGrupoDuplicado = "D17" },
            new GrupoDuplicado { GruGrupoDuplicado = "D18" },
            new GrupoDuplicado { GruGrupoDuplicado = "D19" },
            new GrupoDuplicado { GruGrupoDuplicado = "D20" },
            new GrupoDuplicado { GruGrupoDuplicado = "D21" },
            new GrupoDuplicado { GruGrupoDuplicado = "D22" },
            new GrupoDuplicado { GruGrupoDuplicado = "D23" },
            new GrupoDuplicado { GruGrupoDuplicado = "D24" },
            new GrupoDuplicado { GruGrupoDuplicado = "D25" },
            new GrupoDuplicado { GruGrupoDuplicado = "D26" },
            new GrupoDuplicado { GruGrupoDuplicado = "D27" },
            new GrupoDuplicado { GruGrupoDuplicado = "D28" },
            new GrupoDuplicado { GruGrupoDuplicado = "D29" },
            new GrupoDuplicado { GruGrupoDuplicado = "D30" },
            new GrupoDuplicado { GruGrupoDuplicado = "D31" },
            new GrupoDuplicado { GruGrupoDuplicado = "D32" },
            new GrupoDuplicado { GruGrupoDuplicado = "D33" },
            new GrupoDuplicado { GruGrupoDuplicado = "D34" },
            new GrupoDuplicado { GruGrupoDuplicado = "D35" },
            new GrupoDuplicado { GruGrupoDuplicado = "D36" },
            new GrupoDuplicado { GruGrupoDuplicado = "D37" },
            new GrupoDuplicado { GruGrupoDuplicado = "D38" },
            new GrupoDuplicado { GruGrupoDuplicado = "D39" },
            new GrupoDuplicado { GruGrupoDuplicado = "D40" },
            new GrupoDuplicado { GruGrupoDuplicado = "D41" },
            new GrupoDuplicado { GruGrupoDuplicado = "D42" },
            new GrupoDuplicado { GruGrupoDuplicado = "D43" },
            new GrupoDuplicado { GruGrupoDuplicado = "D44" },
            new GrupoDuplicado { GruGrupoDuplicado = "D45" },
            });
            await db.SaveChangesAsync();
        }
    }

    private static long? ObtenerIdArea(Dictionary<string, long> areas, string nombre)
        => areas.TryGetValue(nombre, out var id) ? id : (long?)null;

    private static async Task ParametrosAsync(AppDbContext db)
    {
        if (await db.Parametro.AnyAsync())
        {
            return;
        }

        db.Parametro.AddRange(new[]
        {
            new Parametro { ParParametro = "dias_habiles_mes", ParValorParametro = 22, ParDescripcionParametro = "Días hábiles al mes" },
            new Parametro { ParParametro = "semanas_por_mes", ParValorParametro = 4.33m, ParDescripcionParametro = "Semanas por mes" },
            new Parametro { ParParametro = "horas_jornada_laboral", ParValorParametro = 8, ParDescripcionParametro = "Horas por jornada laboral" },
        });

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Datos de demostración: una ola vigente, un colaborador, un miembro del Comité,
    /// un jefe inmediato y tres propuestas con su línea de tiempo.
    /// Sirve para el smoke test del flujo principal sin depender de fuentes externas.
    /// </summary>
    private static async Task DemoAsync(AppDbContext db)
    {
        if (await db.Ola.AnyAsync())
        {
            return;
        }

        var hoy = DateOnly.FromDateTime(DateTime.UtcNow);

        var ola = new Ola
        {
            OlaOla = "Ola de prueba - poda de procesos",
            OlaDescripcion = "Ola creada por el seeder para el smoke test del flujo principal.",
            OlaFechaInicio = hoy.AddDays(-2),
            OlaFechaFin = hoy.AddDays(12),
            OlaEstadoOla = EstadoOla.Activa,
            OlaUsuarioCreacion = "seeder",
            OlaFechaCreacion = DateTime.UtcNow
        };

        db.Ola.Add(ola);
        await db.SaveChangesAsync();

        var frecuencia = await db.Frecuencia.FirstAsync(f => f.FreFrecuencia == "semanal");
        var tipoSituacion = await db.TipoSituacion.FirstAsync(s => s.SitTipoSituacion == "una dificultad");
        var area = await db.Area.FirstAsync(a => a.AreArea == "PRODUCCION");
        var subarea = await db.Subarea.FirstAsync(s => s.SubAreIdArea == area.AreIdArea);
        var control = await db.Control.FirstAsync();
        var caminoSugerido = await db.Camino.FirstAsync(c => c.CamTipoCamino == "sugerido" && c.CamCamino == "automatizar");
        var caminoDecidido = await db.Camino.FirstAsync(c => c.CamTipoCamino == "decidido" && c.CamCamino == "pendiente");
        var herramienta = await db.Herramienta.FirstAsync(h => h.HerHerramienta == "Excel");
        var afectacion = await db.Afectacion.FirstAsync(a => a.AfeAfectacion == "a_mi_area");

        var propuestas = new[]
        {
            new Propuesta
            {
                PreIdDocumentoCreador = "1000000301",
                PreNombreCreador = "Colaborador Demo",
                PreActividadProceso = "Consolidar ventas de las regionales",
                PreSitIdTipoSituacion = tipoSituacion.SitIdTipoSituacion,
                PreQuePasa = "Copio datos de 5 archivos de Excel cada semana para armar el consolidado.",
                PreFreIdFrecuencia = frecuencia.FreIdFrecuencia,
                PreCantidadVeces = 2,
                PreValorMinutosPorVez = 90,
                PreCantidadPersonas = 3,
                PreValorFactorMensual = 4.33m,
                PreValorHorasMesTotal = 38.97m,
                PreValorHorasAnoTotal = 467.64m,
                PreConIdControl = control.ConIdControl,
                PreCamIdCaminoSugerido = caminoSugerido.CamIdCamino,
                PreCamIdCaminoDecidido = caminoDecidido.CamIdCamino,
                PreOlaIdOla = ola.OlaIdOla,
                PreEstadoPropuesta = EstadoPropuesta.Nueva,
                PreUsuarioCreacion = "1000000301",
                PreFechaCreacion = DateTime.UtcNow
            },
            new Propuesta
            {
                PreIdDocumentoCreador = "1000000301",
                PreNombreCreador = "Colaborador Demo",
                PreActividadProceso = "Actas de salida de capacho",
                PreSitIdTipoSituacion = tipoSituacion.SitIdTipoSituacion,
                PreQuePasa = "Se deben imprimir las actas y hacerlas firmar a varias personas.",
                PreFreIdFrecuencia = frecuencia.FreIdFrecuencia,
                PreCantidadVeces = 5,
                PreValorMinutosPorVez = 10,
                PreCantidadPersonas = 1,
                PreValorFactorMensual = 4.33m,
                PreValorHorasMesTotal = 3.61m,
                PreValorHorasAnoTotal = 43.32m,
                PreConIdControl = control.ConIdControl,
                PreCamIdCaminoSugerido = caminoSugerido.CamIdCamino,
                PreCamIdCaminoDecidido = caminoDecidido.CamIdCamino,
                PreOlaIdOla = ola.OlaIdOla,
                PreEstadoPropuesta = EstadoPropuesta.EnProgreso,
                PreAccionATomar = "Complementar la cuantificacion de horas por elarea.",
                PreUsuarioCreacion = "1000000301",
                PreFechaCreacion = DateTime.UtcNow.AddDays(-3)
            }
        };

        foreach (var propuesta in propuestas)
        {
            propuesta.PrePropuestaHerramientas.Add(new PropuestaHerramienta
            {
                PreHerIdHerramienta = herramienta.HerIdHerramienta,
                PreUsuarioCreacion = propuesta.PreUsuarioCreacion,
                PreFechaCreacion = DateTime.UtcNow
            });

            propuesta.PrePropuestaAfectaciones.Add(new PropuestaAfectacion
            {
                PreAfeIdAfectacion = afectacion.AfeIdAfectacion,
                PreUsuarioCreacion = propuesta.PreUsuarioCreacion,
                PreFechaCreacion = DateTime.UtcNow
            });

            propuesta.PreEventos.Add(new EventoPropuesta
            {
                EvtTipoEvento = TipoEventoPropuesta.Creacion,
                EvtDescripcion = "Propuesta creada desde el formulario de poda.",
                EvtIdDocumentoActor = propuesta.PreIdDocumentoCreador,
                EvtUsuarioCreacion = propuesta.PreUsuarioCreacion,
                EvtFechaCreacion = DateTime.UtcNow
            });

            db.Propuesta.Add(propuesta);
        }

        await db.SaveChangesAsync();
    }
}
