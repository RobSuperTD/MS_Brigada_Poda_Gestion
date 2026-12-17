-- =====================================================================================================================
-- Brigada de Poda · tanda 4 (E1 a E9) · cambios de la base de gestión en UN SOLO archivo (PostgreSQL)
-- Schema: brigada_poda_gestion
-- Migraciones de EF Core que reemplaza: 20261217020953_TandaCuatro y 20261217182854_AclararNeutral
-- (equivale a ejecutar 03_tanda_cuatro.sql y luego 04_aclarar_neutral.sql)
--
-- Requisito: 01_brigada_poda_gestion.sql ya aplicado (migración 20261215033145_Inicial).
-- NO es re-ejecutable: los ADD COLUMN fallan si las columnas ya existen. No usarlo en una base que ya tenga la tanda 4.
--
-- Cambios de esquema (bpg_propuesta)
--   + pre_justificacion_lider            text                  Justificación obligatoria de la decisión del líder.
--   + pre_cantidad_persona_estimacion    integer               Estimación de coste laboral del líder: personas afectadas.
--   + pre_valor_hora_mes_estimacion      numeric(10,2)         Estimación de coste laboral del líder: horas/mes POR PERSONA.
--   + pre_fecha_estimacion               timestamptz           Cuándo se registró la estimación.
--   + pre_rechazo_pendiente              boolean NOT NULL DEFAULT false   Marca «Asignación rechazada» (líder de un proyecto).
--   ~ ck_bpg_propuesta_estado_propuesta  se recrea admitiendo además 'en_seguimiento'.
-- Cambios de esquema (bpg_seguimiento)
--   + seg_incluye_lider                  boolean NOT NULL DEFAULT false   El seguimiento involucra al líder de la propuesta.
--   + seg_origen                         varchar(20) NOT NULL DEFAULT 'manual'   'manual' o 'automatico'.
--   ~ seg_id_documento_responsable       pasa a admitir NULL (el responsable es el de la propuesta, que puede no tener).
--   + ck_bpg_seguimiento_tipo_origen     seg_origen IN ('manual','automatico').
-- Cambios de datos (bpg_propuesta)
--   ~ Las propuestas que esperaban la confirmación de «aclarar procedimiento» (en_proceso, sin decisión final, con
--     pre_confirmacion_pendiente = true) vuelven a 'en_revision' y la marca queda en false. «Aclarar procedimiento» ya no exige
--     confirmación. Las columnas pre_confirmacion_pendiente, pre_id_documento_confirmador y pre_fecha_confirmacion quedan sin uso
--     (se conservan por el historial).
--
-- No borra ni renombra nada. Permisos: rol_mantenimiento ya tiene SELECT, INSERT y UPDATE sobre todo el schema; no hacen falta nuevos.
-- Se ejecuta con el rol dueño del schema, conectado a la base de la aplicación, ANTES de desplegar la versión nueva:
--     psql -v ON_ERROR_STOP=1 -d <base> -f 03_04_tanda_cuatro_consolidado.sql
-- Una sola transacción: si algo falla no queda nada a medias.
--
-- Reversa (solo desarrollo): dotnet ef database update 20261215033145_Inicial
-- (descarta lo registrado en las columnas nuevas; no restaura qué propuestas esperaban confirmación).
-- =====================================================================================================================

START TRANSACTION;

-- ---- Esquema: bpg_propuesta y bpg_seguimiento ----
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

-- ---- Datos: «aclarar procedimiento» deja de exigir confirmación ----
UPDATE brigada_poda_gestion.bpg_propuesta
   SET pre_estado_propuesta = 'en_revision'
 WHERE pre_confirmacion_pendiente = TRUE
   AND pre_estado_propuesta = 'en_proceso'
   AND pre_cam_id_camino_final IS NULL;

UPDATE brigada_poda_gestion.bpg_propuesta
   SET pre_confirmacion_pendiente = FALSE
 WHERE pre_confirmacion_pendiente = TRUE;

-- ---- Historial de migraciones de EF Core ----
INSERT INTO brigada_poda_gestion.bpg_migracion (mig_id_migracion, mig_version_producto)
VALUES ('20261217020953_TandaCuatro', '8.0.11'),
       ('20261217182854_AclararNeutral', '8.0.11');

COMMIT;
