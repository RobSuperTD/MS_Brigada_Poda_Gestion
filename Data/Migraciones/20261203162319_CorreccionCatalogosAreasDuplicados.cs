using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class CorreccionCatalogosAreasDuplicados : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "area");

            migrationBuilder.DropTable(
                name: "subarea");

            migrationBuilder.AddColumn<string>(
                name: "sit_label",
                table: "tipo_situacion",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "sol_est_id_estado_solicitud_aprobacion",
                table: "solicitud_aprobacion",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pro_label",
                table: "proceso",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "niv_label",
                table: "nivel",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "her_label",
                table: "herramienta",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "gru_label",
                table: "grupo_duplicado",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "fre_label",
                table: "frecuencia",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "evt_tie_id_tipo_evento",
                table: "evento_propuesta",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cri_label",
                table: "criticidad",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "con_label",
                table: "control",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "cat_label",
                table: "categoria",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<long>(
                name: "cat_tic_id_tipo_categoria",
                table: "categoria",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "cam_label",
                table: "camino",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "afe_label",
                table: "afectacion",
                type: "character varying(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "estado_solicitud_aprobacion",
                columns: table => new
                {
                    est_id_estado_solicitud_aprobacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    est_estado_solicitud_aprobacion = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    est_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    est_descripcion_estado_solicitud_aprobacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    est_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    est_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    est_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    est_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    est_estado = table.Column<bool>(type: "boolean", nullable: false),
                    est_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_estado_solicitud_aprobacion", x => x.est_id_estado_solicitud_aprobacion);
                });

            migrationBuilder.CreateTable(
                name: "tipo_categoria",
                columns: table => new
                {
                    tic_id_tipo_categoria = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tic_tipo_categoria = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    tic_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    tic_descripcion_tipo_categoria = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    tic_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tic_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    tic_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    tic_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    tic_estado = table.Column<bool>(type: "boolean", nullable: false),
                    tic_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipo_categoria", x => x.tic_id_tipo_categoria);
                });

            migrationBuilder.CreateTable(
                name: "tipo_evento",
                columns: table => new
                {
                    tie_id_tipo_evento = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tie_tipo_evento = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    tie_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    tie_descripcion_tipo_evento = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    tie_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tie_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    tie_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    tie_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    tie_estado = table.Column<bool>(type: "boolean", nullable: false),
                    tie_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipo_evento", x => x.tie_id_tipo_evento);
                });

            // ------------------------------------------------------------------
            // Datos de los catálogos nuevos y respaldo de las referencias existentes.
            // ------------------------------------------------------------------

            // Catálogo de tipos de evento.
            migrationBuilder.Sql("""
                INSERT INTO tipo_evento (tie_tipo_evento, tie_label, tie_descripcion_tipo_evento, tie_usuario_creacion, tie_fecha_creacion, tie_estado, tie_fecha_insercion)
                SELECT t.codigo, t.label, NULL, 'migracion', NOW(), TRUE, NOW()
                FROM (VALUES
                    ('creacion', 'Propuesta Creada'),
                    ('lectura', 'Consulta del Comité'),
                    ('accion_asignada', 'Acción Asignada'),
                    ('edicion_colaborador', 'Propuesta Editada'),
                    ('cambio_estado', 'Cambio de Estado'),
                    ('solicitud_aprobacion', 'Solicitud de Aprobación'),
                    ('aprobacion', 'Aprobada por el Jefe'),
                    ('rechazo', 'Rechazada por el Jefe'),
                    ('ejecucion', 'Ejecución'),
                    ('clasificacion', 'Clasificación'),
                    ('comentario', 'Comentario')
                ) AS t(codigo, label)
                """);

            // Catálogo de tipos de categoría.
            migrationBuilder.Sql("""
                INSERT INTO tipo_categoria (tic_tipo_categoria, tic_label, tic_descripcion_tipo_categoria, tic_usuario_creacion, tic_fecha_creacion, tic_estado, tic_fecha_insercion)
                SELECT t.codigo, t.label, NULL, 'migracion', NOW(), TRUE, NOW()
                FROM (VALUES
                    ('macroproyecto', 'Macroproyecto'),
                    ('proyecto_organizacional', 'Proyecto Organizacional'),
                    ('grupo', 'Grupo de Actividad')
                ) AS t(codigo, label)
                """);

            // Catálogo de estados de la solicitud de aprobación.
            migrationBuilder.Sql("""
                INSERT INTO estado_solicitud_aprobacion (est_estado_solicitud_aprobacion, est_label, est_descripcion_estado_solicitud_aprobacion, est_usuario_creacion, est_fecha_creacion, est_estado, est_fecha_insercion)
                SELECT t.codigo, t.label, NULL, 'migracion', NOW(), TRUE, NOW()
                FROM (VALUES
                    ('pendiente', 'Pendiente'),
                    ('aprobada', 'Aprobada'),
                    ('rechazada', 'Rechazada'),
                    ('cancelada', 'Cancelada')
                ) AS t(codigo, label)
                """);

            // SeRespaldan las referencias que antes eran texto plano.
            migrationBuilder.Sql("""
                UPDATE evento_propuesta e
                SET evt_tie_id_tipo_evento = te.tie_id_tipo_evento
                FROM tipo_evento te
                WHERE te.tie_tipo_evento = e.evt_tipo_evento;
                """);

            migrationBuilder.Sql("""
                UPDATE solicitud_aprobacion s
                SET sol_est_id_estado_solicitud_aprobacion = es.est_id_estado_solicitud_aprobacion
                FROM estado_solicitud_aprobacion es
                WHERE es.est_estado_solicitud_aprobacion = s.sol_estado_solicitud;
                """);

            migrationBuilder.Sql("""
                UPDATE categoria c
                SET cat_tic_id_tipo_categoria = tc.tic_id_tipo_categoria
                FROM tipo_categoria tc
                WHERE tc.tic_tipo_categoria = c.cat_tipo_categoria;
                """);

            // Etiquetas legibles de los catálogos que ya existían.
            migrationBuilder.Sql("""
                UPDATE tipo_situacion SET sit_label = INITCAP(REPLACE(sit_tipo_situacion, '_', ' '));
                UPDATE proceso SET pro_label = INITCAP(REPLACE(pro_proceso, '_', ' '));
                UPDATE herramienta SET her_label = INITCAP(REPLACE(her_herramienta, '_', ' '));
                UPDATE camino SET cam_label = INITCAP(REPLACE(cam_camino, '_', ' '));
                UPDATE categoria SET cat_label = INITCAP(REPLACE(cat_categoria, '_', ' '));
                UPDATE frecuencia SET fre_label = INITCAP(REPLACE(fre_frecuencia, '_', ' '));
                UPDATE control SET con_label = INITCAP(REPLACE(con_control, '_', ' '));
                UPDATE afectacion SET afe_label = INITCAP(REPLACE(afe_afectacion, '_', ' '));
                UPDATE criticidad SET cri_label = INITCAP(REPLACE(cri_criticidad, '_', ' '));
                UPDATE nivel SET niv_label = INITCAP(REPLACE(niv_nivel, '_', ' '));
                UPDATE grupo_duplicado SET gru_label = INITCAP(REPLACE(gru_grupo_duplicado, '_', ' '));
                """);

            // Los grupos de duplicados ya no se siembran: se crean desde el CRUD.
            // Se retiran los grupos de la siembra anterior que no tienen propuestas agrupadas.
            migrationBuilder.Sql("""
                DELETE FROM grupo_duplicado g
                WHERE NOT EXISTS (
                    SELECT 1 FROM propuesta p
                    WHERE p.pre_gru_id_grupo_duplicado = g.gru_id_grupo_duplicado
                );
                """);

            // Ahora sí se retiran las columnas de texto que sustituyen las claves foráneas.
            migrationBuilder.DropColumn(
                name: "sol_estado_solicitud",
                table: "solicitud_aprobacion");

            migrationBuilder.DropColumn(
                name: "evt_tipo_evento",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "cat_tipo_categoria",
                table: "categoria");

            migrationBuilder.CreateIndex(
                name: "IX_solicitud_aprobacion_sol_est_id_estado_solicitud_aprobacion",
                table: "solicitud_aprobacion",
                column: "sol_est_id_estado_solicitud_aprobacion");

            migrationBuilder.CreateIndex(
                name: "IX_evento_propuesta_evt_tie_id_tipo_evento",
                table: "evento_propuesta",
                column: "evt_tie_id_tipo_evento");

            migrationBuilder.CreateIndex(
                name: "IX_categoria_cat_tic_id_tipo_categoria",
                table: "categoria",
                column: "cat_tic_id_tipo_categoria");

            migrationBuilder.CreateIndex(
                name: "ix_estado_solicitud_aprobacion_codigo",
                table: "estado_solicitud_aprobacion",
                column: "est_estado_solicitud_aprobacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipo_categoria_codigo",
                table: "tipo_categoria",
                column: "tic_tipo_categoria",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipo_evento_codigo",
                table: "tipo_evento",
                column: "tie_tipo_evento",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_categoria_tipo_categoria_cat_tic_id_tipo_categoria",
                table: "categoria",
                column: "cat_tic_id_tipo_categoria",
                principalTable: "tipo_categoria",
                principalColumn: "tic_id_tipo_categoria");

            migrationBuilder.AddForeignKey(
                name: "FK_evento_propuesta_tipo_evento_evt_tie_id_tipo_evento",
                table: "evento_propuesta",
                column: "evt_tie_id_tipo_evento",
                principalTable: "tipo_evento",
                principalColumn: "tie_id_tipo_evento");

            migrationBuilder.AddForeignKey(
                name: "FK_solicitud_aprobacion_estado_solicitud_aprobacion_sol_est_id~",
                table: "solicitud_aprobacion",
                column: "sol_est_id_estado_solicitud_aprobacion",
                principalTable: "estado_solicitud_aprobacion",
                principalColumn: "est_id_estado_solicitud_aprobacion");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_categoria_tipo_categoria_cat_tic_id_tipo_categoria",
                table: "categoria");

            migrationBuilder.DropForeignKey(
                name: "FK_evento_propuesta_tipo_evento_evt_tie_id_tipo_evento",
                table: "evento_propuesta");

            migrationBuilder.DropForeignKey(
                name: "FK_solicitud_aprobacion_estado_solicitud_aprobacion_sol_est_id~",
                table: "solicitud_aprobacion");

            migrationBuilder.DropTable(
                name: "estado_solicitud_aprobacion");

            migrationBuilder.DropTable(
                name: "tipo_categoria");

            migrationBuilder.DropTable(
                name: "tipo_evento");

            migrationBuilder.DropIndex(
                name: "IX_solicitud_aprobacion_sol_est_id_estado_solicitud_aprobacion",
                table: "solicitud_aprobacion");

            migrationBuilder.DropIndex(
                name: "IX_evento_propuesta_evt_tie_id_tipo_evento",
                table: "evento_propuesta");

            migrationBuilder.DropIndex(
                name: "IX_categoria_cat_tic_id_tipo_categoria",
                table: "categoria");

            migrationBuilder.DropColumn(
                name: "sit_label",
                table: "tipo_situacion");

            migrationBuilder.DropColumn(
                name: "sol_est_id_estado_solicitud_aprobacion",
                table: "solicitud_aprobacion");

            migrationBuilder.DropColumn(
                name: "pro_label",
                table: "proceso");

            migrationBuilder.DropColumn(
                name: "niv_label",
                table: "nivel");

            migrationBuilder.DropColumn(
                name: "her_label",
                table: "herramienta");

            migrationBuilder.DropColumn(
                name: "gru_label",
                table: "grupo_duplicado");

            migrationBuilder.DropColumn(
                name: "fre_label",
                table: "frecuencia");

            migrationBuilder.DropColumn(
                name: "evt_tie_id_tipo_evento",
                table: "evento_propuesta");

            migrationBuilder.DropColumn(
                name: "cri_label",
                table: "criticidad");

            migrationBuilder.DropColumn(
                name: "con_label",
                table: "control");

            migrationBuilder.DropColumn(
                name: "cat_label",
                table: "categoria");

            migrationBuilder.DropColumn(
                name: "cat_tic_id_tipo_categoria",
                table: "categoria");

            migrationBuilder.DropColumn(
                name: "cam_label",
                table: "camino");

            migrationBuilder.DropColumn(
                name: "afe_label",
                table: "afectacion");

            migrationBuilder.AddColumn<string>(
                name: "sol_estado_solicitud",
                table: "solicitud_aprobacion",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "evt_tipo_evento",
                table: "evento_propuesta",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "cat_tipo_categoria",
                table: "categoria",
                type: "character varying(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateTable(
                name: "area",
                columns: table => new
                {
                    are_id_area = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    are_area = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    are_descripcion_area = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    are_estado = table.Column<bool>(type: "boolean", nullable: false),
                    are_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    are_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    are_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    are_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    are_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_area", x => x.are_id_area);
                });

            migrationBuilder.CreateTable(
                name: "subarea",
                columns: table => new
                {
                    sub_id_subarea = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sub_are_id_area = table.Column<long>(type: "bigint", nullable: true),
                    sub_descripcion_subarea = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    sub_estado = table.Column<bool>(type: "boolean", nullable: false),
                    sub_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sub_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sub_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sub_subarea = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    sub_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sub_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subarea", x => x.sub_id_subarea);
                });

            migrationBuilder.CreateIndex(
                name: "ix_area_nombre",
                table: "area",
                column: "are_area",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_subarea_nombre",
                table: "subarea",
                column: "sub_subarea",
                unique: true);
        }
    }
}
