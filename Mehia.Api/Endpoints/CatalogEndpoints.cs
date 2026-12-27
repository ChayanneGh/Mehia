using Mehia.Application.Services;
using Mehia.Shared.DTOs.Catalogo;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;

namespace Mehia.Api.Endpoints;

public static class CatalogEndpoints
{
    public static void MapCatalogEndpoints(this WebApplication app)
    {
        var catalog = app.MapGroup("/api/catalog-products")
            .WithTags("Catalogo");

        catalog.MapGet("/", async Task<Ok<IReadOnlyList<CatalogProductResponse>>> (
            ICatalogService service,
            CancellationToken cancellationToken) =>
        {
            var products = await service.GetProductsAsync(cancellationToken);
            return TypedResults.Ok(products);
        })
        .WithName("GetCatalogProducts")
        .WithSummary("Obtiene los productos del catálogo")
        .WithDescription("Devuelve todos los productos con su tipo de trabajo asociado.")
        .Produces<IReadOnlyList<CatalogProductResponse>>(StatusCodes.Status200OK);

        catalog.MapGet("/{id:int}", async Task<Results<Ok<CatalogProductResponse>, NotFound>> (
            int id,
            ICatalogService service,
            CancellationToken cancellationToken) =>
        {
            var product = await service.GetProductByIdAsync(id, cancellationToken);
            return product is null
                ? TypedResults.NotFound()
                : TypedResults.Ok(product);
        })
        .WithName("GetCatalogProductById")
        .WithSummary("Obtiene un producto por identificador")
        .Produces<CatalogProductResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        catalog.MapPost("/", async Task<Results<Created<CatalogProductResponse>, BadRequest<ProblemDetails>>> (
            CreateCatalogProductRequest request,
            ICatalogService service,
            CancellationToken cancellationToken) =>
        {
            var product = await service.CreateProductAsync(request, cancellationToken);
            return TypedResults.Created($"/api/catalog-products/{product.Id}", product);
        })
        .WithName("CreateCatalogProduct")
        .WithSummary("Crea un producto del catálogo")
        .Produces<CatalogProductResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest);

        catalog.MapPut("/{id:int}", async Task<Results<Ok<CatalogProductResponse>, NotFound>> (
            int id,
            UpdateCatalogProductRequest request,
            ICatalogService service,
            CancellationToken cancellationToken) =>
        {
            var product = await service.UpdateProductAsync(id, request, cancellationToken);
            return TypedResults.Ok(product);
        })
        .WithName("UpdateCatalogProduct")
        .WithSummary("Actualiza un producto del catálogo")
        .Produces<CatalogProductResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status404NotFound);

        catalog.MapDelete("/{id:int}", async Task<Results<NoContent, NotFound>> (
            int id,
            ICatalogService service,
            CancellationToken cancellationToken) =>
        {
            await service.DeleteProductAsync(id, cancellationToken);
            return TypedResults.NoContent();
        })
        .WithName("DeleteCatalogProduct")
        .WithSummary("Elimina un producto del catálogo")
        .Produces(StatusCodes.Status204NoContent)
        .Produces(StatusCodes.Status404NotFound);

        app.MapGet("/api/work-types", async Task<Ok<IReadOnlyList<WorkTypeResponse>>> (
            ICatalogService service,
            CancellationToken cancellationToken) =>
        {
            var workTypes = await service.GetWorkTypesAsync(cancellationToken);
            return TypedResults.Ok(workTypes);
        })
        .WithTags("Catalogo")
        .WithName("GetWorkTypes")
        .WithSummary("Obtiene los tipos de trabajo")
        .Produces<IReadOnlyList<WorkTypeResponse>>(StatusCodes.Status200OK);
    }
}
