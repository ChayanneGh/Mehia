using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs.Catalogo;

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
