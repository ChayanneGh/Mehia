-- =============================================================================
-- Lógica de negocio del taller en PostgreSQL (DB_Mehia)
-- Ejecutar DESPUÉS de 00_inspect_domain_values.sql y de UtcTimestampsMigration.sql
--
-- Fuente de verdad:
--   * Inventario: stockactual, valortotal y costopromedio se mantienen por triggers
--     sobre detallecompra y pedidomateriales (promedio ponderado exacto y sin stock negativo).
--   * Compras: totalcompra = SUM(detallecompra.subtotal).
--   * Facturas/Pagos: estadopago se deriva de SUM(pagos vigentes) y se bloquea sobrepago.
--   * Cierres fiscales: totales calculados por fn_calcular_cierre_fiscal(); inmutables,
--     solo se anulan con motivo; periodos activos no se solapan.
--   * Borrado: usuarios/proveedores -> soft delete (activo=false);
--     facturas/pagos/cierresfiscales -> anulación, nunca DELETE.
--
-- Los errores de regla de negocio usan el formato 'MEHIA_<CODIGO>|<mensaje>' para que
-- la API los traduzca a 400/409 con un mensaje claro.
-- =============================================================================

BEGIN;

-- -----------------------------------------------------------------------------
-- 1) Columnas nuevas (idempotente)
-- -----------------------------------------------------------------------------
ALTER TABLE public.materiales     ADD COLUMN IF NOT EXISTS valortotal numeric(18,2) NOT NULL DEFAULT 0;
ALTER TABLE public.facturas       ADD COLUMN IF NOT EXISTS anulado boolean NOT NULL DEFAULT false;
ALTER TABLE public.facturas       ADD COLUMN IF NOT EXISTS fechaanulacion timestamp without time zone;
ALTER TABLE public.facturas       ADD COLUMN IF NOT EXISTS motivoanulacion varchar(500);
ALTER TABLE public.pagos          ADD COLUMN IF NOT EXISTS anulado boolean NOT NULL DEFAULT false;
ALTER TABLE public.pagos          ADD COLUMN IF NOT EXISTS fechaanulacion timestamp without time zone;
ALTER TABLE public.pagos          ADD COLUMN IF NOT EXISTS motivoanulacion varchar(500);
ALTER TABLE public.cierresfiscales ADD COLUMN IF NOT EXISTS anulado boolean NOT NULL DEFAULT false;
ALTER TABLE public.cierresfiscales ADD COLUMN IF NOT EXISTS fechaanulacion timestamp without time zone;
ALTER TABLE public.cierresfiscales ADD COLUMN IF NOT EXISTS motivoanulacion varchar(500);
ALTER TABLE public.cierresfiscales ADD COLUMN IF NOT EXISTS esajuste boolean NOT NULL DEFAULT false;
ALTER TABLE public.cierresfiscales ADD COLUMN IF NOT EXISTS id_cierre_relacionado integer;

DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'cierresfiscales_id_cierre_relacionado_fkey'
          AND conrelid = 'public.cierresfiscales'::regclass
    ) THEN
        ALTER TABLE public.cierresfiscales
            ADD CONSTRAINT cierresfiscales_id_cierre_relacionado_fkey
            FOREIGN KEY (id_cierre_relacionado) REFERENCES public.cierresfiscales(id_cierre);
    END IF;
END $$;

-- Saldo inicial consistente para los materiales ya cargados.
UPDATE public.materiales
   SET valortotal = ROUND(stockactual * costopromedio, 2)
 WHERE valortotal = 0 AND stockactual <> 0;

-- Compatibilidad: facturas históricas con estado 'Anulada'.
UPDATE public.facturas
   SET anulado = true,
       fechaanulacion = COALESCE(fechaanulacion, CURRENT_TIMESTAMP AT TIME ZONE 'UTC'),
       motivoanulacion = COALESCE(motivoanulacion, 'Anulación histórica migrada')
 WHERE estadopago = 'Anulada' AND NOT anulado;

-- -----------------------------------------------------------------------------
-- 2) Constraints de dominio (enums y reglas invariantes)
--    Si hay valores del seed fuera de estas listas, el script aborta con el
--    detalle para que se ajusten los enums en Mehia.Shared.Enums antes de seguir.
-- -----------------------------------------------------------------------------
DO $$
DECLARE
    v_checks text[] := ARRAY[
        'ALTER TABLE public.materiales ADD CONSTRAINT chk_materiales_tipo CHECK (tipo IN (''Madera'',''Herraje'',''Tornilleria'',''Adhesivo'',''Acabado'',''Consumible'',''Otro''))',
        'ALTER TABLE public.materiales ADD CONSTRAINT chk_materiales_stock_no_negativo CHECK (stockactual >= 0)',
        'ALTER TABLE public.materiales ADD CONSTRAINT chk_materiales_valortotal_no_negativo CHECK (valortotal >= 0)',
        'ALTER TABLE public.materiales ADD CONSTRAINT chk_materiales_costo CHECK (costopromedio >= 0)',
        'ALTER TABLE public.cotizaciones ADD CONSTRAINT chk_cotizaciones_origen CHECK (origen IN (''Presencial'',''Telefono'',''WhatsApp'',''Web'',''Referido''))',
        'ALTER TABLE public.cotizaciones ADD CONSTRAINT chk_cotizaciones_estado CHECK (estado IN (''Pendiente'',''Aprobada'',''Rechazada'',''Vencida'',''Anulada''))',
        'ALTER TABLE public.cotizaciones ADD CONSTRAINT chk_cotizaciones_porcentajes CHECK (porcentajedesperdicioaplicado BETWEEN 0 AND 100 AND porcentajemargenaplicado BETWEEN 0 AND 100)',
        'ALTER TABLE public.pedidos ADD CONSTRAINT chk_pedidos_estado CHECK (estado IN (''Cotizado'',''Aprobado'',''EnProduccion'',''Entregado'',''Facturado'',''Anulado''))',
        'ALTER TABLE public.pedidos ADD CONSTRAINT chk_pedidos_tipopedido CHECK (tipopedido IN (''Fabricacion'',''Instalacion'',''Reparacion'',''Restauracion'',''Ajuste''))',
        'ALTER TABLE public.pedidos ADD CONSTRAINT chk_pedidos_porcentajes CHECK (porcentajedesperdicioaplicado BETWEEN 0 AND 100 AND porcentajemargenaplicado BETWEEN 0 AND 100)',
        'ALTER TABLE public.pedidoavances ADD CONSTRAINT chk_pedidoavances_progreso CHECK (porcentajeprogreso BETWEEN 0 AND 100)',
        'ALTER TABLE public.detallecompra ADD CONSTRAINT chk_detallecompra_cantidad CHECK (cantidad > 0)',
        'ALTER TABLE public.detallecompra ADD CONSTRAINT chk_detallecompra_costo CHECK (costounitario > 0)',
        'ALTER TABLE public.facturas ADD CONSTRAINT chk_facturas_tipocomprobante CHECK (tipocomprobante IN (''Factura'',''Recibo'',''NotaCredito''))',
        'ALTER TABLE public.facturas ADD CONSTRAINT chk_facturas_estadopago CHECK (estadopago IN (''Pendiente'',''Parcial'',''Pagada'',''Anulada''))',
        'ALTER TABLE public.facturas ADD CONSTRAINT chk_facturas_montos CHECK (subtotal >= 0 AND impuestos >= 0)',
        'ALTER TABLE public.facturas ADD CONSTRAINT chk_facturas_anulacion CHECK ((NOT anulado AND fechaanulacion IS NULL AND motivoanulacion IS NULL) OR (anulado AND fechaanulacion IS NOT NULL AND length(btrim(coalesce(motivoanulacion, ''''))) > 0))',
        'ALTER TABLE public.pagos ADD CONSTRAINT chk_pagos_metodopago CHECK (metodopago IN (''Efectivo'',''Transferencia'',''Tarjeta'',''Cheque''))',
        'ALTER TABLE public.pagos ADD CONSTRAINT chk_pagos_monto CHECK (monto > 0)',
        'ALTER TABLE public.pagos ADD CONSTRAINT chk_pagos_anulacion CHECK ((NOT anulado AND fechaanulacion IS NULL AND motivoanulacion IS NULL) OR (anulado AND fechaanulacion IS NOT NULL AND length(btrim(coalesce(motivoanulacion, ''''))) > 0))',
        'ALTER TABLE public.cierresfiscales ADD CONSTRAINT chk_cierres_periodo CHECK (fechafinperiodo > fechainicioperiodo)',
        'ALTER TABLE public.cierresfiscales ADD CONSTRAINT chk_cierres_anulacion CHECK ((NOT anulado AND fechaanulacion IS NULL AND motivoanulacion IS NULL) OR (anulado AND fechaanulacion IS NOT NULL AND length(btrim(coalesce(motivoanulacion, ''''))) > 0))'
    ];
    v_stmt text;
    v_name text;
BEGIN
    FOREACH v_stmt IN ARRAY v_checks LOOP
        v_name := substring(v_stmt from 'CONSTRAINT ([a-z0-9_]+)');
        IF NOT EXISTS (
            SELECT 1 FROM pg_constraint
            WHERE conname = v_name
              AND conrelid = substring(v_stmt from 'ALTER TABLE (public\.[a-z_]+)')::regclass
        ) THEN
            BEGIN
                EXECUTE v_stmt;
            EXCEPTION WHEN check_violation THEN
                RAISE EXCEPTION 'Falló %: hay datos existentes fuera del dominio permitido. Revisá 00_inspect_domain_values.sql y ampliá los enums antes de migrar.', v_name;
            END;
        END IF;
    END LOOP;
END $$;

-- Un solo cierre fiscal vigente por periodo (solapamiento prohibido).
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint
        WHERE conname = 'cierresfiscales_periodo_sin_solape'
          AND conrelid = 'public.cierresfiscales'::regclass
    ) THEN
        ALTER TABLE public.cierresfiscales
            ADD CONSTRAINT cierresfiscales_periodo_sin_solape
            EXCLUDE USING gist (tsrange(fechainicioperiodo, fechafinperiodo, '[]') WITH &&)
            WHERE (NOT anulado);
    END IF;
END $$;

-- -----------------------------------------------------------------------------
-- 3) Funciones auxiliares
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.fn_ajustar_stock_material(
    p_id_material integer,
    p_delta_cantidad numeric,
    p_delta_valor numeric
) RETURNS void LANGUAGE plpgsql AS $$
DECLARE
    v_stock numeric(18,4);
    v_valor numeric(18,2);
    v_costo numeric(18,2);
BEGIN
    SELECT stockactual, valortotal, costopromedio
      INTO v_stock, v_valor, v_costo
      FROM public.materiales
     WHERE id_material = p_id_material
       FOR UPDATE;

    IF NOT FOUND THEN
        RAISE EXCEPTION 'MEHIA_MATERIAL_NO_EXISTE|El material % no existe.', p_id_material;
    END IF;

    v_stock := v_stock + p_delta_cantidad;
    v_valor := v_valor + p_delta_valor;

    IF v_stock < 0 THEN
        RAISE EXCEPTION 'MEHIA_STOCK_INSUFICIENTE|Stock insuficiente para el material % (disponible: %, requerido: %).',
            p_id_material, (v_stock - p_delta_cantidad), -p_delta_cantidad
            USING ERRCODE = '23514';
    END IF;

    IF v_stock = 0 THEN
        v_valor := 0;
        -- Se conserva el último costo promedio como referencia histórica.
    ELSE
        v_valor := GREATEST(v_valor, 0);
        v_costo := ROUND(v_valor / v_stock, 2);
    END IF;

    PERFORM set_config('mehia.stock_interno', '1', true);
    UPDATE public.materiales
       SET stockactual = v_stock,
           valortotal = v_valor,
           costopromedio = v_costo
     WHERE id_material = p_id_material;
    PERFORM set_config('mehia.stock_interno', '', true);
END $$;

CREATE OR REPLACE FUNCTION public.fn_actualizar_total_compra(p_id_compra integer)
RETURNS void LANGUAGE plpgsql AS $$
BEGIN
    UPDATE public.compramaterial c
       SET totalcompra = COALESCE((
               SELECT SUM(d.subtotal)
                 FROM public.detallecompra d
                WHERE d.id_compra = p_id_compra
           ), 0)
     WHERE c.id_compra = p_id_compra;
END $$;

CREATE OR REPLACE FUNCTION public.fn_actualizar_estadopago_factura(p_id_factura integer)
RETURNS void LANGUAGE plpgsql AS $$
DECLARE
    v_total numeric(18,2);
    v_pagado numeric(18,2);
    v_anulado boolean;
    v_estado varchar(20);
BEGIN
    SELECT totalfacturado, anulado
      INTO v_total, v_anulado
      FROM public.facturas
     WHERE id_factura = p_id_factura
       FOR UPDATE;

    IF NOT FOUND THEN
        RETURN;
    END IF;

    SELECT COALESCE(SUM(monto), 0)
      INTO v_pagado
      FROM public.pagos
     WHERE id_factura = p_id_factura
       AND NOT anulado;

    v_estado := CASE
        WHEN v_anulado THEN 'Anulada'
        WHEN v_pagado <= 0 THEN 'Pendiente'
        WHEN v_pagado >= v_total THEN 'Pagada'
        ELSE 'Parcial'
    END;

    -- Solo escribir si cambia: evita recursión de triggers.
    UPDATE public.facturas
       SET estadopago = v_estado
     WHERE id_factura = p_id_factura
       AND estadopago IS DISTINCT FROM v_estado;
END $$;

-- Totales fiscales calculados desde cero sobre la BD, nunca desde el JSON del cliente.
-- Efectivo = metodopago 'Efectivo'; resto =_transferencia/tarjeta.
CREATE OR REPLACE FUNCTION public.fn_calcular_cierre_fiscal(
    p_inicio timestamp without time zone,
    p_fin timestamp without time zone
) RETURNS TABLE(
    totalfacturado numeric(18,2),
    totalitbis numeric(18,2),
    cantidadfacturasemitidas integer,
    totalcobradoefectivo numeric(18,2),
    totalcobradotransferenciatarjeta numeric(18,2)
) LANGUAGE sql STABLE AS $$
    SELECT
        COALESCE(SUM(f.totalfacturado), 0)::numeric(18,2),
        COALESCE(SUM(f.impuestos), 0)::numeric(18,2),
        COUNT(*)::integer,
        (
            SELECT COALESCE(SUM(p.monto), 0)::numeric(18,2)
              FROM public.pagos p
              JOIN public.facturas fp ON fp.id_factura = p.id_factura
             WHERE NOT p.anulado
               AND NOT fp.anulado
               AND p.fechapago BETWEEN p_inicio AND p_fin
               AND p.metodopago = 'Efectivo'
        ),
        (
            SELECT COALESCE(SUM(p.monto), 0)::numeric(18,2)
              FROM public.pagos p
              JOIN public.facturas fp ON fp.id_factura = p.id_factura
             WHERE NOT p.anulado
               AND NOT fp.anulado
               AND p.fechapago BETWEEN p_inicio AND p_fin
               AND p.metodopago <> 'Efectivo'
        )
    FROM public.facturas f
    WHERE NOT f.anulado
      AND f.fechaemision BETWEEN p_inicio AND p_fin;
$$;

-- -----------------------------------------------------------------------------
-- 4) Inventario: stock y costo promedio
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.trg_materiales_saldo_inicial()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    NEW.valortotal := ROUND(NEW.costopromedio * NEW.stockactual, 2);
    RETURN NEW;
END $$;

CREATE OR REPLACE FUNCTION public.trg_materiales_evitar_edicion_directa()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF COALESCE(current_setting('mehia.stock_interno', true), '') <> '1'
       AND (NEW.stockactual IS DISTINCT FROM OLD.stockactual
            OR NEW.costopromedio IS DISTINCT FROM OLD.costopromedio
            OR NEW.valortotal IS DISTINCT FROM OLD.valortotal) THEN
        RAISE EXCEPTION 'MEHIA_STOCK_SOLO_MOVIMIENTOS|El stock y el costo promedio solo cambian por compras, consumo de pedidos o ajustes registrados.'
            USING ERRCODE = '23514';
    END IF;
    RETURN NEW;
END $$;

CREATE OR REPLACE FUNCTION public.trg_detallecompra_stock()
RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    v_delta_cantidad numeric(18,4);
    v_delta_valor numeric(18,2);
BEGIN
    IF TG_OP = 'INSERT' THEN
        PERFORM public.fn_ajustar_stock_material(
            NEW.id_material, NEW.cantidad, ROUND(NEW.cantidad * NEW.costounitario, 2));
        PERFORM public.fn_actualizar_total_compra(NEW.id_compra);
    ELSIF TG_OP = 'DELETE' THEN
        PERFORM public.fn_ajustar_stock_material(
            OLD.id_material, -OLD.cantidad, -ROUND(OLD.cantidad * OLD.costounitario, 2));
        PERFORM public.fn_actualizar_total_compra(OLD.id_compra);
    ELSIF TG_OP = 'UPDATE' THEN
        IF NEW.id_material = OLD.id_material THEN
            v_delta_cantidad := NEW.cantidad - OLD.cantidad;
            v_delta_valor := ROUND(NEW.cantidad * NEW.costounitario, 2)
                           - ROUND(OLD.cantidad * OLD.costounitario, 2);
            PERFORM public.fn_ajustar_stock_material(NEW.id_material, v_delta_cantidad, v_delta_valor);
        ELSE
            PERFORM public.fn_ajustar_stock_material(
                OLD.id_material, -OLD.cantidad, -ROUND(OLD.cantidad * OLD.costounitario, 2));
            PERFORM public.fn_ajustar_stock_material(
                NEW.id_material, NEW.cantidad, ROUND(NEW.cantidad * NEW.costounitario, 2));
        END IF;
        PERFORM public.fn_actualizar_total_compra(OLD.id_compra);
        IF NEW.id_compra <> OLD.id_compra THEN
            PERFORM public.fn_actualizar_total_compra(NEW.id_compra);
        END IF;
    END IF;
    RETURN NULL;
END $$;

DROP TRIGGER IF EXISTS trg_materiales_saldo_inicial ON public.materiales;
CREATE TRIGGER trg_materiales_saldo_inicial
    BEFORE INSERT ON public.materiales
    FOR EACH ROW EXECUTE FUNCTION public.trg_materiales_saldo_inicial();

DROP TRIGGER IF EXISTS trg_materiales_evitar_edicion_directa ON public.materiales;
CREATE TRIGGER trg_materiales_evitar_edicion_directa
    BEFORE UPDATE ON public.materiales
    FOR EACH ROW EXECUTE FUNCTION public.trg_materiales_evitar_edicion_directa();

DROP TRIGGER IF EXISTS trg_detallecompra_stock ON public.detallecompra;
CREATE TRIGGER trg_detallecompra_stock
    AFTER INSERT OR UPDATE OR DELETE ON public.detallecompra
    FOR EACH ROW EXECUTE FUNCTION public.trg_detallecompra_stock();

-- -----------------------------------------------------------------------------
-- 5) Consumo de materiales en pedidos
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.trg_pedidomaterial_costo_momento()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.costounitariomomento IS NULL OR NEW.costounitariomomento = 0 THEN
        SELECT costopromedio INTO NEW.costounitariomomento
          FROM public.materiales
         WHERE id_material = NEW.id_material;
    END IF;
    RETURN NEW;
END $$;

CREATE OR REPLACE FUNCTION public.trg_pedidomaterial_stock()
RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    v_delta_cantidad numeric(18,4);
    v_delta_valor numeric(18,2);
BEGIN
    IF TG_OP = 'INSERT' THEN
        IF NEW.cantidadusadareal > 0 THEN
            PERFORM public.fn_ajustar_stock_material(
                NEW.id_material, -NEW.cantidadusadareal,
                -ROUND(NEW.cantidadusadareal * NEW.costounitariomomento, 2));
        END IF;
    ELSIF TG_OP = 'DELETE' THEN
        IF OLD.cantidadusadareal > 0 THEN
            PERFORM public.fn_ajustar_stock_material(
                OLD.id_material, OLD.cantidadusadareal,
                ROUND(OLD.cantidadusadareal * OLD.costounitariomomento, 2));
        END IF;
    ELSIF TG_OP = 'UPDATE' THEN
        IF NEW.id_material = OLD.id_material THEN
            v_delta_cantidad := OLD.cantidadusadareal - NEW.cantidadusadareal;
            v_delta_valor := ROUND(OLD.cantidadusadareal * OLD.costounitariomomento, 2)
                           - ROUND(NEW.cantidadusadareal * NEW.costounitariomomento, 2);
            IF v_delta_cantidad <> 0 OR v_delta_valor <> 0 THEN
                PERFORM public.fn_ajustar_stock_material(NEW.id_material, v_delta_cantidad, v_delta_valor);
            END IF;
        ELSE
            IF OLD.cantidadusadareal > 0 THEN
                PERFORM public.fn_ajustar_stock_material(
                    OLD.id_material, OLD.cantidadusadareal,
                    ROUND(OLD.cantidadusadareal * OLD.costounitariomomento, 2));
            END IF;
            IF NEW.cantidadusadareal > 0 THEN
                PERFORM public.fn_ajustar_stock_material(
                    NEW.id_material, -NEW.cantidadusadareal,
                    -ROUND(NEW.cantidadusadareal * NEW.costounitariomomento, 2));
            END IF;
        END IF;
    END IF;
    RETURN NULL;
END $$;

DROP TRIGGER IF EXISTS trg_pedidomaterial_costo_momento ON public.pedidomateriales;
CREATE TRIGGER trg_pedidomaterial_costo_momento
    BEFORE INSERT OR UPDATE ON public.pedidomateriales
    FOR EACH ROW EXECUTE FUNCTION public.trg_pedidomaterial_costo_momento();

DROP TRIGGER IF EXISTS trg_pedidomaterial_stock ON public.pedidomateriales;
CREATE TRIGGER trg_pedidomaterial_stock
    AFTER INSERT OR UPDATE OR DELETE ON public.pedidomateriales
    FOR EACH ROW EXECUTE FUNCTION public.trg_pedidomaterial_stock();

-- -----------------------------------------------------------------------------
-- 6) Pagos y facturas
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.trg_pago_validar()
RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    v_total numeric(18,2);
    v_factura_anulada boolean;
    v_pagado numeric(18,2);
BEGIN
    IF NOT NEW.anulado THEN
        SELECT totalfacturado, anulado
          INTO v_total, v_factura_anulada
          FROM public.facturas
         WHERE id_factura = NEW.id_factura
           FOR UPDATE;

        IF NOT FOUND THEN
            RAISE EXCEPTION 'MEHIA_FACTURA_NO_EXISTE|La factura % no existe.', NEW.id_factura;
        END IF;
        IF v_factura_anulada THEN
            RAISE EXCEPTION 'MEHIA_FACTURA_ANULADA|No se pueden registrar ni mantener pagos vigentes sobre una factura anulada.'
                USING ERRCODE = '23514';
        END IF;

        SELECT COALESCE(SUM(monto), 0)
          INTO v_pagado
          FROM public.pagos
         WHERE id_factura = NEW.id_factura
           AND NOT anulado
           AND id_pago <> COALESCE(OLD.id_pago, -1);

        IF v_pagado + NEW.monto > v_total + 0.009 THEN
            RAISE EXCEPTION 'MEHIA_PAGO_EXCEDE|El pago supera el saldo pendiente de la factura % (por cobrar: %, pago: %).',
                NEW.id_factura, GREATEST(v_total - v_pagado, 0), NEW.monto
                USING ERRCODE = '23514';
        END IF;
    END IF;
    RETURN NEW;
END $$;

CREATE OR REPLACE FUNCTION public.trg_pago_estadopago()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF TG_OP <> 'DELETE' THEN
        PERFORM public.fn_actualizar_estadopago_factura(NEW.id_factura);
    END IF;
    IF TG_OP <> 'INSERT' AND (TG_OP = 'DELETE' OR OLD.id_factura <> NEW.id_factura) THEN
        PERFORM public.fn_actualizar_estadopago_factura(OLD.id_factura);
    END IF;
    RETURN NULL;
END $$;

CREATE OR REPLACE FUNCTION public.trg_factura_estadopago()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    PERFORM public.fn_actualizar_estadopago_factura(NEW.id_factura);
    RETURN NULL;
END $$;

CREATE OR REPLACE FUNCTION public.trg_factura_periodo_cerrado()
RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    v_fecha timestamp without time zone;
BEGIN
    IF TG_OP = 'DELETE' THEN
        v_fecha := OLD.fechaemision;
    ELSE
        v_fecha := NEW.fechaemision;
    END IF;

    -- Anular una factura emitida en un periodo cerrado es una corrección contable permitida.
    IF TG_OP = 'UPDATE' AND NEW.anulado AND NOT OLD.anulado
       AND NEW.subtotal = OLD.subtotal AND NEW.impuestos = OLD.impuestos
       AND NEW.fechaemision = OLD.fechaemision AND NEW.id_pedido = OLD.id_pedido
       AND NEW.numerofactura = OLD.numerofactura AND NEW.tipocomprobante = OLD.tipocomprobante
       AND NEW.id_cierre IS NOT DISTINCT FROM OLD.id_cierre THEN
        RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
    END IF;

    IF EXISTS (
        SELECT 1 FROM public.cierresfiscales c
         WHERE NOT c.anulado
           AND v_fecha BETWEEN c.fechainicioperiodo AND c.fechafinperiodo
    ) THEN
        RAISE EXCEPTION 'MEHIA_PERIODO_CERRADO|El periodo de la factura ya fue cerrado fiscalmente; anule y reemita en el periodo abierto.'
            USING ERRCODE = '23514';
    END IF;

    RETURN CASE WHEN TG_OP = 'DELETE' THEN OLD ELSE NEW END;
END $$;

CREATE OR REPLACE FUNCTION public.trg_factura_inmutable_con_pagos()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF OLD.anulado THEN
        RAISE EXCEPTION 'MEHIA_FACTURA_ANULADA|Una factura anulada no se puede modificar.'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (SELECT 1 FROM public.pagos WHERE id_factura = OLD.id_factura AND NOT anulado)
       AND (NEW.subtotal IS DISTINCT FROM OLD.subtotal
            OR NEW.impuestos IS DISTINCT FROM OLD.impuestos
            OR NEW.fechaemision IS DISTINCT FROM OLD.fechaemision
            OR NEW.id_pedido IS DISTINCT FROM OLD.id_pedido
            OR NEW.id_cierre IS DISTINCT FROM OLD.id_cierre
            OR NEW.numerofactura IS DISTINCT FROM OLD.numerofactura
            OR NEW.tipocomprobante IS DISTINCT FROM OLD.tipocomprobante) THEN
        RAISE EXCEPTION 'MEHIA_FACTURA_CON_PAGOS|No se pueden alterar los datos de una factura que ya tiene pagos vigentes; anúlela y reemita.'
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END $$;

CREATE OR REPLACE FUNCTION public.trg_factura_anular_pagos()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.anulado AND NOT OLD.anulado THEN
        UPDATE public.pagos
           SET anulado = true,
               fechaanulacion = NEW.fechaanulacion,
               motivoanulacion = 'Factura anulada: ' || NEW.motivoanulacion
         WHERE id_factura = NEW.id_factura
           AND NOT anulado;
    END IF;
    RETURN NULL;
END $$;

CREATE OR REPLACE FUNCTION public.trg_factura_no_borrar()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'MEHIA_FACTURA_INMUTABLE|Las facturas no se eliminan; anúlense con motivo.'
        USING ERRCODE = '23514';
END $$;

CREATE OR REPLACE FUNCTION public.trg_pago_no_borrar()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    RAISE EXCEPTION 'MEHIA_PAGO_INMUTABLE|Los pagos no se eliminan; anúlense con motivo.'
        USING ERRCODE = '23514';
END $$;

DROP TRIGGER IF EXISTS trg_pago_validar ON public.pagos;
CREATE TRIGGER trg_pago_validar
    BEFORE INSERT OR UPDATE ON public.pagos
    FOR EACH ROW EXECUTE FUNCTION public.trg_pago_validar();

DROP TRIGGER IF EXISTS trg_pago_estadopago ON public.pagos;
CREATE TRIGGER trg_pago_estadopago
    AFTER INSERT OR UPDATE OR DELETE ON public.pagos
    FOR EACH ROW EXECUTE FUNCTION public.trg_pago_estadopago();

DROP TRIGGER IF EXISTS trg_pago_no_borrar ON public.pagos;
CREATE TRIGGER trg_pago_no_borrar
    BEFORE DELETE ON public.pagos
    FOR EACH ROW EXECUTE FUNCTION public.trg_pago_no_borrar();

DROP TRIGGER IF EXISTS trg_factura_periodo_cerrado ON public.facturas;
CREATE TRIGGER trg_factura_periodo_cerrado
    BEFORE INSERT OR UPDATE OR DELETE ON public.facturas
    FOR EACH ROW EXECUTE FUNCTION public.trg_factura_periodo_cerrado();

DROP TRIGGER IF EXISTS trg_factura_inmutable_con_pagos ON public.facturas;
CREATE TRIGGER trg_factura_inmutable_con_pagos
    BEFORE UPDATE ON public.facturas
    FOR EACH ROW EXECUTE FUNCTION public.trg_factura_inmutable_con_pagos();

DROP TRIGGER IF EXISTS trg_factura_anular_pagos ON public.facturas;
CREATE TRIGGER trg_factura_anular_pagos
    AFTER UPDATE OF anulado ON public.facturas
    FOR EACH ROW EXECUTE FUNCTION public.trg_factura_anular_pagos();

DROP TRIGGER IF EXISTS trg_factura_estadopago ON public.facturas;
CREATE TRIGGER trg_factura_estadopago
    AFTER INSERT OR UPDATE OF anulado, subtotal, impuestos, totalfacturado ON public.facturas
    FOR EACH ROW EXECUTE FUNCTION public.trg_factura_estadopago();

DROP TRIGGER IF EXISTS trg_factura_no_borrar ON public.facturas;
CREATE TRIGGER trg_factura_no_borrar
    BEFORE DELETE ON public.facturas
    FOR EACH ROW EXECUTE FUNCTION public.trg_factura_no_borrar();

-- -----------------------------------------------------------------------------
-- 7) Cierres fiscales: inmutables, sin solape, solo anulación con motivo
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.trg_cierre_validar_insercion()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.fechafinperiodo <= NEW.fechainicioperiodo THEN
        RAISE EXCEPTION 'MEHIA_CIERRE_PERIODO_INVALIDO|La fecha fin del periodo debe ser mayor a la fecha inicio.'
            USING ERRCODE = '23514';
    END IF;

    IF EXISTS (
        SELECT 1 FROM public.cierresfiscales c
         WHERE NOT c.anulado
           AND tsrange(NEW.fechainicioperiodo, NEW.fechafinperiodo, '[]')
               && tsrange(c.fechainicioperiodo, c.fechafinperiodo, '[]')
    ) THEN
        RAISE EXCEPTION 'MEHIA_CIERRE_SOLAPADO|El periodo se solapa con un cierre fiscal vigente.'
            USING ERRCODE = '23514';
    END IF;

    -- Los totales los calcula fn_calcular_cierre_fiscal(); nadie puede inyectarlos.
    IF NEW.esajuste THEN
        IF NEW.id_cierre_relacionado IS NULL
           OR NOT EXISTS (SELECT 1 FROM public.cierresfiscales WHERE id_cierre = NEW.id_cierre_relacionado AND anulado) THEN
            RAISE EXCEPTION 'MEHIA_CIERRE_AJUSTE_INVALIDO|Un cierre de ajuste debe referenciar un cierre anulado.'
                USING ERRCODE = '23514';
        END IF;
    END IF;

    RETURN NEW;
END $$;

CREATE OR REPLACE FUNCTION public.trg_cierre_guard()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF TG_OP = 'DELETE' THEN
        RAISE EXCEPTION 'MEHIA_CIERRE_INMUTABLE|Los cierres fiscales no se eliminan; se anulan con motivo.'
            USING ERRCODE = '23514';
    END IF;

    IF OLD.anulado THEN
        RAISE EXCEPTION 'MEHIA_CIERRE_INMUTABLE|Un cierre ya anulado no se puede modificar.'
            USING ERRCODE = '23514';
    END IF;

    IF NOT (NEW.anulado
            AND NEW.fechaanulacion IS NOT NULL
            AND length(btrim(coalesce(NEW.motivoanulacion, ''))) > 0
            AND NEW.id_usuariocierre = OLD.id_usuariocierre
            AND NEW.fechainicioperiodo = OLD.fechainicioperiodo
            AND NEW.fechafinperiodo = OLD.fechafinperiodo
            AND NEW.totalfacturado = OLD.totalfacturado
            AND NEW.totalitbis = OLD.totalitbis
            AND NEW.totalcobradoefectivo = OLD.totalcobradoefectivo
            AND NEW.totalcobradotransferenciatarjeta = OLD.totalcobradotransferenciatarjeta
            AND NEW.cantidadfacturasemitidas = OLD.cantidadfacturasemitidas
            AND NEW.fechageneracioncierre = OLD.fechageneracioncierre
            AND NEW.observaciones IS NOT DISTINCT FROM OLD.observaciones
            AND NEW.esajuste = OLD.esajuste
            AND NEW.id_cierre_relacionado IS NOT DISTINCT FROM OLD.id_cierre_relacionado) THEN
        RAISE EXCEPTION 'MEHIA_CIERRE_INMUTABLE|Un cierre emitido no se puede modificar; debe anularse con motivo y emitirse un ajuste.'
            USING ERRCODE = '23514';
    END IF;

    RETURN NEW;
END $$;

DROP TRIGGER IF EXISTS trg_cierre_validar_insercion ON public.cierresfiscales;
CREATE TRIGGER trg_cierre_validar_insercion
    BEFORE INSERT ON public.cierresfiscales
    FOR EACH ROW EXECUTE FUNCTION public.trg_cierre_validar_insercion();

DROP TRIGGER IF EXISTS trg_cierre_guard ON public.cierresfiscales;
CREATE TRIGGER trg_cierre_guard
    BEFORE UPDATE OR DELETE ON public.cierresfiscales
    FOR EACH ROW EXECUTE FUNCTION public.trg_cierre_guard();

-- -----------------------------------------------------------------------------
-- 8) Flujo de pedidos y avances
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.trg_orden_transicion_estado()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.estado IS DISTINCT FROM OLD.estado THEN
        IF NOT (
            (OLD.estado = 'Cotizado' AND NEW.estado IN ('Aprobado', 'Anulado')) OR
            (OLD.estado = 'Aprobado' AND NEW.estado IN ('EnProduccion', 'Anulado')) OR
            (OLD.estado = 'EnProduccion' AND NEW.estado IN ('Entregado', 'Anulado')) OR
            (OLD.estado = 'Entregado' AND NEW.estado IN ('Facturado', 'Anulado'))
        ) THEN
            RAISE EXCEPTION 'MEHIA_ESTADO_PEDIDO|Transición de pedido no permitida: % -> %.',
                OLD.estado, NEW.estado USING ERRCODE = '23514';
        END IF;

        IF NEW.estado = 'Entregado' THEN
            NEW.fechaentregareal := COALESCE(NEW.fechaentregareal, CURRENT_TIMESTAMP AT TIME ZONE 'UTC');
        END IF;
    END IF;
    RETURN NEW;
END $$;

CREATE OR REPLACE FUNCTION public.trg_pedidoavance_estado()
RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE
    v_id_pedido integer;
    v_progreso integer;
    v_estado varchar(20);
BEGIN
    IF TG_OP = 'DELETE' THEN
        v_id_pedido := OLD.id_pedido;
    ELSE
        v_id_pedido := NEW.id_pedido;
    END IF;

    SELECT estado INTO v_estado FROM public.pedidos WHERE id_pedido = v_id_pedido FOR UPDATE;
    IF NOT FOUND THEN
        RETURN NULL;
    END IF;

    SELECT COALESCE(MAX(porcentajeprogreso), 0)
      INTO v_progreso
      FROM public.pedidoavances
     WHERE id_pedido = v_id_pedido;

    IF v_estado IN ('Aprobado', 'EnProduccion') THEN
        IF v_progreso >= 100 THEN
            UPDATE public.pedidos
               SET estado = 'Entregado',
                   fechaentregareal = COALESCE(fechaentregareal, CURRENT_TIMESTAMP AT TIME ZONE 'UTC')
             WHERE id_pedido = v_id_pedido;
        ELSIF v_progreso > 0 AND v_estado = 'Aprobado' THEN
            UPDATE public.pedidos
               SET estado = 'EnProduccion'
             WHERE id_pedido = v_id_pedido;
        END IF;
    END IF;

    IF TG_OP <> 'INSERT' AND (TG_OP = 'DELETE' OR OLD.id_pedido <> NEW.id_pedido) THEN
        -- Recalcular también el pedido anterior si el avance cambió de pedido.
        SELECT estado INTO v_estado FROM public.pedidos WHERE id_pedido = OLD.id_pedido FOR UPDATE;
        IF FOUND AND v_estado IN ('Aprobado', 'EnProduccion') THEN
            SELECT COALESCE(MAX(porcentajeprogreso), 0) INTO v_progreso
              FROM public.pedidoavances WHERE id_pedido = OLD.id_pedido;
            IF v_progreso >= 100 THEN
                UPDATE public.pedidos
                   SET estado = 'Entregado',
                       fechaentregareal = COALESCE(fechaentregareal, CURRENT_TIMESTAMP AT TIME ZONE 'UTC')
                 WHERE id_pedido = OLD.id_pedido;
            ELSIF v_progreso > 0 AND v_estado = 'Aprobado' THEN
                UPDATE public.pedidos SET estado = 'EnProduccion' WHERE id_pedido = OLD.id_pedido;
            END IF;
        END IF;
    END IF;

    RETURN NULL;
END $$;

DROP TRIGGER IF EXISTS trg_orden_transicion_estado ON public.pedidos;
CREATE TRIGGER trg_orden_transicion_estado
    BEFORE UPDATE ON public.pedidos
    FOR EACH ROW EXECUTE FUNCTION public.trg_orden_transicion_estado();

DROP TRIGGER IF EXISTS trg_pedidoavance_estado ON public.pedidoavances;
CREATE TRIGGER trg_pedidoavance_estado
    AFTER INSERT OR UPDATE OR DELETE ON public.pedidoavances
    FOR EACH ROW EXECUTE FUNCTION public.trg_pedidoavance_estado();

-- -----------------------------------------------------------------------------
-- 9) Soft delete de usuarios y proveedores (incluso por SQL directo)
-- -----------------------------------------------------------------------------
CREATE OR REPLACE FUNCTION public.trg_usuario_soft_delete()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    UPDATE public.usuarios SET activo = false WHERE id_usuario = OLD.id_usuario;
    RETURN NULL; -- cancela el DELETE físico
END $$;

CREATE OR REPLACE FUNCTION public.trg_proveedor_soft_delete()
RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    UPDATE public.proveedores SET activo = false WHERE id_proveedor = OLD.id_proveedor;
    RETURN NULL; -- cancela el DELETE físico
END $$;

DROP TRIGGER IF EXISTS trg_usuario_soft_delete ON public.usuarios;
CREATE TRIGGER trg_usuario_soft_delete
    BEFORE DELETE ON public.usuarios
    FOR EACH ROW EXECUTE FUNCTION public.trg_usuario_soft_delete();

DROP TRIGGER IF EXISTS trg_proveedor_soft_delete ON public.proveedores;
CREATE TRIGGER trg_proveedor_soft_delete
    BEFORE DELETE ON public.proveedores
    FOR EACH ROW EXECUTE FUNCTION public.trg_proveedor_soft_delete();

COMMIT;
