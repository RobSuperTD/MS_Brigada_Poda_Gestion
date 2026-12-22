using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Dtos.Gestion;
using BrigadaDePoda.Api.Servicios;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MS_Brigada_Poda_Gestion.Tests.Soporte;
using Xunit;

namespace MS_Brigada_Poda_Gestion.Tests.Servicios;

/// <summary>Tipos de proyecto, proyectos, asociación a propuestas (R-PRY) y seguimientos (R-SEG).</summary>
public class ProyectosSeguimientosTests : IDisposable
{
    private readonly GestionHarness _h = new();

    public ProyectosSeguimientosTests()
    {
        _h.SembrarTiposAsync().GetAwaiter().GetResult();
    }

    public void Dispose() => _h.Dispose();

    private static async Task<ErrorNegocioException> Falla(Func<Task> accion)
        => (await accion.Should().ThrowAsync<ErrorNegocioException>()).Which;

    private async Task<long> TipoAsync(string codigo)
        => (await _h.Db.TipoProyecto.AsNoTracking().SingleAsync(t => t.TipTipoProyecto == codigo)).TipIdTipoProyecto;

    private async Task<ProyectoDetalleResponse> Proyecto(string nombre, string tipo, string? lider = "800002")
    {
        var request = new ProyectoRequest { Nombre = nombre, IdTipoProyecto = await TipoAsync(tipo), DocumentoLider = lider ?? string.Empty };
        return await _h.CrearProyectos().CrearAsync(request);
    }

    /// <summary>Proyecto sin líder, como los de la semilla (se inserta directo: la API exige líder al crear).</summary>
    private async Task<long> ProyectoSinLider(string nombre, string tipo)
    {
        var proyecto = new Proyecto
        {
            PryProyecto = nombre, PryTipIdTipoProyecto = await TipoAsync(tipo), PryUsuarioCreacion = "migracion"
        };
        _h.Db.Proyecto.Add(proyecto);
        await _h.Db.SaveChangesAsync();
        return proyecto.PryIdProyecto;
    }

    private async Task<List<string>> TiposDeEvento(long id = 1)
    {
        var ficha = await _h.Db.Propuesta.AsNoTracking().SingleAsync(p => p.PreIdRespuestaFormulario == id.ToString());
        return await _h.Db.EventoPropuesta.AsNoTracking()
            .Where(e => e.EvtPreIdPropuesta == ficha.PreIdPropuesta)
            .OrderBy(e => e.EvtIdEvento)
            .Select(e => e.EvtTieTipoEvento!.TieTipoEvento)
            .ToListAsync();
    }

    private async Task<Propuesta> FichaAsync(long id = 1)
        => await _h.Db.Propuesta.AsNoTracking().Include(p => p.PreCamCaminoLider).SingleAsync(p => p.PreIdRespuestaFormulario == id.ToString());

    // ================================================================ tipos de proyecto

    [Fact]
    public async Task CrearTipo_GeneraCodigoSinTildes_YRechazaDuplicados()
    {
        var tipo = await _h.CrearProyectos().CrearTipoAsync("  Mejora Contínua ");

        tipo.Codigo.Should().Be("mejora_continua");
        tipo.Semilla.Should().BeFalse();
        (await Falla(() => _h.CrearProyectos().CrearTipoAsync("mejora continua"))).Codigo.Should().Be("TIPO_PROYECTO_DUPLICADO");
    }

    [Fact]
    public async Task LosTiposSemilla_NoSePuedenInactivar()
    {
        var id = await TipoAsync("organizacional");

        (await Falla(() => _h.CrearProyectos().InactivarTipoAsync(id))).Codigo.Should().Be("TIPO_PROYECTO_SEMILLA");
    }

    [Fact]
    public async Task UnTipoConProyectosActivos_NoSePuedeInactivar_PeroSiSeLiberan()
    {
        var servicio = _h.CrearProyectos();
        var tipo = await servicio.CrearTipoAsync("Mantenimiento");
        var proyecto = await servicio.CrearAsync(new ProyectoRequest { Nombre = "P1", IdTipoProyecto = tipo.Id, DocumentoLider = "800002" });

        (await Falla(() => servicio.InactivarTipoAsync(tipo.Id))).Codigo.Should().Be("EN_USO");

        await servicio.InactivarAsync(proyecto.Id);
        await servicio.InactivarTipoAsync(tipo.Id);

        (await servicio.ListarTiposAsync(incluirInactivos: false)).Select(t => t.Id).Should().NotContain(tipo.Id);
        (await servicio.ListarTiposAsync(incluirInactivos: true)).Select(t => t.Id).Should().Contain(tipo.Id);
    }

    [Fact]
    public async Task RenombrarTipo_CambiaLaEtiqueta_ConservaElCodigo()
    {
        var servicio = _h.CrearProyectos();
        var tipo = await servicio.CrearTipoAsync("Ahorros");

        var renombrado = await servicio.RenombrarTipoAsync(tipo.Id, "Ahorros 2027");

        renombrado.Label.Should().Be("Ahorros 2027");
        renombrado.Codigo.Should().Be("ahorros");
    }

    // ================================================================ proyectos

    [Fact]
    public async Task CrearProyecto_GuardaElLiderConSuNombre_YSeListaConSuTipo()
    {
        var creado = await Proyecto("Eficiencia 2027", "organizacional");

        creado.NombreLider.Should().Be("Líder Dos");
        creado.Tipo.Should().Be("organizacional");
        (await _h.CrearProyectos().ListarAsync(false)).Should().ContainSingle(p => p.Id == creado.Id);
    }

    [Fact]
    public async Task CrearProyecto_ExigeLiderActivo_Nombre_YTipo()
    {
        var servicio = _h.CrearProyectos();
        var tipo = await TipoAsync("brigada");

        (await Falla(() => servicio.CrearAsync(new ProyectoRequest { Nombre = "X", IdTipoProyecto = tipo, DocumentoLider = "999999" })))
            .Message.Should().Contain("líder");
        (await Falla(() => servicio.CrearAsync(new ProyectoRequest { Nombre = "  ", IdTipoProyecto = tipo, DocumentoLider = "800002" })))
            .Message.Should().Contain("nombre");
        (await Falla(() => servicio.CrearAsync(new ProyectoRequest { Nombre = "X", IdTipoProyecto = 9999, DocumentoLider = "800002" })))
            .Message.Should().Contain("tipo");
    }

    [Fact]
    public async Task ElLiderDelProyectoDebeEstarEnLaListaDeLideres_422()
    {
        var tipo = await TipoAsync("brigada");

        // 700002 es personal activo pero no es jefe de nadie en la estructura.
        var error = await Falla(() => _h.CrearProyectos().CrearAsync(
            new ProyectoRequest { Nombre = "No lidera", IdTipoProyecto = tipo, DocumentoLider = "700002" }));

        error.Codigo.Should().Be("LIDER_INVALIDO");
        error.StatusCode.Should().Be(422);
    }

    [Fact]
    public async Task AlEditarUnProyecto_ElLiderSoloSeRevalidaSiCambia()
    {
        // Un líder guardado que hoy no figura en la lista (p. ej. de la tanda anterior) se conserva al editar otros datos.
        var tipo = await TipoAsync("brigada");
        var fueraDeLista = new Proyecto
        {
            PryProyecto = "Heredado", PryTipIdTipoProyecto = tipo, PryIdDocumentoLider = "700002", PryNombreLider = "Miembro Dos",
            PryUsuarioCreacion = "migracion"
        };
        _h.Db.Proyecto.Add(fueraDeLista);
        await _h.Db.SaveChangesAsync();

        var renombrado = await _h.CrearProyectos().ActualizarAsync(
            fueraDeLista.PryIdProyecto,
            new ProyectoRequest { Nombre = "Heredado renombrado", IdTipoProyecto = tipo, DocumentoLider = "700002" });
        renombrado.Nombre.Should().Be("Heredado renombrado");
        renombrado.NombreLider.Should().Be("Miembro Dos");

        // Cambiar el líder a alguien que tampoco es líder sí se rechaza.
        var error = await Falla(() => _h.CrearProyectos().ActualizarAsync(
            fueraDeLista.PryIdProyecto,
            new ProyectoRequest { Nombre = "Heredado renombrado", IdTipoProyecto = tipo, DocumentoLider = "700001" }));
        error.Codigo.Should().Be("LIDER_INVALIDO");

        // Y cambiarlo a un líder de la lista funciona.
        var cambiado = await _h.CrearProyectos().ActualizarAsync(
            fueraDeLista.PryIdProyecto,
            new ProyectoRequest { Nombre = "Heredado renombrado", IdTipoProyecto = tipo, DocumentoLider = "800001" });
        cambiado.NombreLider.Should().Be("Líder Uno");
    }

    [Fact]
    public async Task ElNombreEsUnicoEntreActivos_SinDistinguirMayusculas_YSeLiberaAlInactivar()
    {
        var primero = await Proyecto("Calidad", "organizacional");

        (await Falla(() => Proyecto("CALIDAD", "brigada"))).Codigo.Should().Be("PROYECTO_DUPLICADO");

        await _h.CrearProyectos().InactivarAsync(primero.Id);
        var otro = await Proyecto("CALIDAD", "brigada");
        otro.Id.Should().NotBe(primero.Id);
    }

    [Fact]
    public async Task ActualizarProyecto_NoCuentaComoDuplicadoASiMismo()
    {
        var p = await Proyecto("Costos", "organizacional");

        var actualizado = await _h.CrearProyectos().ActualizarAsync(
            p.Id, new ProyectoRequest { Nombre = "Costos", IdTipoProyecto = p.IdTipoProyecto, DocumentoLider = "800001" });

        actualizado.NombreLider.Should().Be("Líder Uno");
    }

    // ================================================================ asociación (R-PRY)

    [Fact]
    public async Task ProyectoOrganizacionalConLider_FijaElLider_YNoAplicaLaJerarquia()
    {
        var proyecto = await Proyecto("Macro A", "organizacional", "800002");
        _h.ComoUsuario("700001");

        await _h.CrearAsociacion().AsignarAsync("1", proyecto.Id);

        var ficha = await FichaAsync();
        ficha.PreIdDocumentoLider.Should().Be("800002", "R-PRY-02 reemplaza al jefe del autor (800001)");
        ficha.PreOrigenLider.Should().Be("proyecto");
        (await TiposDeEvento()).Should().Equal(
            TipoEventoPropuesta.IngresadaFormulario, TipoEventoPropuesta.ProyectoAsociado, TipoEventoPropuesta.LiderAsignado);
        _h.Notificador.Avisos.Should().ContainSingle(a => a.Tipo == "lider_asignado" && a.DocumentoLider == "800002");
    }

    [Fact]
    public async Task ElEventoDeProyectoAsociado_IndicaSiCambioElLider()
    {
        var proyecto = await Proyecto("Macro B", "organizacional", "800002");
        _h.ComoUsuario("700001");
        await _h.CrearAsociacion().AsignarAsync("1", proyecto.Id);

        var evento = await _h.Db.EventoPropuesta.AsNoTracking()
            .SingleAsync(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.ProyectoAsociado);

        evento.EvtDatos.Should().Contain("\"cambioLider\":true").And.Contain("\"tipoProyecto\":\"organizacional\"");
    }

    [Fact]
    public async Task ProyectoDeBrigada_NoCambiaElLider()
    {
        var proyecto = await Proyecto("Taller", "brigada", "800002");
        _h.ComoUsuario("700001");

        await _h.CrearAsociacion().AsignarAsync("1", proyecto.Id);

        (await FichaAsync()).PreIdDocumentoLider.Should().Be("800001", "R-PRY-03: solo cuenta el tipo organizacional");
        (await TiposDeEvento()).Should().NotContain(TipoEventoPropuesta.DecisionLiderDescartada);
    }

    [Fact]
    public async Task ProyectoOrganizacionalSinLider_NoCambiaElLider()
    {
        var id = await ProyectoSinLider("Macro sin líder", "organizacional");
        _h.ComoUsuario("700001");

        await _h.CrearAsociacion().AsignarAsync("1", id);

        (await FichaAsync()).PreIdDocumentoLider.Should().Be("800001");
    }

    [Fact]
    public async Task CambiarElLiderPorProyecto_DescartaLaDecisionDelLiderAnterior()
    {
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Simplificar);
        var proyecto = await Proyecto("Macro C", "organizacional", "800002");
        _h.ComoUsuario("700001");

        await _h.CrearAsociacion().AsignarAsync("1", proyecto.Id);

        var ficha = await FichaAsync();
        ficha.PreIdDocumentoLider.Should().Be("800002");
        ficha.PreCamCaminoLider.Should().BeNull();
        (await TiposDeEvento()).Should().Contain(TipoEventoPropuesta.DecisionLiderDescartada);
    }

    [Fact]
    public async Task ConDecisionFinal_NoSePuedeCambiarElLiderPorProyecto()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Eliminar);
        (await FichaAsync()).PreCamIdCaminoFinal.Should().NotBeNull("brigada y líder coinciden");

        var proyecto = await Proyecto("Macro D", "organizacional", "800002");
        _h.ComoUsuario("700001");

        var error = await Falla(() => _h.CrearAsociacion().AsignarAsync("1", proyecto.Id));

        error.Codigo.Should().Be("DECISION_FINAL_EXISTENTE");
        (await FichaAsync()).PreIdDocumentoLider.Should().Be("800001");
        _h.Db.ChangeTracker.Clear();
        (await _h.Db.PropuestaProyecto.CountAsync()).Should().Be(0, "la operación completa se revierte");
    }

    [Fact]
    public async Task ConDecisionFinal_SiSePuedeAsociarUnProyectoQueNoCambiaElLider()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Eliminar);
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Eliminar);
        var proyecto = await Proyecto("Taller 2", "brigada");
        _h.ComoUsuario("700001");

        await _h.CrearAsociacion().AsignarAsync("1", proyecto.Id);

        (await _h.Db.PropuestaProyecto.CountAsync(x => x.PprEstado)).Should().Be(1);
    }

    [Fact]
    public async Task UnaPropuestaTieneUnSoloProyecto_AlAsignarOtro_ElAnteriorSeDesasocia_YSeReactivaSinDuplicar()
    {
        var a = await Proyecto("A", "brigada");
        var b = await Proyecto("B", "brigada");
        _h.ComoUsuario("700001");

        await _h.CrearAsociacion().AsignarAsync("1", a.Id);
        await _h.CrearAsociacion().AsignarAsync("1", b.Id);
        await _h.CrearAsociacion().AsignarAsync("1", a.Id);

        var filas = await _h.Db.PropuestaProyecto.AsNoTracking().ToListAsync();
        filas.Should().HaveCount(2, "la relación desasociada se reactiva, no se duplica");
        filas.Where(x => x.PprEstado).Should().ContainSingle().Which.PprPryIdProyecto.Should().Be(a.Id);
        (await TiposDeEvento()).Count(t => t == TipoEventoPropuesta.ProyectoDesasociado).Should().Be(2);
        (await TiposDeEvento()).Count(t => t == TipoEventoPropuesta.ProyectoAsociado).Should().Be(3);
    }

    [Fact]
    public async Task AsignarSinProyecto_QuitaElActual()
    {
        var a = await Proyecto("A", "brigada");
        _h.ComoUsuario("700001");
        await _h.CrearAsociacion().AsignarAsync("1", a.Id);

        await _h.CrearAsociacion().AsignarAsync("1", null);

        (await _h.Db.PropuestaProyecto.CountAsync(x => x.PprEstado)).Should().Be(0);
    }

    [Fact]
    public async Task SinProyectoYSinCambios_NoRegistraNadaNiCreaLaFicha()
    {
        _h.ComoUsuario("700001");

        await _h.CrearAsociacion().AsignarAsync("1", null);

        (await _h.Db.Propuesta.CountAsync()).Should().Be(0);
        (await _h.Db.EventoPropuesta.CountAsync()).Should().Be(0);
    }

    [Fact]
    public async Task ProyectoInexistenteOInactivo_SeRechaza()
    {
        var p = await Proyecto("Cerrado", "brigada");
        await _h.CrearProyectos().InactivarAsync(p.Id);
        _h.ComoUsuario("700001");

        (await Falla(() => _h.CrearAsociacion().AsignarAsync("1", 9999L))).Codigo.Should().Be("PROYECTO_INVALIDO");
        (await Falla(() => _h.CrearAsociacion().AsignarAsync("1", p.Id))).Codigo.Should().Be("PROYECTO_INVALIDO");
    }

    [Fact]
    public async Task InactivarUnProyecto_NoLoDesasociaDeLasPropuestas()
    {
        var p = await Proyecto("Vigente", "brigada");
        _h.ComoUsuario("700001");
        await _h.CrearAsociacion().AsignarAsync("1", p.Id);

        await _h.CrearProyectos().InactivarAsync(p.Id);

        var detalle = await _h.CrearConsulta().ObtenerAsync("1", paraLider: false);
        detalle!.Proyecto!.Id.Should().Be(p.Id);
    }

    [Fact]
    public async Task EnBloque_CadaPropuestaVaEnSuPropiaTransaccion()
    {
        _h.Agregar(GestionHarness.Respuesta(2));
        var proyecto = await Proyecto("Lote", "brigada");
        _h.ComoUsuario("700001");
        var gestion = _h.CrearServicio();
        var asociacion = _h.CrearAsociacion(gestion);

        var resultados = await gestion.EnBloqueAsync(new[] { "1", "99", "2" }, id => asociacion.AsignarAsync(id, proyecto.Id));

        resultados.Select(r => r.Ok).Should().Equal(true, false, true);
        resultados[1].Codigo.Should().Be("NOT_FOUND");
        (await _h.Db.PropuestaProyecto.CountAsync()).Should().Be(2);
    }

    // ================================================================ seguimientos (R-SEG)

    private static SeguimientoRequest Seg(
        long? propuesta = 1, long? proyecto = null, string? responsable = null, DateTime? fecha = null, bool incluyeLider = false) => new()
    {
        IdPropuesta = propuesta?.ToString(),
        IdProyecto = proyecto,
        IncluyeLider = incluyeLider,
        Titulo = "Revisar avance",
        Descripcion = "  Llamar al líder ",
        FechaProgramada = fecha ?? new DateTime(2026, 12, 20, 14, 0, 0, DateTimeKind.Utc),
        DocumentoResponsable = responsable
    };

    [Fact]
    public async Task LaBrigadaProgramaSobreUnaPropuesta_CreaLaFicha_YDejaElEvento()
    {
        _h.ComoUsuario("700001", "Miembro Uno");

        var seg = await _h.CrearSeguimientos().CrearAsync(Seg(), esBrigada: true);

        seg.Tipo.Should().Be("propuesta");
        seg.IdPropuesta.Should().Be("1");
        seg.DocumentoResponsable.Should().BeNull("el responsable es el de la propuesta, y esta no tiene (R-SEG-08)");
        seg.IncluyeLider.Should().BeFalse();
        seg.Origen.Should().Be("manual");
        seg.Estado.Should().Be(EstadoSeguimiento.Programado);
        seg.Descripcion.Should().Be("Llamar al líder");
        (await TiposDeEvento()).Should().Contain(TipoEventoPropuesta.SeguimientoProgramado);
    }

    [Fact]
    public async Task Reprogramar_MientrasEstaProgramado_DejaEventoDeReprogramacion()
    {
        _h.ComoUsuario("700001");
        var creado = await _h.CrearSeguimientos().CrearAsync(Seg(), true);
        var nueva = new DateTime(2026, 12, 28, 9, 0, 0, DateTimeKind.Utc);

        var actualizado = await _h.CrearSeguimientos().ActualizarAsync(creado.Id, Seg(fecha: nueva), true);

        actualizado.FechaProgramada.Should().Be(nueva);
        (await TiposDeEvento()).Should().Contain(TipoEventoPropuesta.SeguimientoReprogramado);
        var evento = await _h.Db.EventoPropuesta.AsNoTracking()
            .SingleAsync(e => e.EvtTieTipoEvento!.TieTipoEvento == TipoEventoPropuesta.SeguimientoReprogramado);
        evento.EvtDatos.Should().Contain("fechaAnterior");
    }

    [Fact]
    public async Task Realizado_GuardaLaNota_YYaNoSePuedeModificar()
    {
        _h.ComoUsuario("700001");
        var creado = await _h.CrearSeguimientos().CrearAsync(Seg(), true);

        var hecho = await _h.CrearSeguimientos().CambiarEstadoAsync(
            creado.Id, new SeguimientoEstadoRequest { Estado = "realizado", Resultado = " Todo bien " }, true);

        hecho.Estado.Should().Be("realizado");
        hecho.Resultado.Should().Be("Todo bien");
        (await TiposDeEvento()).Should().Contain(TipoEventoPropuesta.SeguimientoRealizado);
        (await Falla(() => _h.CrearSeguimientos().ActualizarAsync(creado.Id, Seg(), true))).Codigo.Should().Be("SEGUIMIENTO_CERRADO");
        (await Falla(() => _h.CrearSeguimientos().CambiarEstadoAsync(
            creado.Id, new SeguimientoEstadoRequest { Estado = "cancelado" }, true))).Codigo.Should().Be("SEGUIMIENTO_CERRADO");
    }

    [Fact]
    public async Task Cancelado_DejaEvento_SinNota()
    {
        _h.ComoUsuario("700001");
        var creado = await _h.CrearSeguimientos().CrearAsync(Seg(), true);

        var cancelado = await _h.CrearSeguimientos().CambiarEstadoAsync(
            creado.Id, new SeguimientoEstadoRequest { Estado = "cancelado", Resultado = "ignorada" }, true);

        cancelado.Estado.Should().Be("cancelado");
        cancelado.Resultado.Should().BeNull();
        (await TiposDeEvento()).Should().Contain(TipoEventoPropuesta.SeguimientoCancelado);
    }

    [Fact]
    public async Task ElEstadoSoloPuedeSerRealizadoOCancelado()
    {
        _h.ComoUsuario("700001");
        var creado = await _h.CrearSeguimientos().CrearAsync(Seg(), true);

        (await Falla(() => _h.CrearSeguimientos().CambiarEstadoAsync(
            creado.Id, new SeguimientoEstadoRequest { Estado = "programado" }, true))).Codigo.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task ExigeExactamenteUnaPropuestaOUnProyecto_TituloYFecha()
    {
        _h.ComoUsuario("700001");
        var proyecto = await Proyecto("P", "brigada");

        (await Falla(() => _h.CrearSeguimientos().CrearAsync(Seg(propuesta: null), true))).Codigo.Should().Be("VALIDATION_ERROR");
        (await Falla(() => _h.CrearSeguimientos().CrearAsync(Seg(propuesta: 1, proyecto: proyecto.Id), true))).Codigo.Should().Be("VALIDATION_ERROR");
        var sinTitulo = Seg();
        sinTitulo.Titulo = " ";
        (await Falla(() => _h.CrearSeguimientos().CrearAsync(sinTitulo, true))).Codigo.Should().Be("VALIDATION_ERROR");
        var sinFecha = Seg();
        sinFecha.FechaProgramada = default;
        (await Falla(() => _h.CrearSeguimientos().CrearAsync(sinFecha, true))).Codigo.Should().Be("VALIDATION_ERROR");
    }

    [Fact]
    public async Task ElResponsableDelSeguimientoEsElDeLaPropuesta_SeIgnoraElDelCuerpo_YSigueLaReasignacion()
    {
        _h.ComoUsuario("700001");
        await _h.CrearServicio().AsignarResponsableAsync("1", "700002");

        var creado = await _h.CrearSeguimientos().CrearAsync(Seg(responsable: "800001"), true);   // se ignora: no falla

        creado.DocumentoResponsable.Should().Be("700002");
        creado.NombreResponsable.Should().Be("Miembro Dos");

        await _h.CrearServicio().AsignarResponsableAsync("1", "700001");
        (await _h.CrearSeguimientos().ListarAsync(null, null, "1", null, true)).Single().DocumentoResponsable
            .Should().Be("700001", "si se reasigna la propuesta, el seguimiento lo sigue");
    }

    [Fact]
    public async Task ElLider_SoloLee_NoCreaNiReprogramaNiResuelve()
    {
        _h.ComoUsuario("700001");
        var creado = await _h.CrearSeguimientos().CrearAsync(Seg(incluyeLider: true), true);
        _h.ComoUsuario("800001", "Líder Uno");

        (await Falla(() => _h.CrearSeguimientos().CrearAsync(Seg(), false))).Codigo.Should().Be("SIN_PERMISO");
        (await Falla(() => _h.CrearSeguimientos().ActualizarAsync(creado.Id, Seg(), false))).Codigo.Should().Be("SIN_PERMISO");
        (await Falla(() => _h.CrearSeguimientos().CambiarEstadoAsync(creado.Id, new SeguimientoEstadoRequest { Estado = "realizado" }, false)))
            .Codigo.Should().Be("SIN_PERMISO");
    }

    [Fact]
    public async Task Reprogramar_PuedeCambiarSiInvolucraAlLider_YLaFechaYHora()
    {
        _h.ComoUsuario("700001");
        var creado = await _h.CrearSeguimientos().CrearAsync(Seg(incluyeLider: false), true);

        var actualizado = await _h.CrearSeguimientos().ActualizarAsync(
            creado.Id, Seg(incluyeLider: true, fecha: new DateTime(2027, 1, 20, 21, 30, 0, DateTimeKind.Utc)), true);

        actualizado.IncluyeLider.Should().BeTrue();
        actualizado.FechaProgramada.Should().Be(new DateTime(2027, 1, 20, 21, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task ElLiderVeSoloLosSeguimientosDeSusPropuestasEnLosQueEstaInvolucrado()
    {
        _h.Agregar(GestionHarness.Respuesta(2));
        _h.Agregar(GestionHarness.Respuesta(3, autor: "900099"));
        _h.Organizacion.Jefes["900099"] = "800002";                         // otra propuesta, otro líder
        _h.ComoUsuario("700001");
        var conLider = await _h.CrearSeguimientos().CrearAsync(Seg(1, incluyeLider: true), true);
        await _h.CrearSeguimientos().CrearAsync(Seg(1, incluyeLider: false), true);                 // no lo involucra
        await _h.CrearSeguimientos().CrearAsync(Seg(3, incluyeLider: true), true);                  // involucra a otro líder

        _h.ComoUsuario("800001", "Líder Uno");
        var visibles = await _h.CrearSeguimientos().ListarAsync(null, null, null, null, esBrigada: false);

        visibles.Should().ContainSingle().Which.Id.Should().Be(conLider.Id);
        _h.ComoUsuario("700001");
        (await _h.CrearSeguimientos().ListarAsync(null, null, null, null, esBrigada: true)).Should().HaveCount(3);
    }

    [Fact]
    public async Task NoSeProgramaSobreUnaPropuestaCerrada_409()
    {
        await _h.CrearServicio().RegistrarDecisionBrigadaAsync("1", CaminoCodigo.Mantener);
        _h.ComoUsuario("800001", "Líder Uno");
        await _h.CrearServicio().RegistrarDecisionLiderAsync(1, CaminoCodigo.Mantener);     // en seguimiento
        _h.ComoUsuario("700001");
        await _h.CrearServicio().CerrarAsync("1", 2, 3m);

        var error = await Falla(() => _h.CrearSeguimientos().CrearAsync(Seg(), true));

        error.Codigo.Should().Be("PROPUESTA_CERRADA");
        error.StatusCode.Should().Be(409);
    }

    [Fact]
    public async Task ConElFlagApagado_UnSeguimientoDeProyectoSeRechaza_ConElEncendidoSeConserva()
    {
        var proyecto = await Proyecto("P brigada", "brigada", "800002");
        _h.ComoUsuario("700001");

        var apagado = await Falla(() => _h.CrearSeguimientos().CrearAsync(Seg(propuesta: null, proyecto: proyecto.Id), true));
        var encendido = await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(propuesta: null, proyecto: proyecto.Id), true);

        apagado.Codigo.Should().Be("VALIDATION_ERROR");
        apagado.Message.Should().Contain("deshabilitados");
        encendido.Tipo.Should().Be("proyecto");
    }

    [Fact]
    public async Task SoloLaBrigadaProgramaSobreUnaPropuesta()
    {
        _h.ComoUsuario("800001", "Líder Uno");

        (await Falla(() => _h.CrearSeguimientos().CrearAsync(Seg(), esBrigada: false))).Codigo.Should().Be("SIN_PERMISO");
        (await _h.Db.Propuesta.CountAsync()).Should().Be(0, "no se crea ficha si no tiene permiso");
    }

    [Fact]
    public async Task ElLiderDeUnProyectoDeBrigada_ProgramaSobreSuProyecto_YNoSobreOtros()
    {
        var suyo = await Proyecto("Brigada suyo", "brigada", "800002");
        var ajeno = await Proyecto("Brigada ajeno", "brigada", "800001");
        var organizacional = await Proyecto("Org suyo", "organizacional", "800002");
        _h.ComoUsuario("800002", "Líder Dos");

        var creado = await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(propuesta: null, proyecto: suyo.Id), esBrigada: false);

        creado.Tipo.Should().Be("proyecto");
        creado.IdProyecto.Should().Be(suyo.Id);
        creado.DocumentoResponsable.Should().Be("800002", "el líder es su propio responsable por defecto");
        (await Falla(() => _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(propuesta: null, proyecto: ajeno.Id), false))).Codigo.Should().Be("SIN_PERMISO");
        (await Falla(() => _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(propuesta: null, proyecto: organizacional.Id), false))).Codigo.Should().Be("SIN_PERMISO");

        var hecho = await _h.CrearSeguimientos(proyectos: true).CambiarEstadoAsync(creado.Id, new SeguimientoEstadoRequest { Estado = "realizado" }, false);
        hecho.Estado.Should().Be("realizado");
    }

    [Fact]
    public async Task ElCalendario_ConLosSeguimientosDeProyectoEncendidos_ElLiderVeLosDeSusProyectosDeBrigada()
    {
        var suyo = await Proyecto("Brigada suyo", "brigada", "800002");
        var ajeno = await Proyecto("Brigada ajeno", "brigada", "800001");
        _h.ComoUsuario("700001");
        await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(), true);
        await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(propuesta: null, proyecto: suyo.Id), true);
        await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(propuesta: null, proyecto: ajeno.Id), true);

        (await _h.CrearSeguimientos(proyectos: true).ListarAsync(null, null, null, null, esBrigada: true)).Should().HaveCount(3);

        _h.ComoUsuario("800002", "Líder Dos");
        var visibles = await _h.CrearSeguimientos(proyectos: true).ListarAsync(null, null, null, null, esBrigada: false);
        visibles.Should().ContainSingle().Which.IdProyecto.Should().Be(suyo.Id);
    }

    [Fact]
    public async Task ElCalendario_FiltraPorRangoDeFechas_PropuestaYProyecto()
    {
        _h.Agregar(GestionHarness.Respuesta(2));
        var proyecto = await Proyecto("Filtro", "brigada");
        _h.ComoUsuario("700001");
        await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(1, fecha: new DateTime(2026, 12, 10, 8, 0, 0, DateTimeKind.Utc)), true);
        await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(2, fecha: new DateTime(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc)), true);
        await _h.CrearSeguimientos(proyectos: true).CrearAsync(Seg(null, proyecto.Id, fecha: new DateTime(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc)), true);

        var s = _h.CrearSeguimientos(proyectos: true);
        (await s.ListarAsync(new DateTime(2026, 12, 15), new DateTime(2026, 12, 25), null, null, true)).Should().ContainSingle().Which.IdPropuesta.Should().Be("2");
        (await s.ListarAsync(null, null, "1", null, true)).Should().ContainSingle();
        (await s.ListarAsync(null, null, null, proyecto.Id, true)).Should().ContainSingle();
        (await s.ListarAsync(null, null, null, null, true)).Select(x => x.FechaProgramada).Should().BeInAscendingOrder();
    }

    [Fact]
    public void LosEventosDeSeguimiento_NoSeVenAlLider()
    {
        var definicion = BrigadaDePoda.Api.Domain.Servicios.CatalogoEventos.Nuevos
            .Where(d => d.Codigo.StartsWith("seguimiento_"));
        definicion.Should().NotBeEmpty().And.OnlyContain(d => !d.VisibleParaLider);
    }
}
