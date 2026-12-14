using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class QuitarPersonaRolResponsablePorDocumento : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // El responsable pasa a identificarse por documento (SuperIdentity): antes de quitar persona_rol se
            // conserva, para cada propuesta, quién era su responsable (documento y nombre).
            migrationBuilder.AddColumn<string>(
                name: "pre_documento_responsable",
                table: "propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.Sql(@"
UPDATE propuesta p
SET    pre_documento_responsable = r.per_id_documento_persona,
       pre_responsable = COALESCE(p.pre_responsable, r.per_nombre_persona)
FROM   persona_rol r
WHERE  p.pre_per_id_persona_rol = r.per_id_persona_rol;");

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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Solo restituye la estructura: persona_rol vuelve vacía, así que el responsable queda únicamente por
            // documento y nombre (pre_documento_responsable se descarta).
            migrationBuilder.DropColumn(
                name: "pre_documento_responsable",
                table: "propuesta");

            migrationBuilder.AddColumn<long>(
                name: "pre_per_id_persona_rol",
                table: "propuesta",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "rol",
                columns: table => new
                {
                    rol_id_rol = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    rol_descripcion_rol = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    rol_estado = table.Column<bool>(type: "boolean", nullable: false),
                    rol_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    rol_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    rol_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    rol_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    rol_rol = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    rol_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    rol_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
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
                    per_area_persona = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    per_cargo_persona = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    per_estado = table.Column<bool>(type: "boolean", nullable: false),
                    per_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    per_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    per_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    per_id_documento_persona = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    per_nombre_persona = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    per_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    per_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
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
    }
}
