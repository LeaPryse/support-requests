using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>Converts a free-text (Hebrew) question into search filters.</summary>
public interface INaturalLanguageQueryParser
{
    Task<ParsedQuery> ParseAsync(string text, CancellationToken ct);
}

/// <param name="UnrecognizedHints">Tokens that could not be mapped (internal: logging/tests only).</param>
/// <param name="Provider">Lowercase provider id, e.g. <c>"keyword"</c>.</param>
public sealed record ParsedQuery(
    ApplicantType? ApplicantType,
    SupportField? Field,
    RequestStatus? Status,
    int? Year,
    IReadOnlyList<string> UnrecognizedHints,
    string Provider)
{
    /// <summary>True when at least one filter was extracted.</summary>
    public bool IsRecognized => ApplicantType is not null || Field is not null || Status is not null || Year is not null;
}
