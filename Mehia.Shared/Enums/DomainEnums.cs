namespace Mehia.Shared.Enums;

/// <summary>Tipo de material de inventario. Debe coincidir con el check constraint de la BD.</summary>
public enum MaterialType
{
    Madera,
    Herraje,
    Tornilleria,
    Adhesivo,
    Acabado,
    Consumible,
    Otro
}

/// <summary>Canal por el que se originó una cotización.</summary>
public enum QuoteOrigin
{
    Presencial,
    Telefono,
    WhatsApp,
    Web,
    Referido
}

/// <summary>Estados permitidos de una cotización.</summary>
public enum QuoteStatus
{
    Pendiente,
    Aprobada,
    Rechazada,
    Vencida,
    Anulada
}

/// <summary>Estados permitidos de un pedido (flujo: Cotizado -> Aprobado -> EnProduccion -> Entregado -> Facturado).</summary>
public enum OrderStatus
{
    Cotizado,
    Aprobado,
    EnProduccion,
    Entregado,
    Facturado,
    Anulado
}

/// <summary>Tipo de trabajo solicitado.</summary>
public enum OrderType
{
    Fabricacion,
    Instalacion,
    Reparacion,
    Restauracion,
    Ajuste
}

/// <summary>Tipo de comprobante emitido.</summary>
public enum ReceiptType
{
    Factura,
    Recibo,
    NotaCredito
}

/// <summary>Estado de pago de una factura; lo calcula la BD a partir de los pagos vigentes.</summary>
public enum PaymentStatus
{
    Pendiente,
    Parcial,
    Pagada,
    Anulada
}

/// <summary>Forma de pago; 'Efectivo' se reporta por separado en el cierre fiscal, el resto agrupado.</summary>
public enum PaymentMethod
{
    Efectivo,
    Transferencia,
    Tarjeta,
    Cheque
}
