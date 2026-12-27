using Mehia.Shared.DTOs;

namespace Mehia.Application.Services;

public interface IFinanceService
{
    Task<IReadOnlyList<FacturaResponse>> GetFacturasAsync(CancellationToken cancellationToken);
    Task<FacturaResponse?> GetFacturaByIdAsync(int id, CancellationToken cancellationToken);
    Task<FacturaResponse> CreateFacturaAsync(CreateFacturaRequest request, CancellationToken cancellationToken);
    Task<FacturaResponse> UpdateFacturaAsync(int id, UpdateFacturaRequest request, CancellationToken cancellationToken);
    Task DeleteFacturaAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<PagoResponse>> GetPagosAsync(CancellationToken cancellationToken);
    Task<PagoResponse?> GetPagoByIdAsync(int id, CancellationToken cancellationToken);
    Task<PagoResponse> CreatePagoAsync(CreatePagoRequest request, CancellationToken cancellationToken);
    Task<PagoResponse> UpdatePagoAsync(int id, UpdatePagoRequest request, CancellationToken cancellationToken);
    Task DeletePagoAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<CierreFiscalResponse>> GetCierresFiscalesAsync(CancellationToken cancellationToken);
    Task<CierreFiscalResponse?> GetCierreFiscalByIdAsync(int id, CancellationToken cancellationToken);
    Task<CierreFiscalResponse> CreateCierreFiscalAsync(CreateCierreFiscalRequest request, CancellationToken cancellationToken);
    Task<CierreFiscalResponse> UpdateCierreFiscalAsync(int id, UpdateCierreFiscalRequest request, CancellationToken cancellationToken);
    Task DeleteCierreFiscalAsync(int id, CancellationToken cancellationToken);
}
