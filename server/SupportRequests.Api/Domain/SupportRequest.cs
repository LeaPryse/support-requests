namespace SupportRequests.Api.Domain;

/// <summary>A support (grant) request submitted to the Culture &amp; Sport Administration.</summary>
public class SupportRequest
{
    public int Id { get; set; }

    /// <summary>Unique business number, e.g. <c>TR-2025-0042</c>.</summary>
    public string RequestNumber { get; set; } = string.Empty;

    public string OrganizationName { get; set; } = string.Empty;

    public ApplicantType ApplicantType { get; set; }

    public SupportField Field { get; set; }

    public RequestStatus Status { get; set; }

    /// <summary>Support year (2023-2025).</summary>
    public int Year { get; set; }

    public decimal RequestedAmount { get; set; }

    /// <summary>Set only when <see cref="Status"/> is <see cref="RequestStatus.Approved"/>.</summary>
    public decimal? ApprovedAmount { get; set; }

    /// <summary>Submission date, within <see cref="Year"/>.</summary>
    public DateOnly SubmittedAt { get; set; }

    public string? Description { get; set; }
}
