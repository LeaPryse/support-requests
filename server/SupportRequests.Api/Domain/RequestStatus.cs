namespace SupportRequests.Api.Domain;

/// <summary>Processing status of a request. Declaration order = display order (docs/API.md).</summary>
public enum RequestStatus
{
    Submitted,
    InReview,
    Approved,
    Rejected,
}
