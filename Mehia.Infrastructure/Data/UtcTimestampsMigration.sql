-- Corrección única para una base de datos DB_Mehia ya creada.
-- El código (ConfigureConventions en DB_MehiaDbContext) guarda siempre UTC "wall-clock"
-- (DateTimeKind.Unspecified) en columnas "timestamp without time zone" y lee como UTC.
-- Este script deja los defaults de la BD y los datos semilla antiguos en esa misma convención.
-- Revisar antes de ejecutar en producción.

BEGIN;

-- 1) Defaults: CURRENT_TIMESTAMP usa la zona horaria de sesión (America/La_Paz, UTC-4).
--    AT TIME ZONE 'UTC' devuelve el instante UTC como timestamp without time zone.
ALTER TABLE public.cierresfiscales ALTER COLUMN fechageneracioncierre SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.clientes         ALTER COLUMN fecharegistro          SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.compramaterial   ALTER COLUMN fechacompra            SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.cotizaciones     ALTER COLUMN fechacotizacion        SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.facturas         ALTER COLUMN fechaemision           SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.pagos            ALTER COLUMN fechapago              SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.pedidos          ALTER COLUMN fechacreacion          SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.pedidoavances    ALTER COLUMN fecharegistro          SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
ALTER TABLE public.usuarios         ALTER COLUMN fechacreacion          SET DEFAULT (CURRENT_TIMESTAMP AT TIME ZONE 'UTC');

-- 2) Datos semilla: desplazar +4 horas únicamente las columnas que conservan
--    la marca exacta escrita por el script de semilla con CURRENT_TIMESTAMP local.
--    Ajustar seed_timestamp si la marca en tu BD es distinta.
DO $$
DECLARE
    seed_timestamp timestamp := TIMESTAMP '2026-12-27 13:56:58';
    rec record;
BEGIN
    FOR rec IN
        SELECT table_name, column_name
        FROM information_schema.columns
        WHERE table_schema = 'public'
          AND data_type = 'timestamp without time zone'
    LOOP
        EXECUTE format(
            'UPDATE public.%I SET %I = %I + INTERVAL ''4 hours'' WHERE %I = $1',
            rec.table_name, rec.column_name, rec.column_name, rec.column_name
        ) USING seed_timestamp;
    END LOOP;
END $$;

COMMIT;
