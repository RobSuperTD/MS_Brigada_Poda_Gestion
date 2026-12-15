-- =====================================================================================================================
-- Verificación de la nomenclatura del Gobierno de Datos en el schema brigada_poda_gestion (solo lectura).
-- Debe devolver CERO filas. Cada fila es un objeto que incumple una regla.
--     psql -d <base> -f 02_verificar_nomenclatura.sql
-- Reglas comprobadas: minúscula y snake_case sin símbolos ni comillas (≤ 63 caracteres); tablas con el prefijo del
-- schema (bpg_); palabras prohibidas (numero, clave, codigo); campo que describe un ID sin el prefijo NOMBRE_;
-- campos con el prefijo de 3 letras de su tabla y los 5 campos de auditoría + fecha_insercion; ninguna tabla comparte prefijo
-- con otra; ningún campo repite su prefijo (xxx_xxx_…); ninguna llave foránea borra en cascada (ON DELETE CASCADE).
-- =====================================================================================================================
WITH objeto AS (
    SELECT 'tabla' AS tipo, table_name::text AS nombre FROM information_schema.tables WHERE table_schema = 'brigada_poda_gestion'
    UNION ALL SELECT 'campo', column_name FROM information_schema.columns WHERE table_schema = 'brigada_poda_gestion'
    UNION ALL SELECT 'restriccion', conname FROM pg_constraint WHERE connamespace = 'brigada_poda_gestion'::regnamespace
    UNION ALL SELECT 'indice', indexname FROM pg_indexes WHERE schemaname = 'brigada_poda_gestion'
    UNION ALL SELECT 'funcion', proname FROM pg_proc WHERE pronamespace = 'brigada_poda_gestion'::regnamespace
    UNION ALL SELECT 'trigger', tgname FROM pg_trigger WHERE NOT tgisinternal
        AND tgrelid IN (SELECT oid FROM pg_class WHERE relnamespace = 'brigada_poda_gestion'::regnamespace)
)
SELECT tipo, nombre, 'no es minúscula snake_case o pasa de 63 caracteres' AS regla
FROM objeto WHERE nombre !~ '^[a-z0-9_]+$' OR length(nombre) > 63
UNION ALL
SELECT tipo, nombre, 'palabra prohibida (numero, clave, codigo)'
FROM objeto WHERE string_to_array(nombre, '_') && ARRAY['numero', 'clave', 'codigo']
UNION ALL
SELECT 'campo', nombre, 'descriptor de un ID: no lleva NOMBRE_ (usar el nombre del objeto)'
FROM objeto WHERE tipo = 'campo' AND 'nombre' = ANY ((string_to_array(nombre, '_'))[2:])
UNION ALL
SELECT 'tabla', nombre, 'la tabla no lleva el prefijo del schema (bpg_)'
FROM objeto WHERE tipo = 'tabla' AND nombre !~ '^bpg_'
UNION ALL
SELECT 'tabla', t.table_name::text, 'falta el campo de auditoría ' || a.sufijo
FROM information_schema.tables t
CROSS JOIN (VALUES ('usuario_creacion'), ('fecha_creacion'), ('usuario_modificacion'), ('fecha_modificacion'), ('estado'), ('fecha_insercion')) AS a(sufijo)
WHERE t.table_schema = 'brigada_poda_gestion' AND t.table_name <> 'bpg_migracion'
  AND NOT EXISTS (SELECT 1 FROM information_schema.columns c
                  WHERE c.table_schema = t.table_schema AND c.table_name = t.table_name AND c.column_name ~ ('^[a-z]{3}_' || a.sufijo || '$'))
UNION ALL
SELECT 'tabla', string_agg(table_name, ', ' ORDER BY table_name), 'las tablas comparten el prefijo de campos ' || left(column_name, 3)
FROM information_schema.columns
WHERE table_schema = 'brigada_poda_gestion' AND table_name <> 'bpg_migracion' AND column_name ~ '^[a-z]{3}_estado$'
GROUP BY left(column_name, 3) HAVING count(*) > 1
UNION ALL
SELECT 'campo', nombre, 'el prefijo del campo está repetido (xxx_xxx_)'
FROM objeto WHERE tipo = 'campo' AND nombre ~ '^([a-z]{3})_\1_'
UNION ALL
SELECT 'restriccion', conname, 'llave foránea con ON DELETE CASCADE (no hay borrado en cascada)'
FROM pg_constraint WHERE contype = 'f' AND confdeltype = 'c' AND connamespace = 'brigada_poda_gestion'::regnamespace
ORDER BY 1, 2;
