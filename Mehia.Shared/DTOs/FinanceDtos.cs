using System.ComponentModel.DataAnnotations;
using Mehia.Shared.Enums;

namespace Mehia.Shared.DTOs;

/// <summary>Representa una factura emitida.</summary>
public sealed record FacturaResponse(
    int Id, int OrderId, int? FiscalCloseId, string InvoiceNumber, ReceiptType ReceiptType,
    DateTimeOffset IssuedAt, decimal Subtotal, decimal Taxes, decimal? InvoicedTotal,
    PaymentStatus PaymentStatus, bool Annulled, DateTimeOffset? AnnulledAt, string? AnnulmentReason);

/// <summary>Datos para emitir una factura; el estado de pago se deriva de los pagos vigentes.</summary>
public sealed record CreateFacturaRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    [Range(1, int.MaxValue)] public int? FiscalCloseId { get; init; }
    [Required, MaxLength(30)] public required string InvoiceNumber { get; init; }
    [Required] public ReceiptType ReceiptType { get; init; }
    public DateTimeOffset? IssuedAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Subtotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Taxes { get; init; }
}

/// <summary>Datos para actualizar una factura (bloqueada si ya tiene pagos vigentes o esta anulada).</summary>
public sealed record UpdateFacturaRequest
{
    [Required, MaxLength(30)] public required string InvoiceNumber { get; init; }
    [Required] public ReceiptType ReceiptType { get; init; }
    /// <summary>Si se omite, se conserva la fecha de emision original.</summary>
    public DateTimeOffset? IssuedAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Subtotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Taxes { get; init; }
}

/// <summary>Representa un pago recibido.</summary>
public sealed record PagoResponse(
    int Id, int InvoiceId, int ReceivedByUserId, DateTimeOffset PaidAt, decimal Amount,
    PaymentMethod PaymentMethod, string? TransactionReference, bool Annulled, DateTimeOffset? AnnulledAt, string? AnnulmentReason);

/// <summary>Datos para registrar un pago; no puede superar el saldo pendiente de la factura.</summary>
public sealed record CreatePagoRequest
{
    [Range(1, int.MaxValue)] public required int InvoiceId { get; init; }
    [Range(1, int.MaxValue)] public required int ReceivedByUserId { get; init; }
    public DateTimeOffset? PaidAt { get; init; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] public required decimal Amount { get; init; }
    [Required] public PaymentMethod PaymentMethod { get; init; }
    [MaxLength(100)] public string? TransactionReference { get; init; }
}

/// <summary>Datos para actualizar un pago vigente.</summary>
public sealed record UpdatePagoRequest
{
    [Range(1, int.MaxValue)] public required int ReceivedByUserId { get; init; }
    /// <summary>Si se omite, se conserva la fecha de pago original.</summary>
    public DateTimeOffset? PaidAt { get; init; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] public required decimal Amount { get; init; }
    [Required] public PaymentMethod PaymentMethod { get; init; }
    [MaxLength(100)] public string? TransactionReference { get; init; }
}

/// <summary>Representa un cierre fiscal de un periodo; sus totales los calcula la BD.</summary>
public sealed record CierreFiscalResponse(
    int Id, int ClosedByUserId, DateTimeOffset PeriodStartsAt, DateTimeOffset PeriodEndsAt,
    decimal InvoicedTotal, decimal ItbisTotal, decimal CashCollected, decimal TransferAndCardCollected,
    int InvoiceCount, DateTimeOffset GeneratedAt, string? Notes,
    bool Annulled, DateTimeOffset? AnnulledAt, string? AnnulmentReason, bool IsAdjustment);

/// <summary>Datos para emitir un cierre fiscal; los totales se calculan con SUM/COUNT sobre facturas y pagos del periodo.</summary>
public sealed record CreateCierreFiscalRequest
{
    [Range(1, int.MaxValue)] public required int ClosedByUserId { get; init; }
    public DateTimeOffset PeriodStartsAt { get; init; }
    public DateTimeOffset PeriodEndsAt { get; init; }
    public DateTimeOffset? GeneratedAt { get; init; }
    [MaxLength(500)] public string? Notes { get; init; }
    /// <summary>Marca un cierre de ajuste; requiere el cierre que se está corrigiendo.</summary>
    [Range(1, int.MaxValue)] public int? AdjustsCloseId { get; init; }
}
