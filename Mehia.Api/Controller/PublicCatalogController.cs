using Mehia.Application.Services;
using Mehia.Domain.Exceptions;
using Mehia.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Controller;

[ApiController]
[AllowAnonymous]
[Route("api/public/catalog-products")]
[Tags("CatalogoPublico")]
public sealed class PublicCatalogController(ICatalogService service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("Obtiene el cat?logo p?blico (solo visibles, paginado)")]
    [ProducesResponseType<PagedResult<CatalogProductResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CatalogProductResponse>>> GetProducts([FromQuery] PagedRequest page, CancellationToken cancellationToken) =>
        Ok(await service.GetPublicProductsAsync(page, cancellationToken));

    [HttpGet("{id:int}")]
    [EndpointSummary("Obtiene un producto p?blico por identificador")]
    [ProducesResponseType<CatalogProductResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CatalogProductResponse>> GetProductById(int id, CancellationToken cancellationToken)
    {
        var product = await service.GetPublicProductByIdAsync(id, cancellationToken)
            ?? throw new NotFoundDomainException("El producto del cat?logo no existe o no est? visible.");
        return Ok(product);
    }
}
