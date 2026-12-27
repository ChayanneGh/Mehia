using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
public sealed class FinanceController(IFinanceService service) : ControllerBase
{
    #region Facturas

    [HttpGet("api/facturas")]
    [Tags("Facturas")]
    [EndpointSummary("Obtiene las facturas")]
    [ProducesResponseType<IReadOnlyList<FacturaResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FacturaResponse>>> GetFacturas(CancellationToken ct) =>
        Ok(await service.GetFacturasAsync(ct));

    [HttpGet("api/facturas/{id:int}")]
    [Tags("Facturas")]
    [EndpointSummary("Obtiene una factura por ID")]
    [ProducesResponseType<FacturaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacturaResponse>> GetFacturaById(int id, CancellationToken ct) =>
        await service.GetFacturaByIdAsync(id, ct) is { } f ? Ok(f) : NotFound();

    [HttpPost("api/facturas")]
    [Tags("Facturas")]
    [EndpointSummary("Crea una factura")]
    [ProducesResponseType<FacturaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FacturaResponse>> CreateFactura(CreateFacturaRequest req, CancellationToken ct)
    {
        var f = await service.CreateFacturaAsync(req, ct);
        return CreatedAtAction(nameof(GetFacturaById), new { id = f.Id }, f);
    }

    [HttpPut("api/facturas/{id:int}")]
    [Tags("Facturas")]
    [EndpointSummary("Actualiza una factura")]
    [ProducesResponseType<FacturaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FacturaResponse>> UpdateFactura(int id, UpdateFacturaRequest req, CancellationToken ct) =>
        Ok(await service.UpdateFacturaAsync(id, req, ct));

    [HttpDelete("api/facturas/{id:int}")]
    [Tags("Facturas")]
    [EndpointSummary("Elimina una factura")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteFactura(int id, CancellationToken ct)
    {
        await service.DeleteFacturaAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Pagos

    [HttpGet("api/pagos")]
    [Tags("Pagos")]
    [EndpointSummary("Obtiene los pagos")]
    [ProducesResponseType<IReadOnlyList<PagoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PagoResponse>>> GetPagos(CancellationToken ct) =>
        Ok(await service.GetPagosAsync(ct));

    [HttpGet("api/pagos/{id:int}")]
    [Tags("Pagos")]
    [EndpointSummary("Obtiene un pago por ID")]
    [ProducesResponseType<PagoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagoResponse>> GetPagoById(int id, CancellationToken ct) =>
        await service.GetPagoByIdAsync(id, ct) is { } p ? Ok(p) : NotFound();

    [HttpPost("api/pagos")]
    [Tags("Pagos")]
    [EndpointSummary("Registra un pago")]
    [ProducesResponseType<PagoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagoResponse>> CreatePago(CreatePagoRequest req, CancellationToken ct)
    {
        var p = await service.CreatePagoAsync(req, ct);
        return CreatedAtAction(nameof(GetPagoById), new { id = p.Id }, p);
    }

    [HttpPut("api/pagos/{id:int}")]
    [Tags("Pagos")]
    [EndpointSummary("Actualiza un pago")]
    [ProducesResponseType<PagoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PagoResponse>> UpdatePago(int id, UpdatePagoRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePagoAsync(id, req, ct));

    [HttpDelete("api/pagos/{id:int}")]
    [Tags("Pagos")]
    [EndpointSummary("Elimina un pago")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePago(int id, CancellationToken ct)
    {
        await service.DeletePagoAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Cierres Fiscales

    [HttpGet("api/cierres-fiscales")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Obtiene los cierres fiscales")]
    [ProducesResponseType<IReadOnlyList<CierreFiscalResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CierreFiscalResponse>>> GetCierresFiscales(CancellationToken ct) =>
        Ok(await service.GetCierresFiscalesAsync(ct));

    [HttpGet("api/cierres-fiscales/{id:int}")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Obtiene un cierre fiscal por ID")]
    [ProducesResponseType<CierreFiscalResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CierreFiscalResponse>> GetCierreFiscalById(int id, CancellationToken ct) =>
        await service.GetCierreFiscalByIdAsync(id, ct) is { } c ? Ok(c) : NotFound();

    [HttpPost("api/cierres-fiscales")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Crea un cierre fiscal")]
    [ProducesResponseType<CierreFiscalResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CierreFiscalResponse>> CreateCierreFiscal(CreateCierreFiscalRequest req, CancellationToken ct)
    {
        var c = await service.CreateCierreFiscalAsync(req, ct);
        return CreatedAtAction(nameof(GetCierreFiscalById), new { id = c.Id }, c);
    }

    [HttpPut("api/cierres-fiscales/{id:int}")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Actualiza un cierre fiscal")]
    [ProducesResponseType<CierreFiscalResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CierreFiscalResponse>> UpdateCierreFiscal(int id, UpdateCierreFiscalRequest req, CancellationToken ct) =>
        Ok(await service.UpdateCierreFiscalAsync(id, req, ct));

    [HttpDelete("api/cierres-fiscales/{id:int}")]
    [Tags("CierresFiscales")]
    [EndpointSummary("Elimina un cierre fiscal")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCierreFiscal(int id, CancellationToken ct)
    {
        await service.DeleteCierreFiscalAsync(id, ct);
        return NoContent();
    }

    #endregion
}
