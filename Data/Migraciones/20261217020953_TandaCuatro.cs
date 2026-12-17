using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class TandaCuatro : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_bpg_propuesta_estado_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta");

            migrationBuilder.AlterColumn<string>(
                name: "seg_id_documento_responsable",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AddColumn<bool>(
                name: "seg_incluye_lider",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "seg_origen",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "manual");

            migrationBuilder.AddColumn<int>(
                name: "pre_cantidad_persona_estimacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "pre_fecha_estimacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pre_justificacion_lider",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "pre_rechazo_pendiente",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<decimal>(
                name: "pre_valor_hora_mes_estimacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                type: "numeric(10,2)",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_bpg_seguimiento_tipo_origen",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                sql: "seg_origen IN ('manual','automatico')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_bpg_propuesta_estado_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                sql: "pre_estado_propuesta IN ('nueva','revisada','en_progreso','ejecutada','en_revision','en_proceso','en_seguimiento','cerrada')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_bpg_seguimiento_tipo_origen",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento");

            migrationBuilder.DropCheckConstraint(
                name: "ck_bpg_propuesta_estado_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta");

            migrationBuilder.DropColumn(
                name: "seg_incluye_lider",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento");

            migrationBuilder.DropColumn(
                name: "seg_origen",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento");

            migrationBuilder.DropColumn(
                name: "pre_cantidad_persona_estimacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta");

            migrationBuilder.DropColumn(
                name: "pre_fecha_estimacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta");

            migrationBuilder.DropColumn(
                name: "pre_justificacion_lider",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta");

            migrationBuilder.DropColumn(
                name: "pre_rechazo_pendiente",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta");

            migrationBuilder.DropColumn(
                name: "pre_valor_hora_mes_estimacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta");

            migrationBuilder.AlterColumn<string>(
                name: "seg_id_documento_responsable",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_bpg_propuesta_estado_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                sql: "pre_estado_propuesta IN ('nueva','revisada','en_progreso','ejecutada','en_revision','en_proceso','cerrada')");
        }
    }
}
