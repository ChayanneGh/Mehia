namespace Mehia.Shared.DTOs.Catalogo;

/// <summary>Representa un producto del catálogo de Mehia.</summary>
public sealed record CatalogProductResponse(
    int Id,
    int WorkTypeId,
    string WorkTypeName,
    string Name,
    string? Description,
    decimal EstimatedBasePrice,
    int EstimatedTimeDays,
    string? ImageUrl,
    bool VisibleOnWeb);
