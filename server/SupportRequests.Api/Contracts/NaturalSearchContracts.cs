using System.ComponentModel.DataAnnotations;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Contracts;

public sealed record NaturalSearchRequest
{
    /// <summary>The free-text question. Required; 2..500 characters after trimming.</summary>
    [Required(AllowEmptyStrings = false, ErrorMessage = "text is required.")]
    [TrimmedLength(2, 500, ErrorMessage = "text must be between 2 and 500 characters (after trimming).")]
    public string Text { get; init; } = string.Empty;

    /// <summary>Page size of the returned first page, 1..100 (default 20).</summary>
    [Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")]
    public int PageSize { get; init; } = 20;
}

public sealed record NaturalSearchResponse(
    SearchFilters Filters,
    bool Recognized,
    string Provider,
    PagedResult<SupportRequestDto> Results);
