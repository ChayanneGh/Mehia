using System.ComponentModel.DataAnnotations;
using Mehia.Shared.Enums;

namespace Mehia.Shared.DTOs;

/// <summary>Representa un material de inventario.</summary>
public sealed record MaterialResponse(int Id, string Name, MaterialType Type, string UnitOfMeasure, decimal CurrentStock, decimal AverageCost, decimal MinimumStock);
/// <summary>Datos para crear un material (saldo inicial; los movimientos posteriores los calcula la BD).</summary>
public sealed record CreateMaterialRequest
{
    [Required, MaxLength(100)] public required string Name { get; init; }
    [Required] public MaterialType Type { get; init; }
    [Required, MaxLength(20)] public required string UnitOfMeasure { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal CurrentStock { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal AverageCost { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal MinimumStock { get; init; }
}
/// <summary>Datos para actualizar la ficha de un material. Stock y costo promedio solo cambian por movimientos.</summary>
public sealed record UpdateMaterialRequest
{
    [Required, MaxLength(100)] public required string Name { get; init; }
    [Required] public MaterialType Type { get; init; }
    [Required, MaxLength(20)] public required string UnitOfMeasure { get; init; }
    [Range(typeof(decimal), "0", "9999999999999999.99")] public required decimal MinimumStock { get; init; }
}

/// <summary>Representa una compra de materiales.</summary>
public sealed record CompraMaterialResponse(int Id, int SupplierId, int RegisteredByUserId, string? SupplierInvoiceNumber, DateTimeOffset PurchasedAt, decimal Total, string? Notes);
/// <summary>Datos para registrar una compra de materiales; el total se calcula desde sus lineas.</summary>
public sealed record CreateCompraMaterialRequest
{
    [Range(1, int.MaxValue)] public required int SupplierId { get; init; }
    [Range(1, int.MaxValue)] public required int RegisteredByUserId { get; init; }
    [MaxLength(50)] public string? SupplierInvoiceNumber { get; init; }
    public DateTimeOffset? PurchasedAt { get; init; }
    [MaxLength(500)] public string? Notes { get; init; }
}
/// <summary>Datos para actualizar una compra de materiales; el total se calcula desde sus lineas.</summary>
public sealed record UpdateCompraMaterialRequest
{
    [Range(1, int.MaxValue)] public required int SupplierId { get; init; }
    [Range(1, int.MaxValue)] public required int RegisteredByUserId { get; init; }
    [MaxLength(50)] public string? SupplierInvoiceNumber { get; init; }
    /// <summary>Si se omite, se conserva la fecha original.</summary>
    public DateTimeOffset? PurchasedAt { get; init; }
    [MaxLength(500)] public string? Notes { get; init; }
}

/// <summary>Representa una linea de detalle de compra.</summary>
public sealed record DetalleCompraResponse(int Id, int PurchaseId, int MaterialId, decimal Quantity, decimal UnitCost, decimal? Subtotal);
/// <summary>Datos para agregar una linea a una compra; incrementa stock y recalcula costo promedio en la BD.</summary>
public sealed record CreateDetalleCompraRequest
{
    [Range(1, int.MaxValue)] public required int PurchaseId { get; init; }
    [Range(1, int.MaxValue)] public required int MaterialId { get; init; }
    [Range(typeof(decimal), "0.0001", "9999999999999999.99")] public required decimal Quantity { get; init; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] public required decimal UnitCost { get; init; }
}
/// <summary>Datos para actualizar una linea de compra; ajusta stock y costo promedio en la BD.</summary>
public sealed record UpdateDetalleCompraRequest
{
    [Range(1, int.MaxValue)] public required int PurchaseId { get; init; }
    [Range(1, int.MaxValue)] public required int MaterialId { get; init; }
    [Range(typeof(decimal), "0.0001", "9999999999999999.99")] public required decimal Quantity { get; init; }
    [Range(typeof(decimal), "0.01", "9999999999999999.99")] public required decimal UnitCost { get; init; }
}