using Mehia.Shared.Enums;

namespace Mehia.Domain.StateMachines;

/// <summary>Transiciones permitidas entre estados de cotización y pedido.</summary>
public static class WorkflowRules
{
    private static readonly IReadOnlyDictionary<QuoteStatus, IReadOnlySet<QuoteStatus>> QuoteTransitions =
        new Dictionary<QuoteStatus, IReadOnlySet<QuoteStatus>>
        {
            [QuoteStatus.Pendiente] = new HashSet<QuoteStatus> { QuoteStatus.Aprobada, QuoteStatus.Rechazada, QuoteStatus.Vencida, QuoteStatus.Anulada },
            [QuoteStatus.Aprobada] = new HashSet<QuoteStatus> { QuoteStatus.Anulada },
            [QuoteStatus.Rechazada] = new HashSet<QuoteStatus> { QuoteStatus.Pendiente },
            [QuoteStatus.Vencida] = new HashSet<QuoteStatus> { QuoteStatus.Pendiente },
            [QuoteStatus.Anulada] = new HashSet<QuoteStatus>()
        };

    private static readonly IReadOnlyDictionary<OrderStatus, IReadOnlySet<OrderStatus>> OrderTransitions =
        new Dictionary<OrderStatus, IReadOnlySet<OrderStatus>>
        {
            [OrderStatus.Cotizado] = new HashSet<OrderStatus> { OrderStatus.Aprobado, OrderStatus.Anulado },
            [OrderStatus.Aprobado] = new HashSet<OrderStatus> { OrderStatus.EnProduccion, OrderStatus.Anulado },
            [OrderStatus.EnProduccion] = new HashSet<OrderStatus> { OrderStatus.Entregado, OrderStatus.Anulado },
            [OrderStatus.Entregado] = new HashSet<OrderStatus> { OrderStatus.Facturado, OrderStatus.Anulado },
            [OrderStatus.Facturado] = new HashSet<OrderStatus>(),
            [OrderStatus.Anulado] = new HashSet<OrderStatus>()
        };

    public static void EnsureQuoteTransition(QuoteStatus from, QuoteStatus to)
    {
        if (from == to || QuoteTransitions[from].Contains(to))
            return;

        throw new Exceptions.BusinessRuleException(
            $"Transición de cotización no permitida: {from} -> {to}.");
    }

    public static void EnsureOrderTransition(OrderStatus from, OrderStatus to)
    {
        if (from == to || OrderTransitions[from].Contains(to))
            return;

        throw new Exceptions.BusinessRuleException(
            $"Transición de pedido no permitida: {from} -> {to}.");
    }

    /// <summary>Estado al que avanza un pedido cuando se registra un avance de progreso.</summary>
    public static OrderStatus StatusFromProgress(OrderStatus current, int? progressPercentage) =>
        progressPercentage switch
        {
            100 when current is OrderStatus.Aprobado or OrderStatus.EnProduccion or OrderStatus.Entregado => OrderStatus.Entregado,
            > 0 and < 100 when current is OrderStatus.Aprobado or OrderStatus.EnProduccion => OrderStatus.EnProduccion,
            _ => current
        };

    /// <summary>El progreso solo se registra una vez el pedido fue aprobado y mientras está en producción.</summary>
    public static void EnsureCanRegisterAdvance(OrderStatus status)
    {
        if (status is not (OrderStatus.Aprobado or OrderStatus.EnProduccion))
            throw new Exceptions.BusinessRuleException(
                $"No se pueden registrar avances en un pedido en estado {status}.");
    }

    /// <summary>Un pedido facturable debe estar entregado o ya facturado (reemisión no permitida).</summary>
    public static void EnsureCanInvoice(OrderStatus status)
    {
        if (status is not (OrderStatus.Entregado or OrderStatus.Facturado))
            throw new Exceptions.BusinessRuleException(
                $"No se puede emitir factura para un pedido en estado {status}.");
    }
}
