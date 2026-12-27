using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
public sealed class OrderController(IOrderService service) : ControllerBase
{
    #region Cotizaciones

    [HttpGet("api/cotizaciones")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Obtiene las cotizaciones")]
    [ProducesResponseType<IReadOnlyList<CotizacionResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CotizacionResponse>>> GetCotizaciones(CancellationToken ct) =>
        Ok(await service.GetCotizacionesAsync(ct));

    [HttpGet("api/cotizaciones/{id:int}")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Obtiene una cotización por ID")]
    [ProducesResponseType<CotizacionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CotizacionResponse>> GetCotizacionById(int id, CancellationToken ct) =>
        await service.GetCotizacionByIdAsync(id, ct) is { } c ? Ok(c) : NotFound();

    [HttpPost("api/cotizaciones")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Crea una cotización")]
    [ProducesResponseType<CotizacionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CotizacionResponse>> CreateCotizacion(CreateCotizacionRequest req, CancellationToken ct)
    {
        var c = await service.CreateCotizacionAsync(req, ct);
        return CreatedAtAction(nameof(GetCotizacionById), new { id = c.Id }, c);
    }

    [HttpPut("api/cotizaciones/{id:int}")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Actualiza una cotización")]
    [ProducesResponseType<CotizacionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CotizacionResponse>> UpdateCotizacion(int id, UpdateCotizacionRequest req, CancellationToken ct) =>
        Ok(await service.UpdateCotizacionAsync(id, req, ct));

    [HttpDelete("api/cotizaciones/{id:int}")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Elimina una cotización")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCotizacion(int id, CancellationToken ct)
    {
        await service.DeleteCotizacionAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Pedidos

    [HttpGet("api/pedidos")]
    [Tags("Pedidos")]
    [EndpointSummary("Obtiene los pedidos")]
    [ProducesResponseType<IReadOnlyList<PedidoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PedidoResponse>>> GetPedidos(CancellationToken ct) =>
        Ok(await service.GetPedidosAsync(ct));

    [HttpGet("api/pedidos/{id:int}")]
    [Tags("Pedidos")]
    [EndpointSummary("Obtiene un pedido por ID")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoResponse>> GetPedidoById(int id, CancellationToken ct) =>
        await service.GetPedidoByIdAsync(id, ct) is { } p ? Ok(p) : NotFound();

    [HttpPost("api/pedidos")]
    [Tags("Pedidos")]
    [EndpointSummary("Crea un pedido")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PedidoResponse>> CreatePedido(CreatePedidoRequest req, CancellationToken ct)
    {
        var p = await service.CreatePedidoAsync(req, ct);
        return CreatedAtAction(nameof(GetPedidoById), new { id = p.Id }, p);
    }

    [HttpPut("api/pedidos/{id:int}")]
    [Tags("Pedidos")]
    [EndpointSummary("Actualiza un pedido")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoResponse>> UpdatePedido(int id, UpdatePedidoRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePedidoAsync(id, req, ct));

    [HttpDelete("api/pedidos/{id:int}")]
    [Tags("Pedidos")]
    [EndpointSummary("Elimina un pedido")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePedido(int id, CancellationToken ct)
    {
        await service.DeletePedidoAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Pedido Avances

    [HttpGet("api/pedido-avances")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Obtiene los avances de pedidos")]
    [ProducesResponseType<IReadOnlyList<PedidoAvanceResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PedidoAvanceResponse>>> GetPedidoAvances(CancellationToken ct) =>
        Ok(await service.GetPedidoAvancesAsync(ct));

    [HttpGet("api/pedido-avances/{id:int}")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Obtiene un avance de pedido por ID")]
    [ProducesResponseType<PedidoAvanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoAvanceResponse>> GetPedidoAvanceById(int id, CancellationToken ct) =>
        await service.GetPedidoAvanceByIdAsync(id, ct) is { } a ? Ok(a) : NotFound();

    [HttpPost("api/pedido-avances")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Crea un avance de pedido")]
    [ProducesResponseType<PedidoAvanceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PedidoAvanceResponse>> CreatePedidoAvance(CreatePedidoAvanceRequest req, CancellationToken ct)
    {
        var a = await service.CreatePedidoAvanceAsync(req, ct);
        return CreatedAtAction(nameof(GetPedidoAvanceById), new { id = a.Id }, a);
    }

    [HttpPut("api/pedido-avances/{id:int}")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Actualiza un avance de pedido")]
    [ProducesResponseType<PedidoAvanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoAvanceResponse>> UpdatePedidoAvance(int id, UpdatePedidoAvanceRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePedidoAvanceAsync(id, req, ct));

    [HttpDelete("api/pedido-avances/{id:int}")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Elimina un avance de pedido")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePedidoAvance(int id, CancellationToken ct)
    {
        await service.DeletePedidoAvanceAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Pedido Materiales

    [HttpGet("api/pedido-materiales")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Obtiene los materiales asignados a pedidos")]
    [ProducesResponseType<IReadOnlyList<PedidoMaterialResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PedidoMaterialResponse>>> GetPedidoMateriales(CancellationToken ct) =>
        Ok(await service.GetPedidoMaterialesAsync(ct));

    [HttpGet("api/pedido-materiales/{id:int}")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Obtiene un material de pedido por ID")]
    [ProducesResponseType<PedidoMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoMaterialResponse>> GetPedidoMaterialById(int id, CancellationToken ct) =>
        await service.GetPedidoMaterialByIdAsync(id, ct) is { } pm ? Ok(pm) : NotFound();

    [HttpPost("api/pedido-materiales")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Asigna un material a un pedido")]
    [ProducesResponseType<PedidoMaterialResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PedidoMaterialResponse>> CreatePedidoMaterial(CreatePedidoMaterialRequest req, CancellationToken ct)
    {
        var pm = await service.CreatePedidoMaterialAsync(req, ct);
        return CreatedAtAction(nameof(GetPedidoMaterialById), new { id = pm.Id }, pm);
    }

    [HttpPut("api/pedido-materiales/{id:int}")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Actualiza un material asignado a pedido")]
    [ProducesResponseType<PedidoMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoMaterialResponse>> UpdatePedidoMaterial(int id, UpdatePedidoMaterialRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePedidoMaterialAsync(id, req, ct));

    [HttpDelete("api/pedido-materiales/{id:int}")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Elimina un material asignado a pedido")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePedidoMaterial(int id, CancellationToken ct)
    {
        await service.DeletePedidoMaterialAsync(id, ct);
        return NoContent();
    }

    #endregion
}
