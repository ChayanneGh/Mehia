using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class InventoryService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : IInventoryService
{
    #region Materiales

    public async Task<PagedResult<MaterialResponse>> GetMaterialsAsync(PagedRequest page, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Materiales.AsNoTracking().OrderBy(m => m.Nombre);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize)
            .Select(m => new MaterialResponse(m.IdMaterial, m.Nombre, Enum.Parse<MaterialType>(m.Tipo), m.Unidadmedida, m.Stockactual, m.Costopromedio, m.Stockminimo))
            .ToListAsync(cancellationToken);
        return new PagedResult<MaterialResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            var material = new Materiale
            {
                Nombre = request.Name.Trim(),
                Tipo = request.Type.ToString(),
                Unidadmedida = request.UnitOfMeasure.Trim(),
                Stockactual = request.CurrentStock,
                Costopromedio = request.AverageCost,
                Stockminimo = request.MinimumStock
            };

            dbContext.Materiales.Add(material);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(material).ReloadAsync(cancellationToken);
            return ToMaterialResponse(material);
        });
    }

    public async Task<MaterialResponse> UpdateMaterialAsync(int id, UpdateMaterialRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            // El token de concurrencia xmin evita last-write-wins entre editores.
            var material = await dbContext.Materiales
                .FirstOrDefaultAsync(m => m.IdMaterial == id, cancellationToken)
                ?? throw new NotFoundDomainException("El material no existe.");

            material.Nombre = request.Name.Trim();
            material.Tipo = request.Type.ToString();
            material.Unidadmedida = request.UnitOfMeasure.Trim();
            material.Stockminimo = request.MinimumStock;

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(material).ReloadAsync(cancellationToken);
            return ToMaterialResponse(material);
        });
    }

    public async Task DeleteMaterialAsync(int id, CancellationToken cancellationToken)
    {
        await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            var material = await dbContext.Materiales
                .FirstOrDefaultAsync(m => m.IdMaterial == id, cancellationToken)
                ?? throw new NotFoundDomainException("El material no existe.");

            var hasMovements = await dbContext.Detallecompras.AnyAsync(d => d.IdMaterial == id, cancellationToken)
                || await dbContext.Pedidomateriales.AnyAsync(pm => pm.IdMaterial == id, cancellationToken);
            if (hasMovements)
                throw new ConflictDomainException("El material tiene compras o consumos registrados y no se puede eliminar.");

            dbContext.Materiales.Remove(material);
            await dbContext.SaveChangesAsync(cancellationToken);
        });
    }

    #endregion

    #region Compras de Materiales

    public async Task<PagedResult<CompraMaterialResponse>> GetComprasAsync(PagedRequest page, int? supplierId, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Compramaterials.AsNoTracking().AsQueryable();
        if (supplierId.HasValue) query = query.Where(c => c.IdProveedor == supplierId.Value);
        if (desde.HasValue) query = query.Where(c => c.Fechacompra >= desde.Value.UtcDateTime);
        if (hasta.HasValue) query = query.Where(c => c.Fechacompra <= hasta.Value.UtcDateTime);
        query = query.OrderByDescending(c => c.Fechacompra);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToCompraResponse).ToList();
        return new PagedResult<CompraMaterialResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            await EnsureProveedorActivoAsync(dbContext, request.SupplierId, cancellationToken);
            await EnsureUsuarioActivoAsync(dbContext, request.RegisteredByUserId, cancellationToken);

            var compra = new Compramaterial
            {
                IdProveedor = request.SupplierId,
                IdUsuarioregistro = request.RegisteredByUserId,
                Numerofacturaproveedor = request.SupplierInvoiceNumber?.Trim(),
                Fechacompra = (request.PurchasedAt ?? DateTimeOffset.UtcNow).UtcDateTime,
                Totalcompra = 0, // lo calcula el trigger sobre detallecompra
                Observaciones = request.Notes?.Trim()
            };

            dbContext.Compramaterials.Add(compra);
            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToCompraResponse(compra);
        });
    }

    public async Task<CompraMaterialResponse> UpdateCompraAsync(int id, UpdateCompraMaterialRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var compra = await dbContext.Compramaterials
                .FirstOrDefaultAsync(c => c.IdCompra == id, cancellationToken)
                ?? throw new NotFoundDomainException("La compra de material no existe.");

            await EnsureProveedorActivoAsync(dbContext, request.SupplierId, cancellationToken);
            await EnsureUsuarioActivoAsync(dbContext, request.RegisteredByUserId, cancellationToken);

            compra.IdProveedor = request.SupplierId;
            compra.IdUsuarioregistro = request.RegisteredByUserId;
            compra.Numerofacturaproveedor = request.SupplierInvoiceNumber?.Trim();
            if (request.PurchasedAt.HasValue)
                compra.Fechacompra = request.PurchasedAt.Value.UtcDateTime;
            compra.Observaciones = request.Notes?.Trim();

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(compra).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToCompraResponse(compra);
        });
    }

    public async Task DeleteCompraAsync(int id, CancellationToken cancellationToken)
    {
        await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var compra = await dbContext.Compramaterials
                .FirstOrDefaultAsync(c => c.IdCompra == id, cancellationToken)
                ?? throw new NotFoundDomainException("La compra de material no existe.");

            // El borrado en cascada de las líneas dispara los triggers que revierten el stock.
            var detalles = await dbContext.Detallecompras
                .Where(d => d.IdCompra == id)
                .ToListAsync(cancellationToken);
            foreach (var detalle in detalles)
            {
                await EnsureStockDisponibleParaRevertirAsync(dbContext, detalle.IdMaterial, detalle.Cantidad, cancellationToken);
            }

            dbContext.Compramaterials.Remove(compra);
            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        });
    }

    #endregion

    #region Detalle de Compras

    public async Task<PagedResult<DetalleCompraResponse>> GetDetallesCompraAsync(PagedRequest page, int? purchaseId, int? materialId, CancellationToken cancellationToken)
    {
        if (!purchaseId.HasValue)
            throw new ArgumentException("El identificador de la compra (purchaseId) es obligatorio para listar sus detalles.");

        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Detallecompras.AsNoTracking().AsQueryable();
        query = query.Where(d => d.IdCompra == purchaseId.Value);
        if (materialId.HasValue) query = query.Where(d => d.IdMaterial == materialId.Value);
        query = query.OrderBy(d => d.IdDetalle);
        var total = await query.CountAsync(cancellationToken);
        var items = (await query.Skip((page.NormalizedPage - 1) * page.NormalizedPageSize).Take(page.NormalizedPageSize).ToListAsync(cancellationToken))
            .Select(ToDetalleResponse).ToList();
        return new PagedResult<DetalleCompraResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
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
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            await EnsureCompraExistsAsync(dbContext, request.PurchaseId, cancellationToken);
            await EnsureMaterialExistsAsync(dbContext, request.MaterialId, cancellationToken);

            var detalle = new Detallecompra
            {
                IdCompra = request.PurchaseId,
                IdMaterial = request.MaterialId,
                Cantidad = request.Quantity,
                Costounitario = request.UnitCost
            };

            dbContext.Detallecompras.Add(detalle);
            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(detalle).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToDetalleResponse(detalle);
        });
    }

    public async Task<DetalleCompraResponse> UpdateDetalleCompraAsync(int id, UpdateDetalleCompraRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var detalle = await dbContext.Detallecompras
                .FirstOrDefaultAsync(d => d.IdDetalle == id, cancellationToken)
                ?? throw new NotFoundDomainException("El detalle de compra no existe.");

            await EnsureCompraExistsAsync(dbContext, request.PurchaseId, cancellationToken);
            await EnsureMaterialExistsAsync(dbContext, request.MaterialId, cancellationToken);

            if (detalle.IdMaterial == request.MaterialId && request.Quantity < detalle.Cantidad)
            {
                await EnsureStockDisponibleParaRevertirAsync(
                    dbContext, detalle.IdMaterial, detalle.Cantidad - request.Quantity, cancellationToken);
            }

            detalle.IdCompra = request.PurchaseId;
            detalle.IdMaterial = request.MaterialId;
            detalle.Cantidad = request.Quantity;
            detalle.Costounitario = request.UnitCost;

            await dbContext.SaveChangesAsync(cancellationToken);
            await dbContext.Entry(detalle).ReloadAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
            return ToDetalleResponse(detalle);
        });
    }

    public async Task DeleteDetalleCompraAsync(int id, CancellationToken cancellationToken)
    {
        await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await using var tx = await PostgresErrorTranslator.BeginBusinessTransactionAsync(dbContext, cancellationToken);
            var detalle = await dbContext.Detallecompras
                .FirstOrDefaultAsync(d => d.IdDetalle == id, cancellationToken)
                ?? throw new NotFoundDomainException("El detalle de compra no existe.");

            await EnsureStockDisponibleParaRevertirAsync(dbContext, detalle.IdMaterial, detalle.Cantidad, cancellationToken);

            dbContext.Detallecompras.Remove(detalle);
            await dbContext.SaveChangesAsync(cancellationToken);
            await tx.CommitAsync(cancellationToken);
        });
    }

    #endregion

    private static async Task EnsureStockDisponibleParaRevertirAsync(
        DB_MehiaDbContext dbContext, int materialId, decimal cantidad, CancellationToken cancellationToken)
    {
        var material = await dbContext.Materiales
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.IdMaterial == materialId, cancellationToken);
        if (material is not null && material.Stockactual < cantidad)
            throw new ConflictDomainException(
                $"No se puede revertir {cantidad} unidades del material '{material.Nombre}': solo hay {material.Stockactual} en stock.");
    }

    private static async Task EnsureProveedorActivoAsync(DB_MehiaDbContext dbContext, int supplierId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Proveedores.AnyAsync(p => p.IdProveedor == supplierId && p.Activo, cancellationToken))
            throw new NotFoundDomainException("El proveedor especificado no existe o está inactivo.");
    }

    private static async Task EnsureUsuarioActivoAsync(DB_MehiaDbContext dbContext, int userId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Usuarios.AnyAsync(u => u.IdUsuario == userId && u.Activo, cancellationToken))
            throw new NotFoundDomainException("El usuario especificado no existe o está inactivo.");
    }

    private static async Task EnsureCompraExistsAsync(DB_MehiaDbContext dbContext, int purchaseId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Compramaterials.AnyAsync(c => c.IdCompra == purchaseId, cancellationToken))
            throw new NotFoundDomainException("La compra especificada no existe.");
    }

    private static async Task EnsureMaterialExistsAsync(DB_MehiaDbContext dbContext, int materialId, CancellationToken cancellationToken)
    {
        if (!await dbContext.Materiales.AnyAsync(m => m.IdMaterial == materialId, cancellationToken))
            throw new NotFoundDomainException("El material especificado no existe.");
    }

    private static MaterialResponse ToMaterialResponse(Materiale material) =>
        new(
            material.IdMaterial,
            material.Nombre,
            Enum.Parse<MaterialType>(material.Tipo),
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
