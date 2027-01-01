using System.ComponentModel.DataAnnotations;

namespace Mehia.Shared.DTOs;

/// <summary>Motivo obligatorio para anular un registro fiscal o contable.</summary>
public sealed record AnnulRequest
{
    [Required, MaxLength(500)] public required string Reason { get; init; }
}

/// <summary>Parámetros comunes de paginación para listados.</summary>
public sealed record PagedRequest
{
    private const int DefaultPageSize = 20;
    private const int MaxPageSize = 200;

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, MaxPageSize)]
    public int PageSize { get; init; } = DefaultPageSize;

    public int Skip => (Page - 1) * PageSize;
    public int Take => PageSize;
    public int NormalizedPage => Page < 1 ? 1 : Page;
    public int NormalizedPageSize => PageSize < 1 ? DefaultPageSize : (PageSize > MaxPageSize ? MaxPageSize : PageSize);
}

/// <summary>Resultado paginado.</summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}
