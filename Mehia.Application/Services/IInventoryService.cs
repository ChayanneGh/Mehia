using Mehia.Shared.DTOs;

namespace Mehia.Application.Services;

public interface IInventoryService
{
    Task<IReadOnlyList<MaterialResponse>> GetMaterialsAsync(CancellationToken cancellationToken);
    Task<MaterialResponse?> GetMaterialByIdAsync(int id, CancellationToken cancellationToken);
    Task<MaterialResponse> CreateMaterialAsync(CreateMaterialRequest request, CancellationToken cancellationToken);
    Task<MaterialResponse> UpdateMaterialAsync(int id, UpdateMaterialRequest request, CancellationToken cancellationToken);
    Task DeleteMaterialAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<CompraMaterialResponse>> GetComprasAsync(CancellationToken cancellationToken);
    Task<CompraMaterialResponse?> GetCompraByIdAsync(int id, CancellationToken cancellationToken);
    Task<CompraMaterialResponse> CreateCompraAsync(CreateCompraMaterialRequest request, CancellationToken cancellationToken);
    Task<CompraMaterialResponse> UpdateCompraAsync(int id, UpdateCompraMaterialRequest request, CancellationToken cancellationToken);
    Task DeleteCompraAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<DetalleCompraResponse>> GetDetallesCompraAsync(CancellationToken cancellationToken);
    Task<DetalleCompraResponse?> GetDetalleCompraByIdAsync(int id, CancellationToken cancellationToken);
    Task<DetalleCompraResponse> CreateDetalleCompraAsync(CreateDetalleCompraRequest request, CancellationToken cancellationToken);
    Task<DetalleCompraResponse> UpdateDetalleCompraAsync(int id, UpdateDetalleCompraRequest request, CancellationToken cancellationToken);
    Task DeleteDetalleCompraAsync(int id, CancellationToken cancellationToken);
}
