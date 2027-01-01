using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;

namespace Mehia.Application.Services;

public interface IOrderService
{
    Task<PagedResult<CotizacionResponse>> GetCotizacionesAsync(PagedRequest page, int? clientId, QuoteStatus? status, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken);
    Task<CotizacionResponse?> GetCotizacionByIdAsync(int id, CancellationToken cancellationToken);
    Task<CotizacionResponse> CreateCotizacionAsync(CreateCotizacionRequest request, CancellationToken cancellationToken);
    Task<CotizacionResponse> UpdateCotizacionAsync(int id, UpdateCotizacionRequest request, CancellationToken cancellationToken);
    Task<CotizacionResponse> AnularCotizacionAsync(int id, AnnulRequest request, CancellationToken cancellationToken);

    Task<PagedResult<PedidoResponse>> GetPedidosAsync(PagedRequest page, int? clientId, OrderStatus? status, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken);
    Task<PedidoResponse?> GetPedidoByIdAsync(int id, CancellationToken cancellationToken);
    Task<PedidoResponse> CreatePedidoAsync(CreatePedidoRequest request, CancellationToken cancellationToken);
    Task<PedidoResponse> UpdatePedidoAsync(int id, UpdatePedidoRequest request, CancellationToken cancellationToken);
    Task<PedidoResponse> AnularPedidoAsync(int id, AnnulRequest request, CancellationToken cancellationToken);

    Task<PagedResult<PedidoAvanceResponse>> GetPedidoAvancesAsync(PagedRequest page, int? orderId, CancellationToken cancellationToken);
    Task<PedidoAvanceResponse?> GetPedidoAvanceByIdAsync(int id, CancellationToken cancellationToken);
    Task<PedidoAvanceResponse> CreatePedidoAvanceAsync(CreatePedidoAvanceRequest request, CancellationToken cancellationToken);
    Task<PedidoAvanceResponse> UpdatePedidoAvanceAsync(int id, UpdatePedidoAvanceRequest request, CancellationToken cancellationToken);
    Task DeletePedidoAvanceAsync(int id, CancellationToken cancellationToken);

    Task<PagedResult<PedidoMaterialResponse>> GetPedidoMaterialesAsync(PagedRequest page, int? orderId, int? materialId, CancellationToken cancellationToken);
    Task<PedidoMaterialResponse?> GetPedidoMaterialByIdAsync(int id, CancellationToken cancellationToken);
    Task<PedidoMaterialResponse> CreatePedidoMaterialAsync(CreatePedidoMaterialRequest request, CancellationToken cancellationToken);
    Task<PedidoMaterialResponse> UpdatePedidoMaterialAsync(int id, UpdatePedidoMaterialRequest request, CancellationToken cancellationToken);
    Task DeletePedidoMaterialAsync(int id, CancellationToken cancellationToken);
}
