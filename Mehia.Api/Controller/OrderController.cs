using Mehia.Api.Security;
using Mehia.Application.Services;
using Mehia.Shared.DTOs;
using Mehia.Domain.Exceptions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Staff)]
public sealed class OrderController(IOrderService service) : ControllerBase
{
    #region Cotizaciones

    [HttpGet("api/cotizaciones")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Obtiene las cotizaciones (paginado, filtros: clientId, status, desde, hasta)")]
    [ProducesResponseType<PagedResult<CotizacionResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CotizacionResponse>>> GetCotizaciones([FromQuery] PagedRequest page, [FromQuery] int? clientId, [FromQuery] Mehia.Shared.Enums.QuoteStatus? status, [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta, CancellationToken ct) =>
        Ok(await service.GetCotizacionesAsync(page, clientId, status, desde, hasta, ct));

    [HttpGet("api/cotizaciones/{id:int}")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Obtiene una cotización por ID")]
    [ProducesResponseType<CotizacionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CotizacionResponse>> GetCotizacionById(int id, CancellationToken ct)
    {
        var c = await service.GetCotizacionByIdAsync(id, ct)
            ?? throw new NotFoundDomainException("La cotización no existe.");
        return Ok(c);
    }

    [HttpPost("api/cotizaciones")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Crea una cotización")]
    [ProducesResponseType<CotizacionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CotizacionResponse>> CreateCotizacion(CreateCotizacionRequest req, CancellationToken ct)
    {
        var c = await service.CreateCotizacionAsync(req, ct);
        return CreatedAtAction(nameof(GetCotizacionById), new { id = c.Id }, c);
    }

    [HttpPut("api/cotizaciones/{id:int}")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Actualiza una cotización (solo si no fue convertida en pedido)")]
    [ProducesResponseType<CotizacionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CotizacionResponse>> UpdateCotizacion(int id, UpdateCotizacionRequest req, CancellationToken ct) =>
        Ok(await service.UpdateCotizacionAsync(id, req, ct));

    [HttpPost("api/cotizaciones/{id:int}/anular")]
    [Tags("Cotizaciones")]
    [EndpointSummary("Anula una cotización con motivo")]
    [ProducesResponseType<CotizacionResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CotizacionResponse>> AnularCotizacion(int id, AnnulRequest req, CancellationToken ct) =>
        Ok(await service.AnularCotizacionAsync(id, req, ct));

    #endregion

    #region Pedidos

    [HttpGet("api/pedidos")]
    [Tags("Pedidos")]
    [EndpointSummary("Obtiene los pedidos (paginado, filtros: clientId, status, desde, hasta)")]
    [ProducesResponseType<PagedResult<PedidoResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<PedidoResponse>>> GetPedidos([FromQuery] PagedRequest page, [FromQuery] int? clientId, [FromQuery] Mehia.Shared.Enums.OrderStatus? status, [FromQuery] DateTimeOffset? desde, [FromQuery] DateTimeOffset? hasta, CancellationToken ct) =>
        Ok(await service.GetPedidosAsync(page, clientId, status, desde, hasta, ct));

    [HttpGet("api/pedidos/{id:int}")]
    [Tags("Pedidos")]
    [EndpointSummary("Obtiene un pedido por ID")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoResponse>> GetPedidoById(int id, CancellationToken ct)
    {
        var p = await service.GetPedidoByIdAsync(id, ct)
            ?? throw new NotFoundDomainException("El pedido no existe.");
        return Ok(p);
    }

    [HttpPost("api/pedidos")]
    [Tags("Pedidos")]
    [EndpointSummary("Crea un pedido (si usa cotización, debe estar aprobada y coincidir cliente/tipo)")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoResponse>> CreatePedido(CreatePedidoRequest req, CancellationToken ct)
    {
        var p = await service.CreatePedidoAsync(req, ct);
        return CreatedAtAction(nameof(GetPedidoById), new { id = p.Id }, p);
    }

    [HttpPut("api/pedidos/{id:int}")]
    [Tags("Pedidos")]
    [EndpointSummary("Actualiza un pedido (solo transiciones de estado válidas)")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoResponse>> UpdatePedido(int id, UpdatePedidoRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePedidoAsync(id, req, ct));

    [HttpPost("api/pedidos/{id:int}/anular")]
    [Tags("Pedidos")]
    [EndpointSummary("Anula un pedido con motivo")]
    [ProducesResponseType<PedidoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoResponse>> AnularPedido(int id, AnnulRequest req, CancellationToken ct) =>
        Ok(await service.AnularPedidoAsync(id, req, ct));

    #endregion

    #region Pedido Avances

    [HttpGet("api/pedido-avances")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Obtiene los avances de un pedido (paginado; orderId obligatorio)")]
    [ProducesResponseType<PagedResult<PedidoAvanceResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<PedidoAvanceResponse>>> GetPedidoAvances([FromQuery] PagedRequest page, [FromQuery] int? orderId, CancellationToken ct) =>
        Ok(await service.GetPedidoAvancesAsync(page, orderId, ct));

    [HttpGet("api/pedidos/{orderId:int}/avances")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Obtiene los avances de un pedido especifico (paginado)")]
    [ProducesResponseType<PagedResult<PedidoAvanceResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<PedidoAvanceResponse>>> GetAvancesByPedido(int orderId, [FromQuery] PagedRequest page, CancellationToken ct) =>
        Ok(await service.GetPedidoAvancesAsync(page, orderId, ct));

    [HttpGet("api/pedido-avances/{id:int}")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Obtiene un avance de pedido por ID")]
    [ProducesResponseType<PedidoAvanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoAvanceResponse>> GetPedidoAvanceById(int id, CancellationToken ct)
    {
        var a = await service.GetPedidoAvanceByIdAsync(id, ct)
            ?? throw new NotFoundDomainException("El avance de pedido no existe.");
        return Ok(a);
    }

    [HttpPost("api/pedido-avances")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Crea un avance de pedido (100% marca el pedido como entregado)")]
    [ProducesResponseType<PedidoAvanceResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoAvanceResponse>> CreatePedidoAvance(CreatePedidoAvanceRequest req, CancellationToken ct)
    {
        var a = await service.CreatePedidoAvanceAsync(req, ct);
        return CreatedAtAction(nameof(GetPedidoAvanceById), new { id = a.Id }, a);
    }

    [HttpPut("api/pedido-avances/{id:int}")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Actualiza un avance de pedido")]
    [ProducesResponseType<PedidoAvanceResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoAvanceResponse>> UpdatePedidoAvance(int id, UpdatePedidoAvanceRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePedidoAvanceAsync(id, req, ct));

    [HttpDelete("api/pedido-avances/{id:int}")]
    [Tags("PedidoAvances")]
    [EndpointSummary("Elimina un avance de pedido")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePedidoAvance(int id, CancellationToken ct)
    {
        await service.DeletePedidoAvanceAsync(id, ct);
        return NoContent();
    }

    #endregion

    #region Pedido Materiales

    [HttpGet("api/pedido-materiales")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Obtiene materiales de un pedido (paginado; orderId obligatorio, materialId opcional)")]
    [ProducesResponseType<PagedResult<PedidoMaterialResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<PedidoMaterialResponse>>> GetPedidoMateriales([FromQuery] PagedRequest page, [FromQuery] int? orderId, [FromQuery] int? materialId, CancellationToken ct) =>
        Ok(await service.GetPedidoMaterialesAsync(page, orderId, materialId, ct));

    [HttpGet("api/pedidos/{orderId:int}/materiales")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Obtiene los materiales de un pedido especifico (paginado)")]
    [ProducesResponseType<PagedResult<PedidoMaterialResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<PedidoMaterialResponse>>> GetMaterialesByPedido(int orderId, [FromQuery] PagedRequest page, [FromQuery] int? materialId, CancellationToken ct) =>
        Ok(await service.GetPedidoMaterialesAsync(page, orderId, materialId, ct));

    [HttpGet("api/pedido-materiales/{id:int}")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Obtiene un material de pedido por ID")]
    [ProducesResponseType<PedidoMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PedidoMaterialResponse>> GetPedidoMaterialById(int id, CancellationToken ct)
    {
        var pm = await service.GetPedidoMaterialByIdAsync(id, ct)
            ?? throw new NotFoundDomainException("El material del pedido no existe.");
        return Ok(pm);
    }

    [HttpPost("api/pedido-materiales")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Asigna un material a un pedido (descuenta stock por consumo real)")]
    [ProducesResponseType<PedidoMaterialResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoMaterialResponse>> CreatePedidoMaterial(CreatePedidoMaterialRequest req, CancellationToken ct)
    {
        var pm = await service.CreatePedidoMaterialAsync(req, ct);
        return CreatedAtAction(nameof(GetPedidoMaterialById), new { id = pm.Id }, pm);
    }

    [HttpPut("api/pedido-materiales/{id:int}")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Actualiza un material asignado a pedido (ajusta stock por diferencia de consumo)")]
    [ProducesResponseType<PedidoMaterialResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PedidoMaterialResponse>> UpdatePedidoMaterial(int id, UpdatePedidoMaterialRequest req, CancellationToken ct) =>
        Ok(await service.UpdatePedidoMaterialAsync(id, req, ct));

    [HttpDelete("api/pedido-materiales/{id:int}")]
    [Tags("PedidoMateriales")]
    [EndpointSummary("Elimina un material asignado a pedido (revierte el consumo)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePedidoMaterial(int id, CancellationToken ct)
    {
        await service.DeletePedidoMaterialAsync(id, ct);
        return NoContent();
    }

    #endregion
}


