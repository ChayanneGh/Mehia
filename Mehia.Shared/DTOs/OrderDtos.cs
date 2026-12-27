using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs;

/// <summary>Representa una cotización de un trabajo.</summary>
public sealed record CotizacionResponse(int Id, int ClientId, int WorkTypeId, int? ProductId, string Origin, DateTimeOffset QuotedAt, DateTimeOffset? ExpiresAt, string RequestDescription, decimal AppliedWastePercentage, decimal AppliedMarginPercentage, decimal RiskCost, bool ManuallyEdited, string? ManualAdjustmentNote, decimal EstimatedMaterialCost, decimal EstimatedLaborCost, decimal TotalQuoted, string Status);
/// <summary>Datos para crear una cotización.</summary>
public sealed record CreateCotizacionRequest
{
    [Range(1, int.MaxValue)] public required int ClientId { get; init; }
    [Range(1, int.MaxValue)] public required int WorkTypeId { get; init; }
    public int? ProductId { get; init; }
    [Required, MaxLength(20)] public required string Origin { get; init; }
    public DateTimeOffset QuotedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    [Required, MaxLength(4000)] public required string RequestDescription { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedWastePercentage { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedMarginPercentage { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal RiskCost { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal EstimatedMaterialCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal EstimatedLaborCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal TotalQuoted { get; init; }
    [Required, MaxLength(20)] public required string Status { get; init; }
}
/// <summary>Datos para actualizar una cotización.</summary>
public sealed record UpdateCotizacionRequest
{
    [Range(1, int.MaxValue)] public required int ClientId { get; init; }
    [Range(1, int.MaxValue)] public required int WorkTypeId { get; init; }
    public int? ProductId { get; init; }
    [Required, MaxLength(20)] public required string Origin { get; init; }
    public DateTimeOffset QuotedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    [Required, MaxLength(4000)] public required string RequestDescription { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedWastePercentage { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedMarginPercentage { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal RiskCost { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal EstimatedMaterialCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal EstimatedLaborCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal TotalQuoted { get; init; }
    [Required, MaxLength(20)] public required string Status { get; init; }
}

/// <summary>Representa un pedido confirmado.</summary>
public sealed record PedidoResponse(int Id, int? QuoteId, int ClientId, int WorkTypeId, string OrderType, string Status, decimal AppliedWastePercentage, decimal AppliedMarginPercentage, decimal RiskCost, bool ManuallyEdited, string? ManualAdjustmentNote, DateTimeOffset CreatedAt, DateTimeOffset? EstimatedDeliveryAt, DateTimeOffset? DeliveredAt, decimal AgreedTotal);
/// <summary>Datos para crear un pedido.</summary>
public sealed record CreatePedidoRequest
{
    public int? QuoteId { get; init; }
    [Range(1, int.MaxValue)] public required int ClientId { get; init; }
    [Range(1, int.MaxValue)] public required int WorkTypeId { get; init; }
    [Required, MaxLength(30)] public required string OrderType { get; init; }
    [Required, MaxLength(30)] public required string Status { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedWastePercentage { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedMarginPercentage { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal RiskCost { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? EstimatedDeliveryAt { get; init; }
    public DateTimeOffset? DeliveredAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal AgreedTotal { get; init; }
}
/// <summary>Datos para actualizar un pedido.</summary>
public sealed record UpdatePedidoRequest
{
    public int? QuoteId { get; init; }
    [Range(1, int.MaxValue)] public required int ClientId { get; init; }
    [Range(1, int.MaxValue)] public required int WorkTypeId { get; init; }
    [Required, MaxLength(30)] public required string OrderType { get; init; }
    [Required, MaxLength(30)] public required string Status { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedWastePercentage { get; init; }
    [Range(typeof(decimal), "0", "100")] public required decimal AppliedMarginPercentage { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal RiskCost { get; init; }
    public bool ManuallyEdited { get; init; }
    [MaxLength(500)] public string? ManualAdjustmentNote { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? EstimatedDeliveryAt { get; init; }
    public DateTimeOffset? DeliveredAt { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal AgreedTotal { get; init; }
}

/// <summary>Representa una actualización del progreso de un pedido.</summary>
public sealed record PedidoAvanceResponse(int Id, int OrderId, int UserId, DateTimeOffset RegisteredAt, string Note, string? PhotoUrl, int? ProgressPercentage);
/// <summary>Datos para registrar el avance de un pedido.</summary>
public sealed record CreatePedidoAvanceRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    [Range(1, int.MaxValue)] public required int UserId { get; init; }
    public DateTimeOffset? RegisteredAt { get; init; }
    [Required, MaxLength(2000)] public required string Note { get; init; }
    [MaxLength(500), Url] public string? PhotoUrl { get; init; }
    [Range(0, 100)] public int? ProgressPercentage { get; init; }
}
/// <summary>Datos para actualizar un avance de pedido.</summary>
public sealed record UpdatePedidoAvanceRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    [Range(1, int.MaxValue)] public required int UserId { get; init; }
    public DateTimeOffset RegisteredAt { get; init; }
    [Required, MaxLength(2000)] public required string Note { get; init; }
    [MaxLength(500), Url] public string? PhotoUrl { get; init; }
    [Range(0, 100)] public int? ProgressPercentage { get; init; }
}

/// <summary>Representa un material asignado a un pedido.</summary>
public sealed record PedidoMaterialResponse(int Id, int OrderId, int MaterialId, decimal EstimatedQuantity, decimal ActualQuantityUsed, decimal UnitCostAtAssignment);
/// <summary>Datos para asignar material a un pedido.</summary>
public sealed record CreatePedidoMaterialRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    [Range(1, int.MaxValue)] public required int MaterialId { get; init; }
    [Range(typeof(decimal), "0.0001", "9999999999999999.99")] public required decimal EstimatedQuantity { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal ActualQuantityUsed { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal UnitCostAtAssignment { get; init; }
}
/// <summary>Datos para actualizar el material asignado a un pedido.</summary>
public sealed record UpdatePedidoMaterialRequest
{
    [Range(1, int.MaxValue)] public required int OrderId { get; init; }
    [Range(1, int.MaxValue)] public required int MaterialId { get; init; }
    [Range(typeof(decimal), "0.0001", "9999999999999999.99")] public required decimal EstimatedQuantity { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal ActualQuantityUsed { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal UnitCostAtAssignment { get; init; }
}
