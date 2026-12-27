namespace Mehia.Shared.DTOs.Catalogo;

/// <summary>Representa un tipo de trabajo disponible para el catálogo.</summary>
public sealed record WorkTypeResponse(
    int Id,
    string Name,
    decimal WastePercentageBase,
    decimal MarginPercentageBase,
    int ComplexityLevel,
    bool RequiresDefaultRiskCost,
    decimal SuggestedRiskCost);
