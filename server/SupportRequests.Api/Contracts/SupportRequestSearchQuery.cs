using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Contracts;

/// <summary>
/// Server-only query object for <c>GET /api/support-requests</c>.
/// Enum values are matched case-insensitively by name (see <see cref="StrictEnumModelBinder"/>).
/// </summary>
public sealed class SupportRequestSearchQuery
{
    [FromQuery(Name = "applicantType")]
    public ApplicantType? ApplicantType { get; init; }

    [FromQuery(Name = "field")]
    public SupportField? Field { get; init; }

    [FromQuery(Name = "status")]
    public RequestStatus? Status { get; init; }

    [FromQuery(Name = "year")]
    [Range(SupportedYears.Min, SupportedYears.Max, ErrorMessage = SupportedYears.ErrorMessage)]
    public int? Year { get; init; }

    [FromQuery(Name = "page")]
    [Range(1, int.MaxValue, ErrorMessage = "page must be 1 or greater.")]
    public int Page { get; init; } = 1;

    [FromQuery(Name = "pageSize")]
    [Range(1, 100, ErrorMessage = "pageSize must be between 1 and 100.")]
    public int PageSize { get; init; } = 20;

    public SearchFilters ToFilters() => new(ApplicantType, Field, Status, Year);
}
