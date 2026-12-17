-- =====================================================================================================================
-- Brigada de Poda · tanda 4 · E9 · «Aclarar procedimiento» pasa a ser una decisión neutral (PostgreSQL)
-- Schema: brigada_poda_gestion     Migración de EF Core: 20261217182854_AclararNeutral
--
-- Qué hace este script (se ejecuta UNA vez, DESPUÉS de 03_tanda_cuatro.sql; no es re-ejecutable):
--   NO cambia el esquema. Solo corrige datos de bpg_propuesta:
--     - Las propuestas que esperaban la confirmación de otro miembro de la brigada (pre_confirmacion_pendiente = TRUE, en_proceso y
--       sin decisión final) vuelven a 'en_revision'. Conservan la decisión de la brigada («aclarar procedimiento»), que ahora es
--       neutral y se puede cambiar mientras no haya decisión final.
--     - pre_confirmacion_pendiente queda en FALSE en todas las filas.
--   Las columnas pre_confirmacion_pendiente, pre_id_documento_confirmador y pre_fecha_confirmacion ya no las usa la aplicación;
--   se conservan por el historial y pueden eliminarse en una migración posterior.
--
-- Nota: el estado se recalcula con las decisiones del líder y de la brigada en cuanto alguien cambie una decisión; si el autor y el
-- líder habían coincidido, la decisión final aparece entonces.
--
-- Cómo se ejecuta: con el rol dueño del schema, conectado a la base de datos de la aplicación:
--     psql -v ON_ERROR_STOP=1 -d <base> -f 04_aclarar_neutral.sql
-- Está en una sola transacción: si algo falla no queda nada a medias.
--
-- Reversa: no restaura los datos (no se sabe qué propuestas esperaban la confirmación):
--     dotnet ef database update 20261217020953_TandaCuatro
-- =====================================================================================================================
BEGIN;

UPDATE brigada_poda_gestion.bpg_propuesta
   SET pre_estado_propuesta = 'en_revision'
 WHERE pre_confirmacion_pendiente = TRUE
   AND pre_estado_propuesta = 'en_proceso'
   AND pre_cam_id_camino_final IS NULL;

UPDATE brigada_poda_gestion.bpg_propuesta
   SET pre_confirmacion_pendiente = FALSE
 WHERE pre_confirmacion_pendiente = TRUE;

INSERT INTO brigada_poda_gestion.bpg_migracion (mig_id_migracion, mig_version_producto)
VALUES ('20261217182854_AclararNeutral', '8.0.11');

COMMIT;
