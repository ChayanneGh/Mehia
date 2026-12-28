using Mehia.Domain.Exceptions;
using Mehia.Infrastructure.Data;
using Mehia.Infrastructure.Models;
using Mehia.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace Mehia.Application.Services;

public sealed class CatalogService(IDbContextFactory<DB_MehiaDbContext> contextFactory) : ICatalogService
{
    public async Task<IReadOnlyList<CatalogProductResponse>> GetProductsAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var products = await dbContext.Catalogoproductos
            .AsNoTracking()
            .Include(product => product.IdTipotrabajoNavigation)
            .OrderBy(product => product.Nombre)
            .ToListAsync(cancellationToken);

        return products.Select(ToResponse).ToList();
    }

    public async Task<CatalogProductResponse?> GetProductByIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var product = await dbContext.Catalogoproductos
            .AsNoTracking()
            .Include(item => item.IdTipotrabajoNavigation)
            .FirstOrDefaultAsync(item => item.IdProducto == id, cancellationToken);

        return product is null ? null : ToResponse(product);
    }

    public async Task<CatalogProductResponse> CreateProductAsync(CreateCatalogProductRequest request, CancellationToken cancellationToken)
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

        await dbContext.Entry(product).Reference(item => item.IdTipotrabajoNavigation).LoadAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task<CatalogProductResponse> UpdateProductAsync(int id, UpdateCatalogProductRequest request, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var product = await dbContext.Catalogoproductos
            .Include(item => item.IdTipotrabajoNavigation)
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
        await dbContext.Entry(product).Reference(item => item.IdTipotrabajoNavigation).LoadAsync(cancellationToken);
        return ToResponse(product);
    }

    public async Task DeleteProductAsync(int id, CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        var product = await dbContext.Catalogoproductos
            .Include(item => item.Cotizaciones)
            .FirstOrDefaultAsync(item => item.IdProducto == id, cancellationToken)
            ?? throw new NotFoundDomainException("El producto del catálogo no existe.");

        if (product.Cotizaciones.Count > 0)
            throw new ConflictDomainException("No se puede eliminar un producto asociado a cotizaciones.");

        dbContext.Catalogoproductos.Remove(product);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<WorkTypeResponse>> GetWorkTypesAsync(CancellationToken cancellationToken)
    {
        await using var dbContext = await contextFactory.CreateDbContextAsync(cancellationToken);
        return await dbContext.Tipostrabajos
            .AsNoTracking()
            .OrderBy(workType => workType.Nombre)
            .Select(workType => new WorkTypeResponse(
                workType.IdTipotrabajo,
                workType.Nombre,
                workType.Porcentajedesperdiciobase,
                workType.Porcentajemargenbase,
                workType.Nivelcomplejidad,
                workType.Requierecostoriesgopordefecto,
                workType.Costoriesgosugerido))
            .ToListAsync(cancellationToken);
    }

    private static async Task EnsureWorkTypeExistsAsync(DB_MehiaDbContext dbContext, int workTypeId, CancellationToken cancellationToken)
    {
        var exists = await dbContext.Tipostrabajos
            .AsNoTracking()
            .AnyAsync(workType => workType.IdTipotrabajo == workTypeId, cancellationToken);

        if (!exists)
            throw new NotFoundDomainException("El tipo de trabajo no existe.");
    }

    private static CatalogProductResponse ToResponse(Catalogoproducto product)
    {
        return new CatalogProductResponse(
            product.IdProducto,
            product.IdTipotrabajo,
            product.IdTipotrabajoNavigation.Nombre,
            product.Nombre,
            product.Descripcion,
            product.Preciobaseestimado,
            product.Tiempoestimadodias,
            product.Imagenurl,
            product.Visibleenweb);
    }
}
