using Mehia.Api.Security;
using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Mehia.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Staff)]
public sealed class InventoryController(IInventoryService service) : ControllerBase
{
    [HttpGet("api/materiales")]
    [Tags("Materiales")]
    [EndpointSummary("Obtiene los materiales (paginado)")]
    [ProducesResponseType<PagedResult<MaterialResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<MaterialResponse>>> GetMateriales([FromQuery] PagedRequest page, CancellationToken ct) =>
        Ok(await service.GetMaterialsAsync(page, ct));

    [HttpGet("api/materiales/{id:int}")]
    [Tags("Materiales")]
    [EndpointSummary("Obtiene un material por ID")]
    [ProducesResponseType<MaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaterialResponse>> GetMaterialById(int id, CancellationToken ct) =>
        Ok(await service.GetMaterialByIdAsync(id, ct) ?? throw new NotFoundDomainException("El material no existe."));

    [HttpPost("api/materiales")]
    [Tags("Materiales")]
    [EndpointSummary("Crea un material")]
    [ProducesResponseType<MaterialResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaterialResponse>> CreateMaterial(CreateMaterialRequest req, CancellationToken ct)
    {
        var m = await service.CreateMaterialAsync(req, ct);
        return CreatedAtAction(nameof(GetMaterialById), new { id = m.Id }, m);
    }

    [HttpPut("api/materiales/{id:int}")]
    [Tags("Materiales")]
    [EndpointSummary("Actualiza un material")]
    [ProducesResponseType<MaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MaterialResponse>> UpdateMaterial(int id, UpdateMaterialRequest req, CancellationToken ct) =>
        Ok(await service.UpdateMaterialAsync(id, req, ct));

    [HttpDelete("api/materiales/{id:int}")]
    [Tags("Materiales")]
    [EndpointSummary("Elimina un material (si no tiene movimientos)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteMaterial(int id, CancellationToken ct)
    {
        await service.DeleteMaterialAsync(id, ct);
        return NoContent();
    }

    [HttpGet("api/compras-materiales")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Obtiene compras de materiales (paginado, filtros: supplierId, desde, hasta)")]
    [ProducesResponseType<PagedResult<CompraMaterialResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CompraMaterialResponse>>> GetComprasMateriales([FromQuery] PagedRequest page, [FromQuery] int? supplierId, [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta, CancellationToken ct) =>
        Ok(await service.GetComprasAsync(page, supplierId, desde, hasta, ct));

    [HttpGet("api/compras-materiales/{id:int}")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Obtiene una compra por ID")]
    [ProducesResponseType<CompraMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompraMaterialResponse>> GetCompraMaterialById(int id, CancellationToken ct) =>
        Ok(await service.GetCompraByIdAsync(id, ct) ?? throw new NotFoundDomainException("La compra de material no existe."));

    [HttpPost("api/compras-materiales")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Crea una compra de materiales")]
    [ProducesResponseType<CompraMaterialResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompraMaterialResponse>> CreateCompraMaterial(CreateCompraMaterialRequest req, CancellationToken ct)
    {
        var c = await service.CreateCompraAsync(req, ct);
        return CreatedAtAction(nameof(GetCompraMaterialById), new { id = c.Id }, c);
    }

    [HttpPut("api/compras-materiales/{id:int}")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Actualiza una compra de materiales")]
    [ProducesResponseType<CompraMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CompraMaterialResponse>> UpdateCompraMaterial(int id, UpdateCompraMaterialRequest req, CancellationToken ct) =>
        Ok(await service.UpdateCompraAsync(id, req, ct));

    [HttpDelete("api/compras-materiales/{id:int}")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Elimina una compra de materiales (revierte stock)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCompraMaterial(int id, CancellationToken ct)
    {
        await service.DeleteCompraAsync(id, ct);
        return NoContent();
    }

    [HttpGet("api/detalles-compra")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Obtiene detalles de una compra (paginado; purchaseId obligatorio, materialId opcional)")]
    [ProducesResponseType<PagedResult<DetalleCompraResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<DetalleCompraResponse>>> GetDetallesCompra([FromQuery] PagedRequest page, [FromQuery] int? purchaseId, [FromQuery] int? materialId, CancellationToken ct) =>
        Ok(await service.GetDetallesCompraAsync(page, purchaseId, materialId, ct));

    [HttpGet("api/compras-materiales/{purchaseId:int}/detalles")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Obtiene las lineas de una compra especifica (paginado)")]
    [ProducesResponseType<PagedResult<DetalleCompraResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<DetalleCompraResponse>>> GetDetallesByCompra(int purchaseId, [FromQuery] PagedRequest page, [FromQuery] int? materialId, CancellationToken ct) =>
        Ok(await service.GetDetallesCompraAsync(page, purchaseId, materialId, ct));

    [HttpGet("api/detalles-compra/{id:int}")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Obtiene un detalle de compra por ID")]
    [ProducesResponseType<DetalleCompraResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DetalleCompraResponse>> GetDetalleCompraById(int id, CancellationToken ct) =>
        Ok(await service.GetDetalleCompraByIdAsync(id, ct) ?? throw new NotFoundDomainException("El detalle de compra no existe."));

    [HttpPost("api/detalles-compra")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Crea un detalle de compra (ajusta stock/costo promedio)")]
    [ProducesResponseType<DetalleCompraResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DetalleCompraResponse>> CreateDetalleCompra(CreateDetalleCompraRequest req, CancellationToken ct)
    {
        var d = await service.CreateDetalleCompraAsync(req, ct);
        return CreatedAtAction(nameof(GetDetalleCompraById), new { id = d.Id }, d);
    }

    [HttpPut("api/detalles-compra/{id:int}")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Actualiza un detalle de compra")]
    [ProducesResponseType<DetalleCompraResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DetalleCompraResponse>> UpdateDetalleCompra(int id, UpdateDetalleCompraRequest req, CancellationToken ct) =>
        Ok(await service.UpdateDetalleCompraAsync(id, req, ct));

    [HttpDelete("api/detalles-compra/{id:int}")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Elimina un detalle de compra (revierte stock)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteDetalleCompra(int id, CancellationToken ct)
    {
        await service.DeleteDetalleCompraAsync(id, ct);
        return NoContent();
    }
}
