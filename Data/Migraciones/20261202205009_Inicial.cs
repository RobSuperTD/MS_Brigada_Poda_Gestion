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
            migrationBuilder.CreateTable(
                name: "afectacion",
                columns: table => new
                {
                    afe_id_afectacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    afe_afectacion = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    afe_descripcion_afectacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    afe_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    afe_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    afe_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    afe_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    afe_estado = table.Column<bool>(type: "boolean", nullable: false),
                    afe_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_afectacion", x => x.afe_id_afectacion);
                });

            migrationBuilder.CreateTable(
                name: "area",
                columns: table => new
                {
                    are_id_area = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    are_area = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    are_descripcion_area = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    are_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    are_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    are_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    are_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    are_estado = table.Column<bool>(type: "boolean", nullable: false),
                    are_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_area", x => x.are_id_area);
                });

            migrationBuilder.CreateTable(
                name: "camino",
                columns: table => new
                {
                    cam_id_camino = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cam_camino = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cam_descripcion_camino = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    cam_tipo_camino = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    cam_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cam_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cam_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cam_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cam_estado = table.Column<bool>(type: "boolean", nullable: false),
                    cam_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_camino", x => x.cam_id_camino);
                });

            migrationBuilder.CreateTable(
                name: "categoria",
                columns: table => new
                {
                    cat_id_categoria = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cat_categoria = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cat_descripcion_categoria = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    cat_tipo_categoria = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    cat_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cat_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cat_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cat_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cat_estado = table.Column<bool>(type: "boolean", nullable: false),
                    cat_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_categoria", x => x.cat_id_categoria);
                });

            migrationBuilder.CreateTable(
                name: "control",
                columns: table => new
                {
                    con_id_control = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    con_control = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    con_descripcion_control = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    con_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    con_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    con_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    con_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    con_estado = table.Column<bool>(type: "boolean", nullable: false),
                    con_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_control", x => x.con_id_control);
                });

            migrationBuilder.CreateTable(
                name: "criticidad",
                columns: table => new
                {
                    cri_id_criticidad = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    cri_criticidad = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    cri_descripcion_criticidad = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    cri_valor_puntaje_minimo = table.Column<decimal>(type: "numeric(6,2)", nullable: false),
                    cri_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    cri_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    cri_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cri_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    cri_estado = table.Column<bool>(type: "boolean", nullable: false),
                    cri_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_criticidad", x => x.cri_id_criticidad);
                });

            migrationBuilder.CreateTable(
                name: "frecuencia",
                columns: table => new
                {
                    fre_id_frecuencia = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    fre_frecuencia = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    fre_descripcion_frecuencia = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    fre_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    fre_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    fre_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    fre_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    fre_estado = table.Column<bool>(type: "boolean", nullable: false),
                    fre_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_frecuencia", x => x.fre_id_frecuencia);
                });

            migrationBuilder.CreateTable(
                name: "grupo_duplicado",
                columns: table => new
                {
                    gru_id_grupo_duplicado = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    gru_grupo_duplicado = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    gru_descripcion_grupo_duplicado = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    gru_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    gru_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    gru_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    gru_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    gru_estado = table.Column<bool>(type: "boolean", nullable: false),
                    gru_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grupo_duplicado", x => x.gru_id_grupo_duplicado);
                });

            migrationBuilder.CreateTable(
                name: "herramienta",
                columns: table => new
                {
                    her_id_herramienta = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    her_herramienta = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    her_descripcion_herramienta = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    her_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    her_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    her_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    her_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    her_estado = table.Column<bool>(type: "boolean", nullable: false),
                    her_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_herramienta", x => x.her_id_herramienta);
                });

            migrationBuilder.CreateTable(
                name: "nivel",
                columns: table => new
                {
                    niv_id_nivel = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    niv_nivel = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    niv_descripcion_nivel = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    niv_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    niv_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    niv_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    niv_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    niv_estado = table.Column<bool>(type: "boolean", nullable: false),
                    niv_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_nivel", x => x.niv_id_nivel);
                });

            migrationBuilder.CreateTable(
                name: "ola",
                columns: table => new
                {
                    ola_id_ola = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ola_ola = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ola_descripcion = table.Column<string>(type: "text", nullable: true),
                    ola_fecha_inicio = table.Column<DateOnly>(type: "date", nullable: false),
                    ola_fecha_fin = table.Column<DateOnly>(type: "date", nullable: false),
                    ola_estado_ola = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ola_fecha_cierre = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ola_cerrada_por = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ola_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ola_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ola_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    ola_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    ola_estado = table.Column<bool>(type: "boolean", nullable: false),
                    ola_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ola", x => x.ola_id_ola);
                });

            migrationBuilder.CreateTable(
                name: "parametro",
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
                    table.PrimaryKey("PK_parametro", x => x.par_id_parametro);
                });

            migrationBuilder.CreateTable(
                name: "proceso",
                columns: table => new
                {
                    pro_id_proceso = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pro_proceso = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    pro_descripcion_proceso = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    pro_tipo_proceso = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pro_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pro_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pro_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pro_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pro_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pro_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_proceso", x => x.pro_id_proceso);
                });

            migrationBuilder.CreateTable(
                name: "regla",
                columns: table => new
                {
                    reg_id_regla = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    reg_tipo_regla = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    reg_valor_resultado = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    reg_palabra_clave = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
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
                    table.PrimaryKey("PK_regla", x => x.reg_id_regla);
                });

            migrationBuilder.CreateTable(
                name: "subarea",
                columns: table => new
                {
                    sub_id_subarea = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sub_subarea = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    sub_descripcion_subarea = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    sub_are_id_area = table.Column<long>(type: "bigint", nullable: true),
                    sub_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sub_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sub_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sub_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sub_estado = table.Column<bool>(type: "boolean", nullable: false),
                    sub_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_subarea", x => x.sub_id_subarea);
                });

            migrationBuilder.CreateTable(
                name: "tipo_situacion",
                columns: table => new
                {
                    sit_id_tipo_situacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sit_tipo_situacion = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    sit_descripcion_tipo_situacion = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    sit_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sit_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sit_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sit_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sit_estado = table.Column<bool>(type: "boolean", nullable: false),
                    sit_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tipo_situacion", x => x.sit_id_tipo_situacion);
                });

            migrationBuilder.CreateTable(
                name: "ola_poblacion",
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
                    table.PrimaryKey("PK_ola_poblacion", x => x.ola_id_ola_poblacion);
                    table.ForeignKey(
                        name: "FK_ola_poblacion_ola_ola_ola_id_ola",
                        column: x => x.ola_ola_id_ola,
                        principalTable: "ola",
                        principalColumn: "ola_id_ola",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "propuesta",
                columns: table => new
                {
                    pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    pre_id_documento_creador = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    pre_nombre_creador = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_actividad_proceso = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    pre_sit_id_tipo_situacion = table.Column<long>(type: "bigint", nullable: true),
                    pre_que_pasa = table.Column<string>(type: "text", nullable: false),
                    pre_fre_id_frecuencia = table.Column<long>(type: "bigint", nullable: true),
                    pre_cantidad_veces = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_valor_minutos_por_vez = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_cantidad_eventos_al_mes = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_cantidad_personas = table.Column<decimal>(type: "numeric(10,2)", nullable: true),
                    pre_valor_factor_mensual = table.Column<decimal>(type: "numeric(10,4)", nullable: true),
                    pre_valor_horas_mes_total = table.Column<decimal>(type: "numeric(14,2)", nullable: false),
                    pre_valor_horas_ano_total = table.Column<decimal>(type: "numeric(14,2)", nullable: false),
                    pre_con_id_control = table.Column<long>(type: "bigint", nullable: true),
                    pre_otras_areas_involucradas = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    pre_cam_id_camino_sugerido = table.Column<long>(type: "bigint", nullable: true),
                    pre_cam_id_camino_decidido = table.Column<long>(type: "bigint", nullable: true),
                    pre_pro_id_proceso = table.Column<long>(type: "bigint", nullable: true),
                    pre_tipo_proceso = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    pre_valor_puntaje_criticidad = table.Column<decimal>(type: "numeric(6,2)", nullable: true),
                    pre_cri_id_criticidad = table.Column<long>(type: "bigint", nullable: true),
                    pre_gru_id_grupo_duplicado = table.Column<long>(type: "bigint", nullable: true),
                    pre_idea_mejora = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                    pre_analisis_informacion = table.Column<string>(type: "text", nullable: true),
                    pre_responsable = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_accion_a_tomar = table.Column<string>(type: "text", nullable: true),
                    pre_estado_propuesta = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    pre_ola_id_ola = table.Column<long>(type: "bigint", nullable: true),
                    pre_requiere_aprobacion = table.Column<bool>(type: "boolean", nullable: false),
                    pre_clasificacion_automatica = table.Column<bool>(type: "boolean", nullable: false),
                    pre_datos_incompletos = table.Column<bool>(type: "boolean", nullable: false),
                    pre_fecha_creacion_formulario = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_origen = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    pre_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    pre_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    pre_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    pre_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    pre_estado = table.Column<bool>(type: "boolean", nullable: false),
                    pre_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_propuesta", x => x.pre_id_propuesta);
                    table.ForeignKey(
                        name: "FK_propuesta_camino_pre_cam_id_camino_decidido",
                        column: x => x.pre_cam_id_camino_decidido,
                        principalTable: "camino",
                        principalColumn: "cam_id_camino");
                    table.ForeignKey(
                        name: "FK_propuesta_camino_pre_cam_id_camino_sugerido",
                        column: x => x.pre_cam_id_camino_sugerido,
                        principalTable: "camino",
                        principalColumn: "cam_id_camino");
                    table.ForeignKey(
                        name: "FK_propuesta_control_pre_con_id_control",
                        column: x => x.pre_con_id_control,
                        principalTable: "control",
                        principalColumn: "con_id_control");
                    table.ForeignKey(
                        name: "FK_propuesta_criticidad_pre_cri_id_criticidad",
                        column: x => x.pre_cri_id_criticidad,
                        principalTable: "criticidad",
                        principalColumn: "cri_id_criticidad");
                    table.ForeignKey(
                        name: "FK_propuesta_frecuencia_pre_fre_id_frecuencia",
                        column: x => x.pre_fre_id_frecuencia,
                        principalTable: "frecuencia",
                        principalColumn: "fre_id_frecuencia");
                    table.ForeignKey(
                        name: "FK_propuesta_grupo_duplicado_pre_gru_id_grupo_duplicado",
                        column: x => x.pre_gru_id_grupo_duplicado,
                        principalTable: "grupo_duplicado",
                        principalColumn: "gru_id_grupo_duplicado");
                    table.ForeignKey(
                        name: "FK_propuesta_ola_pre_ola_id_ola",
                        column: x => x.pre_ola_id_ola,
                        principalTable: "ola",
                        principalColumn: "ola_id_ola");
                    table.ForeignKey(
                        name: "FK_propuesta_proceso_pre_pro_id_proceso",
                        column: x => x.pre_pro_id_proceso,
                        principalTable: "proceso",
                        principalColumn: "pro_id_proceso");
                    table.ForeignKey(
                        name: "FK_propuesta_tipo_situacion_pre_sit_id_tipo_situacion",
                        column: x => x.pre_sit_id_tipo_situacion,
                        principalTable: "tipo_situacion",
                        principalColumn: "sit_id_tipo_situacion");
                });

            migrationBuilder.CreateTable(
                name: "evento_propuesta",
                columns: table => new
                {
                    evt_id_evento = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    evt_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    evt_tipo_evento = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    evt_descripcion = table.Column<string>(type: "text", nullable: true),
                    evt_accion_a_tomar = table.Column<string>(type: "text", nullable: true),
                    evt_estado_resultante = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    evt_id_documento_actor = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    evt_visible_para_jefe = table.Column<bool>(type: "boolean", nullable: false),
                    evt_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    evt_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    evt_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    evt_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    evt_estado = table.Column<bool>(type: "boolean", nullable: false),
                    evt_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_evento_propuesta", x => x.evt_id_evento);
                    table.ForeignKey(
                        name: "FK_evento_propuesta_propuesta_evt_pre_id_propuesta",
                        column: x => x.evt_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "propuesta_afectacion",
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
                    table.PrimaryKey("PK_propuesta_afectacion", x => x.pre_id_propuesta_afectacion);
                    table.ForeignKey(
                        name: "FK_propuesta_afectacion_afectacion_pre_afe_id_afectacion",
                        column: x => x.pre_afe_id_afectacion,
                        principalTable: "afectacion",
                        principalColumn: "afe_id_afectacion",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_propuesta_afectacion_propuesta_pre_pre_id_propuesta",
                        column: x => x.pre_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "propuesta_categoria",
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
                    table.PrimaryKey("PK_propuesta_categoria", x => x.pre_id_propuesta_categoria);
                    table.ForeignKey(
                        name: "FK_propuesta_categoria_categoria_pre_cat_id_categoria",
                        column: x => x.pre_cat_id_categoria,
                        principalTable: "categoria",
                        principalColumn: "cat_id_categoria",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_propuesta_categoria_propuesta_pre_pre_id_propuesta",
                        column: x => x.pre_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "propuesta_herramienta",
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
                    table.PrimaryKey("PK_propuesta_herramienta", x => x.pre_id_propuesta_herramienta);
                    table.ForeignKey(
                        name: "FK_propuesta_herramienta_herramienta_pre_her_id_herramienta",
                        column: x => x.pre_her_id_herramienta,
                        principalTable: "herramienta",
                        principalColumn: "her_id_herramienta",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_propuesta_herramienta_propuesta_pre_pre_id_propuesta",
                        column: x => x.pre_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "solicitud_aprobacion",
                columns: table => new
                {
                    sol_id_solicitud_aprobacion = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    sol_pre_id_propuesta = table.Column<long>(type: "bigint", nullable: false),
                    sol_id_documento_solicitante = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sol_id_documento_destinatario = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    sol_comentario = table.Column<string>(type: "text", nullable: true),
                    sol_fecha_solicitud = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sol_estado_solicitud = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    sol_usuario_creacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    sol_fecha_creacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    sol_usuario_modificacion = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    sol_fecha_modificacion = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    sol_estado = table.Column<bool>(type: "boolean", nullable: false),
                    sol_fecha_insercion = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_solicitud_aprobacion", x => x.sol_id_solicitud_aprobacion);
                    table.ForeignKey(
                        name: "FK_solicitud_aprobacion_propuesta_sol_pre_id_propuesta",
                        column: x => x.sol_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "decision_jefe",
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
                    table.PrimaryKey("PK_decision_jefe", x => x.dec_id_decision_jefe);
                    table.ForeignKey(
                        name: "FK_decision_jefe_propuesta_dec_pre_id_propuesta",
                        column: x => x.dec_pre_id_propuesta,
                        principalTable: "propuesta",
                        principalColumn: "pre_id_propuesta",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_decision_jefe_solicitud_aprobacion_dec_sol_id_solicitud_apr~",
                        column: x => x.dec_sol_id_solicitud_aprobacion,
                        principalTable: "solicitud_aprobacion",
                        principalColumn: "sol_id_solicitud_aprobacion");
                });

            migrationBuilder.CreateIndex(
                name: "ix_afectacion_nombre",
                table: "afectacion",
                column: "afe_afectacion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_area_nombre",
                table: "area",
                column: "are_area",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_camino_nombre",
                table: "camino",
                columns: new[] { "cam_tipo_camino", "cam_camino" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_categoria_nombre",
                table: "categoria",
                column: "cat_categoria",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_control_nombre",
                table: "control",
                column: "con_control",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_criticidad_nombre",
                table: "criticidad",
                column: "cri_criticidad",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_decision_jefe_dec_sol_id_solicitud_aprobacion",
                table: "decision_jefe",
                column: "dec_sol_id_solicitud_aprobacion");

            migrationBuilder.CreateIndex(
                name: "ix_decision_jefe_propuesta",
                table: "decision_jefe",
                column: "dec_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_evento_propuesta_propuesta",
                table: "evento_propuesta",
                column: "evt_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_frecuencia_nombre",
                table: "frecuencia",
                column: "fre_frecuencia",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_grupo_duplicado_nombre",
                table: "grupo_duplicado",
                column: "gru_grupo_duplicado",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_herramienta_nombre",
                table: "herramienta",
                column: "her_herramienta",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_nivel_nombre",
                table: "nivel",
                column: "niv_nivel",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ola_estado",
                table: "ola",
                column: "ola_estado_ola");

            migrationBuilder.CreateIndex(
                name: "ix_ola_poblacion_ola",
                table: "ola_poblacion",
                column: "ola_ola_id_ola");

            migrationBuilder.CreateIndex(
                name: "ix_parametro_nombre",
                table: "parametro",
                column: "par_parametro",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_proceso_nombre",
                table: "proceso",
                column: "pro_proceso",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_documento_creador",
                table: "propuesta",
                column: "pre_id_documento_creador");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_estado_propuesta",
                table: "propuesta",
                column: "pre_estado_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_horas",
                table: "propuesta",
                column: "pre_valor_horas_mes_total");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_ola",
                table: "propuesta",
                column: "pre_ola_id_ola");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_cam_id_camino_decidido",
                table: "propuesta",
                column: "pre_cam_id_camino_decidido");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_cam_id_camino_sugerido",
                table: "propuesta",
                column: "pre_cam_id_camino_sugerido");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_con_id_control",
                table: "propuesta",
                column: "pre_con_id_control");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_cri_id_criticidad",
                table: "propuesta",
                column: "pre_cri_id_criticidad");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_fre_id_frecuencia",
                table: "propuesta",
                column: "pre_fre_id_frecuencia");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_gru_id_grupo_duplicado",
                table: "propuesta",
                column: "pre_gru_id_grupo_duplicado");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_pro_id_proceso",
                table: "propuesta",
                column: "pre_pro_id_proceso");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_pre_sit_id_tipo_situacion",
                table: "propuesta",
                column: "pre_sit_id_tipo_situacion");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_requiere_aprobacion",
                table: "propuesta",
                column: "pre_requiere_aprobacion");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_afectacion_pre_afe_id_afectacion",
                table: "propuesta_afectacion",
                column: "pre_afe_id_afectacion");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_afectacion_propuesta",
                table: "propuesta_afectacion",
                column: "pre_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_categoria_pre_cat_id_categoria",
                table: "propuesta_categoria",
                column: "pre_cat_id_categoria");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_categoria_propuesta",
                table: "propuesta_categoria",
                column: "pre_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "IX_propuesta_herramienta_pre_her_id_herramienta",
                table: "propuesta_herramienta",
                column: "pre_her_id_herramienta");

            migrationBuilder.CreateIndex(
                name: "ix_propuesta_herramienta_propuesta",
                table: "propuesta_herramienta",
                column: "pre_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_regla_tipo",
                table: "regla",
                column: "reg_tipo_regla");

            migrationBuilder.CreateIndex(
                name: "ix_solicitud_aprobacion_propuesta",
                table: "solicitud_aprobacion",
                column: "sol_pre_id_propuesta");

            migrationBuilder.CreateIndex(
                name: "ix_subarea_nombre",
                table: "subarea",
                column: "sub_subarea",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tipo_situacion_nombre",
                table: "tipo_situacion",
                column: "sit_tipo_situacion",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "area");

            migrationBuilder.DropTable(
                name: "decision_jefe");

            migrationBuilder.DropTable(
                name: "evento_propuesta");

            migrationBuilder.DropTable(
                name: "nivel");

            migrationBuilder.DropTable(
                name: "ola_poblacion");

            migrationBuilder.DropTable(
                name: "parametro");

            migrationBuilder.DropTable(
                name: "propuesta_afectacion");

            migrationBuilder.DropTable(
                name: "propuesta_categoria");

            migrationBuilder.DropTable(
                name: "propuesta_herramienta");

            migrationBuilder.DropTable(
                name: "regla");

            migrationBuilder.DropTable(
                name: "subarea");

            migrationBuilder.DropTable(
                name: "solicitud_aprobacion");

            migrationBuilder.DropTable(
                name: "afectacion");

            migrationBuilder.DropTable(
                name: "categoria");

            migrationBuilder.DropTable(
                name: "herramienta");

            migrationBuilder.DropTable(
                name: "propuesta");

            migrationBuilder.DropTable(
                name: "camino");

            migrationBuilder.DropTable(
                name: "control");

            migrationBuilder.DropTable(
                name: "criticidad");

            migrationBuilder.DropTable(
                name: "frecuencia");

            migrationBuilder.DropTable(
                name: "grupo_duplicado");

            migrationBuilder.DropTable(
                name: "ola");

            migrationBuilder.DropTable(
                name: "proceso");

            migrationBuilder.DropTable(
                name: "tipo_situacion");
        }
    }
}
