using Mehia.Api.Security;
using Mehia.Application.Services;
using Mehia.Domain.Exceptions;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
[Authorize(Policy = AuthorizationPolicies.Staff)]
[Route("api/catalog-products")]
[Tags("Catalogo")]
public sealed class CatalogController(ICatalogService service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Obtiene los productos del cat?logo para el taller (paginado)")]
    [ProducesResponseType<PagedResult<CatalogProductResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CatalogProductResponse>>> GetProducts([FromQuery] PagedRequest page, CancellationToken cancellationToken) =>
        Ok(await service.GetProductsAsync(page, cancellationToken));

    [HttpGet("{id:int}")]
    [EndpointSummary("Obtiene un producto por identificador")]
    [ProducesResponseType<CatalogProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CatalogProductResponse>> GetProductById(int id, CancellationToken cancellationToken)
    {
        var product = await service.GetProductByIdAsync(id, cancellationToken)
            ?? throw new NotFoundDomainException("El producto del cat?logo no existe.");
        return Ok(product);
    }

    [HttpPost]
    [Authorize(Policy = AuthorizationPolicies.Admin)]
    [EndpointSummary("Crea un producto del cat?logo")]
    [ProducesResponseType<CatalogProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CatalogProductResponse>> CreateProduct(CreateCatalogProductRequest request, CancellationToken cancellationToken)
    {
        var product = await service.CreateProductAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.Admin)]
    [EndpointSummary("Actualiza un producto del cat?logo")]
    [ProducesResponseType<CatalogProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CatalogProductResponse>> UpdateProduct(int id, UpdateCatalogProductRequest request, CancellationToken cancellationToken) =>
        Ok(await service.UpdateProductAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    [Authorize(Policy = AuthorizationPolicies.Admin)]
    [EndpointSummary("Elimina un producto del cat?logo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        await service.DeleteProductAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("/api/work-types")]
    [EndpointSummary("Obtiene los tipos de trabajo (paginado)")]
    [ProducesResponseType<PagedResult<WorkTypeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<WorkTypeResponse>>> GetWorkTypes([FromQuery] PagedRequest page, CancellationToken cancellationToken) =>
        Ok(await service.GetWorkTypesAsync(page, cancellationToken));
}
