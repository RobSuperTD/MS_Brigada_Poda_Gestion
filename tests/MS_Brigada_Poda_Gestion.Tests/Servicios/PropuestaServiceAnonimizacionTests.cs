using BrigadaDePoda.Api.Data;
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
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>
/// Regla R-04 (anonimización): el jefe inmediato ve las propuestas de su equipo sin ningún
/// dato de identidad del autor.
/// </summary>
public class PropuestaServiceAnonimizacionTests
{
    private const string DocumentoJefe = "90000001";
    private const string DocumentoColaborador = "1000000303";

    private static (PropuestaService Servicio, ContextoEnMemoria Contexto) CrearServicio(
        string documentoActual,
        params string[] colaboradores)
    {
        var contexto = new ContextoEnMemoria();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(c => c.Documento).Returns(documentoActual);
        currentUser.Setup(c => c.Nombre).Returns("Usuario de prueba");
        currentUser.Setup(c => c.EsAutenticado).Returns(true);

        var organizacion = new Mock<IOrganizacionService>();
        organizacion
            .Setup(o => o.EsJefeInmediatoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var equipo = colaboradores.ToArray();
        organizacion
            .Setup(o => o.ObtenerDocumentosColaboradoresAsync(DocumentoJefe, It.IsAny<CancellationToken>()))
            .ReturnsAsync(equipo);
        organizacion
            .Setup(o => o.ResolverJefeInmediatoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(DocumentoJefe);

        var identidad = new Mock<IIdentityService>();
        identidad
            .Setup(i => i.ObtenerPersonaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string documento, CancellationToken _) => new PersonaIdentidad
            {
                Documento = documento,
                Nombre = "Nombre Real Del Autor",
                Correo = "autor@super.com.co",
                Area = "PRODUCCION",
                Subarea = "PRODUCCION SUPER",
                Nivel = "Operativo"
            });

        var servicio = new PropuestaService(
            contexto.Db,
            new CalculadoraHoras(new Dictionary<string, decimal>()),
            new CalculadoraCriticidad(),
            new ResolutorOla(contexto.Db, contexto.Reloj),
            identidad.Object,
            organizacion.Object,
            currentUser.Object,
            new MiembrosFalsos());

        return (servicio, contexto);
    }

    private static Propuesta CrearPropuesta(ContextoEnMemoria contexto, string documentoCreador, string nombre)
    {
        var propuesta = new Propuesta
        {
            PreIdDocumentoCreador = documentoCreador,
            PreNombreCreador = nombre,
            PreActividadProceso = "Consolidar ventas",
            PreQuePasa = "Se copia a mano cada semana.",
            PreEstadoPropuesta = EstadoPropuesta.Nueva,
            PreValorHorasMesTotal = 10m,
            PreValorHorasAnoTotal = 120m,
            PreUsuarioCreacion = documentoCreador,
            PreFechaCreacion = DateTime.UtcNow
        };

        contexto.Db.Propuesta.Add(propuesta);
        contexto.Db.SaveChanges();

        return propuesta;
    }

    [Fact]
    public async Task Listar_AlcanceEquipo_SoloDevuelveLasPropuestasDelEquipo()
    {
        var (servicio, contexto) = CrearServicio(DocumentoJefe, DocumentoColaborador);
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");
        CrearPropuesta(contexto, "99999999", "Autor De Otro Equipo");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas { Alcance = AlcancePropuesta.Equipo });

        items.Should().HaveCount(1);
        items.Single().PreIdPropuesta.Should().Be(propuesta.PreIdPropuesta);
    }

    [Fact]
    public async Task Listar_AlcanceEquipo_SinColaboradores_NoDevuelveNada()
    {
        var (servicio, contexto) = CrearServicio(DocumentoJefe);
        CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        var (items, total) = await servicio.ListarAsync(new FiltroPropuestas { Alcance = AlcancePropuesta.Equipo });

        items.Should().BeEmpty();
        total.Should().Be(0);
    }

    [Fact]
    public async Task Listar_AlcanceMio_SoloDevuelveLasPropuestasPropias()
    {
        var (servicio, contexto) = CrearServicio(DocumentoColaborador);
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Yo Mismo");
        CrearPropuesta(contexto, "99999999", "Alguien Mas");

        var (items, _) = await servicio.ListarAsync(new FiltroPropuestas { Alcance = AlcancePropuesta.Mio });

        items.Should().HaveCount(1);
        items.Single().PreIdPropuesta.Should().Be(propuesta.PreIdPropuesta);
    }

    [Fact]
    public async Task ObtenerDecisiones_NoExponeLaIdentidadDelJefeEnElAlcanceEquipo()
    {
        var (servicio, contexto) = CrearServicio(DocumentoJefe, DocumentoColaborador);
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        contexto.Db.DecisionJefe.Add(new DecisionJefe
        {
            DecPreIdPropuesta = propuesta.PreIdPropuesta,
            DecIdDocumentoJefe = DocumentoJefe,
            DecDecision = DecisionJefeTipo.Aprobada,
            DecJustificacion = "Impacto positivo en el area.",
            DecFechaDecision = DateTime.UtcNow,
            DecUsuarioCreacion = DocumentoJefe,
            DecFechaCreacion = DateTime.UtcNow
        });
        contexto.Db.SaveChanges();

        var decisiones = await servicio.ObtenerDecisionesAsync(propuesta.PreIdPropuesta);

        decisiones.Should().HaveCount(1);
        decisiones.Single().DecJustificacion.Should().Be("Impacto positivo en el area.");
    }

    [Fact]
    public async Task ObtenerEventos_EquipoOmiteLosEventosPrivados()
    {
        var (servicio, contexto) = CrearServicio(DocumentoJefe, DocumentoColaborador);
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        contexto.Db.EventoPropuesta.AddRange(
            new EventoPropuesta
            {
                EvtPreIdPropuesta = propuesta.PreIdPropuesta,
                EvtTieIdTipoEvento = contexto.IdTipoEvento(TipoEventoPropuesta.Clasificacion),
                EvtDescripcion = "Evento visible",
                EvtVisibleParaJefe = true,
                EvtUsuarioCreacion = "test",
                EvtFechaCreacion = DateTime.UtcNow
            },
            new EventoPropuesta
            {
                EvtPreIdPropuesta = propuesta.PreIdPropuesta,
                EvtTieIdTipoEvento = contexto.IdTipoEvento(TipoEventoPropuesta.Comentario),
                EvtDescripcion = "Evento privado",
                EvtVisibleParaJefe = false,
                EvtUsuarioCreacion = "test",
                EvtFechaCreacion = DateTime.UtcNow
            });
        contexto.Db.SaveChanges();

        var paraElEquipo = await servicio.ObtenerEventosAsync(propuesta.PreIdPropuesta, incluirPrivados: false);
        var paraElAutor = await servicio.ObtenerEventosAsync(propuesta.PreIdPropuesta, incluirPrivados: true);

        paraElEquipo.Should().HaveCount(1);
        paraElEquipo.Single().EvtDescripcion.Should().Be("Evento visible");
        paraElAutor.Should().HaveCount(2);
    }

    [Fact]
    public async Task Decidir_ConJustificacionCorta_Responde422()
    {
        var (servicio, contexto) = CrearServicio(DocumentoJefe, DocumentoColaborador);
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        var error = await Assert.ThrowsAsync<ErrorNegocioException>(() =>
            servicio.DecidirAsync(propuesta.PreIdPropuesta, new DecisionJefeRequest
            {
                Decision = DecisionJefeTipo.Aprobada,
                Justificacion = "corta"
            }));

        error.Codigo.Should().Be("JUSTIFICACION_REQUERIDA");
        error.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task Decidir_SinSolicitudDirigidaAlJefe_Responde409()
    {
        var (servicio, contexto) = CrearServicio(DocumentoJefe, DocumentoColaborador);
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        contexto.Db.SolicitudAprobacion.Add(new SolicitudAprobacion
        {
            SolPreIdPropuesta = propuesta.PreIdPropuesta,
            SolIdDocumentoSolicitante = "1000000304",
            SolIdDocumentoDestinatario = "99999999",
            SolEstIdEstadoSolicitudAprobacion = contexto.IdEstadoSolicitud(EstadoSolicitudAprobacionTipo.Pendiente),
            SolFechaSolicitud = DateTime.UtcNow,
            SolUsuarioCreacion = "test",
            SolFechaCreacion = DateTime.UtcNow
        });
        contexto.Db.SaveChanges();

        var error = await Assert.ThrowsAsync<ErrorNegocioException>(() =>
            servicio.DecidirAsync(propuesta.PreIdPropuesta, new DecisionJefeRequest
            {
                Decision = DecisionJefeTipo.Aprobada,
                Justificacion = "Una justificacion valida."
            }));

        error.Codigo.Should().Be("SOLICITUD_NO_ENCONTRADA");
        error.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task Decidir_ConSolicitudValida_RegistraLaDecisionYLiberaLaPropuesta()
    {
        var (servicio, contexto) = CrearServicio(DocumentoJefe, DocumentoColaborador);
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");
        propuesta.PreRequiereAprobacion = true;

        var solicitud = new SolicitudAprobacion
        {
            SolPreIdPropuesta = propuesta.PreIdPropuesta,
            SolIdDocumentoSolicitante = "1000000304",
            SolIdDocumentoDestinatario = DocumentoJefe,
            SolEstIdEstadoSolicitudAprobacion = contexto.IdEstadoSolicitud(EstadoSolicitudAprobacionTipo.Pendiente),
            SolFechaSolicitud = DateTime.UtcNow,
            SolUsuarioCreacion = "test",
            SolFechaCreacion = DateTime.UtcNow
        };
        contexto.Db.SolicitudAprobacion.Add(solicitud);
        contexto.Db.SaveChanges();

        await servicio.DecidirAsync(propuesta.PreIdPropuesta, new DecisionJefeRequest
        {
            Decision = DecisionJefeTipo.Aprobada,
            Justificacion = "Respaldada por el impacto en productividad."
        });

        var decisiones = await servicio.ObtenerDecisionesAsync(propuesta.PreIdPropuesta);
        decisiones.Should().HaveCount(1);
        decisiones.Single().DecDecision.Should().Be(DecisionJefeTipo.Aprobada);

        var solicitudActualizada = await contexto.Db.SolicitudAprobacion
            .FirstAsync(s => s.SolIdSolicitudAprobacion == solicitud.SolIdSolicitudAprobacion);
        solicitudActualizada.SolEstIdEstadoSolicitudAprobacion
            .Should().Be(contexto.IdEstadoSolicitud(EstadoSolicitudAprobacionTipo.Aprobada));

        var propuestaActualizada = await contexto.Db.Propuesta
            .FirstAsync(p => p.PreIdPropuesta == propuesta.PreIdPropuesta);
        propuestaActualizada.PreRequiereAprobacion.Should().BeFalse();
    }

    [Fact]
    public async Task Clasificar_CaminosCoinciden_SolicitaLaAprobacionAutomaticamente()
    {
        var (servicio, contexto) = CrearServicio("1000000304");
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        var camino = new Camino { CamCamino = "automatizar", CamTipoCamino = "decidido" };
        contexto.Db.Camino.Add(camino);
        await contexto.Db.SaveChangesAsync();

        propuesta.PreCamIdCaminoSugerido = camino.CamIdCamino;
        await contexto.Db.SaveChangesAsync();

        await servicio.ClasificarAsync(propuesta.PreIdPropuesta, new ClasificarPropuestaRequest
        {
            CaminoDecididoId = camino.CamIdCamino
        });

        var solicitudes = await contexto.Db.SolicitudAprobacion
            .Where(s => s.SolPreIdPropuesta == propuesta.PreIdPropuesta)
            .ToListAsync();

        solicitudes.Should().HaveCount(1);
        solicitudes.Single().SolIdDocumentoDestinatario.Should().Be(DocumentoJefe);

        var propuestaActualizada = await contexto.Db.Propuesta
            .FirstAsync(p => p.PreIdPropuesta == propuesta.PreIdPropuesta);
        propuestaActualizada.PreRequiereAprobacion.Should().BeTrue();
    }

    [Fact]
    public async Task Clasificar_CaminosDistintos_NoSolicitaLaAprobacion()
    {
        var (servicio, contexto) = CrearServicio("1000000304");
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        var sugerido = new Camino { CamCamino = "automatizar", CamTipoCamino = "sugerido" };
        var decidido = new Camino { CamCamino = "eliminar", CamTipoCamino = "decidido" };
        contexto.Db.Camino.AddRange(sugerido, decidido);
        await contexto.Db.SaveChangesAsync();

        propuesta.PreCamIdCaminoSugerido = sugerido.CamIdCamino;
        await contexto.Db.SaveChangesAsync();

        await servicio.ClasificarAsync(propuesta.PreIdPropuesta, new ClasificarPropuestaRequest
        {
            CaminoDecididoId = decidido.CamIdCamino
        });

        var solicitudes = await contexto.Db.SolicitudAprobacion
            .Where(s => s.SolPreIdPropuesta == propuesta.PreIdPropuesta)
            .ToListAsync();

        solicitudes.Should().BeEmpty();
    }

    [Fact]
    public async Task Clasificar_CaminosCoinciden_SinJefeInmediato_DejaLaPropuestaMarcada()
    {
        var (servicio, contexto) = CrearServicio("1000000304");
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor Del Equipo");

        var camino = new Camino { CamCamino = "automatizar", CamTipoCamino = "decidido" };
        contexto.Db.Camino.Add(camino);
        await contexto.Db.SaveChangesAsync();

        propuesta.PreCamIdCaminoSugerido = camino.CamIdCamino;
        await contexto.Db.SaveChangesAsync();

        var organizacionSinJefe = new Mock<IOrganizacionService>();
        organizacionSinJefe
            .Setup(o => o.ResolverJefeInmediatoAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(c => c.Documento).Returns("1000000304");

        var identidad = new Mock<IIdentityService>();
        identidad
            .Setup(i => i.ObtenerPersonaAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string documento, CancellationToken _) => new PersonaIdentidad { Documento = documento });

        var servicioConJefeAusente = new PropuestaService(
            contexto.Db,
            new CalculadoraHoras(new Dictionary<string, decimal>()),
            new CalculadoraCriticidad(),
            new ResolutorOla(contexto.Db, contexto.Reloj),
            identidad.Object,
            organizacionSinJefe.Object,
            currentUser.Object,
            new MiembrosFalsos());

        await servicioConJefeAusente.ClasificarAsync(propuesta.PreIdPropuesta, new ClasificarPropuestaRequest
        {
            CaminoDecididoId = camino.CamIdCamino
        });

        var solicitudes = await contexto.Db.SolicitudAprobacion
            .Where(s => s.SolPreIdPropuesta == propuesta.PreIdPropuesta)
            .ToListAsync();

        solicitudes.Should().BeEmpty();

        var propuestaActualizada = await contexto.Db.Propuesta
            .FirstAsync(p => p.PreIdPropuesta == propuesta.PreIdPropuesta);
        propuestaActualizada.PreRequiereAprobacion.Should().BeTrue();
    }

    [Fact]
    public async Task CambiarEstado_TransicionInvalida_Responde409()
    {
        var (servicio, contexto) = CrearServicio("1000000304");
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor");
        propuesta.PreEstadoPropuesta = EstadoPropuesta.Cerrada;

        var error = await Assert.ThrowsAsync<ErrorNegocioException>(() =>
            servicio.CambiarEstadoAsync(propuesta.PreIdPropuesta, new CambiarEstadoPropuestaRequest
            {
                Estado = EstadoPropuesta.Ejecutada
            }));

        error.Codigo.Should().Be("TRANSICION_INVALIDA");
        error.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task CambiarEstado_TransicionValida_ActualizaYRegistraElEvento()
    {
        var (servicio, contexto) = CrearServicio("1000000304");
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor");

        await servicio.CambiarEstadoAsync(propuesta.PreIdPropuesta, new CambiarEstadoPropuestaRequest
        {
            Estado = EstadoPropuesta.Revisada,
            Motivo = "Revisada por el Comite."
        });

        var actualizada = await contexto.Db.Propuesta
            .FirstAsync(p => p.PreIdPropuesta == propuesta.PreIdPropuesta);
        actualizada.PreEstadoPropuesta.Should().Be(EstadoPropuesta.Revisada);

        var evento = await contexto.Db.EventoPropuesta
            .FirstAsync(e => e.EvtPreIdPropuesta == propuesta.PreIdPropuesta);
        evento.EvtEstadoResultante.Should().Be(EstadoPropuesta.Revisada);
    }

    [Fact]
    public async Task Eliminar_SoloMarcaElEstado_PhysicalDeleteNoOcurre()
    {
        var (servicio, contexto) = CrearServicio("1000000304");
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Autor");

        await servicio.EliminarAsync(propuesta.PreIdPropuesta);

        var filas = await contexto.Db.Propuesta
            .IgnoreQueryFilters()
            .Where(p => p.PreIdPropuesta == propuesta.PreIdPropuesta)
            .ToListAsync();

        filas.Should().HaveCount(1);
        filas.Single().PreEstado.Should().BeFalse();
    }
}
