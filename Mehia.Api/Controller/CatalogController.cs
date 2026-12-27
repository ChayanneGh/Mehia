using Mehia.Application.Services;
using Mehia.Shared.DTOs.Catalogo;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
[Route("api/catalog-products")]
[Tags("Catalogo")]
public sealed class CatalogController(ICatalogService service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Obtiene los productos del catálogo")]
    [EndpointDescription("Devuelve todos los productos con su tipo de trabajo asociado.")]
    [ProducesResponseType<IReadOnlyList<CatalogProductResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CatalogProductResponse>>> GetProducts(CancellationToken cancellationToken)
    {
        var products = await service.GetProductsAsync(cancellationToken);
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    [EndpointSummary("Obtiene un producto por identificador")]
    [ProducesResponseType<CatalogProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CatalogProductResponse>> GetProductById(int id, CancellationToken cancellationToken)
    {
        var product = await service.GetProductByIdAsync(id, cancellationToken);
        return product is null ? NotFound() : Ok(product);
    }

    [HttpPost]
    [EndpointSummary("Crea un producto del catálogo")]
    [ProducesResponseType<CatalogProductResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CatalogProductResponse>> CreateProduct(
        CreateCatalogProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await service.CreateProductAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetProductById), new { id = product.Id }, product);
    }

    [HttpPut("{id:int}")]
    [EndpointSummary("Actualiza un producto del catálogo")]
    [ProducesResponseType<CatalogProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CatalogProductResponse>> UpdateProduct(
        int id,
        UpdateCatalogProductRequest request,
        CancellationToken cancellationToken)
    {
        var product = await service.UpdateProductAsync(id, request, cancellationToken);
        return Ok(product);
    }

    [HttpDelete("{id:int}")]
    [EndpointSummary("Elimina un producto del catálogo")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken cancellationToken)
    {
        await service.DeleteProductAsync(id, cancellationToken);
        return NoContent();
    }

    [HttpGet("/api/work-types")]
    [EndpointSummary("Obtiene los tipos de trabajo")]
    [ProducesResponseType<IReadOnlyList<WorkTypeResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WorkTypeResponse>>> GetWorkTypes(CancellationToken cancellationToken)
    {
        var workTypes = await service.GetWorkTypesAsync(cancellationToken);
        return Ok(workTypes);
    }
}
