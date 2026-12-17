-- =====================================================================================================================
-- Brigada de Poda · tanda 4 · cambios de la base de gestión (PostgreSQL)
-- Schema: brigada_poda_gestion     Migración de EF Core: 20261217020953_TandaCuatro
--
-- Qué hace este script (se ejecuta UNA vez, DESPUÉS de 01_brigada_poda_gestion.sql; no es re-ejecutable):
--   bpg_propuesta
--     + pre_justificacion_lider            text                  Justificación obligatoria de la decisión del líder.
--     + pre_cantidad_persona_estimacion    integer               Estimación de coste laboral del líder: personas afectadas.
--     + pre_valor_hora_mes_estimacion      numeric(10,2)         Estimación de coste laboral del líder: horas/mes POR PERSONA.
--     + pre_fecha_estimacion               timestamptz           Cuándo se registró la estimación.
--     + pre_rechazo_pendiente              boolean NOT NULL DEFAULT false
--                                                                El líder de un proyecto devolvió la propuesta a la brigada.
--     ~ ck_bpg_propuesta_estado_propuesta  admite además 'en_seguimiento'.
--   bpg_seguimiento
--     + seg_incluye_lider                  boolean NOT NULL DEFAULT false   El seguimiento involucra al líder de la propuesta.
--     + seg_origen                         varchar(20) NOT NULL DEFAULT 'manual'   'manual' o 'automatico'.
--     ~ seg_id_documento_responsable       pasa a admitir NULL: el responsable es el de la propuesta (y puede no tener).
--     + ck_bpg_seguimiento_tipo_origen     seg_origen IN ('manual','automatico').
--
-- No toca datos: las filas existentes conservan sus valores (las nuevas columnas toman su DEFAULT) y no se borra ni se renombra nada.
-- No hace falta otorgar permisos: rol_mantenimiento ya tiene SELECT, INSERT y UPDATE sobre todo el schema (nada se borra).
-- Los tipos de evento nuevos (asignacion_rechazada, pasada_a_seguimiento) los inserta la aplicación al usarlos o con --seed.
--
-- Cómo se ejecuta: con el rol dueño del schema (el del DBA), conectado a la base de datos de la aplicación:
--     psql -v ON_ERROR_STOP=1 -d <base> -f 03_tanda_cuatro.sql
-- Está en una sola transacción: si algo falla no queda nada a medias.
--
-- Reversa (solo en desarrollo; descarta lo registrado en las columnas nuevas):
--     dotnet ef database update 20261215033145_Inicial
--
-- Fuente: se genera con «dotnet ef migrations script 20261215033145_Inicial 20261217020953_TandaCuatro» (Data/Migraciones).
-- =====================================================================================================================

START TRANSACTION;

ALTER TABLE brigada_poda_gestion.bpg_propuesta DROP CONSTRAINT ck_bpg_propuesta_estado_propuesta;

ALTER TABLE brigada_poda_gestion.bpg_seguimiento ALTER COLUMN seg_id_documento_responsable DROP NOT NULL;

ALTER TABLE brigada_poda_gestion.bpg_seguimiento ADD seg_incluye_lider boolean NOT NULL DEFAULT FALSE;

ALTER TABLE brigada_poda_gestion.bpg_seguimiento ADD seg_origen character varying(20) NOT NULL DEFAULT 'manual';

ALTER TABLE brigada_poda_gestion.bpg_propuesta ADD pre_cantidad_persona_estimacion integer;

ALTER TABLE brigada_poda_gestion.bpg_propuesta ADD pre_fecha_estimacion timestamp with time zone;

ALTER TABLE brigada_poda_gestion.bpg_propuesta ADD pre_justificacion_lider text;

ALTER TABLE brigada_poda_gestion.bpg_propuesta ADD pre_rechazo_pendiente boolean NOT NULL DEFAULT FALSE;

ALTER TABLE brigada_poda_gestion.bpg_propuesta ADD pre_valor_hora_mes_estimacion numeric(10,2);

ALTER TABLE brigada_poda_gestion.bpg_seguimiento ADD CONSTRAINT ck_bpg_seguimiento_tipo_origen CHECK (seg_origen IN ('manual','automatico'));

ALTER TABLE brigada_poda_gestion.bpg_propuesta ADD CONSTRAINT ck_bpg_propuesta_estado_propuesta CHECK (pre_estado_propuesta IN ('nueva','revisada','en_progreso','ejecutada','en_revision','en_proceso','en_seguimiento','cerrada'));

INSERT INTO brigada_poda_gestion.bpg_migracion (mig_id_migracion, mig_version_producto)
VALUES ('20261217020953_TandaCuatro', '8.0.11');

COMMIT;
