using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class AclararNeutral : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // «Aclarar procedimiento» ya no exige confirmación: las propuestas que la esperaban vuelven a revisión (la decisión de la
            // brigada se conserva y se puede cambiar) y la marca se apaga. No cambia el esquema.
            migrationBuilder.Sql(@"
UPDATE brigada_poda_gestion.bpg_propuesta
   SET pre_estado_propuesta = 'en_revision'
 WHERE pre_confirmacion_pendiente = TRUE
   AND pre_estado_propuesta = 'en_proceso'
   AND pre_cam_id_camino_final IS NULL;

UPDATE brigada_poda_gestion.bpg_propuesta
   SET pre_confirmacion_pendiente = FALSE
 WHERE pre_confirmacion_pendiente = TRUE;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Los datos no se restauran: no hay forma de saber qué propuestas esperaban la confirmación.
        }
    }
}
