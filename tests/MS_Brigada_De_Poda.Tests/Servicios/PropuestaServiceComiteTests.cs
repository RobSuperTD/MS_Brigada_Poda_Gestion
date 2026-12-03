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

/// <summary>
/// Reglas nuevas de la tanda de correcciones: responsable de comité (catálogo de roles y
/// balanceo de carga), aprobación automática y acciones masivas.
/// </summary>
public class PropuestaServiceComiteTests
{
    private const string DocumentoComite = "1000000304";
    private const string DocumentoColaborador = "1000000303";

    private static (PropuestaService Servicio, ContextoEnMemoria Contexto) CrearServicio(
        string documentoActual = DocumentoComite)
    {
        var contexto = new ContextoEnMemoria();

        var currentUser = new Mock<ICurrentUser>();
        currentUser.Setup(c => c.Documento).Returns(documentoActual);

        var organizacion = new Mock<IOrganizacionService>();
        organizacion
            .Setup(o => o.ObtenerDocumentosColaboradoresAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());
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
            .ReturnsAsync(Array.Empty<string>());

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

    /// <summary>Siembra el rol de miembro del Comité con las personas indicadas.</summary>
    private static async Task<PersonaRol[]> SembrarComiteAsync(
        ContextoEnMemoria contexto,
        params (string Documento, string Nombre)[] miembros)
    {
        var rol = new Rol
        {
            RolRol = RolComite.MiembroComite,
            RolLabel = RolComite.MiembroComiteLabel,
            RolUsuarioCreacion = "test",
            RolFechaCreacion = DateTime.UtcNow
        };

        contexto.Db.Rol.Add(rol);
        await contexto.Db.SaveChangesAsync();

        var personas = miembros.Select(miembro => new PersonaRol
        {
            PerRolIdRol = rol.RolIdRol,
            PerIdDocumentoPersona = miembro.Documento,
            PerNombrePersona = miembro.Nombre,
            PerUsuarioCreacion = "test",
            PerFechaCreacion = DateTime.UtcNow
        }).ToArray();

        contexto.Db.PersonaRol.AddRange(personas);
        await contexto.Db.SaveChangesAsync();

        return personas;
    }

    private static Propuesta CrearPropuesta(
        ContextoEnMemoria contexto,
        string documentoCreador,
        string actividad,
        string estado = EstadoPropuesta.Nueva,
        long? responsableId = null)
    {
        var propuesta = new Propuesta
        {
            PreIdDocumentoCreador = documentoCreador,
            PreNombreCreador = "Autor",
            PreActividadProceso = actividad,
            PreQuePasa = "Se copia a mano.",
            PreEstadoPropuesta = estado,
            PreValorHorasMesTotal = 10m,
            PreValorHorasAnoTotal = 120m,
            PrePerIdPersonaRol = responsableId,
            PreUsuarioCreacion = documentoCreador,
            PreFechaCreacion = DateTime.UtcNow
        };

        contexto.Db.Propuesta.Add(propuesta);
        contexto.Db.SaveChanges();

        return propuesta;
    }

    [Fact]
    public async Task Crear_AsignaResponsablePorBalanceo()
    {
        var (servicio, contexto) = CrearServicio(DocumentoColaborador);
        await SembrarComiteAsync(contexto, ("10000001", "Miembro A"), ("10000002", "Miembro B"));

        var (id, _) = await servicio.CrearAsync(new CrearPropuestaRequest
        {
            ActividadProceso = "Nueva actividad",
            QuePasa = "Se copia a mano.",
            Borrador = false
        });

        var propuesta = await contexto.Db.Propuesta.FirstAsync(p => p.PreIdPropuesta == id);

        propuesta.PrePerIdPersonaRol.Should().NotBeNull();
        propuesta.PreResponsable.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task Crear_ReparteLaCargaEntreLosMiembrosDelComite()
    {
        var (servicio, contexto) = CrearServicio(DocumentoColaborador);
        await SembrarComiteAsync(contexto, ("10000001", "Miembro A"), ("10000002", "Miembro B"));

        var (primera, _) = await servicio.CrearAsync(new CrearPropuestaRequest
        {
            ActividadProceso = "Actividad 1",
            QuePasa = "Se copia a mano.",
            Borrador = false
        });

        var (segunda, _) = await servicio.CrearAsync(new CrearPropuestaRequest
        {
            ActividadProceso = "Actividad 2",
            QuePasa = "Se copia a mano.",
            Borrador = false
        });

        var responsables = await contexto.Db.Propuesta
            .Where(p => p.PreIdPropuesta == primera || p.PreIdPropuesta == segunda)
            .Select(p => p.PrePerIdPersonaRol)
            .ToListAsync();

        responsables.Should().OnlyHaveUniqueItems();
        responsables.Should().NotContainNulls();
    }

    [Fact]
    public async Task Crear_SinMiembrosDelComite_DejaLaPropuestaSinResponsable()
    {
        var (servicio, contexto) = CrearServicio(DocumentoColaborador);

        var (id, _) = await servicio.CrearAsync(new CrearPropuestaRequest
        {
            ActividadProceso = "Actividad sin comité",
            QuePasa = "Se copia a mano.",
            Borrador = false
        });

        var propuesta = await contexto.Db.Propuesta.FirstAsync(p => p.PreIdPropuesta == id);
        propuesta.PrePerIdPersonaRol.Should().BeNull();
    }

    [Fact]
    public async Task AsignarResponsable_PersisteElMiembroElegido()
    {
        var (servicio, contexto) = CrearServicio();
        var miembros = await SembrarComiteAsync(contexto, ("10000001", "Miembro A"));
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Actividad");

        await servicio.AsignarResponsableAsync(propuesta.PreIdPropuesta, miembros[0].PerIdPersonaRol);

        var actualizada = await contexto.Db.Propuesta.FirstAsync(p => p.PreIdPropuesta == propuesta.PreIdPropuesta);
        actualizada.PrePerIdPersonaRol.Should().Be(miembros[0].PerIdPersonaRol);
        actualizada.PreResponsable.Should().Be("Miembro A");
    }

    [Fact]
    public async Task AsignarResponsable_ConAlguienQueNoEsDelComite_Responde422()
    {
        var (servicio, contexto) = CrearServicio();
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Actividad");

        var error = await Assert.ThrowsAsync<ErrorNegocioException>(() =>
            servicio.AsignarResponsableAsync(propuesta.PreIdPropuesta, 999999));

        error.Codigo.Should().Be("RESPONSABLE_INVALIDO");
        error.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task Clasificar_CaminoDecididoIgualAlSugerido_EnDistintasFilas_SolicitaLaAprobacion()
    {
        var (servicio, contexto) = CrearServicio();

        var sugerido = new Camino { CamCamino = "automatizar", CamTipoCamino = "sugerido" };
        var decidido = new Camino { CamCamino = "automatizar", CamTipoCamino = "decidido" };
        contexto.Db.Camino.AddRange(sugerido, decidido);
        await contexto.Db.SaveChangesAsync();

        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Actividad");
        propuesta.PreCamIdCaminoSugerido = sugerido.CamIdCamino;
        await contexto.Db.SaveChangesAsync();

        await servicio.ClasificarAsync(propuesta.PreIdPropuesta, new ClasificarPropuestaRequest
        {
            CaminoDecididoId = decidido.CamIdCamino
        });

        var solicitudes = await contexto.Db.SolicitudAprobacion
            .Where(s => s.SolPreIdPropuesta == propuesta.PreIdPropuesta)
            .ToListAsync();

        solicitudes.Should().HaveCount(1);
    }

    [Fact]
    public async Task Clasificar_ConResponsableInvalido_Responde422()
    {
        var (servicio, contexto) = CrearServicio();
        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Actividad");

        var error = await Assert.ThrowsAsync<ErrorNegocioException>(() =>
            servicio.ClasificarAsync(propuesta.PreIdPropuesta, new ClasificarPropuestaRequest
            {
                ResponsableId = 999999
            }));

        error.Codigo.Should().Be("RESPONSABLE_INVALIDO");
    }

    [Fact]
    public async Task Clasificar_NoRecibeElPuntajeDeCriticidad()
    {
        var (servicio, contexto) = CrearServicio();

        var criticidad = new Criticidad { CriCriticidad = "alta", CriValorPuntajeMinimo = 8 };
        contexto.Db.Criticidad.Add(criticidad);
        await contexto.Db.SaveChangesAsync();

        var propuesta = CrearPropuesta(contexto, DocumentoColaborador, "Actividad");

        await servicio.ClasificarAsync(propuesta.PreIdPropuesta, new ClasificarPropuestaRequest
        {
            CriticidadId = criticidad.CriIdCriticidad
        });

        var actualizada = await contexto.Db.Propuesta.FirstAsync(p => p.PreIdPropuesta == propuesta.PreIdPropuesta);
        actualizada.PreValorPuntajeCriticidad.Should().Be(8m);
    }

    [Fact]
    public async Task AccionMasiva_Asignar_AplicaElResponsableATodas()
    {
        var (servicio, contexto) = CrearServicio();
        var miembros = await SembrarComiteAsync(contexto, ("10000001", "Miembro A"));

        var primera = CrearPropuesta(contexto, DocumentoColaborador, "Primera");
        var segunda = CrearPropuesta(contexto, DocumentoColaborador, "Segunda");

        var resultados = await servicio.AccionMasivaAsync(new AccionMasivaRequest
        {
            IdsPropuesta = new List<long> { primera.PreIdPropuesta, segunda.PreIdPropuesta },
            Accion = AccionMasivaTipo.Asignar,
            ResponsableId = miembros[0].PerIdPersonaRol
        });

        resultados.Should().OnlyContain(r => r.Exitosa);

        var actualizadas = await contexto.Db.Propuesta
            .Where(p => p.PreIdPropuesta == primera.PreIdPropuesta || p.PreIdPropuesta == segunda.PreIdPropuesta)
            .ToListAsync();

        actualizadas.Should().OnlyContain(p => p.PrePerIdPersonaRol == miembros[0].PerIdPersonaRol);
    }

    [Fact]
    public async Task AccionMasiva_Clasificar_AplicaLaMismaClasificacionATodas()
    {
        var (servicio, contexto) = CrearServicio();

        var criticidad = new Criticidad { CriCriticidad = "alta", CriValorPuntajeMinimo = 8 };
        contexto.Db.Criticidad.Add(criticidad);
        await contexto.Db.SaveChangesAsync();

        var primera = CrearPropuesta(contexto, DocumentoColaborador, "Primera");
        var segunda = CrearPropuesta(contexto, DocumentoColaborador, "Segunda");

        var resultados = await servicio.AccionMasivaAsync(new AccionMasivaRequest
        {
            IdsPropuesta = new List<long> { primera.PreIdPropuesta, segunda.PreIdPropuesta },
            Accion = AccionMasivaTipo.Clasificar,
            Clasificacion = new ClasificarPropuestaRequest { CriticidadId = criticidad.CriIdCriticidad }
        });

        resultados.Should().OnlyContain(r => r.Exitosa);

        var actualizadas = await contexto.Db.Propuesta
            .Where(p => p.PreIdPropuesta == primera.PreIdPropuesta || p.PreIdPropuesta == segunda.PreIdPropuesta)
            .ToListAsync();

        actualizadas.Should().OnlyContain(p => p.PreCriIdCriticidad == criticidad.CriIdCriticidad);
    }

    [Fact]
    public async Task Listar_FiltraPorVariosValoresDeCatalogo()
    {
        var (servicio, contexto) = CrearServicio();
        CrearPropuesta(contexto, "1", "Nueva", EstadoPropuesta.Nueva);
        CrearPropuesta(contexto, "2", "Revisada", EstadoPropuesta.Revisada);
        CrearPropuesta(contexto, "3", "Ejecutada", EstadoPropuesta.Ejecutada);

        var (items, total) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            Estados = new[] { EstadoPropuesta.Nueva, EstadoPropuesta.Revisada }
        });

        total.Should().Be(2);
        items.Select(p => p.PreActividadProceso).Should().BeEquivalentTo(new[] { "Nueva", "Revisada" });
    }

    [Fact]
    public async Task Listar_FiltraPorVariasOlas()
    {
        var (servicio, contexto) = CrearServicio();

        var ola1 = contexto.AgregarOla("Ola 1", new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30));
        var ola2 = contexto.AgregarOla("Ola 2", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31));

        var primera = CrearPropuesta(contexto, "1", "En la ola 1");
        primera.PreOlaIdOla = ola1.OlaIdOla;
        var segunda = CrearPropuesta(contexto, "2", "En la ola 2");
        segunda.PreOlaIdOla = ola2.OlaIdOla;
        CrearPropuesta(contexto, "3", "Sin ola");
        await contexto.Db.SaveChangesAsync();

        var (items, total) = await servicio.ListarAsync(new FiltroPropuestas
        {
            Alcance = AlcancePropuesta.Backlog,
            OlaIds = new[] { ola1.OlaIdOla, ola2.OlaIdOla }
        });

        total.Should().Be(2);
        items.Should().HaveCount(2);
    }
}
