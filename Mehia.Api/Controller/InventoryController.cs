using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
public sealed class InventoryController(IInventoryService service) : ControllerBase
{
    #region Materiales

    [HttpGet("api/materiales")]
    [Tags("Materiales")]
    [EndpointSummary("Obtiene los materiales")]
    [ProducesResponseType<IReadOnlyList<MaterialResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<MaterialResponse>>> GetMateriales(CancellationToken ct) =>
        Ok(await service.GetMaterialsAsync(ct));

    [HttpGet("api/materiales/{id:int}")]
    [Tags("Materiales")]
    [EndpointSummary("Obtiene un material por ID")]
    [ProducesResponseType<MaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaterialResponse>> GetMaterialById(int id, CancellationToken ct) =>
        await service.GetMaterialByIdAsync(id, ct) is { } m ? Ok(m) : NotFound();

    [HttpPost("api/materiales")]
    [Tags("Materiales")]
    [EndpointSummary("Crea un material")]
    [ProducesResponseType<MaterialResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<MaterialResponse>> CreateMaterial(CreateMaterialRequest req, CancellationToken ct)
    {
        var m = await service.CreateMaterialAsync(req, ct);
        return CreatedAtAction(nameof(GetMaterialById), new { id = m.Id }, m);
    }

    [HttpPut("api/materiales/{id:int}")]
    [Tags("Materiales")]
    [EndpointSummary("Actualiza un material")]
    [ProducesResponseType<MaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MaterialResponse>> UpdateMaterial(int id, UpdateMaterialRequest req, CancellationToken ct) =>
        Ok(await service.UpdateMaterialAsync(id, req, ct));

    [HttpDelete("api/materiales/{id:int}")]
    [Tags("Materiales")]
    [EndpointSummary("Elimina un material")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteMaterial(int id, CancellationToken ct)
    {
        await service.DeleteMaterialAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Compras de Materiales

    [HttpGet("api/compras-materiales")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Obtiene las compras de materiales")]
    [ProducesResponseType<IReadOnlyList<CompraMaterialResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CompraMaterialResponse>>> GetComprasMateriales(CancellationToken ct) =>
        Ok(await service.GetComprasAsync(ct));

    [HttpGet("api/compras-materiales/{id:int}")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Obtiene una compra por ID")]
    [ProducesResponseType<CompraMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompraMaterialResponse>> GetCompraMaterialById(int id, CancellationToken ct) =>
        await service.GetCompraByIdAsync(id, ct) is { } c ? Ok(c) : NotFound();

    [HttpPost("api/compras-materiales")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Crea una compra de materiales")]
    [ProducesResponseType<CompraMaterialResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CompraMaterialResponse>> CreateCompraMaterial(CreateCompraMaterialRequest req, CancellationToken ct)
    {
        var c = await service.CreateCompraAsync(req, ct);
        return CreatedAtAction(nameof(GetCompraMaterialById), new { id = c.Id }, c);
    }

    [HttpPut("api/compras-materiales/{id:int}")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Actualiza una compra de materiales")]
    [ProducesResponseType<CompraMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompraMaterialResponse>> UpdateCompraMaterial(int id, UpdateCompraMaterialRequest req, CancellationToken ct) =>
        Ok(await service.UpdateCompraAsync(id, req, ct));

    [HttpDelete("api/compras-materiales/{id:int}")]
    [Tags("ComprasMateriales")]
    [EndpointSummary("Elimina una compra de materiales")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCompraMaterial(int id, CancellationToken ct)
    {
        await service.DeleteCompraAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Detalles de Compra

    [HttpGet("api/detalles-compra")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Obtiene los detalles de compra")]
    [ProducesResponseType<IReadOnlyList<DetalleCompraResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DetalleCompraResponse>>> GetDetallesCompra(CancellationToken ct) =>
        Ok(await service.GetDetallesCompraAsync(ct));

    [HttpGet("api/detalles-compra/{id:int}")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Obtiene un detalle de compra por ID")]
    [ProducesResponseType<DetalleCompraResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DetalleCompraResponse>> GetDetalleCompraById(int id, CancellationToken ct) =>
        await service.GetDetalleCompraByIdAsync(id, ct) is { } d ? Ok(d) : NotFound();

    [HttpPost("api/detalles-compra")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Crea un detalle de compra")]
    [ProducesResponseType<DetalleCompraResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<DetalleCompraResponse>> CreateDetalleCompra(CreateDetalleCompraRequest req, CancellationToken ct)
    {
        var d = await service.CreateDetalleCompraAsync(req, ct);
        return CreatedAtAction(nameof(GetDetalleCompraById), new { id = d.Id }, d);
    }

    [HttpPut("api/detalles-compra/{id:int}")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Actualiza un detalle de compra")]
    [ProducesResponseType<DetalleCompraResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DetalleCompraResponse>> UpdateDetalleCompra(int id, UpdateDetalleCompraRequest req, CancellationToken ct) =>
        Ok(await service.UpdateDetalleCompraAsync(id, req, ct));

    [HttpDelete("api/detalles-compra/{id:int}")]
    [Tags("DetallesCompra")]
    [EndpointSummary("Elimina un detalle de compra")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteDetalleCompra(int id, CancellationToken ct)
    {
        await service.DeleteDetalleCompraAsync(id, ct);
        return NoContent();
    }

    #endregion
}
