using BrigadaDePoda.Api.Domain.Enumeraciones;

namespace BrigadaDePoda.Api.Domain.Servicios;

/// <summary>Definición de un tipo de evento de la línea de tiempo (tanda 3 §2.10).</summary>
public sealed record DefinicionEvento(string Codigo, string Etiqueta, string Descripcion, bool VisibleParaLider);

/// <summary>
/// Catálogo de los eventos del flujo nuevo y su visibilidad por defecto para el líder (R-EVT-08).
/// Debe coincidir con las filas que inserta la migración <c>TandaTresGestion</c>.
/// </summary>
public static class CatalogoEventos
{
    public static readonly IReadOnlyList<DefinicionEvento> Nuevos = new[]
    {
        new DefinicionEvento(TipoEventoPropuesta.IngresadaFormulario, "Ingresada desde el formulario", "La respuesta del formulario entró a la gestión.", true),
        new DefinicionEvento(TipoEventoPropuesta.ContenidoModificado, "Contenido modificado", "Cambió el contenido de la respuesta en el formulario.", true),
        new DefinicionEvento(TipoEventoPropuesta.ResponsableAsignado, "Responsable asignado", "Se asignó o reasignó el responsable de la brigada.", false),
        new DefinicionEvento(TipoEventoPropuesta.LiderAsignado, "Líder asignado", "Se asignó o cambió el líder de la propuesta.", true),
        new DefinicionEvento(TipoEventoPropuesta.DecisionLiderDescartada, "Decisión del líder descartada", "Se descartó la decisión del líder anterior al cambiar de líder.", true),
        new DefinicionEvento(TipoEventoPropuesta.DecisionBrigada, "Decisión de la brigada", "La brigada registró o cambió su decisión.", false),
        new DefinicionEvento(TipoEventoPropuesta.DecisionLider, "Decisión del líder", "El líder registró o cambió su decisión.", true),
        new DefinicionEvento(TipoEventoPropuesta.DecisionFinal, "Decisión final", "Se calculó la decisión final por concordancia.", true),
        new DefinicionEvento(TipoEventoPropuesta.ConfirmacionFinal, "Confirmación final", "Otro miembro de la brigada confirmó la decisión tras aclarar el procedimiento (solo en propuestas anteriores a la tanda 4 · E9).", true),
        new DefinicionEvento(TipoEventoPropuesta.ImpactoRegistrado, "Impacto registrado", "La brigada registró personas y horas/mes liberadas.", false),
        new DefinicionEvento(TipoEventoPropuesta.Cerrada, "Cerrada", "La propuesta se cerró.", true),
        new DefinicionEvento(TipoEventoPropuesta.ProyectoAsociado, "Proyecto asociado", "Se asoció un proyecto a la propuesta.", true),
        new DefinicionEvento(TipoEventoPropuesta.ProyectoDesasociado, "Proyecto desasociado", "Se desasoció un proyecto de la propuesta.", true),
        new DefinicionEvento(TipoEventoPropuesta.SeguimientoProgramado, "Seguimiento programado", "Se programó un seguimiento.", false),
        new DefinicionEvento(TipoEventoPropuesta.SeguimientoReprogramado, "Seguimiento reprogramado", "Se reprogramó un seguimiento.", false),
        new DefinicionEvento(TipoEventoPropuesta.SeguimientoRealizado, "Seguimiento realizado", "Se marcó un seguimiento como realizado.", false),
        new DefinicionEvento(TipoEventoPropuesta.SeguimientoCancelado, "Seguimiento cancelado", "Se canceló un seguimiento.", false),
        new DefinicionEvento(TipoEventoPropuesta.NotificacionSlack, "Aviso por Slack", "Resultado del envío de un aviso por Slack.", false),
        new DefinicionEvento(TipoEventoPropuesta.PasadaASeguimiento, "Pasada a seguimiento", "La brigada pasó la propuesta a seguimiento.", true),
        // La justificación del rechazo es para la brigada: el líder (el siguiente) no la ve.
        new DefinicionEvento(TipoEventoPropuesta.AsignacionRechazada, "Asignación rechazada", "El líder rechazó la asignación de la propuesta.", false)
    };

    /// <summary>
    /// Visibilidad para el líder de un tipo de evento. Los tipos heredados (comentario, clasificación,
    /// lectura…) son internos de la brigada.
    /// </summary>
    public static bool VisibleParaLider(string codigo)
        => Nuevos.FirstOrDefault(d => d.Codigo == codigo)?.VisibleParaLider ?? false;
}
