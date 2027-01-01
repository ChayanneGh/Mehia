using Mehia.Shared.DTOs;
using Mehia.Shared.Enums;

namespace Mehia.Application.Services;

public interface IFinanceService
{
    Task<PagedResult<FacturaResponse>> GetFacturasAsync(PagedRequest page, int? orderId, PaymentStatus? status, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken);
    Task<FacturaResponse?> GetFacturaByIdAsync(int id, CancellationToken cancellationToken);
    Task<FacturaResponse> CreateFacturaAsync(CreateFacturaRequest request, CancellationToken cancellationToken);
    Task<FacturaResponse> UpdateFacturaAsync(int id, UpdateFacturaRequest request, CancellationToken cancellationToken);
    Task<FacturaResponse> AnularFacturaAsync(int id, AnnulRequest request, CancellationToken cancellationToken);

    Task<PagedResult<PagoResponse>> GetPagosAsync(PagedRequest page, int? invoiceId, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken);
    Task<PagoResponse?> GetPagoByIdAsync(int id, CancellationToken cancellationToken);
    Task<PagoResponse> CreatePagoAsync(CreatePagoRequest request, CancellationToken cancellationToken);
    Task<PagoResponse> UpdatePagoAsync(int id, UpdatePagoRequest request, CancellationToken cancellationToken);
    Task<PagoResponse> AnularPagoAsync(int id, AnnulRequest request, CancellationToken cancellationToken);

    Task<PagedResult<CierreFiscalResponse>> GetCierresFiscalesAsync(PagedRequest page, DateTimeOffset? desde, DateTimeOffset? hasta, CancellationToken cancellationToken);
    Task<CierreFiscalResponse?> GetCierreFiscalByIdAsync(int id, CancellationToken cancellationToken);
    Task<CierreFiscalResponse> CreateCierreFiscalAsync(CreateCierreFiscalRequest request, CancellationToken cancellationToken);
    Task<CierreFiscalResponse> AnularCierreFiscalAsync(int id, AnnulRequest request, CancellationToken cancellationToken);
}
