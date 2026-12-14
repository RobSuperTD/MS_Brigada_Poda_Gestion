using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace BrigadaDePoda.Api.Data.Migraciones
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "brigada_poda_gestion");

            migrationBuilder.CreateTable(
                name: "bpg_afectacion",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    afe_id_afectacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    afe_afectacion = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    afe_descripcion_afectacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    afe_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    afe_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    afe_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    afe_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    afe_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    afe_estado = table.Column<bool>(type: "boolean", nullable: false),
                    afe_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_afectacion", x => x.afe_id_afectacion);
                });

            migrationBuilder.CreateTable(
                name: "bpg_camino",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    cam_id_camino = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cam_camino = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cam_descripcion_camino = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    cam_tipo_camino = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cam_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cam_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cam_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cam_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cam_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cam_estado = table.Column<bool>(type: "boolean", nullable: false),
                    cam_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_camino", x => x.cam_id_camino);
                });

            migrationBuilder.CreateTable(
                name: "bpg_control",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    con_id_control = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    con_control = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    con_descripcion_control = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    con_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    con_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    con_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    con_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    con_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    con_estado = table.Column<bool>(type: "boolean", nullable: false),
                    con_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_control", x => x.con_id_control);
                });

            migrationBuilder.CreateTable(
                name: "bpg_criticidad",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    cri_id_criticidad = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cri_criticidad = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cri_descripcion_criticidad = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    cri_valor_puntaje_minimo = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    cri_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cri_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cri_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cri_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cri_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cri_estado = table.Column<bool>(type: "boolean", nullable: false),
                    cri_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_criticidad", x => x.cri_id_criticidad);
                });

            migrationBuilder.CreateTable(
                name: "bpg_estado_solicitud_aprobacion",
                schema: "brigada_poda_gestion",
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
                    table.PrimaryKey("pk_bpg_estado_solicitud_aprobacion", x => x.est_id_estado_solicitud_aprobacion);
                });

            migrationBuilder.CreateTable(
                name: "bpg_frecuencia",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    fre_id_frecuencia = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fre_frecuencia = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    fre_descripcion_frecuencia = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    fre_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    fre_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fre_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fre_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fre_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    fre_estado = table.Column<bool>(type: "boolean", nullable: false),
                    fre_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_frecuencia", x => x.fre_id_frecuencia);
                });

            migrationBuilder.CreateTable(
                name: "bpg_grupo_duplicado",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    gru_id_grupo_duplicado = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    gru_grupo_duplicado = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    gru_descripcion_grupo_duplicado = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    gru_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    gru_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    gru_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    gru_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    gru_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    gru_estado = table.Column<bool>(type: "boolean", nullable: false),
                    gru_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_grupo_duplicado", x => x.gru_id_grupo_duplicado);
                });

            migrationBuilder.CreateTable(
                name: "bpg_herramienta",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    her_id_herramienta = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    her_herramienta = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    her_descripcion_herramienta = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    her_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    her_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    her_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    her_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    her_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    her_estado = table.Column<bool>(type: "boolean", nullable: false),
                    her_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_herramienta", x => x.her_id_herramienta);
                });

            migrationBuilder.CreateTable(
                name: "bpg_nivel",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    niv_id_nivel = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    niv_nivel = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    niv_descripcion_nivel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    niv_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    niv_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    niv_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    niv_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    niv_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    niv_estado = table.Column<bool>(type: "boolean", nullable: false),
                    niv_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_nivel", x => x.niv_id_nivel);
                });

            migrationBuilder.CreateTable(
                name: "bpg_ola",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    ola_id_ola = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ola_ola = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ola_descripcion_ola = table.Column<string>(type: "text", nullable: true),
                    ola_fecha_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    ola_fecha_fin = table.Column<DateOnly>(type: "date", nullable: false),
                    ola_estado_ola = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ola_fecha_cierre = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ola_usuario_cierre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ola_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ola_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ola_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ola_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ola_estado = table.Column<bool>(type: "boolean", nullable: false),
                    ola_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_ola", x => x.ola_id_ola);
                });

            migrationBuilder.CreateTable(
                name: "bpg_parametro",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    par_id_parametro = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    par_parametro = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    par_valor_parametro = table.Column<decimal>(type: "numeric(12,4)", nullable: false),
                    par_descripcion_parametro = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    par_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    par_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    par_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    par_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    par_estado = table.Column<bool>(type: "boolean", nullable: false),
                    par_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_parametro", x => x.par_id_parametro);
                });

            migrationBuilder.CreateTable(
                name: "bpg_proceso",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    pro_id_proceso = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pro_proceso = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    pro_descripcion_proceso = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    pro_tipo_proceso = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pro_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    pro_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pro_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pro_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pro_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pro_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pro_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_proceso", x => x.pro_id_proceso);
                });

            migrationBuilder.CreateTable(
                name: "bpg_regla",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    reg_id_regla = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reg_tipo_regla = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    reg_valor_resultado = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    reg_palabra = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    reg_cantidad_prioridad = table.Column<int>(type: "integer", nullable: false),
                    reg_activa = table.Column<bool>(type: "boolean", nullable: false),
                    reg_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    reg_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    reg_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    reg_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    reg_estado = table.Column<bool>(type: "boolean", nullable: false),
                    reg_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_regla", x => x.reg_id_regla);
                });

            migrationBuilder.CreateTable(
                name: "bpg_tipo_categoria",
                schema: "brigada_poda_gestion",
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
                    table.PrimaryKey("pk_bpg_tipo_categoria", x => x.tic_id_tipo_categoria);
                });

            migrationBuilder.CreateTable(
                name: "bpg_tipo_evento",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    tie_id_tipo_evento = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    tie_tipo_evento = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    tie_label = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    tie_descripcion_tipo_evento = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    tie_visible_lider = table.Column<bool>(type: "boolean", nullable: false),
                    tie_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    tie_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    tie_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    tie_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    tie_estado = table.Column<bool>(type: "boolean", nullable: false),
                    tie_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_tipo_evento", x => x.tie_id_tipo_evento);
                });

            migrationBuilder.CreateTable(
                name: "bpg_tipo_proyecto",
                schema: "brigada_poda_gestion",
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
                    table.PrimaryKey("pk_bpg_tipo_proyecto", x => x.tip_id_tipo_proyecto);
                });

            migrationBuilder.CreateTable(
                name: "bpg_tipo_situacion",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    sit_id_tipo_situacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sit_tipo_situacion = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    sit_descripcion_tipo_situacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    sit_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    sit_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sit_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sit_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sit_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sit_estado = table.Column<bool>(type: "boolean", nullable: false),
                    sit_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_tipo_situacion", x => x.sit_id_tipo_situacion);
                });

            migrationBuilder.CreateTable(
                name: "bpg_ola_poblacion",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    ola_id_ola_poblacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ola_ola_id_ola = table.Column<long>(type: "bigint", nullable: false),
                    ola_tipo_filtro = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ola_valor_filtro = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ola_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ola_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ola_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ola_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ola_estado = table.Column<bool>(type: "boolean", nullable: false),
                    ola_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_ola_poblacion", x => x.ola_id_ola_poblacion);
                    table.ForeignKey(
                        name: "fk_bpg_ola_poblacion_ola_ola_id_ola",
                        column: x => x.ola_ola_id_ola,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_ola",
                        principalColumn: "ola_id_ola",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bpg_categoria",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    cat_id_categoria = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cat_categoria = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cat_descripcion_categoria = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    cat_tic_id_tipo_categoria = table.Column<long>(type: "bigint", nullable: true),
                    cat_label = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cat_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cat_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cat_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cat_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cat_estado = table.Column<bool>(type: "boolean", nullable: false),
                    cat_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_categoria", x => x.cat_id_categoria);
                    table.ForeignKey(
                        name: "fk_bpg_categoria_cat_tic_id_tipo_categoria",
                        column: x => x.cat_tic_id_tipo_categoria,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_tipo_categoria",
                        principalColumn: "tic_id_tipo_categoria");
                });

            migrationBuilder.CreateTable(
                name: "bpg_proyecto",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    pry_id_proyecto = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pry_proyecto = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pry_tip_id_tipo_proyecto = table.Column<long>(type: "bigint", nullable: false),
                    pry_id_documento_lider = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pry_lider = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pry_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pry_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pry_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pry_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pry_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pry_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_proyecto", x => x.pry_id_proyecto);
                    table.ForeignKey(
                        name: "fk_bpg_proyecto_pry_tip_id_tipo_proyecto",
                        column: x => x.pry_tip_id_tipo_proyecto,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_tipo_proyecto",
                        principalColumn: "tip_id_tipo_proyecto",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bpg_propuesta",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pre_id_documento_creador = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_creador = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_actividad_proceso = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    pre_sit_id_tipo_situacion = table.Column<long>(type: "bigint", nullable: true),
                    pre_descripcion_situacion = table.Column<string>(type: "text", nullable: true),
                    pre_fre_id_frecuencia = table.Column<long>(type: "bigint", nullable: true),
                    pre_cantidad_vez = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_valor_minuto_vez = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_cantidad_evento_mes = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_cantidad_persona = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_valor_factor_mensual = table.Column<decimal>(type: "numeric(10,4)", nullable: true),
                    pre_valor_hora_mes_total = table.Column<decimal>(type: "numeric(14,2)", nullable: false),
                    pre_valor_hora_ano_total = table.Column<decimal>(type: "numeric(14,2)", nullable: false),
                    pre_con_id_control = table.Column<long>(type: "bigint", nullable: true),
                    pre_otra_area_involucrada = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    pre_cam_id_camino_sugerido = table.Column<long>(type: "bigint", nullable: true),
                    pre_cam_id_camino_decidido = table.Column<long>(type: "bigint", nullable: true),
                    pre_pro_id_proceso = table.Column<long>(type: "bigint", nullable: true),
                    pre_tipo_proceso = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_valor_puntaje_criticidad = table.Column<decimal>(type: "numeric(6,2)", nullable: true),
                    pre_cri_id_criticidad = table.Column<long>(type: "bigint", nullable: true),
                    pre_gru_id_grupo_duplicado = table.Column<long>(type: "bigint", nullable: true),
                    pre_idea_mejora = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    pre_analisis_informacion = table.Column<string>(type: "text", nullable: true),
                    pre_documento_responsable = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_accion_tomar = table.Column<string>(type: "text", nullable: true),
                    pre_responsable = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_estado_propuesta = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    pre_ola_id_ola = table.Column<long>(type: "bigint", nullable: true),
                    pre_requiere_aprobacion = table.Column<bool>(type: "boolean", nullable: false),
                    pre_clasificacion_automatica = table.Column<bool>(type: "boolean", nullable: false),
                    pre_dato_incompleto = table.Column<bool>(type: "boolean", nullable: false),
                    pre_fecha_creacion_formulario = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_origen = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    pre_id_respuesta_formulario = table.Column<long>(type: "bigint", nullable: true),
                    pre_hash_contenido = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    pre_cam_id_camino_brigada = table.Column<long>(type: "bigint", nullable: true),
                    pre_id_documento_decisor_brigada = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_fecha_decision_brigada = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_id_documento_lider = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_lider = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_origen_lider = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_cam_id_camino_lider = table.Column<long>(type: "bigint", nullable: true),
                    pre_fecha_decision_lider = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_cam_id_camino_final = table.Column<long>(type: "bigint", nullable: true),
                    pre_fecha_decision_final = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_confirmacion_pendiente = table.Column<bool>(type: "boolean", nullable: false),
                    pre_id_documento_confirmador = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_fecha_confirmacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_cantidad_persona_impacto = table.Column<int>(type: "integer", nullable: true),
                    pre_valor_hora_mes_impacto = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_fecha_cierre = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pre_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pre_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pre_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_propuesta", x => x.pre_id_propuesta);
                    table.CheckConstraint("ck_bpg_propuesta_estado_propuesta", "pre_estado_propuesta IN ('nueva','revisada','en_progreso','ejecutada','en_revision','en_proceso','cerrada')");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_cam_id_camino_brigada",
                        column: x => x.pre_cam_id_camino_brigada,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_camino",
                        principalColumn: "cam_id_camino");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_cam_id_camino_decidido",
                        column: x => x.pre_cam_id_camino_decidido,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_camino",
                        principalColumn: "cam_id_camino");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_cam_id_camino_final",
                        column: x => x.pre_cam_id_camino_final,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_camino",
                        principalColumn: "cam_id_camino");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_cam_id_camino_lider",
                        column: x => x.pre_cam_id_camino_lider,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_camino",
                        principalColumn: "cam_id_camino");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_cam_id_camino_sugerido",
                        column: x => x.pre_cam_id_camino_sugerido,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_camino",
                        principalColumn: "cam_id_camino");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_con_id_control",
                        column: x => x.pre_con_id_control,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_control",
                        principalColumn: "con_id_control");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_cri_id_criticidad",
                        column: x => x.pre_cri_id_criticidad,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_criticidad",
                        principalColumn: "cri_id_criticidad");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_fre_id_frecuencia",
                        column: x => x.pre_fre_id_frecuencia,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_frecuencia",
                        principalColumn: "fre_id_frecuencia");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_gru_id_grupo_duplicado",
                        column: x => x.pre_gru_id_grupo_duplicado,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_grupo_duplicado",
                        principalColumn: "gru_id_grupo_duplicado");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_ola_id_ola",
                        column: x => x.pre_ola_id_ola,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_ola",
                        principalColumn: "ola_id_ola");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_pro_id_proceso",
                        column: x => x.pre_pro_id_proceso,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_proceso",
                        principalColumn: "pro_id_proceso");
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_pre_sit_id_tipo_situacion",
                        column: x => x.pre_sit_id_tipo_situacion,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_tipo_situacion",
                        principalColumn: "sit_id_tipo_situacion");
                });

            migrationBuilder.CreateTable(
                name: "bpg_evento_propuesta",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    evt_id_evento_propuesta = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    evt_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    evt_tie_id_tipo_evento = table.Column<long>(type: "bigint", nullable: true),
                    evt_descripcion_evento = table.Column<string>(type: "text", nullable: true),
                    evt_accion_tomar = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    evt_estado_resultante = table.Column<string>(type: "text", nullable: true),
                    evt_id_documento_actor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    evt_visible_jefe = table.Column<bool>(type: "boolean", nullable: false),
                    evt_fecha_evento = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    evt_origen = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    evt_actor = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    evt_estado_anterior = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    evt_dato = table.Column<string>(type: "jsonb", nullable: true),
                    evt_visible_lider = table.Column<bool>(type: "boolean", nullable: false),
                    evt_id_operacion = table.Column<Guid>(type: "uuid", nullable: true),
                    evt_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    evt_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    evt_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    evt_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    evt_estado = table.Column<bool>(type: "boolean", nullable: false),
                    evt_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_evento_propuesta", x => x.evt_id_evento_propuesta);
                    table.ForeignKey(
                        name: "fk_bpg_evento_propuesta_evt_pre_id_propuesta",
                        column: x => x.evt_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_bpg_evento_propuesta_evt_tie_id_tipo_evento",
                        column: x => x.evt_tie_id_tipo_evento,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_tipo_evento",
                        principalColumn: "tie_id_tipo_evento");
                });

            migrationBuilder.CreateTable(
                name: "bpg_propuesta_afectacion",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    pre_id_propuesta_afectacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pre_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    pre_afe_id_afectacion = table.Column<long>(type: "bigint", nullable: false),
                    pre_otra_area = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    pre_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pre_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pre_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pre_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_propuesta_afectacion", x => x.pre_id_propuesta_afectacion);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_afectacion_pre_afe_id_afectacion",
                        column: x => x.pre_afe_id_afectacion,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_afectacion",
                        principalColumn: "afe_id_afectacion",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_afectacion_pre_pre_id_propuesta",
                        column: x => x.pre_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bpg_propuesta_categoria",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    pre_id_propuesta_categoria = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pre_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    pre_cat_id_categoria = table.Column<long>(type: "bigint", nullable: false),
                    pre_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pre_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pre_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pre_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_propuesta_categoria", x => x.pre_id_propuesta_categoria);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_categoria_pre_cat_id_categoria",
                        column: x => x.pre_cat_id_categoria,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_categoria",
                        principalColumn: "cat_id_categoria",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_categoria_pre_pre_id_propuesta",
                        column: x => x.pre_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bpg_propuesta_herramienta",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    pre_id_propuesta_herramienta = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pre_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    pre_her_id_herramienta = table.Column<long>(type: "bigint", nullable: false),
                    pre_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pre_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pre_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pre_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_propuesta_herramienta", x => x.pre_id_propuesta_herramienta);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_herramienta_pre_her_id_herramienta",
                        column: x => x.pre_her_id_herramienta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_herramienta",
                        principalColumn: "her_id_herramienta",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_herramienta_pre_pre_id_propuesta",
                        column: x => x.pre_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bpg_propuesta_proyecto",
                schema: "brigada_poda_gestion",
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
                    table.PrimaryKey("pk_bpg_propuesta_proyecto", x => x.ppr_id_propuesta_proyecto);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_proyecto_ppr_pre_id_propuesta",
                        column: x => x.ppr_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_bpg_propuesta_proyecto_ppr_pry_id_proyecto",
                        column: x => x.ppr_pry_id_proyecto,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_proyecto",
                        principalColumn: "pry_id_proyecto",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bpg_seguimiento",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    seg_id_seguimiento = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    seg_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: true),
                    seg_pry_id_proyecto = table.Column<long>(type: "bigint", nullable: true),
                    seg_titulo = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    seg_descripcion_seguimiento = table.Column<string>(type: "text", nullable: true),
                    seg_fecha_programada = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    seg_id_documento_responsable = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    seg_responsable = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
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
                    table.PrimaryKey("pk_bpg_seguimiento", x => x.seg_id_seguimiento);
                    table.CheckConstraint("ck_bpg_seguimiento_estado", "seg_estado_seguimiento IN ('programado','realizado','cancelado')");
                    table.CheckConstraint("ck_bpg_seguimiento_origen", "(seg_pre_id_propuesta IS NOT NULL) <> (seg_pry_id_proyecto IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_bpg_seguimiento_seg_pre_id_propuesta",
                        column: x => x.seg_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta");
                    table.ForeignKey(
                        name: "fk_bpg_seguimiento_seg_pry_id_proyecto",
                        column: x => x.seg_pry_id_proyecto,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_proyecto",
                        principalColumn: "pry_id_proyecto");
                });

            migrationBuilder.CreateTable(
                name: "bpg_solicitud_aprobacion",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    sol_id_solicitud_aprobacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sol_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    sol_id_documento_solicitante = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sol_id_documento_destinatario = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    sol_comentario = table.Column<string>(type: "text", nullable: true),
                    sol_fecha_solicitud = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sol_est_id_estado_solicitud_aprobacion = table.Column<long>(type: "bigint", nullable: true),
                    sol_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sol_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sol_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sol_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sol_estado = table.Column<bool>(type: "boolean", nullable: false),
                    sol_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_solicitud_aprobacion", x => x.sol_id_solicitud_aprobacion);
                    table.ForeignKey(
                        name: "fk_bpg_solicitud_aprobacion_sol_est_id_estado_solicitu_c41db40b",
                        column: x => x.sol_est_id_estado_solicitud_aprobacion,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_estado_solicitud_aprobacion",
                        principalColumn: "est_id_estado_solicitud_aprobacion");
                    table.ForeignKey(
                        name: "fk_bpg_solicitud_aprobacion_sol_pre_id_propuesta",
                        column: x => x.sol_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "bpg_decision_jefe",
                schema: "brigada_poda_gestion",
                columns: table => new
                {
                    dec_id_decision_jefe = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    dec_sol_id_solicitud_aprobacion = table.Column<long>(type: "bigint", nullable: true),
                    dec_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    dec_id_documento_jefe = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    dec_decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    dec_justificacion = table.Column<string>(type: "text", nullable: false),
                    dec_fecha_decision = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    dec_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    dec_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    dec_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    dec_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    dec_estado = table.Column<bool>(type: "boolean", nullable: false),
                    dec_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_bpg_decision_jefe", x => x.dec_id_decision_jefe);
                    table.ForeignKey(
                        name: "fk_bpg_decision_jefe_dec_pre_id_propuesta",
                        column: x => x.dec_pre_id_propuesta,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_bpg_decision_jefe_dec_sol_id_solicitud_aprobacion",
                        column: x => x.dec_sol_id_solicitud_aprobacion,
                        principalSchema: "brigada_poda_gestion",
                        principalTable: "bpg_solicitud_aprobacion",
                        principalColumn: "sol_id_solicitud_aprobacion");
                });

            migrationBuilder.CreateIndex(
                name: "ux_bpg_afectacion_afe_afectacion",
                schema: "brigada_poda_gestion",
                table: "bpg_afectacion",
                column: "afe_afectacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_camino_cam_tipo_camino_cam_camino",
                schema: "brigada_poda_gestion",
                table: "bpg_camino",
                columns: new[] { "cam_tipo_camino", "cam_camino" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bpg_categoria_cat_tic_id_tipo_categoria",
                schema: "brigada_poda_gestion",
                table: "bpg_categoria",
                column: "cat_tic_id_tipo_categoria");

            migrationBuilder.CreateIndex(
                name: "ux_bpg_categoria_cat_categoria",
                schema: "brigada_poda_gestion",
                table: "bpg_categoria",
                column: "cat_categoria",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_control_con_control",
                schema: "brigada_poda_gestion",
                table: "bpg_control",
                column: "con_control",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_criticidad_cri_criticidad",
                schema: "brigada_poda_gestion",
                table: "bpg_criticidad",
                column: "cri_criticidad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bpg_decision_jefe_dec_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_decision_jefe",
                column: "dec_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_decision_jefe_dec_sol_id_solicitud_aprobacion",
                schema: "brigada_poda_gestion",
                table: "bpg_decision_jefe",
                column: "dec_sol_id_solicitud_aprobacion");

            migrationBuilder.CreateIndex(
                name: "ux_bpg_estado_solicitud_aprobacion_est_estado_solicitu_3e67cfd5",
                schema: "brigada_poda_gestion",
                table: "bpg_estado_solicitud_aprobacion",
                column: "est_estado_solicitud_aprobacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bpg_evento_propuesta_evt_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_evento_propuesta",
                column: "evt_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_evento_propuesta_evt_tie_id_tipo_evento",
                schema: "brigada_poda_gestion",
                table: "bpg_evento_propuesta",
                column: "evt_tie_id_tipo_evento");

            migrationBuilder.CreateIndex(
                name: "ux_bpg_frecuencia_fre_frecuencia",
                schema: "brigada_poda_gestion",
                table: "bpg_frecuencia",
                column: "fre_frecuencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_grupo_duplicado_gru_grupo_duplicado",
                schema: "brigada_poda_gestion",
                table: "bpg_grupo_duplicado",
                column: "gru_grupo_duplicado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_herramienta_her_herramienta",
                schema: "brigada_poda_gestion",
                table: "bpg_herramienta",
                column: "her_herramienta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_nivel_niv_nivel",
                schema: "brigada_poda_gestion",
                table: "bpg_nivel",
                column: "niv_nivel",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bpg_ola_ola_estado_ola",
                schema: "brigada_poda_gestion",
                table: "bpg_ola",
                column: "ola_estado_ola");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_ola_poblacion_ola_ola_id_ola",
                schema: "brigada_poda_gestion",
                table: "bpg_ola_poblacion",
                column: "ola_ola_id_ola");

            migrationBuilder.CreateIndex(
                name: "ux_bpg_parametro_par_parametro",
                schema: "brigada_poda_gestion",
                table: "bpg_parametro",
                column: "par_parametro",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_proceso_pro_proceso",
                schema: "brigada_poda_gestion",
                table: "bpg_proceso",
                column: "pro_proceso",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_cam_id_camino_brigada",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_cam_id_camino_brigada");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_cam_id_camino_decidido",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_cam_id_camino_decidido");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_cam_id_camino_final",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_cam_id_camino_final");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_cam_id_camino_lider",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_cam_id_camino_lider");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_cam_id_camino_sugerido",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_cam_id_camino_sugerido");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_con_id_control",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_con_id_control");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_cri_id_criticidad",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_cri_id_criticidad");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_estado_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_estado_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_fre_id_frecuencia",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_fre_id_frecuencia");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_gru_id_grupo_duplicado",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_gru_id_grupo_duplicado");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_id_documento_creador",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_id_documento_creador");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_id_documento_lider",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_id_documento_lider");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_ola_id_ola",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_ola_id_ola");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_pro_id_proceso",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_pro_id_proceso");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_requiere_aprobacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_requiere_aprobacion");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_sit_id_tipo_situacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_sit_id_tipo_situacion");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_pre_valor_hora_mes_total",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_valor_hora_mes_total");

            migrationBuilder.CreateIndex(
                name: "ux_bpg_propuesta_respuesta_formulario",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta",
                column: "pre_id_respuesta_formulario",
                unique: true,
                filter: "pre_id_respuesta_formulario IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_afectacion_pre_afe_id_afectacion",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_afectacion",
                column: "pre_afe_id_afectacion");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_afectacion_pre_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_afectacion",
                column: "pre_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_categoria_pre_cat_id_categoria",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_categoria",
                column: "pre_cat_id_categoria");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_categoria_pre_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_categoria",
                column: "pre_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_herramienta_pre_her_id_herramienta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_herramienta",
                column: "pre_her_id_herramienta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_herramienta_pre_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_herramienta",
                column: "pre_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_proyecto_ppr_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_proyecto",
                column: "ppr_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_propuesta_proyecto_ppr_pry_id_proyecto",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_proyecto",
                column: "ppr_pry_id_proyecto");

            migrationBuilder.CreateIndex(
                name: "ux_bpg_propuesta_proyecto_unico_activo",
                schema: "brigada_poda_gestion",
                table: "bpg_propuesta_proyecto",
                column: "ppr_pre_id_propuesta",
                unique: true,
                filter: "ppr_estado");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_proyecto_pry_tip_id_tipo_proyecto",
                schema: "brigada_poda_gestion",
                table: "bpg_proyecto",
                column: "pry_tip_id_tipo_proyecto");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_regla_reg_tipo_regla",
                schema: "brigada_poda_gestion",
                table: "bpg_regla",
                column: "reg_tipo_regla");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_seguimiento_seg_fecha_programada",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                column: "seg_fecha_programada");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_seguimiento_seg_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                column: "seg_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_seguimiento_seg_pry_id_proyecto",
                schema: "brigada_poda_gestion",
                table: "bpg_seguimiento",
                column: "seg_pry_id_proyecto");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_solicitud_aprobacion_sol_est_id_estado_solicitu_9ae2bb1c",
                schema: "brigada_poda_gestion",
                table: "bpg_solicitud_aprobacion",
                column: "sol_est_id_estado_solicitud_aprobacion");

            migrationBuilder.CreateIndex(
                name: "ix_bpg_solicitud_aprobacion_sol_pre_id_propuesta",
                schema: "brigada_poda_gestion",
                table: "bpg_solicitud_aprobacion",
                column: "sol_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ux_bpg_tipo_categoria_tic_tipo_categoria",
                schema: "brigada_poda_gestion",
                table: "bpg_tipo_categoria",
                column: "tic_tipo_categoria",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_tipo_evento_tie_tipo_evento",
                schema: "brigada_poda_gestion",
                table: "bpg_tipo_evento",
                column: "tie_tipo_evento",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_tipo_proyecto_tip_tipo_proyecto",
                schema: "brigada_poda_gestion",
                table: "bpg_tipo_proyecto",
                column: "tip_tipo_proyecto",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_bpg_tipo_situacion_sit_tipo_situacion",
                schema: "brigada_poda_gestion",
                table: "bpg_tipo_situacion",
                column: "sit_tipo_situacion",
                unique: true);

            // ---- Reglas que EF Core no modela (todo calificado con el schema de la app) ----

            // Nombre de proyecto único entre los activos, sin distinguir mayúsculas (R-PRY, §2.6).
            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX ux_bpg_proyecto_nombre_activo ON brigada_poda_gestion.bpg_proyecto (lower(pry_proyecto)) WHERE pry_estado;");

            // R-EVT-03: la línea de tiempo es solo de anexar. `brigada.permitir_borrado_eventos` existe únicamente
            // para tareas de mantenimiento puntuales y autorizadas.
            migrationBuilder.Sql(@"
CREATE OR REPLACE FUNCTION brigada_poda_gestion.bpg_ft_evento_propuesta_inmutable() RETURNS trigger AS $$
BEGIN
    IF current_setting('brigada.permitir_borrado_eventos', true) = 'on' THEN
        IF TG_OP = 'DELETE' THEN RETURN OLD; END IF;
        RETURN NEW;
    END IF;
    RAISE EXCEPTION 'bpg_evento_propuesta es de solo anexar: no se permite % (R-EVT-03)', TG_OP;
END;
$$ LANGUAGE plpgsql;");
            migrationBuilder.Sql(@"
CREATE TRIGGER bpg_tr_evento_propuesta_inmutable
BEFORE UPDATE OR DELETE ON brigada_poda_gestion.bpg_evento_propuesta
FOR EACH ROW EXECUTE FUNCTION brigada_poda_gestion.bpg_ft_evento_propuesta_inmutable();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS bpg_tr_evento_propuesta_inmutable ON brigada_poda_gestion.bpg_evento_propuesta;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS brigada_poda_gestion.bpg_ft_evento_propuesta_inmutable();");

            migrationBuilder.DropTable(
                name: "bpg_decision_jefe",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_evento_propuesta",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_nivel",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_ola_poblacion",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_parametro",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_propuesta_afectacion",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_propuesta_categoria",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_propuesta_herramienta",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_propuesta_proyecto",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_regla",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_seguimiento",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_solicitud_aprobacion",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_tipo_evento",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_afectacion",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_categoria",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_herramienta",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_proyecto",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_estado_solicitud_aprobacion",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_propuesta",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_tipo_categoria",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_tipo_proyecto",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_camino",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_control",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_criticidad",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_frecuencia",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_grupo_duplicado",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_ola",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_proceso",
                schema: "brigada_poda_gestion");

            migrationBuilder.DropTable(
                name: "bpg_tipo_situacion",
                schema: "brigada_poda_gestion");
        }
    }
}
