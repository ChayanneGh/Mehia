using Mehia.Shared.DTOs;

namespace Mehia.Application.Services;

public interface IOrderService
{
    Task<IReadOnlyList<CotizacionResponse>> GetCotizacionesAsync(CancellationToken cancellationToken);
    Task<CotizacionResponse?> GetCotizacionByIdAsync(int id, CancellationToken cancellationToken);
    Task<CotizacionResponse> CreateCotizacionAsync(CreateCotizacionRequest request, CancellationToken cancellationToken);
    Task<CotizacionResponse> UpdateCotizacionAsync(int id, UpdateCotizacionRequest request, CancellationToken cancellationToken);
    Task DeleteCotizacionAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PedidoResponse>> GetPedidosAsync(CancellationToken cancellationToken);
    Task<PedidoResponse?> GetPedidoByIdAsync(int id, CancellationToken cancellationToken);
    Task<PedidoResponse> CreatePedidoAsync(CreatePedidoRequest request, CancellationToken cancellationToken);
    Task<PedidoResponse> UpdatePedidoAsync(int id, UpdatePedidoRequest request, CancellationToken cancellationToken);
    Task DeletePedidoAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PedidoAvanceResponse>> GetPedidoAvancesAsync(CancellationToken cancellationToken);
    Task<PedidoAvanceResponse?> GetPedidoAvanceByIdAsync(int id, CancellationToken cancellationToken);
    Task<PedidoAvanceResponse> CreatePedidoAvanceAsync(CreatePedidoAvanceRequest request, CancellationToken cancellationToken);
    Task<PedidoAvanceResponse> UpdatePedidoAvanceAsync(int id, UpdatePedidoAvanceRequest request, CancellationToken cancellationToken);
    Task DeletePedidoAvanceAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PedidoMaterialResponse>> GetPedidoMaterialesAsync(CancellationToken cancellationToken);
    Task<PedidoMaterialResponse?> GetPedidoMaterialByIdAsync(int id, CancellationToken cancellationToken);
    Task<PedidoMaterialResponse> CreatePedidoMaterialAsync(CreatePedidoMaterialRequest request, CancellationToken cancellationToken);
    Task<PedidoMaterialResponse> UpdatePedidoMaterialAsync(int id, UpdatePedidoMaterialRequest request, CancellationToken cancellationToken);
    Task DeletePedidoMaterialAsync(int id, CancellationToken cancellationToken);
}
