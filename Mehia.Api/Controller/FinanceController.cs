using Mehia.Api.Security;
using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Mehia.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Admin)]
public sealed class FinanceController(IFinanceService service) : ControllerBase
{
    #region Facturas

    [HttpGet("api/facturas")]
    [Tags("Facturas")]
    [EndpointSummary("Obtiene las facturas (paginado, filtros: orderId, status, desde, hasta)")]
    [ProducesResponseType<PagedResult<FacturaResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<FacturaResponse>>> GetFacturas([FromQuery] PagedRequest page, [FromQuery] int? orderId, [FromQuery] Mehia.Shared.Enums.PaymentStatus? status, [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta, CancellationToken ct) =>
        Ok(await service.GetFacturasAsync(page, orderId, status, desde, hasta, ct));

    [HttpGet("api/facturas/{id:int}")]
    [Tags("Facturas")]
    [EndpointSummary("Obtiene una factura por ID")]
    [ProducesResponseType<FacturaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacturaResponse>> GetFacturaById(int id, CancellationToken ct)
    {
        var f = await service.GetFacturaByIdAsync(id, ct)
            ?? throw new NotFoundDomainException("La factura no existe.");
        return Ok(f);
    }

    [HttpPost("api/facturas")]
    [Tags("Facturas")]
    [EndpointSummary("Crea una factura")]
    [ProducesResponseType<FacturaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FacturaResponse>> CreateFactura(CreateFacturaRequest req, CancellationToken ct)
    {
        var f = await service.CreateFacturaAsync(req, ct);
        return CreatedAtAction(nameof(GetFacturaById), new { id = f.Id }, f);
    }

    [HttpPut("api/facturas/{id:int}")]
    [Tags("Facturas")]
    [EndpointSummary("Actualiza una factura (solo si no tiene pagos vigentes ni está anulada)")]
    [ProducesResponseType<FacturaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FacturaResponse>> UpdateFactura(int id, UpdateFacturaRequest req, CancellationToken ct) =>
        Ok(await service.UpdateFacturaAsync(id, req, ct));

    [HttpPost("api/facturas/{id:int}/anular")]
    [Tags("Facturas")]
    [EndpointSummary("Anula una factura con motivo (no se elimina físicamente)")]
    [ProducesResponseType<FacturaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<FacturaResponse>> AnularFactura(int id, AnnulRequest req, CancellationToken ct) =>
        Ok(await service.AnularFacturaAsync(id, req, ct));

    #endregion

    #region Pagos

    [HttpGet("api/pagos")]
    [Tags("Pagos")]
    [EndpointSummary("Obtiene los pagos (paginado, filtros: invoiceId, desde, hasta)")]
    [ProducesResponseType<PagedResult<PagoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<PagoResponse>>> GetPagos([FromQuery] PagedRequest page, [FromQuery] int? invoiceId, [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta, CancellationToken ct) =>
        Ok(await service.GetPagosAsync(page, invoiceId, desde, hasta, ct));

    [HttpGet("api/pagos/{id:int}")]
    [Tags("Pagos")]
    [EndpointSummary("Obtiene un pago por ID")]
    [ProducesResponseType<PagoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PagoResponse>> GetPagoById(int id, CancellationToken ct)
    {
        var p = await service.GetPagoByIdAsync(id, ct)
            ?? throw new NotFoundDomainException("El pago no existe.");
        return Ok(p);
    }

    [HttpPost("api/pagos")]
    [Tags("Pagos")]
    [EndpointSummary("Registra un pago")]
    [ProducesResponseType<PagoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PagoResponse>> CreatePago(CreatePagoRequest req, CancellationToken ct)
    {
        var p = await service.CreatePagoAsync(req, ct);
        return CreatedAtAction(nameof(GetPagoById), new { id = p.Id }, p);
    }

    [HttpPut("api/pagos/{id:int}")]
    [Tags("Pagos")]
    [EndpointSummary("Actualiza un pago vigente")]
    [ProducesResponseType<PagoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PagoResponse>> UpdatePago(int id, UpdatePagoRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePagoAsync(id, req, ct));

    [HttpPost("api/pagos/{id:int}/anular")]
    [Tags("Pagos")]
    [EndpointSummary("Anula un pago con motivo (no se elimina físicamente)")]
    [ProducesResponseType<PagoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PagoResponse>> AnularPago(int id, AnnulRequest req, CancellationToken ct) =>
        Ok(await service.AnularPagoAsync(id, req, ct));

    #endregion

    #region Cierres Fiscales

    [HttpGet("api/cierres-fiscales")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Obtiene los cierres fiscales (paginado, filtros: desde, hasta)")]
    [ProducesResponseType<PagedResult<CierreFiscalResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CierreFiscalResponse>>> GetCierresFiscales([FromQuery] PagedRequest page, [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta, CancellationToken ct) =>
        Ok(await service.GetCierresFiscalesAsync(page, desde, hasta, ct));

    [HttpGet("api/cierres-fiscales/{id:int}")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Obtiene un cierre fiscal por ID")]
    [ProducesResponseType<CierreFiscalResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CierreFiscalResponse>> GetCierreFiscalById(int id, CancellationToken ct)
    {
        var c = await service.GetCierreFiscalByIdAsync(id, ct)
            ?? throw new NotFoundDomainException("El cierre fiscal no existe.");
        return Ok(c);
    }

    [HttpPost("api/cierres-fiscales")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Emite un cierre fiscal; los totales se calculan desde facturas y pagos del periodo")]
    [ProducesResponseType<CierreFiscalResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CierreFiscalResponse>> CreateCierreFiscal(CreateCierreFiscalRequest req, CancellationToken ct)
    {
        var c = await service.CreateCierreFiscalAsync(req, ct);
        return CreatedAtAction(nameof(GetCierreFiscalById), new { id = c.Id }, c);
    }

    [HttpPost("api/cierres-fiscales/{id:int}/anular")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Anula un cierre fiscal con motivo; para corregirlo emita un cierre de ajuste")]
    [ProducesResponseType<CierreFiscalResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CierreFiscalResponse>> AnularCierreFiscal(int id, AnnulRequest req, CancellationToken ct) =>
        Ok(await service.AnularCierreFiscalAsync(id, req, ct));

    #endregion
}


