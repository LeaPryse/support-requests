using System.ComponentModel.DataAnnotations;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Contracts;

public sealed record SavedQueryDto(
    int Id,
    string Name,
    SearchFilters Filters,
    string? FreeText,
    DateTime CreatedAt);

public sealed record CreateSavedQueryRequest
{
    /// <summary>Required; 1..100 characters after trimming; stored trimmed; unique.</summary>
    [Required(AllowEmptyStrings = false, ErrorMessage = "name is required.")]
    [TrimmedLength(1, 100, ErrorMessage = "name must be between 1 and 100 characters (after trimming).")]
    public string Name { get; init; } = string.Empty;

    /// <summary>Required object; its properties may be null.</summary>
    [Required(ErrorMessage = "filters is required.")]
    public SearchFilters? Filters { get; init; }

    /// <summary>Optional original question; max 500 characters; empty/whitespace is stored as null.</summary>
    [TrimmedLength(0, 500, ErrorMessage = "freeText must be at most 500 characters.")]
    public string? FreeText { get; init; }
}
