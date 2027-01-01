using Mehia.Shared.DTOs;

namespace Mehia.Application.Services;

public interface ICatalogService
{
    Task<PagedResult<CatalogProductResponse>> GetPublicProductsAsync(PagedRequest page, CancellationToken cancellationToken);
    Task<CatalogProductResponse?> GetPublicProductByIdAsync(int id, CancellationToken cancellationToken);
    Task<PagedResult<CatalogProductResponse>> GetProductsAsync(PagedRequest page, CancellationToken cancellationToken);
    Task<CatalogProductResponse?> GetProductByIdAsync(int id, CancellationToken cancellationToken);
    Task<CatalogProductResponse> CreateProductAsync(CreateCatalogProductRequest request, CancellationToken cancellationToken);
    Task<CatalogProductResponse> UpdateProductAsync(int id, UpdateCatalogProductRequest request, CancellationToken cancellationToken);
    Task DeleteProductAsync(int id, CancellationToken cancellationToken);
    Task<PagedResult<WorkTypeResponse>> GetWorkTypesAsync(PagedRequest page, CancellationToken cancellationToken);
}
