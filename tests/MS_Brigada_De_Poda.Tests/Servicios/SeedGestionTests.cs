using BrigadaDePoda.Api.Data.Seeds;
using BrigadaDePoda.Api.Domain.Entidades;
using BrigadaDePoda.Api.Domain.Enumeraciones;
using BrigadaDePoda.Api.Domain.Servicios;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using MS_Brigada_De_Poda.Tests.Soporte;
using Xunit;

namespace MS_Brigada_De_Poda.Tests.Servicios;

/// <summary>Catálogos del flujo de gestión de la tanda 3: tipos de evento, rol, tipos de proyecto.</summary>
public class SeedGestionTests
{
    [Fact]
    public async Task Seed_CreaLosCatalogosDelFlujoNuevo_Idempotente()
    {
        using var ctx = new ContextoEnMemoria();

        await SeedDatos.AplicarAsync(ctx.Db, incluirDemo: false);
        await SeedDatos.AplicarAsync(ctx.Db, incluirDemo: false);

        var codigos = await ctx.Db.TipoEvento.Select(t => t.TieTipoEvento).ToListAsync();
        foreach (var definicion in CatalogoEventos.Nuevos)
        {
            codigos.Count(c => c == definicion.Codigo).Should().Be(1, $"el tipo {definicion.Codigo} no debe duplicarse");
        }

        (await ctx.Db.TipoProyecto.Where(t => t.TipSemilla).Select(t => t.TipTipoProyecto).ToListAsync())
            .Should().BeEquivalentTo(new[] { TipoProyecto.Organizacional, TipoProyecto.Brigada });
        (await ctx.Db.Rol.AnyAsync(r => r.RolRol == RolComite.MiembroBrigada)).Should().BeTrue();
        (await ctx.Db.Rol.AnyAsync(r => r.RolRol == RolComite.MiembroComite)).Should().BeTrue("el rol anterior se conserva");
    }

    [Fact]
    public async Task Seed_GuardaLaVisibilidadDelLiderDeCadaTipoDeEvento()
    {
        using var ctx = new ContextoEnMemoria();

        await SeedDatos.AplicarAsync(ctx.Db, incluirDemo: false);

        var decisionFinal = await ctx.Db.TipoEvento.FirstAsync(t => t.TieTipoEvento == TipoEventoPropuesta.DecisionFinal);
        var decisionBrigada = await ctx.Db.TipoEvento.FirstAsync(t => t.TieTipoEvento == TipoEventoPropuesta.DecisionBrigada);
        decisionFinal.TieVisibleParaLider.Should().BeTrue();
        decisionBrigada.TieVisibleParaLider.Should().BeFalse("el líder no ve la decisión de la brigada hasta la final");
    }

    [Fact]
    public void CatalogoEventos_NoRepiteCodigos_YMarcaInternosComoNoVisibles()
    {
        CatalogoEventos.Nuevos.Select(d => d.Codigo).Should().OnlyHaveUniqueItems();
        CatalogoEventos.VisibleParaLider(TipoEventoPropuesta.NotificacionSlack).Should().BeFalse();
        CatalogoEventos.VisibleParaLider(TipoEventoPropuesta.Comentario).Should().BeFalse("los tipos heredados son internos");
        CatalogoEventos.VisibleParaLider(TipoEventoPropuesta.LiderAsignado).Should().BeTrue();
    }

    [Fact]
    public async Task Propuesta_PuedeCrearseComoFichaDeGestion_SinContenidoDelFormulario()
    {
        using var ctx = new ContextoEnMemoria();

        ctx.Db.Propuesta.Add(new Propuesta
        {
            PreIdRespuestaFormulario = 150,
            PreUsuarioCreacion = "sistema",
            PreFechaCreacion = DateTime.UtcNow
        });
        await ctx.Db.SaveChangesAsync();

        var ficha = await ctx.Db.Propuesta.SingleAsync();
        ficha.PreEstadoPropuesta.Should().Be(EstadoPropuesta.Nueva);
        ficha.PreIdDocumentoCreador.Should().BeNull("el autor no se guarda en PostgreSQL");
        ficha.PreActividadProceso.Should().BeNull();
        ficha.PreConfirmacionPendiente.Should().BeFalse();
    }
}

public class SeedRolesTests
{
    [Fact]
    public async Task Seed_CreaElRolDelComite_AunqueLaMigracionYaHayaInsertadoMiembroBrigada()
    {
        using var ctx = new ContextoEnMemoria();
        // Estado real tras `dotnet ef database update`: ya existe `miembro_brigada`, falta `miembro_comite`.
        ctx.Db.Rol.Add(new Rol
        {
            RolRol = RolComite.MiembroBrigada, RolLabel = "Brigada", RolUsuarioCreacion = "migracion", RolFechaCreacion = DateTime.UtcNow
        });
        await ctx.Db.SaveChangesAsync();

        var accion = () => SeedDatos.AplicarAsync(ctx.Db, incluirDemo: false);

        await accion.Should().NotThrowAsync();
        (await ctx.Db.Rol.CountAsync(r => r.RolRol == RolComite.MiembroComite)).Should().Be(1);
        (await ctx.Db.PersonaRol.AnyAsync()).Should().BeFalse("la semilla no crea personas: los miembros salen de SuperIdentity");
    }
}
