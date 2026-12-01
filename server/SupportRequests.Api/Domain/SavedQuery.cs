namespace SupportRequests.Api.Domain;

/// <summary>A named, reusable set of search filters. A null filter means "any".</summary>
public class SavedQuery
{
    public int Id { get; set; }

    /// <summary>Unique, trimmed, max 100 chars.</summary>
    public string Name { get; set; } = string.Empty;

    public ApplicantType? ApplicantType { get; set; }

    public SupportField? Field { get; set; }

    public RequestStatus? Status { get; set; }

    public int? Year { get; set; }

    /// <summary>Original free-text question, display only (never re-parsed).</summary>
    public string? FreeText { get; set; }

    /// <summary>Creation time, always UTC.</summary>
    public DateTime CreatedAt { get; set; }
}
