using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class UnProyectoPorPropuesta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Una propuesta tiene a lo sumo un proyecto. Si alguna ya tuviera varios activos, se conserva el más
            // reciente y los demás se desactivan (nunca se borra: Gobierno de Datos).
            migrationBuilder.Sql(@"
UPDATE propuesta_proyecto p
SET    ppr_estado = false,
       ppr_fecha_modificacion = now(),
       ppr_usuario_modificacion = 'migracion'
WHERE  p.ppr_estado
  AND  p.ppr_id_propuesta_proyecto <> (SELECT MAX(q.ppr_id_propuesta_proyecto)
                                       FROM propuesta_proyecto q
                                       WHERE q.ppr_pre_id_propuesta = p.ppr_pre_id_propuesta AND q.ppr_estado);");

            migrationBuilder.DropIndex(
                name: "ux_propuesta_proyecto_activo",
                table: "propuesta_proyecto");

            migrationBuilder.CreateIndex(
                name: "ux_propuesta_proyecto_unico_activo",
                table: "propuesta_proyecto",
                column: "ppr_pre_id_propuesta",
                unique: true,
                filter: "ppr_estado");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_propuesta_proyecto_unico_activo",
                table: "propuesta_proyecto");

            migrationBuilder.CreateIndex(
                name: "ux_propuesta_proyecto_activo",
                table: "propuesta_proyecto",
                columns: new[] { "ppr_pre_id_propuesta", "ppr_pry_id_proyecto" },
                unique: true,
                filter: "ppr_estado");
        }
    }
}
