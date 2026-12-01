using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Contracts;

public sealed record SupportRequestDto(
    int Id,
    string RequestNumber,
    string OrganizationName,
    ApplicantType ApplicantType,
    SupportField Field,
    RequestStatus Status,
    int Year,
    decimal RequestedAmount,
    decimal? ApprovedAmount,
    DateOnly SubmittedAt,
    string? Description);
