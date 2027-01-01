using System.Linq.Expressions;
using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class CatalogService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : ICatalogService
{
    private static Expression<Func<Catalogoproducto, CatalogProductResponse>> Projection => product =>
        new CatalogProductResponse(
            product.IdProducto,
            product.IdTipotrabajo,
            product.IdTipotrabajoNavigation.Nombre,
            product.Nombre,
            product.Descripcion,
            product.Preciobaseestimado,
            product.Tiempoestimadodias,
            product.Imagenurl,
            product.Visibleenweb);

    public async Task<PagedResult<CatalogProductResponse>> GetPublicProductsAsync(PagedRequest page, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Catalogoproductos
            .AsNoTracking()
            .Where(product => product.Visibleenweb)
            .OrderBy(product => product.Nombre);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page.NormalizedPage - 1) * page.NormalizedPageSize)
            .Take(page.NormalizedPageSize)
            .Select(Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<CatalogProductResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
    }

    public async Task<CatalogProductResponse?> GetPublicProductByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Catalogoproductos
            .AsNoTracking()
            .Where(item => item.IdProducto == id && item.Visibleenweb)
            .Select(Projection)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<PagedResult<CatalogProductResponse>> GetProductsAsync(PagedRequest page, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Catalogoproductos
            .AsNoTracking()
            .OrderBy(product => product.Nombre);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page.NormalizedPage - 1) * page.NormalizedPageSize)
            .Take(page.NormalizedPageSize)
            .Select(Projection)
            .ToListAsync(cancellationToken);

        return new PagedResult<CatalogProductResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
    }

    public async Task<CatalogProductResponse?> GetProductByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Catalogoproductos
            .AsNoTracking()
            .Where(item => item.IdProducto == id)
            .Select(Projection)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<CatalogProductResponse> CreateProductAsync(CreateCatalogProductRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            await EnsureWorkTypeExistsAsync(dbContext, request.WorkTypeId, cancellationToken);

            var product = new Catalogoproducto
            {
                IdTipotrabajo = request.WorkTypeId,
                Nombre = request.Name.Trim(),
                Descripcion = request.Description?.Trim(),
                Preciobaseestimado = request.EstimatedBasePrice,
                Tiempoestimadodias = request.EstimatedTimeDays,
                Imagenurl = request.ImageUrl?.Trim(),
                Visibleenweb = request.VisibleOnWeb
            };

            dbContext.Catalogoproductos.Add(product);
            await dbContext.SaveChangesAsync(cancellationToken);

            return await dbContext.Catalogoproductos
                .AsNoTracking()
                .Where(item => item.IdProducto == product.IdProducto)
                .Select(Projection)
                .FirstAsync(cancellationToken);
        });
    }

    public async Task<CatalogProductResponse> UpdateProductAsync(int id, UpdateCatalogProductRequest request, CancellationToken cancellationToken)
    {
        return await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            var product = await dbContext.Catalogoproductos
                .FirstOrDefaultAsync(item => item.IdProducto == id, cancellationToken)
                ?? throw new NotFoundDomainException("El producto del catálogo no existe.");

            await EnsureWorkTypeExistsAsync(dbContext, request.WorkTypeId, cancellationToken);

            product.IdTipotrabajo = request.WorkTypeId;
            product.Nombre = request.Name.Trim();
            product.Descripcion = request.Description?.Trim();
            product.Preciobaseestimado = request.EstimatedBasePrice;
            product.Tiempoestimadodias = request.EstimatedTimeDays;
            product.Imagenurl = request.ImageUrl?.Trim();
            product.Visibleenweb = request.VisibleOnWeb;

            await dbContext.SaveChangesAsync(cancellationToken);

            return await dbContext.Catalogoproductos
                .AsNoTracking()
                .Where(item => item.IdProducto == id)
                .Select(Projection)
                .FirstAsync(cancellationToken);
        });
    }

    public async Task DeleteProductAsync(int id, CancellationToken cancellationToken)
    {
        await PostgresErrorTranslator.ExecuteAsync(async () =>
        {
            await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
            var product = await dbContext.Catalogoproductos
                .FirstOrDefaultAsync(item => item.IdProducto == id, cancellationToken)
                ?? throw new NotFoundDomainException("El producto del catálogo no existe.");

            if (await dbContext.Cotizaciones.AnyAsync(c => c.IdProducto == id, cancellationToken))
                throw new ConflictDomainException("No se puede eliminar un producto asociado a cotizaciones.");

            dbContext.Catalogoproductos.Remove(product);
            await dbContext.SaveChangesAsync(cancellationToken);
        });
    }

    public async Task<PagedResult<WorkTypeResponse>> GetWorkTypesAsync(PagedRequest page, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var query = dbContext.Tipostrabajos
            .AsNoTracking()
            .OrderBy(workType => workType.Nombre);

        var total = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page.NormalizedPage - 1) * page.NormalizedPageSize)
            .Take(page.NormalizedPageSize)
            .Select(workType => new WorkTypeResponse(
                workType.IdTipotrabajo,
                workType.Nombre,
                workType.Porcentajedesperdiciobase,
                workType.Porcentajemargenbase,
                workType.Nivelcomplejidad,
                workType.Requierecostoriesgopordefecto,
                workType.Costoriesgosugerido))
            .ToListAsync(cancellationToken);

        return new PagedResult<WorkTypeResponse>(items, page.NormalizedPage, page.NormalizedPageSize, total);
    }

    private static async Task EnsureWorkTypeExistsAsync(DB_MehiaDbContext dbContext, int workTypeId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Tipostrabajos
            .AsNoTracking()
            .AnyAsync(workType => workType.IdTipotrabajo == workTypeId, cancellationToken);

        if (!exists)
            throw new NotFoundDomainException("El tipo de trabajo no existe.");
    }
}
