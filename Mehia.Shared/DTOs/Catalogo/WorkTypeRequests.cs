using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs.Catalogo;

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
