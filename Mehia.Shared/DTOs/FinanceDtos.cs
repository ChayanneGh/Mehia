using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs;

/// <summary>Representa una factura emitida.</summary>
public sealed record FacturaResponse(int Id, int OrderId, int? FiscalCloseId, string InvoiceNumber, string ReceiptType, DateTimeOffset IssuedAt, decimal Subtotal, decimal Taxes, decimal? InvoicedTotal, string PaymentStatus);
/// <summary>Datos para emitir una factura.</summary>
public sealed record CreateFacturaRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    public int? FiscalCloseId { get; init; }
    [Required, MaxLength(50)] public required string InvoiceNumber { get; init; }
    [Required, MaxLength(30)] public required string ReceiptType { get; init; }
    public DateTimeOffset? IssuedAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Subtotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Taxes { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? InvoicedTotal { get; init; }
    [Required, MaxLength(20)] public required string PaymentStatus { get; init; }
}
/// <summary>Datos para actualizar una factura.</summary>
public sealed record UpdateFacturaRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    public int? FiscalCloseId { get; init; }
    [Required, MaxLength(50)] public required string InvoiceNumber { get; init; }
    [Required, MaxLength(30)] public required string ReceiptType { get; init; }
    public DateTimeOffset IssuedAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Subtotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal Taxes { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? InvoicedTotal { get; init; }
    [Required, MaxLength(20)] public required string PaymentStatus { get; init; }
}

/// <summary>Representa un pago recibido.</summary>
public sealed record PagoResponse(int Id, int InvoiceId, int ReceivedByUserId, DateTimeOffset PaidAt, decimal Amount, string PaymentMethod, string? TransactionReference);
/// <summary>Datos para registrar un pago.</summary>
public sealed record CreatePagoRequest
{
    [Range(1, int.MaxValue)] public required int InvoiceId { get; init; }
    [Range(1, int.MaxValue)] public required int ReceivedByUserId { get; init; }
    public DateTimeOffset? PaidAt { get; init; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] public required decimal Amount { get; init; }
    [Required, MaxLength(30)] public required string PaymentMethod { get; init; }
    [MaxLength(100)] public string? TransactionReference { get; init; }
}
/// <summary>Datos para actualizar un pago.</summary>
public sealed record UpdatePagoRequest
{
    [Range(1, int.MaxValue)] public required int InvoiceId { get; init; }
    [Range(1, int.MaxValue)] public required int ReceivedByUserId { get; init; }
    public DateTimeOffset PaidAt { get; init; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] public required decimal Amount { get; init; }
    [Required, MaxLength(30)] public required string PaymentMethod { get; init; }
    [MaxLength(100)] public string? TransactionReference { get; init; }
}

/// <summary>Representa un cierre fiscal de un periodo.</summary>
public sealed record CierreFiscalResponse(int Id, int ClosedByUserId, DateTimeOffset PeriodStartsAt, DateTimeOffset PeriodEndsAt, decimal InvoicedTotal, decimal ItbisTotal, decimal CashCollected, decimal TransferAndCardCollected, int InvoiceCount, DateTimeOffset GeneratedAt, string? Notes);
/// <summary>Datos para registrar un cierre fiscal.</summary>
public sealed record CreateCierreFiscalRequest
{
    [Range(1, int.MaxValue)] public required int ClosedByUserId { get; init; }
    public DateTimeOffset PeriodStartsAt { get; init; }
    public DateTimeOffset PeriodEndsAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal InvoicedTotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal ItbisTotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal CashCollected { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal TransferAndCardCollected { get; init; }
    [Range(0, int.MaxValue)] public required int InvoiceCount { get; init; }
    public DateTimeOffset? GeneratedAt { get; init; }
    [MaxLength(500)] public string? Notes { get; init; }
}
/// <summary>Datos para actualizar un cierre fiscal.</summary>
public sealed record UpdateCierreFiscalRequest
{
    [Range(1, int.MaxValue)] public required int ClosedByUserId { get; init; }
    public DateTimeOffset PeriodStartsAt { get; init; }
    public DateTimeOffset PeriodEndsAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal InvoicedTotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal ItbisTotal { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal CashCollected { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal TransferAndCardCollected { get; init; }
    [Range(0, int.MaxValue)] public required int InvoiceCount { get; init; }
    public DateTimeOffset GeneratedAt { get; init; }
    [MaxLength(500)] public string? Notes { get; init; }
}
