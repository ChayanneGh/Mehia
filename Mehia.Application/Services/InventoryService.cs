using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class InventoryService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : IInventoryService
{
    #region Materiales

    public async Task<IReadOnlyList<MaterialResponse>> GetMaterialsAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var materials = await dbContext.Materiales
            .AsNoTracking()
            .OrderBy(m => m.Nombre)
            .ToListAsync(cancellationToken);

        return materials.Select(ToMaterialResponse).ToList();
    }

    public async Task<MaterialResponse?> GetMaterialByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var material = await dbContext.Materiales
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.IdMaterial == id, cancellationToken);

        return material is null ? null : ToMaterialResponse(material);
    }

    public async Task<MaterialResponse> CreateMaterialAsync(CreateMaterialRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var material = new Materiale
        {
            Nombre = request.Name.Trim(),
            Tipo = request.Type.Trim(),
            Unidadmedida = request.UnitOfMeasure.Trim(),
            Stockactual = request.CurrentStock,
            Costopromedio = request.AverageCost,
            Stockminimo = request.MinimumStock
        };

        dbContext.Materiales.Add(material);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToMaterialResponse(material);
    }

    public async Task<MaterialResponse> UpdateMaterialAsync(int id, UpdateMaterialRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var material = await dbContext.Materiales
            .FirstOrDefaultAsync(m => m.IdMaterial == id, cancellationToken)
            ?? throw new NotFoundDomainException("El material no existe.");

        material.Nombre = request.Name.Trim();
        material.Tipo = request.Type.Trim();
        material.Unidadmedida = request.UnitOfMeasure.Trim();
        material.Stockactual = request.CurrentStock;
        material.Costopromedio = request.AverageCost;
        material.Stockminimo = request.MinimumStock;

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToMaterialResponse(material);
    }

    public async Task DeleteMaterialAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var material = await dbContext.Materiales
            .FirstOrDefaultAsync(m => m.IdMaterial == id, cancellationToken)
            ?? throw new NotFoundDomainException("El material no existe.");

        dbContext.Materiales.Remove(material);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Compras de Materiales

    public async Task<IReadOnlyList<CompraMaterialResponse>> GetComprasAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var compras = await dbContext.Compramaterials
            .AsNoTracking()
            .OrderByDescending(c => c.Fechacompra)
            .ToListAsync(cancellationToken);

        return compras.Select(ToCompraResponse).ToList();
    }

    public async Task<CompraMaterialResponse?> GetCompraByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var compra = await dbContext.Compramaterials
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.IdCompra == id, cancellationToken);

        return compra is null ? null : ToCompraResponse(compra);
    }

    public async Task<CompraMaterialResponse> CreateCompraAsync(CreateCompraMaterialRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureProveedorExistsAsync(dbContext, request.SupplierId, cancellationToken);
        await EnsureUsuarioExistsAsync(dbContext, request.RegisteredByUserId, cancellationToken);

        var compra = new Compramaterial
        {
            IdProveedor = request.SupplierId,
            IdUsuarioregistro = request.RegisteredByUserId,
            Numerofacturaproveedor = request.SupplierInvoiceNumber?.Trim(),
            Fechacompra = (request.PurchasedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
            Totalcompra = request.Total,
            Observaciones = request.Notes?.Trim()
        };

        dbContext.Compramaterials.Add(compra);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToCompraResponse(compra);
    }

    public async Task<CompraMaterialResponse> UpdateCompraAsync(int id, UpdateCompraMaterialRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var compra = await dbContext.Compramaterials
            .FirstOrDefaultAsync(c => c.IdCompra == id, cancellationToken)
            ?? throw new NotFoundDomainException("La compra de material no existe.");

        await EnsureProveedorExistsAsync(dbContext, request.SupplierId, cancellationToken);
        await EnsureUsuarioExistsAsync(dbContext, request.RegisteredByUserId, cancellationToken);

        compra.IdProveedor = request.SupplierId;
        compra.IdUsuarioregistro = request.RegisteredByUserId;
        compra.Numerofacturaproveedor = request.SupplierInvoiceNumber?.Trim();
        compra.Fechacompra = request.PurchasedAt.UtcDateTime;
        compra.Totalcompra = request.Total;
        compra.Observaciones = request.Notes?.Trim();

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToCompraResponse(compra);
    }

    public async Task DeleteCompraAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var compra = await dbContext.Compramaterials
            .FirstOrDefaultAsync(c => c.IdCompra == id, cancellationToken)
            ?? throw new NotFoundDomainException("La compra de material no existe.");

        dbContext.Compramaterials.Remove(compra);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    #region Detalle de Compras

    public async Task<IReadOnlyList<DetalleCompraResponse>> GetDetallesCompraAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var detalles = await dbContext.Detallecompras
            .AsNoTracking()
            .OrderBy(d => d.IdDetalle)
            .ToListAsync(cancellationToken);

        return detalles.Select(ToDetalleResponse).ToList();
    }

    public async Task<DetalleCompraResponse?> GetDetalleCompraByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var detalle = await dbContext.Detallecompras
            .AsNoTracking()
            .FirstOrDefaultAsync(d => d.IdDetalle == id, cancellationToken);

        return detalle is null ? null : ToDetalleResponse(detalle);
    }

    public async Task<DetalleCompraResponse> CreateDetalleCompraAsync(CreateDetalleCompraRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        await EnsureCompraExistsAsync(dbContext, request.PurchaseId, cancellationToken);
        await EnsureMaterialExistsAsync(dbContext, request.MaterialId, cancellationToken);

        var detalle = new Detallecompra
        {
            IdCompra = request.PurchaseId,
            IdMaterial = request.MaterialId,
            Cantidad = request.Quantity,
            Costounitario = request.UnitCost,
            Subtotal = request.Subtotal ?? (request.Quantity * request.UnitCost)
        };

        dbContext.Detallecompras.Add(detalle);
        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDetalleResponse(detalle);
    }

    public async Task<DetalleCompraResponse> UpdateDetalleCompraAsync(int id, UpdateDetalleCompraRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var detalle = await dbContext.Detallecompras
            .FirstOrDefaultAsync(d => d.IdDetalle == id, cancellationToken)
            ?? throw new NotFoundDomainException("El detalle de compra no existe.");

        await EnsureCompraExistsAsync(dbContext, request.PurchaseId, cancellationToken);
        await EnsureMaterialExistsAsync(dbContext, request.MaterialId, cancellationToken);

        detalle.IdCompra = request.PurchaseId;
        detalle.IdMaterial = request.MaterialId;
        detalle.Cantidad = request.Quantity;
        detalle.Costounitario = request.UnitCost;
        detalle.Subtotal = request.Subtotal ?? (request.Quantity * request.UnitCost);

        await dbContext.SaveChangesAsync(cancellationToken);
        return ToDetalleResponse(detalle);
    }

    public async Task DeleteDetalleCompraAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var detalle = await dbContext.Detallecompras
            .FirstOrDefaultAsync(d => d.IdDetalle == id, cancellationToken)
            ?? throw new NotFoundDomainException("El detalle de compra no existe.");

        dbContext.Detallecompras.Remove(detalle);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    #endregion

    private static async Task EnsureProveedorExistsAsync(DB_MehiaDbContext dbContext, int supplierId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Proveedores.AnyAsync(p => p.IdProveedor == supplierId, cancellationToken))
        {
            throw new NotFoundDomainException("El proveedor especificado no existe.");
        }
    }

    private static async Task EnsureUsuarioExistsAsync(DB_MehiaDbContext dbContext, int userId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Usuarios.AnyAsync(u => u.IdUsuario == userId, cancellationToken))
        {
            throw new NotFoundDomainException("El usuario especificado no existe.");
        }
    }

    private static async Task EnsureCompraExistsAsync(DB_MehiaDbContext dbContext, int purchaseId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Compramaterials.AnyAsync(c => c.IdCompra == purchaseId, cancellationToken))
        {
            throw new NotFoundDomainException("La compra especificada no existe.");
        }
    }

    private static async Task EnsureMaterialExistsAsync(DB_MehiaDbContext dbContext, int materialId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Materiales.AnyAsync(m => m.IdMaterial == materialId, cancellationToken))
        {
            throw new NotFoundDomainException("El material especificado no existe.");
        }
    }

    private static MaterialResponse ToMaterialResponse(Materiale material) =>
        new(
            material.IdMaterial,
            material.Nombre,
            material.Tipo,
            material.Unidadmedida,
            material.Stockactual,
            material.Costopromedio,
            material.Stockminimo);

    private static CompraMaterialResponse ToCompraResponse(Compramaterial compra) =>
        new(
            compra.IdCompra,
            compra.IdProveedor,
            compra.IdUsuarioregistro,
            compra.Numerofacturaproveedor,
            new DateTimeOffset(DateTime.SpecifyKind(compra.Fechacompra, DateTimeKind.Utc)),
            compra.Totalcompra,
            compra.Observaciones);

    private static DetalleCompraResponse ToDetalleResponse(Detallecompra detalle) =>
        new(
            detalle.IdDetalle,
            detalle.IdCompra,
            detalle.IdMaterial,
            detalle.Cantidad,
            detalle.Costounitario,
            detalle.Subtotal);
}
