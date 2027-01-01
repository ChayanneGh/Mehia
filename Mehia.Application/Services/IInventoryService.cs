using Mehia.Shared.DTOs;

namespace Mehia.Application.Services;

public interface IInventoryService
{
    Task<PagedResult<MaterialResponse>> GetMaterialsAsync(PagedRequest page, CancellationToken cancellationToken);
    Task<MaterialResponse?> GetMaterialByIdAsync(int id, CancellationToken cancellationToken);
    Task<MaterialResponse> CreateMaterialAsync(CreateMaterialRequest request, CancellationToken cancellationToken);
    Task<MaterialResponse> UpdateMaterialAsync(int id, UpdateMaterialRequest request, CancellationToken cancellationToken);
    Task DeleteMaterialAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<CompraMaterialResponse>> GetComprasAsync(PagedRequest page, int? supplierId, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken);
    Task<CompraMaterialResponse?> GetCompraByIdAsync(int id, CancellationToken cancellationToken);
    Task<CompraMaterialResponse> CreateCompraAsync(CreateCompraMaterialRequest request, CancellationToken cancellationToken);
    Task<CompraMaterialResponse> UpdateCompraAsync(int id, UpdateCompraMaterialRequest request, CancellationToken cancellationToken);
    Task DeleteCompraAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<DetalleCompraResponse>> GetDetallesCompraAsync(PagedRequest page, int? purchaseId, int? materialId, CancellationToken cancellationToken);
    Task<DetalleCompraResponse?> GetDetalleCompraByIdAsync(int id, CancellationToken cancellationToken);
    Task<DetalleCompraResponse> CreateDetalleCompraAsync(CreateDetalleCompraRequest request, CancellationToken cancellationToken);
    Task<DetalleCompraResponse> UpdateDetalleCompraAsync(int id, UpdateDetalleCompraRequest request, CancellationToken cancellationToken);
    Task DeleteDetalleCompraAsync(int id, CancellationToken cancellationToken);
}
