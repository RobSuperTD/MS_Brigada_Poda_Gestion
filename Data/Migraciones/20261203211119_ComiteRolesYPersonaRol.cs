using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class ComiteRolesYPersonaRol : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "pre_per_id_persona_rol",
                table: "propuesta",
                type: "bigint",
                nullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "evt_estado_resultante",
                table: "evento_propuesta",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "evt_accion_a_tomar",
                table: "evento_propuesta",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "rol",
                columns: table => new
                {
                    rol_id_rol = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    rol_rol = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    rol_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    rol_descripcion_rol = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    rol_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    rol_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    rol_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    rol_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    rol_estado = table.Column<bool>(type: "boolean", nullable: false),
                    rol_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_rol", x => x.rol_id_rol);
                });

            migrationBuilder.CreateTable(
                name: "persona_rol",
                columns: table => new
                {
                    per_id_persona_rol = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    per_rol_id_rol = table.Column<long>(type: "bigint", nullable: false),
                    per_id_documento_persona = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    per_nombre_persona = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    per_cargo_persona = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    per_area_persona = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    per_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    per_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    per_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    per_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    per_estado = table.Column<bool>(type: "boolean", nullable: false),
                    per_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_persona_rol", x => x.per_id_persona_rol);
                    table.ForeignKey(
                        name: "FK_persona_rol_rol_per_rol_id_rol",
                        column: x => x.per_rol_id_rol,
                        principalTable: "rol",
                        principalColumn: "rol_id_rol",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_per_id_persona_rol",
                table: "propuesta",
                column: "pre_per_id_persona_rol");

            migrationBuilder.CreateIndex(
                name: "ix_persona_rol_documento",
                table: "persona_rol",
                column: "per_id_documento_persona");

            migrationBuilder.CreateIndex(
                name: "ix_persona_rol_rol",
                table: "persona_rol",
                column: "per_rol_id_rol");

            migrationBuilder.CreateIndex(
                name: "ix_rol_codigo",
                table: "rol",
                column: "rol_rol",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_propuesta_persona_rol_pre_per_id_persona_rol",
                table: "propuesta",
                column: "pre_per_id_persona_rol",
                principalTable: "persona_rol",
                principalColumn: "per_id_persona_rol");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_propuesta_persona_rol_pre_per_id_persona_rol",
                table: "propuesta");

            migrationBuilder.DropTable(
                name: "persona_rol");

            migrationBuilder.DropTable(
                name: "rol");

            migrationBuilder.DropIndex(
                name: "IX_propuesta_pre_per_id_persona_rol",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_per_id_persona_rol",
                table: "propuesta");

            migrationBuilder.AlterColumn<string>(
                name: "evt_estado_resultante",
                table: "evento_propuesta",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "evt_accion_a_tomar",
                table: "evento_propuesta",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(30)",
                oldMaxLength: 30,
                oldNullable: true);
        }
    }
}
