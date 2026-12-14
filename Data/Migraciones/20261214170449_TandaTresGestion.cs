using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class TandaTresGestion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "tie_visible_para_lider",
                table: "tipo_evento",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "pre_que_pasa",
                table: "propuesta",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "pre_id_documento_creador",
                table: "propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20);

            migrationBuilder.AlterColumn<string>(
                name: "pre_actividad_proceso",
                table: "propuesta",
                type: "character varying(400)",
                maxLength: 400,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(400)",
                oldMaxLength: 400);

            migrationBuilder.AddColumn<long>(
                name: "pre_cam_id_camino_brigada",
                table: "propuesta",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "pre_cam_id_camino_final",
                table: "propuesta",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "pre_cam_id_camino_lider",
                table: "propuesta",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "pre_cantidad_personas_impacto",
                table: "propuesta",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "pre_confirmacion_pendiente",
                table: "propuesta",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "pre_fecha_cierre",
                table: "propuesta",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "pre_fecha_confirmacion",
                table: "propuesta",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "pre_fecha_decision_brigada",
                table: "propuesta",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "pre_fecha_decision_final",
                table: "propuesta",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "pre_fecha_decision_lider",
                table: "propuesta",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pre_hash_contenido",
                table: "propuesta",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pre_id_documento_confirmador",
                table: "propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pre_id_documento_decisor_brigada",
                table: "propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pre_id_documento_lider",
                table: "propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "pre_id_respuesta_formulario",
                table: "propuesta",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pre_nombre_lider",
                table: "propuesta",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pre_origen_lider",
                table: "propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "pre_valor_horas_mes_impacto",
                table: "propuesta",
                type: "numeric(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evt_datos",
                table: "evento_propuesta",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evt_estado_anterior",
                table: "evento_propuesta",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "evt_fecha_evento",
                table: "evento_propuesta",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<Guid>(
                name: "evt_id_operacion",
                table: "evento_propuesta",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evt_nombre_actor",
                table: "evento_propuesta",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "evt_origen",
                table: "evento_propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "usuario");

            migrationBuilder.AddColumn<bool>(
                name: "evt_visible_para_lider",
                table: "evento_propuesta",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "tipo_proyecto",
                columns: table => new
                {
                    tip_id_tipo_proyecto = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tip_tipo_proyecto = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    tip_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    tip_semilla = table.Column<bool>(type: "boolean", nullable: false),
                    tip_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tip_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    tip_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    tip_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    tip_estado = table.Column<bool>(type: "boolean", nullable: false),
                    tip_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipo_proyecto", x => x.tip_id_tipo_proyecto);
                });

            migrationBuilder.CreateTable(
                name: "proyecto",
                columns: table => new
                {
                    pry_id_proyecto = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pry_proyecto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pry_tip_id_tipo_proyecto = table.Column<long>(type: "bigint", nullable: false),
                    pry_id_documento_lider = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pry_nombre_lider = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pry_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pry_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pry_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pry_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pry_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pry_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proyecto", x => x.pry_id_proyecto);
                    table.ForeignKey(
                        name: "FK_proyecto_tipo_proyecto_pry_tip_id_tipo_proyecto",
                        column: x => x.pry_tip_id_tipo_proyecto,
                        principalTable: "tipo_proyecto",
                        principalColumn: "tip_id_tipo_proyecto",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "propuesta_proyecto",
                columns: table => new
                {
                    ppr_id_propuesta_proyecto = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ppr_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    ppr_pry_id_proyecto = table.Column<long>(type: "bigint", nullable: false),
                    ppr_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ppr_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ppr_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ppr_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ppr_estado = table.Column<bool>(type: "boolean", nullable: false),
                    ppr_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_propuesta_proyecto", x => x.ppr_id_propuesta_proyecto);
                    table.ForeignKey(
                        name: "FK_propuesta_proyecto_propuesta_ppr_pre_id_propuesta",
                        column: x => x.ppr_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_propuesta_proyecto_proyecto_ppr_pry_id_proyecto",
                        column: x => x.ppr_pry_id_proyecto,
                        principalTable: "proyecto",
                        principalColumn: "pry_id_proyecto",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "seguimiento",
                columns: table => new
                {
                    seg_id_seguimiento = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    seg_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: true),
                    seg_pry_id_proyecto = table.Column<long>(type: "bigint", nullable: true),
                    seg_titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    seg_descripcion = table.Column<string>(type: "text", nullable: true),
                    seg_fecha_programada = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    seg_id_documento_responsable = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    seg_nombre_responsable = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    seg_estado_seguimiento = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    seg_resultado = table.Column<string>(type: "text", nullable: true),
                    seg_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    seg_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    seg_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    seg_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    seg_estado = table.Column<bool>(type: "boolean", nullable: false),
                    seg_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_seguimiento", x => x.seg_id_seguimiento);
                    table.CheckConstraint("ck_seguimiento_estado", "seg_estado_seguimiento IN ('programado','realizado','cancelado')");
                    table.CheckConstraint("ck_seguimiento_origen", "(seg_pre_id_propuesta IS NOT NULL) <> (seg_pry_id_proyecto IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_seguimiento_propuesta_seg_pre_id_propuesta",
                        column: x => x.seg_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta");
                    table.ForeignKey(
                        name: "FK_seguimiento_proyecto_seg_pry_id_proyecto",
                        column: x => x.seg_pry_id_proyecto,
                        principalTable: "proyecto",
                        principalColumn: "pry_id_proyecto");
                });

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_camino_final",
                table: "propuesta",
                column: "pre_cam_id_camino_final");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_lider",
                table: "propuesta",
                column: "pre_id_documento_lider");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_cam_id_camino_brigada",
                table: "propuesta",
                column: "pre_cam_id_camino_brigada");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_cam_id_camino_lider",
                table: "propuesta",
                column: "pre_cam_id_camino_lider");

            migrationBuilder.CreateIndex(
                name: "ux_propuesta_respuesta_formulario",
                table: "propuesta",
                column: "pre_id_respuesta_formulario",
                unique: true,
                filter: "pre_id_respuesta_formulario IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_propuesta_estado_propuesta",
                table: "propuesta",
                sql: "pre_estado_propuesta IN ('nueva','revisada','en_progreso','ejecutada','en_revision','en_proceso','cerrada')");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_proyecto_propuesta",
                table: "propuesta_proyecto",
                column: "ppr_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_proyecto_proyecto",
                table: "propuesta_proyecto",
                column: "ppr_pry_id_proyecto");

            migrationBuilder.CreateIndex(
                name: "ux_propuesta_proyecto_activo",
                table: "propuesta_proyecto",
                columns: new[] { "ppr_pre_id_propuesta", "ppr_pry_id_proyecto" },
                unique: true,
                filter: "ppr_estado");

            migrationBuilder.CreateIndex(
                name: "ix_proyecto_tipo",
                table: "proyecto",
                column: "pry_tip_id_tipo_proyecto");

            migrationBuilder.CreateIndex(
                name: "ix_seguimiento_fecha",
                table: "seguimiento",
                column: "seg_fecha_programada");

            migrationBuilder.CreateIndex(
                name: "ix_seguimiento_propuesta",
                table: "seguimiento",
                column: "seg_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_seguimiento_proyecto",
                table: "seguimiento",
                column: "seg_pry_id_proyecto");

            migrationBuilder.CreateIndex(
                name: "ix_tipo_proyecto_codigo",
                table: "tipo_proyecto",
                column: "tip_tipo_proyecto",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_propuesta_camino_pre_cam_id_camino_brigada",
                table: "propuesta",
                column: "pre_cam_id_camino_brigada",
                principalTable: "camino",
                principalColumn: "cam_id_camino");

            migrationBuilder.AddForeignKey(
                name: "FK_propuesta_camino_pre_cam_id_camino_final",
                table: "propuesta",
                column: "pre_cam_id_camino_final",
                principalTable: "camino",
                principalColumn: "cam_id_camino");

            migrationBuilder.AddForeignKey(
                name: "FK_propuesta_camino_pre_cam_id_camino_lider",
                table: "propuesta",
                column: "pre_cam_id_camino_lider",
                principalTable: "camino",
                principalColumn: "cam_id_camino");

            // ---- Datos y reglas que EF Core no modela (tanda 3 §3.5) ----

            // 1) Los eventos existentes ocurrieron cuando se registraron. Debe ir ANTES del trigger.
            migrationBuilder.Sql("UPDATE evento_propuesta SET evt_fecha_evento = evt_fecha_creacion;");

            // 2) Nombre de proyecto único entre los activos, sin distinguir mayúsculas (R-PRY, §2.6).
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_proyecto_nombre_activo ON proyecto (lower(pry_proyecto)) WHERE pry_estado;");

            // 3) R-EVT-03: la línea de tiempo es solo de anexar. El `brigada.permitir_borrado_eventos`
            //    existe únicamente para el reinicio de la semilla de desarrollo.
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION fn_evento_propuesta_inmutable() RETURNS trigger AS $$
BEGIN
    IF current_setting('brigada.permitir_borrado_eventos', true) = 'on' THEN
        IF TG_OP = 'DELETE' THEN RETURN OLD; END IF;
        RETURN NEW;
    END IF;
    RAISE EXCEPTION 'evento_propuesta es de solo anexar: no se permite % (R-EVT-03)', TG_OP;
END;
$$ LANGUAGE plpgsql;");
            migrationBuilder.Sql(@"
CREATE TRIGGER tr_evento_propuesta_inmutable
BEFORE UPDATE OR DELETE ON evento_propuesta
FOR EACH ROW EXECUTE FUNCTION fn_evento_propuesta_inmutable();");

            // 4) Catálogos que exige el flujo nuevo (idempotentes).
            migrationBuilder.Sql(@"
INSERT INTO tipo_proyecto (tip_tipo_proyecto, tip_label, tip_semilla, tip_usuario_creacion, tip_fecha_creacion, tip_estado, tip_fecha_insercion)
VALUES ('organizacional', 'Organizacional', true, 'migracion', now(), true, now()),
       ('brigada', 'Brigada', true, 'migracion', now(), true, now())
ON CONFLICT (tip_tipo_proyecto) DO NOTHING;");

            migrationBuilder.Sql(@"
INSERT INTO rol (rol_rol, rol_label, rol_descripcion_rol, rol_usuario_creacion, rol_fecha_creacion, rol_estado, rol_fecha_insercion)
VALUES ('miembro_brigada', 'Miembro de la Brigada de Poda', 'Persona que integra la Brigada de Poda (sinónimo de miembro_comite).', 'migracion', now(), true, now())
ON CONFLICT (rol_rol) DO NOTHING;");

            migrationBuilder.Sql(@"
INSERT INTO tipo_evento (tie_tipo_evento, tie_label, tie_descripcion_tipo_evento, tie_visible_para_lider, tie_usuario_creacion, tie_fecha_creacion, tie_estado, tie_fecha_insercion)
VALUES
 ('ingresada_formulario', 'Ingresada desde el formulario', 'La respuesta del formulario entró a la gestión.', true, 'migracion', now(), true, now()),
 ('contenido_modificado', 'Contenido modificado', 'Cambió el contenido de la respuesta en el formulario.', true, 'migracion', now(), true, now()),
 ('responsable_asignado', 'Responsable asignado', 'Se asignó o reasignó el responsable de la brigada.', false, 'migracion', now(), true, now()),
 ('lider_asignado', 'Líder asignado', 'Se asignó o cambió el líder de la propuesta.', true, 'migracion', now(), true, now()),
 ('decision_lider_descartada', 'Decisión del líder descartada', 'Se descartó la decisión del líder anterior al cambiar de líder.', true, 'migracion', now(), true, now()),
 ('decision_brigada', 'Decisión de la brigada', 'La brigada registró o cambió su decisión.', false, 'migracion', now(), true, now()),
 ('decision_lider', 'Decisión del líder', 'El líder registró o cambió su decisión.', true, 'migracion', now(), true, now()),
 ('decision_final', 'Decisión final', 'Se calculó la decisión final por concordancia.', true, 'migracion', now(), true, now()),
 ('confirmacion_final', 'Confirmación final', 'Otro miembro de la brigada confirmó la decisión tras aclarar el procedimiento.', true, 'migracion', now(), true, now()),
 ('impacto_registrado', 'Impacto registrado', 'La brigada registró personas y horas/mes liberadas.', false, 'migracion', now(), true, now()),
 ('cerrada', 'Cerrada', 'La propuesta se cerró.', true, 'migracion', now(), true, now()),
 ('proyecto_asociado', 'Proyecto asociado', 'Se asoció un proyecto a la propuesta.', true, 'migracion', now(), true, now()),
 ('proyecto_desasociado', 'Proyecto desasociado', 'Se desasoció un proyecto de la propuesta.', true, 'migracion', now(), true, now()),
 ('seguimiento_programado', 'Seguimiento programado', 'Se programó un seguimiento.', false, 'migracion', now(), true, now()),
 ('seguimiento_reprogramado', 'Seguimiento reprogramado', 'Se reprogramó un seguimiento.', false, 'migracion', now(), true, now()),
 ('seguimiento_realizado', 'Seguimiento realizado', 'Se marcó un seguimiento como realizado.', false, 'migracion', now(), true, now()),
 ('seguimiento_cancelado', 'Seguimiento cancelado', 'Se canceló un seguimiento.', false, 'migracion', now(), true, now()),
 ('notificacion_slack', 'Aviso por Slack', 'Resultado del envío de un aviso por Slack.', false, 'migracion', now(), true, now())
ON CONFLICT (tie_tipo_evento) DO NOTHING;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS tr_evento_propuesta_inmutable ON evento_propuesta;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS fn_evento_propuesta_inmutable();");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ux_proyecto_nombre_activo;");

            migrationBuilder.DropForeignKey(
                name: "FK_propuesta_camino_pre_cam_id_camino_brigada",
                table: "propuesta");

            migrationBuilder.DropForeignKey(
                name: "FK_propuesta_camino_pre_cam_id_camino_final",
                table: "propuesta");

            migrationBuilder.DropForeignKey(
                name: "FK_propuesta_camino_pre_cam_id_camino_lider",
                table: "propuesta");

            migrationBuilder.DropTable(
                name: "propuesta_proyecto");

            migrationBuilder.DropTable(
                name: "seguimiento");

            migrationBuilder.DropTable(
                name: "proyecto");

            migrationBuilder.DropTable(
                name: "tipo_proyecto");

            migrationBuilder.DropIndex(
                name: "ix_propuesta_camino_final",
                table: "propuesta");

            migrationBuilder.DropIndex(
                name: "ix_propuesta_lider",
                table: "propuesta");

            migrationBuilder.DropIndex(
                name: "IX_propuesta_pre_cam_id_camino_brigada",
                table: "propuesta");

            migrationBuilder.DropIndex(
                name: "IX_propuesta_pre_cam_id_camino_lider",
                table: "propuesta");

            migrationBuilder.DropIndex(
                name: "ux_propuesta_respuesta_formulario",
                table: "propuesta");

            migrationBuilder.DropCheckConstraint(
                name: "ck_propuesta_estado_propuesta",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "tie_visible_para_lider",
                table: "tipo_evento");

            migrationBuilder.DropColumn(
                name: "pre_cam_id_camino_brigada",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_cam_id_camino_final",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_cam_id_camino_lider",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_cantidad_personas_impacto",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_confirmacion_pendiente",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_fecha_cierre",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_fecha_confirmacion",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_fecha_decision_brigada",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_fecha_decision_final",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_fecha_decision_lider",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_hash_contenido",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_id_documento_confirmador",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_id_documento_decisor_brigada",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_id_documento_lider",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_id_respuesta_formulario",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_nombre_lider",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_origen_lider",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "pre_valor_horas_mes_impacto",
                table: "propuesta");

            migrationBuilder.DropColumn(
                name: "evt_datos",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "evt_estado_anterior",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "evt_fecha_evento",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "evt_id_operacion",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "evt_nombre_actor",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "evt_origen",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "evt_visible_para_lider",
                table: "evento_propuesta");

            migrationBuilder.AlterColumn<string>(
                name: "pre_que_pasa",
                table: "propuesta",
                type: "text",
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "pre_id_documento_creador",
                table: "propuesta",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(20)",
                oldMaxLength: 20,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "pre_actividad_proceso",
                table: "propuesta",
                type: "character varying(400)",
                maxLength: 400,
                nullable: false,
                defaultValue: "",
                oldClrType: typeof(string),
                oldType: "character varying(400)",
                oldMaxLength: 400,
                oldNullable: true);
        }
    }
}
