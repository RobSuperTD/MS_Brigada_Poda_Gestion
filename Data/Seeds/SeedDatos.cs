using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using Microsoft.EntityFrameworkCore;

namespace BrigadaDePoda.Api.Data.Seeds;

// Seeders de catálogos y parámetros de la Brigada de Poda.
// Los valores provienen del histórico de la hoja "Base" del Excel de la iniciativa
// (461 propuestas, 11 procesos, 46 herramientas observadas).
// Los seeders son idempotentes: si el catálogo ya existe, no se duplica.
//
// Nota: las áreas y subáreas NO se persisten aquí; viven en la fuente organizacional externa
// (ver Servicios/Externos/Mocks/EstructuraOrganizacionalMock.cs y D-02 de la especificación).
public static class SeedDatos
{
    public static async Task AplicarAsync(AppDbContext db, bool incluirDemo)
    {
        await TiposAsync(db);
        await CatalogoAsync(db);
        await ParametrosAsync(db);
        await RolesAsync(db);

        if (incluirDemo)
        {
            await DemoAsync(db);
        }
    }

    /// <summary>
    /// Roles de negocio y personas por rol. El Comité de Poda se siembra con los miembros
    /// reales (cédulas consultadas en la fuente de colaboradores de Snowflake); la tabla
    /// alimenta las listas desplegables de responsable y el balanceo de carga, **no** la
    /// autorización (esa es de SuperIdentity).
    /// </summary>
    private static async Task RolesAsync(AppDbContext db)
    {
        if (!await db.Rol.AnyAsync())
        {
            db.Rol.Add(new Rol
            {
                RolRol = RolComite.MiembroComite,
                RolLabel = RolComite.MiembroComiteLabel,
                RolDescripcionRol = "Persona que integra el Comité de Poda y puede clasificar propuestas.",
                RolUsuarioCreacion = "seed",
                RolFechaCreacion = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
        }

        var rolComite = await db.Rol.FirstAsync(r => r.RolRol == RolComite.MiembroComite);

        // Miembros del Comité de Poda (documento, nombre legible, área y cargo).
        var miembros = new (string Documento, string Nombre, string? Area, string? Cargo)[]
        {
            ("1000000307", "Brigada Sintética Dos", "TRANSFORMACION DIGITAL", "Desarrollador de analítica de datos"),
            ("1000000310", "Brigada Sintética Tres", "DESARROLLO DEL TALENTO HUMANO", "Líder de sistema integrado de gestión"),
            ("1000000306", "Brigada Sintética Cuatro", "DESARROLLO DEL TALENTO HUMANO", "Jefe de modelo integrado de gestión"),
            ("1000000305", "Brigada Sintética Cinco", "DESARROLLO DEL TALENTO HUMANO", "Líder de seguridad y salud en el trabajo"),
            ("1000000308", "Brigada Sintética Uno", "TRANSFORMACION PRODUCTIVA", "Jefe de sistemas de información"),
            ("1000000311", "Brigada Sintética Seis", "GESTION ESTRATEGICA", "Gerente de proyectos"),
            ("1000000312", "Brigada Sintética Siete", "GESTION ESTRATEGICA", "Planeador de producción"),
            ("1000000313", "Brigada Sintética Ocho", "DESARROLLO DEL TALENTO HUMANO", "Analista de bienestar y comunicaciones")
        };

        foreach (var miembro in miembros)
        {
            var existente = await db.PersonaRol
                .FirstOrDefaultAsync(p => p.PerIdDocumentoPersona == miembro.Documento && p.PerRolIdRol == rolComite.RolIdRol);

            if (existente is not null)
            {
                continue;
            }

            db.PersonaRol.Add(new PersonaRol
            {
                PerRolIdRol = rolComite.RolIdRol,
                PerIdDocumentoPersona = miembro.Documento,
                PerNombrePersona = miembro.Nombre,
                PerAreaPersona = miembro.Area,
                PerCargoPersona = miembro.Cargo,
                PerUsuarioCreacion = "seed",
                PerFechaCreacion = DateTime.UtcNow
            });
        }

        await db.SaveChangesAsync();
    }

    /// <summary>Catálogos de tipos: eventos, tipos de categoría y estados de solicitud.</summary>
    private static async Task TiposAsync(AppDbContext db)
    {
        if (!await db.TipoEvento.AnyAsync())
        {
            db.TipoEvento.AddRange(new[]
            {
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.Creacion, TieLabel = "Propuesta Creada", TieDescripcionTipoEvento = "El colaborador postuló la propuesta desde el formulario de poda." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.Lectura, TieLabel = "Consulta del Comité", TieDescripcionTipoEvento = "El Comité revisó la propuesta." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.EdicionColaborador, TieLabel = "Propuesta Editada", TieDescripcionTipoEvento = "El autor actualizó la información de la propuesta." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.Clasificacion, TieLabel = "Clasificación", TieDescripcionTipoEvento = "El Comité clasificó la propuesta (proceso, camino, criticidad o categoría)." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.CambioEstado, TieLabel = "Cambio de Estado", TieDescripcionTipoEvento = "La propuesta cambió de estado." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.Comentario, TieLabel = "Comentario", TieDescripcionTipoEvento = "Se dejó un comentario en la línea de tiempo." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.SolicitudAprobacion, TieLabel = "Solicitud de Aprobación", TieDescripcionTipoEvento = "El Comité solicitó la aprobación del jefe inmediato." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.Aprobacion, TieLabel = "Aprobada por el Jefe", TieDescripcionTipoEvento = "El jefe inmediato aprobó la propuesta." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.Rechazo, TieLabel = "Rechazada por el Jefe", TieDescripcionTipoEvento = "El jefe inmediato rechazó la propuesta." },
                new TipoEvento { TieTipoEvento = TipoEventoPropuesta.Ejecucion, TieLabel = "Ejecución", TieDescripcionTipoEvento = "La propuesta se marcó como ejecutada." }
            });

            await db.SaveChangesAsync();
        }

        if (!await db.TipoCategoria.AnyAsync())
        {
            db.TipoCategoria.AddRange(new[]
            {
                new TipoCategoria { TicTipoCategoria = "macroproyecto", TicLabel = "Macroproyecto", TicDescripcionTipoCategoria = "Iniciativa estratégica de la organización." },
                new TipoCategoria { TicTipoCategoria = "proyecto_organizacional", TicLabel = "Proyecto Organizacional", TicDescripcionTipoCategoria = "Proyecto transversal con responsables definidos." },
                new TipoCategoria { TicTipoCategoria = "grupo", TicLabel = "Grupo de Actividad", TicDescripcionTipoCategoria = "Agrupación de actividades del mismo tipo." }
            });

            await db.SaveChangesAsync();
        }

        if (!await db.EstadoSolicitudAprobacion.AnyAsync())
        {
            db.EstadoSolicitudAprobacion.AddRange(new[]
            {
                new EstadoSolicitudAprobacion { EstEstadoSolicitudAprobacion = EstadoSolicitudAprobacionTipo.Pendiente, EstLabel = "Pendiente", EstDescripcionEstadoSolicitudAprobacion = "La solicitud espera la decisión del jefe inmediato." },
                new EstadoSolicitudAprobacion { EstEstadoSolicitudAprobacion = EstadoSolicitudAprobacionTipo.Aprobada, EstLabel = "Aprobada", EstDescripcionEstadoSolicitudAprobacion = "El jefe inmediato aprobó la propuesta." },
                new EstadoSolicitudAprobacion { EstEstadoSolicitudAprobacion = EstadoSolicitudAprobacionTipo.Rechazada, EstLabel = "Rechazada", EstDescripcionEstadoSolicitudAprobacion = "El jefe inmediato rechazó la propuesta." },
                new EstadoSolicitudAprobacion { EstEstadoSolicitudAprobacion = EstadoSolicitudAprobacionTipo.Cancelada, EstLabel = "Cancelada", EstDescripcionEstadoSolicitudAprobacion = "La solicitud se canceló." }
            });

            await db.SaveChangesAsync();
        }
    }

    private static async Task CatalogoAsync(AppDbContext db)
    {
        if (!await db.Nivel.AnyAsync())
        {
            db.Nivel.AddRange(new[]
            {
                new Nivel { NivNivel = "Operativo", NivLabel = "Operativo", NivDescripcionNivel = "Operativo o auxiliar" },
                new Nivel { NivNivel = "Contribuyente individual", NivLabel = "Contribuyente Individual", NivDescripcionNivel = "Contribuyente individual" },
                new Nivel { NivNivel = "Lider de procesos", NivLabel = "Líder de Procesos", NivDescripcionNivel = "Lider de procesos" },
                new Nivel { NivNivel = "Lider tactico", NivLabel = "Líder Táctico", NivDescripcionNivel = "Lider tactico" },
                new Nivel { NivNivel = "Lider tactico funcional", NivLabel = "Líder Táctico Funcional", NivDescripcionNivel = "Lider tactico funcional" },
                new Nivel { NivNivel = "Gerencia funcional", NivLabel = "Gerencia Funcional", NivDescripcionNivel = "Gerencia funcional" },
                new Nivel { NivNivel = "Gerencia estrategica", NivLabel = "Gerencia Estratégica", NivDescripcionNivel = "Gerencia estrategica" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Proceso.AnyAsync())
        {
            db.Proceso.AddRange(new[]
            {
                new Proceso { ProProceso = "Producir", ProLabel = "Producir", ProTipoProceso = "critico" },
                new Proceso { ProProceso = "Desarrollar producto", ProLabel = "Desarrollar Producto", ProTipoProceso = "critico" },
                new Proceso { ProProceso = "Vender y cobrar", ProLabel = "Vender y Cobrar", ProTipoProceso = "critico" },
                new Proceso { ProProceso = "Abastecer", ProLabel = "Abastecer", ProTipoProceso = "critico" },
                new Proceso { ProProceso = "Entregar", ProLabel = "Entregar", ProTipoProceso = "critico" },
                new Proceso { ProProceso = "Planear", ProLabel = "Planear", ProTipoProceso = "critico" },
                new Proceso { ProProceso = "Transformación digital", ProLabel = "Transformación Digital", ProTipoProceso = "estrategico" },
                new Proceso { ProProceso = "Planeación estratégica", ProLabel = "Planeación Estratégica", ProTipoProceso = "estrategico" },
                new Proceso { ProProceso = "Talento humano", ProLabel = "Talento Humano", ProTipoProceso = "soporte" },
                new Proceso { ProProceso = "TI / SAP", ProLabel = "TI / SAP", ProTipoProceso = "soporte" },
                new Proceso { ProProceso = "Jurídica y financiera", ProLabel = "Jurídica y Financiera", ProTipoProceso = "soporte" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Herramienta.AnyAsync())
        {
            db.Herramienta.AddRange(new[]
            {
                new Herramienta { HerHerramienta = "Excel", HerLabel = "Excel" },
                new Herramienta { HerHerramienta = "Correo", HerLabel = "Correo" },
                new Herramienta { HerHerramienta = "SAP o ERP", HerLabel = "SAP o ERP" },
                new Herramienta { HerHerramienta = "Papel o firma física", HerLabel = "Papel o Firma Física" },
                new Herramienta { HerHerramienta = "Power BI o informes", HerLabel = "Power BI o Informes" },
                new Herramienta { HerHerramienta = "Teams o WhatsApp", HerLabel = "Teams o WhatsApp" },
                new Herramienta { HerHerramienta = "OneDrive", HerLabel = "OneDrive" },
                new Herramienta { HerHerramienta = "Word", HerLabel = "Word" },
                new Herramienta { HerHerramienta = "Power Apps", HerLabel = "Power Apps" },
                new Herramienta { HerHerramienta = "Tableau", HerLabel = "Tableau" },
                new Herramienta { HerHerramienta = "Slack", HerLabel = "Slack" },
                new Herramienta { HerHerramienta = "Snowflake", HerLabel = "Snowflake" },
                new Herramienta { HerHerramienta = "Python", HerLabel = "Python" },
                new Herramienta { HerHerramienta = "Easy", HerLabel = "Easy" },
                new Herramienta { HerHerramienta = "Conecta", HerLabel = "Conecta" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Camino.AnyAsync())
        {
            db.Camino.AddRange(new[]
            {
                new Camino { CamCamino = "eliminar", CamLabel = "Eliminar", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
                new Camino { CamCamino = "simplificar", CamLabel = "Simplificar", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
                new Camino { CamCamino = "automatizar", CamLabel = "Automatizar", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
                new Camino { CamCamino = "aclarar_procedimiento", CamLabel = "Aclarar Procedimiento", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
                new Camino { CamCamino = "mantener", CamLabel = "Mantener", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
                new Camino { CamCamino = "no_se", CamLabel = "No Sé", CamTipoCamino = "sugerido", CamDescripcionCamino = "Camino sugerido por el colaborador" },
                new Camino { CamCamino = "pendiente", CamLabel = "Pendiente", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
                new Camino { CamCamino = "eliminar", CamLabel = "Eliminar", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
                new Camino { CamCamino = "simplificar", CamLabel = "Simplificar", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
                new Camino { CamCamino = "automatizar", CamLabel = "Automatizar", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
                new Camino { CamCamino = "aclarar_procedimiento", CamLabel = "Aclarar Procedimiento", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
                new Camino { CamCamino = "mantener", CamLabel = "Mantener", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" },
                new Camino { CamCamino = "obsoleto", CamLabel = "Obsoleto", CamTipoCamino = "decidido", CamDescripcionCamino = "Camino decidido por el Comité de Poda" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Categoria.AnyAsync())
        {
            var macroproyecto = await db.TipoCategoria.FirstAsync(t => t.TicTipoCategoria == "macroproyecto");
            var proyecto = await db.TipoCategoria.FirstAsync(t => t.TicTipoCategoria == "proyecto_organizacional");

            db.Categoria.AddRange(new[]
            {
                new Categoria { CatCategoria = "Cultura", CatLabel = "Cultura", CatTicIdTipoCategoria = macroproyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Ciclo PVO", CatLabel = "Ciclo PVO", CatTicIdTipoCategoria = macroproyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Operaciones", CatLabel = "Operaciones", CatTicIdTipoCategoria = macroproyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Compras", CatLabel = "Compras", CatTicIdTipoCategoria = macroproyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Conecta PRO", CatLabel = "Conecta PRO", CatTicIdTipoCategoria = proyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Conecta PVO", CatLabel = "Conecta PVO", CatTicIdTipoCategoria = proyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Conecta Talento Humano", CatLabel = "Conecta Talento Humano", CatTicIdTipoCategoria = proyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "GPS", CatLabel = "GPS", CatTicIdTipoCategoria = proyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "SST", CatLabel = "SST", CatTicIdTipoCategoria = proyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Backlog", CatLabel = "Backlog", CatTicIdTipoCategoria = proyecto.TicIdTipoCategoria },
                new Categoria { CatCategoria = "Sherlock 2.0", CatLabel = "Sherlock 2.0", CatTicIdTipoCategoria = proyecto.TicIdTipoCategoria }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.TipoSituacion.AnyAsync())
        {
            db.TipoSituacion.AddRange(new[]
            {
                new TipoSituacion { SitTipoSituacion = "un problema", SitLabel = "Un Problema", SitDescripcionTipoSituacion = "Algo falla, genera errores o reprocesos" },
                new TipoSituacion { SitTipoSituacion = "una dificultad", SitLabel = "Una Dificultad", SitDescripcionTipoSituacion = "Funciona, pero consume más tiempo o esfuerzo del necesario" },
                new TipoSituacion { SitTipoSituacion = "una oportunidad de mejora", SitLabel = "Una Oportunidad de Mejora", SitDescripcionTipoSituacion = "Funciona, pero se podría hacer mejor" },
                new TipoSituacion { SitTipoSituacion = "se repite con otro proceso", SitLabel = "Se Repite con Otro Proceso", SitDescripcionTipoSituacion = "Se repite con otro proceso, reporte o sistema" },
                new TipoSituacion { SitTipoSituacion = "no agrega valor", SitLabel = "No Agrega Valor", SitDescripcionTipoSituacion = "No agrega valor al proceso, al cliente interno o al resultado del área" },
                new TipoSituacion { SitTipoSituacion = "es obsoleta", SitLabel = "Es Obsoleta", SitDescripcionTipoSituacion = "El proceso o actividad es obsoleta" },
                new TipoSituacion { SitTipoSituacion = "nadie lo valida", SitLabel = "Nadie lo Valida", SitDescripcionTipoSituacion = "Lo hacen o lo entregan pero nadie lo valida ni lo usa" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Frecuencia.AnyAsync())
        {
            db.Frecuencia.AddRange(new[]
            {
                new Frecuencia { FreFrecuencia = "diaria", FreLabel = "Diaria", FreDescripcionFrecuencia = "Todos los días" },
                new Frecuencia { FreFrecuencia = "semanal", FreLabel = "Semanal", FreDescripcionFrecuencia = "Una vez a la semana" },
                new Frecuencia { FreFrecuencia = "mensual", FreLabel = "Mensual", FreDescripcionFrecuencia = "Una vez al mes" },
                new Frecuencia { FreFrecuencia = "por_eventos", FreLabel = "Por Eventos", FreDescripcionFrecuencia = "Por eventos puntuales" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Control.AnyAsync())
        {
            db.Control.AddRange(new[]
            {
                new Control { ConControl = "si", ConLabel = "Sí", ConDescripcionControl = "Tiene control legal, de calidad o seguridad" },
                new Control { ConControl = "no", ConLabel = "No", ConDescripcionControl = "No tiene control legal, de calidad o seguridad" },
                new Control { ConControl = "no_se", ConLabel = "No Sé", ConDescripcionControl = "No sabe si tiene control legal, de calidad o seguridad" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Afectacion.AnyAsync())
        {
            db.Afectacion.AddRange(new[]
            {
                new Afectacion { AfeAfectacion = "a_mi", AfeLabel = "A Mí", AfeDescripcionAfectacion = "A mí" },
                new Afectacion { AfeAfectacion = "a_mi_area", AfeLabel = "A Mi Área", AfeDescripcionAfectacion = "A mi área" },
                new Afectacion { AfeAfectacion = "a_otra_area", AfeLabel = "A Otra Área", AfeDescripcionAfectacion = "A otra área" },
                new Afectacion { AfeAfectacion = "al_cliente_externo", AfeLabel = "Al Cliente Externo", AfeDescripcionAfectacion = "Al cliente externo" }
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Criticidad.AnyAsync())
        {
            db.Criticidad.AddRange(new[]
            {
                new Criticidad { CriCriticidad = "baja", CriLabel = "Baja", CriValorPuntajeMinimo = 0 },
                new Criticidad { CriCriticidad = "media", CriLabel = "Media", CriValorPuntajeMinimo = 6 },
                new Criticidad { CriCriticidad = "alta", CriLabel = "Alta", CriValorPuntajeMinimo = 8 }
            });
            await db.SaveChangesAsync();
        }

        // Los grupos de duplicados NO se siembran: se crean desde el CRUD a medida que el
        // Comité va agrupando las propuestas que considera duplicadas.
    }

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
            new Parametro { ParParametro = "horas_jornada_laboral", ParValorParametro = 8, ParDescripcionParametro = "Horas por jornada laboral" }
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
        var control = await db.Control.FirstAsync();
        var caminoSugerido = await db.Camino.FirstAsync(c => c.CamTipoCamino == "sugerido" && c.CamCamino == "automatizar");
        var caminoDecidido = await db.Camino.FirstAsync(c => c.CamTipoCamino == "decidido" && c.CamCamino == "pendiente");
        var herramienta = await db.Herramienta.FirstAsync(h => h.HerHerramienta == "Excel");
        var afectacion = await db.Afectacion.FirstAsync(a => a.AfeAfectacion == "a_mi_area");
        var tipoCreacion = await db.TipoEvento.FirstAsync(t => t.TieTipoEvento == TipoEventoPropuesta.Creacion);
        var proceso = await db.Proceso.FirstAsync(p => p.ProProceso == "Producir");
        var criticidadMedia = await db.Criticidad.FirstAsync(c => c.CriCriticidad == "media");
        var criticidadAlta = await db.Criticidad.FirstAsync(c => c.CriCriticidad == "alta");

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
                PreProIdProceso = proceso.ProIdProceso,
                PreTipoProceso = proceso.ProTipoProceso,
                PreCriIdCriticidad = criticidadMedia.CriIdCriticidad,
                PreValorPuntajeCriticidad = criticidadMedia.CriValorPuntajeMinimo,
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
                PreProIdProceso = proceso.ProIdProceso,
                PreTipoProceso = proceso.ProTipoProceso,
                PreCriIdCriticidad = criticidadAlta.CriIdCriticidad,
                PreValorPuntajeCriticidad = criticidadAlta.CriValorPuntajeMinimo,
                PreOlaIdOla = ola.OlaIdOla,
                PreEstadoPropuesta = EstadoPropuesta.EnProgreso,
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
                EvtTieIdTipoEvento = tipoCreacion.TieIdTipoEvento,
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
