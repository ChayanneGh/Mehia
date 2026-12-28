using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs;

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

/// <summary>Datos requeridos para crear un producto del catálogo.</summary>
public sealed record CreateCatalogProductRequest
{
    [Range(1, int.MaxValue)]
    public required int WorkTypeId { get; init; }

    [Required, MaxLength(150)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public required decimal EstimatedBasePrice { get; init; }

    [Range(1, int.MaxValue)]
    public required int EstimatedTimeDays { get; init; }

    [MaxLength(500)]
    [Url]
    public string? ImageUrl { get; init; }

    public bool VisibleOnWeb { get; init; } = true;
}

/// <summary>Datos requeridos para actualizar un producto del catálogo.</summary>
public sealed record UpdateCatalogProductRequest
{
    [Range(1, int.MaxValue)]
    public required int WorkTypeId { get; init; }

    [Required, MaxLength(150)]
    public required string Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public required decimal EstimatedBasePrice { get; init; }

    [Range(1, int.MaxValue)]
    public required int EstimatedTimeDays { get; init; }

    [MaxLength(500)]
    [Url]
    public string? ImageUrl { get; init; }

    public bool VisibleOnWeb { get; init; }
}

/// <summary>Representa un tipo de trabajo disponible para el catálogo.</summary>
public sealed record WorkTypeResponse(
    int Id,
    string Name,
    decimal WastePercentageBase,
    decimal MarginPercentageBase,
    int ComplexityLevel,
    bool RequiresDefaultRiskCost,
    decimal SuggestedRiskCost);

/// <summary>Datos para crear un tipo de trabajo.</summary>
public sealed record CreateWorkTypeRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal BaseWastePercentage { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal BaseMarginPercentage { get; init; }

    [Range(1, 5)]
    public required int ComplexityLevel { get; init; }

    public bool RequiresDefaultRiskCost { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public required decimal SuggestedRiskCost { get; init; }
}

/// <summary>Datos para actualizar un tipo de trabajo.</summary>
public sealed record UpdateWorkTypeRequest
{
    [Required, MaxLength(100)]
    public required string Name { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal BaseWastePercentage { get; init; }

    [Range(typeof(decimal), "0", "100")]
    public required decimal BaseMarginPercentage { get; init; }

    [Range(1, 5)]
    public required int ComplexityLevel { get; init; }

    public bool RequiresDefaultRiskCost { get; init; }

    [Range(typeof(decimal), "0", "9999999999999999.99")]
    public required decimal SuggestedRiskCost { get; init; }
}
