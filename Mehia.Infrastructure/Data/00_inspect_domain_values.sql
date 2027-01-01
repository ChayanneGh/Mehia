-- Ejecutar ANTES de BusinessRulesMigration.sql sobre DB_Mehia.
-- Muestra los valores actuales de las columnas que pasarán a ser enums/check constraints,
-- para confirmar que el seed del taller encaja con Mehia.Shared.Enums.DomainEnums.

SELECT 'materiales.tipo' AS columna, tipo AS valor, count(*) AS filas FROM public.materiales GROUP BY tipo
UNION ALL SELECT 'cotizaciones.origen', origen, count(*) FROM public.cotizaciones GROUP BY origen
UNION ALL SELECT 'cotizaciones.estado', estado, count(*) FROM public.cotizaciones GROUP BY estado
UNION ALL SELECT 'pedidos.estado', estado, count(*) FROM public.pedidos GROUP BY estado
UNION ALL SELECT 'pedidos.tipopedido', tipopedido, count(*) FROM public.pedidos GROUP BY tipopedido
UNION ALL SELECT 'facturas.tipocomprobante', tipocomprobante, count(*) FROM public.facturas GROUP BY tipocomprobante
UNION ALL SELECT 'facturas.estadopago', estadopago, count(*) FROM public.facturas GROUP BY estadopago
UNION ALL SELECT 'pagos.metodopago', metodopago, count(*) FROM public.pagos GROUP BY metodopago
ORDER BY columna, valor;
