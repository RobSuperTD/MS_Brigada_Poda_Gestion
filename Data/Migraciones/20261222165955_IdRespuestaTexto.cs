using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class IdRespuestaTexto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // RES_ID_RESPUESTA de Snowflake pasó de NUMBER a VARCHAR (el histórico trae IDs como «EI-114» y «NO-246»): la columna que
            // lo guarda en la ficha pasa de bigint a texto. Los valores existentes se conservan como texto («13»); el índice único
            // parcial se reconstruye solo.
            migrationBuilder.AlterColumn<string>(
                name: "pre_id_respuesta_formulario",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                type: "character varying(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(long),
                oldType: "bigint",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Falla (y no cambia nada) si alguna ficha ya tiene un ID no numérico como «EI-114»: no se puede convertir a bigint.
            migrationBuilder.Sql(@"
ALTER TABLE brigada_poda_gestion.bpg_propuesta
    ALTER COLUMN pre_id_respuesta_formulario TYPE bigint USING pre_id_respuesta_formulario::bigint;");
        }
    }
}
