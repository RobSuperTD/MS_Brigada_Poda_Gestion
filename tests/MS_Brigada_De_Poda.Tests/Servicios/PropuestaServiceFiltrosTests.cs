using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using BrigadaDePoda.Api.Dtos.Propuestas;
using BrigadaDePoda.Api.Seguridad;
using BrigadaDePoda.Api.Servicios;
using BrigadaDePoda.Api.Servicios.Externos;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using MS_Brigada_De_Poda.Tests.Soporte;
using Xunit;

namespace MS_Brigada_De_Poda.Tests.Servicios;

/// <summary>Filtros combinables del backlog y acciones masivas (US-CM-01).</summary>
public class PropuestaServiceFiltrosTests
{
    private const string DocumentoComite = "1000000304";
    private const string DocumentoColaborador = "1000000303";

    private static (PropuestaService Servicio, ContextoEnMemoria Contexto) CrearServicio(
        string documentoActual = DocumentoComite,
        params string[] colaboradores)
    {
        var contexto = new ContextoEnMemoria();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(c => c.Documento).Returns(documentoActual);

        var organizacion = new Mock<IOrganizacionService>();
        var equipo = colaboradores.ToArray();
        organizacion
            .Setup(o => o.ObtenerDocumentosColaboradoresAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(equipo);
        organizacion
            .Setup(o => o.ResolverJefeInmediatoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DocumentoComite);

        var identidad = new Mock<IIdentityService>();
        identidad
            .Setup(i => i.ObtenerPersonaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string documento, CancellationToken _) => new PersonaIdentidad
            {
                Documento = documento,
                Nombre = "Persona de prueba",
                Area = "PRODUCCION",
                Subarea = "PRODUCCION SUPER"
            });
        identidad
            .Setup(i => i.ObtenerDocumentosPorAreaAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string? area, string? subarea, CancellationToken _) =>
                area == "PRODUCCION"
                    ? new[] { DocumentoColaborador, "99999999" }
                    : Array.Empty<string>());

        var servicio = new PropuestaService(
            contexto.Db,
            new CalculadoraHoras(new Dictionary<string, decimal>()),
            new CalculadoraCriticidad(),
            new ResolutorOla(contexto.Db, contexto.Reloj),
            identidad.Object,
            organizacion.Object,
            currentUser.Object);

        return (servicio, contexto);
    }

    private static Propuesta CrearPropuesta(
        ContextoEnMemoria contexto,
        string documentoCreador,
        string actividad,
        string estado = EstadoPropuesta.Nueva,
        string? caminoDecidido = null,
        string? criticidad = null,
        string? proceso = null,
        decimal horas = 10m,
        bool requiereAprobacion = false,
        long? grupoDuplicado = null,
        string? autor = null)
    {
        var propuesta = new Propuesta
        {
            PreIdDocumentoCreador = documentoCreador,
            PreNombreCreador = autor ?? "Autor",
            PreActividadProceso = actividad,
            PreQuePasa = "Descripcion",
            PreEstadoPropuesta = estado,
            PreCamIdCaminoDecidido = caminoDecidido is null
                ? null
                : contexto.Db.Camino.First(c => c.CamCamino == caminoDecidido).CamIdCamino,
            PreCriIdCriticidad = criticidad is null
                ? null
                : contexto.Db.Criticidad.First(c => c.CriCriticidad == criticidad).CriIdCriticidad,
            PreProIdProceso = proceso is null
                ? null
                : contexto.Db.Proceso.First(p => p.ProProceso == proceso).ProIdProceso,
            PreValorHorasMesTotal = horas,
            PreValorHorasAnoTotal = horas * 12,
            PreRequiereAprobacion = requiereAprobacion,
            PreGruIdGrupoDuplicado = grupoDuplicado,
            PreUsuarioCreacion = documentoCreador,
            PreFechaCreacion = DateTime.UtcNow
        };

        contexto.Db.Propuesta.Add(propuesta);
        contexto.Db.SaveChanges();

        return propuesta;
    }

    private static async Task SembrarCatalogos(ContextoEnMemoria contexto)
    {
        if (await contexto.Db.Camino.AnyAsync())
        {
            return;
        }

        contexto.Db.Camino.AddRange(
            new Camino { CamCamino = "eliminar", CamTipoCamino = "decidido" },
            new Camino { CamCamino = "automatizar", CamTipoCamino = "decidido" });
        contexto.Db.Criticidad.AddRange(
            new Criticidad { CriCriticidad = "baja", CriValorPuntajeMinimo = 0 },
            new Criticidad { CriCriticidad = "alta", CriValorPuntajeMinimo = 8 });
        contexto.Db.Proceso.Add(new Proceso { ProProceso = "Producir", ProTipoProceso = "critico" });
        contexto.Db.GrupoDuplicado.Add(new GrupoDuplicado { GruGrupoDuplicado = "D01" });
        await contexto.Db.SaveChangesAsync();
    }

    /// <summary>Sembra un miembro del Comité y devuelve su id en <c>persona_rol</c>.</summary>
    private static async Task<long> SembrarMiembroComiteAsync(
        ContextoEnMemoria contexto,
        string documento,
        string nombre)
    {
        var rol = await contexto.Db.Rol.FirstOrDefaultAsync(r => r.RolRol == RolComite.MiembroComite);
        if (rol is null)
        {
            rol = new Rol
            {
                RolRol = RolComite.MiembroComite,
                RolLabel = RolComite.MiembroComiteLabel,
                RolUsuarioCreacion = "test",
                RolFechaCreacion = DateTime.UtcNow
            };
            contexto.Db.Rol.Add(rol);
            await contexto.Db.SaveChangesAsync();
        }

        var persona = new PersonaRol
        {
            PerRolIdRol = rol.RolIdRol,
            PerIdDocumentoPersona = documento,
            PerNombrePersona = nombre,
            PerUsuarioCreacion = "test",
            PerFechaCreacion = DateTime.UtcNow
        };

        contexto.Db.PersonaRol.Add(persona);
        await contexto.Db.SaveChangesAsync();

        return persona.PerIdPersonaRol;
    }

    [Fact]
    public async Task Listar_FiltraPorEstado()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Nueva", EstadoPropuesta.Nueva);
        CrearPropuesta(contexto, "2", "Ejecutada", EstadoPropuesta.Ejecutada);

        var (items, total) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Estados = new[] { EstadoPropuesta.Ejecutada }
        });

        total.Should().Be(1);
        items.Single().PreActividadProceso.Should().Be("Ejecutada");
    }

    [Fact]
    public async Task Listar_FiltraPorCaminoDecidido()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Sin camino");
        CrearPropuesta(contexto, "2", "Con camino", caminoDecidido: "automatizar");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            CaminosDecididos = new[] { "automatizar" }
        });

        items.Should().HaveCount(1);
        items.Single().PreActividadProceso.Should().Be("Con camino");
    }

    [Fact]
    public async Task Listar_FiltraPorCriticidad()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Baja", criticidad: "baja");
        CrearPropuesta(contexto, "2", "Alta", criticidad: "alta");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Criticidad = "alta"
        });

        items.Should().HaveCount(1);
        items.Single().PreActividadProceso.Should().Be("Alta");
    }

    [Fact]
    public async Task Listar_FiltraPorProceso()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Sin proceso");
        CrearPropuesta(contexto, "2", "Con proceso", proceso: "Producir");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Procesos = new[] { "Producir" }
        });

        items.Should().HaveCount(1);
        items.Single().PreActividadProceso.Should().Be("Con proceso");
    }

    [Fact]
    public async Task Listar_FiltraPorRangoDeHoras()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "Poca", horas: 5m);
        CrearPropuesta(contexto, "2", "Mucha", horas: 50m);

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            HorasMesMin = 10m,
            HorasMesMax = 100m
        });

        items.Should().HaveCount(1);
        items.Single().PreActividadProceso.Should().Be("Mucha");
    }

    [Fact]
    public async Task Listar_FiltraPorRequiereAprobacion()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "Normal");
        CrearPropuesta(contexto, "2", "En revision", requiereAprobacion: true);

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            RequiereAprobacion = true
        });

        items.Should().HaveCount(1);
        items.Single().PreActividadProceso.Should().Be("En revision");
    }

    [Fact]
    public async Task Listar_FiltraPorGrupoDuplicado()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        var grupo = await contexto.Db.GrupoDuplicado.FirstAsync();
        CrearPropuesta(contexto, "1", "Agrupada", grupoDuplicado: grupo.GruIdGrupoDuplicado);
        CrearPropuesta(contexto, "2", "Suelta");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            GrupoDuplicadoIds = new[] { grupo.GruIdGrupoDuplicado }
        });

        items.Should().HaveCount(1);
        items.Single().PreActividadProceso.Should().Be("Agrupada");
    }

    [Fact]
    public async Task Listar_FiltraPorVariosResponsables()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);

        var ana = await SembrarMiembroComiteAsync(contexto, "1000000313", "Brigada Sintética Ocho");
        var luis = await SembrarMiembroComiteAsync(contexto, "1000000307", "Brigada Sintética Dos");

        var primera = CrearPropuesta(contexto, "1", "De Ana");
        primera.PrePerIdPersonaRol = ana;
        var segunda = CrearPropuesta(contexto, "2", "De Luis");
        segunda.PrePerIdPersonaRol = luis;
        CrearPropuesta(contexto, "3", "Sin responsable");
        await contexto.Db.SaveChangesAsync();

        var (items, total) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            ResponsableIds = new[] { ana, luis }
        });

        total.Should().Be(2);
        items.Select(p => p.PreActividadProceso).Should().BeEquivalentTo(new[] { "De Ana", "De Luis" });
    }

    [Fact]
    public async Task Listar_SoloMiResponsable_FiltraPorElUsuarioEnSesion()
    {
        var (servicio, contexto) = CrearServicio(DocumentoComite);
        await SembrarCatalogos(contexto);

        var mia = await SembrarMiembroComiteAsync(contexto, DocumentoComite, "Miembro en sesion");
        var otra = await SembrarMiembroComiteAsync(contexto, "1000000313", "Brigada Sintética Ocho");

        var primera = CrearPropuesta(contexto, "1", "Mia");
        primera.PrePerIdPersonaRol = mia;
        var segunda = CrearPropuesta(contexto, "2", "De otra");
        segunda.PrePerIdPersonaRol = otra;
        await contexto.Db.SaveChangesAsync();

        var (items, total) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            SoloMiResponsable = true
        });

        total.Should().Be(1);
        items.Single().PreActividadProceso.Should().Be("Mia");
    }

    [Fact]
    public async Task Listar_FiltraPorVariosGruposDuplicados()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);

        var primero = await contexto.Db.GrupoDuplicado.FirstAsync();
        var segundo = new GrupoDuplicado { GruGrupoDuplicado = "D02" };
        contexto.Db.GrupoDuplicado.Add(segundo);
        await contexto.Db.SaveChangesAsync();

        var agrupada = CrearPropuesta(contexto, "1", "Agrupada", grupoDuplicado: primero.GruIdGrupoDuplicado);
        var otraAgrupada = CrearPropuesta(contexto, "2", "Otra agrupada", grupoDuplicado: segundo.GruIdGrupoDuplicado);
        CrearPropuesta(contexto, "3", "Suelta");

        var (items, total) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            GrupoDuplicadoIds = new[] { primero.GruIdGrupoDuplicado, segundo.GruIdGrupoDuplicado }
        });

        total.Should().Be(2);
        items.Should().Contain(p => p.PreIdPropuesta == agrupada.PreIdPropuesta);
        items.Should().Contain(p => p.PreIdPropuesta == otraAgrupada.PreIdPropuesta);
    }

    [Fact]
    public async Task Listar_FechaSinZonaHoraria_NoFalla()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Con fecha");

        // El filtro de fecha llega del query string como DateTimeKind.Unspecified: comparar
        // contra una columna `timestamp with time zone` lanzaba una excepcion en PostgreSQL.
        var desde = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);
        var hasta = new DateTime(2026, 12, 31, 0, 0, 0, DateTimeKind.Unspecified);

        var (_, total) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Desde = desde,
            Hasta = hasta
        });

        total.Should().Be(1);
    }

    [Fact]
    public async Task Listar_FiltraPorArea()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, DocumentoColaborador, "De produccion");
        CrearPropuesta(contexto, "55555555", "De otra area");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Area = "PRODUCCION"
        });

        items.Should().HaveCount(1);
        items.Single().PreActividadProceso.Should().Be("De produccion");
    }

    [Fact]
    public async Task Listar_OrdenaPorHorasDescendente()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "Poca", horas: 5m);
        CrearPropuesta(contexto, "2", "Mucha", horas: 50m);
        CrearPropuesta(contexto, "3", "Media", horas: 20m);

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Orden = OrdenPropuesta.Horas,
            Direccion = DireccionOrden.Desc
        });

        items.Select(i => i.PreActividadProceso).Should().ContainInOrder("Mucha", "Media", "Poca");
    }

    [Fact]
    public async Task Listar_OrdenaPorActividadAscendente()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "Zeta");
        CrearPropuesta(contexto, "2", "Alfa");
        CrearPropuesta(contexto, "3", "Media");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Orden = OrdenPropuesta.Actividad,
            Direccion = DireccionOrden.Asc
        });

        items.Select(i => i.PreActividadProceso).Should().ContainInOrder("Alfa", "Media", "Zeta");
    }

    [Fact]
    public async Task Listar_SinDireccion_MantieneElOrdenNaturalPorFecha()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "Antigua");
        CrearPropuesta(contexto, "2", "Reciente");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Orden = OrdenPropuesta.Actividad
        });

        // Sin direccion explicita se ordena por fecha descendente (la mas reciente primero).
        items.First().PreActividadProceso.Should().Be("Reciente");
    }

    [Fact]
    public async Task Listar_OrdenaPorCriticidadAscendente()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Alta", criticidad: "alta");
        CrearPropuesta(contexto, "2", "Baja", criticidad: "baja");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Orden = OrdenPropuesta.Criticidad,
            Direccion = DireccionOrden.Asc
        });

        items.First().PreCriCriticidad!.CriCriticidad.Should().Be("baja");
    }

    [Fact]
    public async Task Listar_LaBusquedaCubreActividadAutorYDescripcion()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "Consolidar ventas");
        CrearPropuesta(contexto, "2", "Otra actividad", autor: "Zapata");

        var porActividad = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Busqueda = "Consolidar"
        });
        porActividad.Items.Should().HaveCount(1);

        var porAutor = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Busqueda = "Zapata"
        });
        porAutor.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task ObtenerResumen_CuentaSoloLoQueCumpleElFiltro()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Nueva", EstadoPropuesta.Nueva, horas: 10m);
        CrearPropuesta(contexto, "2", "Alta", EstadoPropuesta.Revisada, criticidad: "alta", horas: 30m);
        CrearPropuesta(contexto, "3", "Ejecutada", EstadoPropuesta.Ejecutada, horas: 20m);

        var resumen = await servicio.ObtenerResumenAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog
        });

        resumen.Total.Should().Be(3);
        resumen.HorasMesTotal.Should().Be(60m);
        resumen.EnEstado(EstadoPropuesta.Nueva).Should().Be(1);
        resumen.EnEstado(EstadoPropuesta.Ejecutada).Should().Be(1);
    }

    [Fact]
    public async Task AccionMasiva_CambiaElEstadoDeTodasLasPropuestas()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "A");
        CrearPropuesta(contexto, "2", "B");

        var resultados = await servicio.AccionMasivaAsync(new AccionMasivaRequest
        {
            IdsPropuesta = new List<long> { 1, 2 },
            Accion = AccionMasivaTipo.Estado,
            Estado = EstadoPropuesta.Revisada
        });

        resultados.Should().HaveCount(2);
        resultados.Should().OnlyContain(r => r.Exitosa);

        var propuestas = await contexto.Db.Propuesta.ToListAsync();
        propuestas.Should().OnlyContain(p => p.PreEstadoPropuesta == EstadoPropuesta.Revisada);
    }

    [Fact]
    public async Task AccionMasiva_ReportaElErrorDeCadaPropuestaSinRevertirLasOtras()
    {
        var (servicio, contexto) = CrearServicio();
        var abierta = CrearPropuesta(contexto, "1", "A");
        var cerrada = CrearPropuesta(contexto, "2", "B", EstadoPropuesta.Cerrada);

        var resultados = await servicio.AccionMasivaAsync(new AccionMasivaRequest
        {
            IdsPropuesta = new List<long> { abierta.PreIdPropuesta, cerrada.PreIdPropuesta },
            Accion = AccionMasivaTipo.Estado,
            Estado = EstadoPropuesta.Revisada
        });

        resultados.Should().HaveCount(2);
        resultados.Single(r => r.IdPropuesta == abierta.PreIdPropuesta).Exitosa.Should().BeTrue();
        // La cerrada no admite la transicion: se reporta el error sin revertir la otra.
        resultados.Single(r => r.IdPropuesta == cerrada.PreIdPropuesta).Exitosa.Should().BeFalse();

        var actualizada = await contexto.Db.Propuesta.FirstAsync(p => p.PreIdPropuesta == abierta.PreIdPropuesta);
        actualizada.PreEstadoPropuesta.Should().Be(EstadoPropuesta.Revisada);
    }

    [Fact]
    public async Task AccionMasiva_RechazaUnaAccionDesconocida()
    {
        var (servicio, contexto) = CrearServicio();

        var error = await Assert.ThrowsAsync<ErrorNegocioException>(() =>
            servicio.AccionMasivaAsync(new AccionMasivaRequest
            {
                IdsPropuesta = new List<long> { 1 },
                Accion = "inventada"
            }));

        error.Codigo.Should().Be("ACCION_INVALIDA");
    }

    [Fact]
    public async Task AccionMasiva_ExigeAlMenosUnaPropuesta()
    {
        var (servicio, contexto) = CrearServicio();

        var error = await Assert.ThrowsAsync<ErrorNegocioException>(() =>
            servicio.AccionMasivaAsync(new AccionMasivaRequest
            {
                IdsPropuesta = new List<long>(),
                Accion = AccionMasivaTipo.Estado,
                Estado = EstadoPropuesta.Revisada
            }));

        error.Codigo.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task ExportarXlsx_RespetaElCorteDeFiltros()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        CrearPropuesta(contexto, "1", "Se incluye", criticidad: "alta");
        CrearPropuesta(contexto, "2", "Se excluye", criticidad: "baja");

        var libro = await servicio.ExportarXlsxAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Criticidad = "alta"
        });

        using var xlsx = new ClosedXML.Excel.XLWorkbook(new MemoryStream(libro));
        var hoja = xlsx.Worksheet("Backlog");

        var actividades = hoja.Column(2).CellsUsed().Skip(1).Select(c => c.GetString()).ToList();

        actividades.Should().Contain("Se incluye");
        actividades.Should().NotContain("Se excluye");
    }

    [Fact]
    public async Task ObtenerDuplicados_DistingueLasHorasReportadasDeLasSinDuplicar()
    {
        var (servicio, contexto) = CrearServicio();
        await SembrarCatalogos(contexto);
        var grupo = await contexto.Db.GrupoDuplicado.FirstAsync();

        CrearPropuesta(contexto, "1", "Primera", horas: 20m, grupoDuplicado: grupo.GruIdGrupoDuplicado);
        CrearPropuesta(contexto, "2", "Segunda", horas: 30m, grupoDuplicado: grupo.GruIdGrupoDuplicado);

        var resumen = await servicio.ObtenerDuplicadosAsync();

        var grupoResumen = resumen.Single(r => r.IdGrupoDuplicado == grupo.GruIdGrupoDuplicado);
        grupoResumen.CantidadPropuestas.Should().Be(2);
        grupoResumen.HorasMesReportadas.Should().Be(50m);
        // Solo la primera propuesta del grupo acumula horas (R-DUP).
        grupoResumen.HorasMesSinDuplicar.Should().Be(20m);
    }
}
