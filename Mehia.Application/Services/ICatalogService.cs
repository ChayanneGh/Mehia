using Mehia.Shared.DTOs.Catalogo;

namespace Mehia.Application.Services;

public interface ICatalogService
{
    Task<IReadOnlyList<CatalogProductResponse>> GetProductsAsync(CancellationToken cancellationToken);
    Task<CatalogProductResponse?> GetProductByIdAsync(int id, CancellationToken cancellationToken);
    Task<CatalogProductResponse> CreateProductAsync(CreateCatalogProductRequest request, CancellationToken cancellationToken);
    Task<CatalogProductResponse> UpdateProductAsync(int id, UpdateCatalogProductRequest request, CancellationToken cancellationToken);
    Task DeleteProductAsync(int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<WorkTypeResponse>> GetWorkTypesAsync(CancellationToken cancellationToken);
}
