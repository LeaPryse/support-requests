using System.ComponentModel.DataAnnotations;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Contracts;

/// <summary>
/// The four search filters (shared shape). A null value means "any".
/// In request bodies a missing property is treated as null.
/// </summary>
public sealed record SearchFilters(
    ApplicantType? ApplicantType,
    SupportField? Field,
    RequestStatus? Status,
    [Range(SupportedYears.Min, SupportedYears.Max, ErrorMessage = SupportedYears.ErrorMessage)]
    int? Year)
{
    /// <summary>All filters null ("all requests").</summary>
    public static SearchFilters Empty { get; } = new(null, null, null, null);
}
