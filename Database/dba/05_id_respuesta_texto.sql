-- =====================================================================================================================
-- Brigada de Poda · el ID de respuesta del formulario pasa a ser TEXTO (PostgreSQL)
-- Schema: brigada_poda_gestion     Migración de EF Core: 20261222165955_IdRespuestaTexto
--
-- Por qué: en Snowflake, MAN_BDP_RESPUESTA_FORMULARIO.RES_ID_RESPUESTA pasó de NUMBER a VARCHAR. El formulario sigue trayendo el ID
-- numérico de Forms como texto («13»), pero el histórico trae IDs con prefijo («EI-114», «NO-246»). La ficha de gestión guarda ese ID
-- como llave, así que su columna deja de ser numérica.
--
-- Qué hace este script (se ejecuta UNA vez, DESPUÉS de 04_aclarar_neutral.sql o del consolidado 03_04; no es re-ejecutable):
--   bpg_propuesta
--     ~ pre_id_respuesta_formulario   bigint  →  varchar(50)   Los valores existentes se conservan como texto («13»).
--   El índice único parcial ux_bpg_propuesta_respuesta_formulario (WHERE pre_id_respuesta_formulario IS NOT NULL) se reconstruye solo.
--
-- No borra ni renombra nada y no toca otros datos. No hace falta otorgar permisos.
-- Tiene que estar aplicado ANTES de desplegar la versión nueva de la aplicación: la versión nueva lee y escribe esa columna como texto.
--
-- Cómo se ejecuta: con el rol dueño del schema, conectado a la base de datos de la aplicación:
--     psql -v ON_ERROR_STOP=1 -d <base> -f 05_id_respuesta_texto.sql
-- Está en una sola transacción: si algo falla no queda nada a medias.
--
-- Reversa (solo si ninguna ficha tiene un ID no numérico como «EI-114»; si lo hay, falla y no cambia nada):
--     dotnet ef database update 20261217182854_AclararNeutral
--
-- Fuente: se genera con «dotnet ef migrations script 20261217182854_AclararNeutral 20261222165955_IdRespuestaTexto» (Data/Migraciones).
-- =====================================================================================================================
START TRANSACTION;

ALTER TABLE brigada_poda_gestion.bpg_propuesta ALTER COLUMN pre_id_respuesta_formulario TYPE character varying(50);

INSERT INTO brigada_poda_gestion.bpg_migracion (mig_id_migracion, mig_version_producto)
VALUES ('20261222165955_IdRespuestaTexto', '8.0.11');

COMMIT;
