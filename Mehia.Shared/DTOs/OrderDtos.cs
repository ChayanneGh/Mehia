using System.ComponentModel.DataAnnotations;
using Mehia.Shared.Enums;

namespace Mehia.Shared.DTOs;

/// <summary>Representa una cotización de un trabajo.</summary>
public sealed record CotizacionResponse(
    int Id, int ClientId, int WorkTypeId, int? ProductId, QuoteOrigin Origin,
    DateTimeOffset QuotedAt, DateTimeOffset? ExpiresAt, string RequestDescription,
    decimal AppliedWastePercentage, decimal AppliedMarginPercentage, decimal RiskCost,
    bool ManuallyEdited, string? ManualAdjustmentNote, decimal EstimatedMaterialCost,
    decimal EstimatedLaborCost, decimal TotalQuoted, QuoteStatus Status);

/// <summary>
/// Datos para crear una cotización. Si ManuallyEdited = false, el servidor calcula
/// desperdicio, margen, riesgo y total a partir de tipostrabajo y pedidomateriales;
/// los montos enviados por el cliente se ignoran.
/// </summary>
public sealed record CreateCotizacionRequest
{
    [Range(1, int.MaxValue)] public required int ClientId { get; init; }
    [Range(1, int.MaxValue)] public required int WorkTypeId { get; init; }
    [Range(1, int.MaxValue)] public int? ProductId { get; init; }
    [Required] public QuoteOrigin Origin { get; init; }
    public DateTimeOffset? QuotedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    [Required, MaxLength(4000)] public required string RequestDescription { get; init; }
    public QuoteStatus? Status { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    [Range(typeof(decimal), "0", "100")] public decimal? AppliedWastePercentage { get; init; }
    [Range(typeof(decimal), "0", "100")] public decimal? AppliedMarginPercentage { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? RiskCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? EstimatedMaterialCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? EstimatedLaborCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? TotalQuoted { get; init; }
}

/// <summary>Datos para actualizar una cotización; sigue las mismas reglas de cálculo y estados.</summary>
public sealed record UpdateCotizacionRequest
{
    [Required] public QuoteOrigin Origin { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    [Required, MaxLength(4000)] public required string RequestDescription { get; init; }
    [Required] public QuoteStatus Status { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    [Range(typeof(decimal), "0", "100")] public decimal? AppliedWastePercentage { get; init; }
    [Range(typeof(decimal), "0", "100")] public decimal? AppliedMarginPercentage { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? RiskCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? EstimatedMaterialCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? EstimatedLaborCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? TotalQuoted { get; init; }
}

/// <summary>Representa un pedido confirmado.</summary>
public sealed record PedidoResponse(
    int Id, int? QuoteId, int ClientId, int WorkTypeId, OrderType OrderType, OrderStatus Status,
    decimal AppliedWastePercentage, decimal AppliedMarginPercentage, decimal RiskCost,
    bool ManuallyEdited, string? ManualAdjustmentNote, DateTimeOffset CreatedAt,
    DateTimeOffset? EstimatedDeliveryAt, DateTimeOffset? DeliveredAt, decimal AgreedTotal);

/// <summary>Datos para crear un pedido; si usa QuoteId, hereda cliente/tipo de trabajo y totales de la cotización aprobada.</summary>
public sealed record CreatePedidoRequest
{
    [Range(1, int.MaxValue)] public int? QuoteId { get; init; }
    [Range(1, int.MaxValue)] public required int ClientId { get; init; }
    [Range(1, int.MaxValue)] public required int WorkTypeId { get; init; }
    [Required] public OrderType OrderType { get; init; }
    public OrderStatus? Status { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? EstimatedDeliveryAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? AgreedTotal { get; init; }
}

/// <summary>Datos para actualizar un pedido; solo permite transiciones válidas de estado.</summary>
public sealed record UpdatePedidoRequest
{
    [Required] public OrderType OrderType { get; init; }
    [Required] public OrderStatus Status { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    public DateTimeOffset? EstimatedDeliveryAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? AgreedTotal { get; init; }
}

/// <summary>Representa una actualización del progreso de un pedido.</summary>
public sealed record PedidoAvanceResponse(int Id, int OrderId, int UserId, DateTimeOffset RegisteredAt, string Note, string? PhotoUrl, int? ProgressPercentage);
/// <summary>Datos para registrar el avance de un pedido.</summary>
public sealed record CreatePedidoAvanceRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    [Range(1, int.MaxValue)] public required int UserId { get; init; }
    public DateTimeOffset? RegisteredAt { get; init; }
    [Required, MaxLength(1000)] public required string Note { get; init; }
    [MaxLength(500), Url] public string? PhotoUrl { get; init; }
    [Range(0, 100)] public int? ProgressPercentage { get; init; }
}
/// <summary>Datos para actualizar un avance de pedido.</summary>
public sealed record UpdatePedidoAvanceRequest
{
    [Required, MaxLength(1000)] public required string Note { get; init; }
    [MaxLength(500), Url] public string? PhotoUrl { get; init; }
    [Range(0, 100)] public int? ProgressPercentage { get; init; }
}

/// <summary>Representa un material asignado a un pedido.</summary>
public sealed record PedidoMaterialResponse(int Id, int OrderId, int MaterialId, decimal EstimatedQuantity, decimal ActualQuantityUsed, decimal UnitCostAtAssignment);
/// <summary>Datos para asignar material a un pedido; el consumo real descuenta stock en la BD.</summary>
public sealed record CreatePedidoMaterialRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    [Range(1, int.MaxValue)] public required int MaterialId { get; init; }
    [Range(typeof(decimal), "0.0001", "9999999999999999.99")] public required decimal EstimatedQuantity { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal ActualQuantityUsed { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? UnitCostAtAssignment { get; init; }
}
/// <summary>Datos para actualizar el material asignado a un pedido; ajusta el consumo descontado.</summary>
public sealed record UpdatePedidoMaterialRequest
{
    [Range(typeof(decimal), "0.0001", "9999999999999999.99")] public required decimal EstimatedQuantity { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal ActualQuantityUsed { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public decimal? UnitCostAtAssignment { get; init; }
}
