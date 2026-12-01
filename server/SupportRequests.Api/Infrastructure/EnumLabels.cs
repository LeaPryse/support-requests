using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Infrastructure;

/// <summary>The single place that holds the Hebrew display labels of the domain enums.</summary>
public static class EnumLabels
{
    private static readonly Dictionary<ApplicantType, string> ApplicantTypes = new()
    {
        [ApplicantType.NonProfit] = "עמותה",
        [ApplicantType.LocalAuthority] = "רשות מקומית",
        [ApplicantType.Association] = "אגודה",
        [ApplicantType.CulturalInstitution] = "מוסד תרבות",
    };

    private static readonly Dictionary<SupportField, string> Fields = new()
    {
        [SupportField.Culture] = "תרבות",
        [SupportField.Sport] = "ספורט",
        [SupportField.Museums] = "מוזיאונים",
        [SupportField.Libraries] = "ספריות",
    };

    private static readonly Dictionary<RequestStatus, string> Statuses = new()
    {
        [RequestStatus.Submitted] = "הוגשה",
        [RequestStatus.InReview] = "בבדיקה",
        [RequestStatus.Approved] = "אושרה",
        [RequestStatus.Rejected] = "נדחתה",
    };

    public static string Label(this ApplicantType value) => ApplicantTypes[value];

    public static string Label(this SupportField value) => Fields[value];

    public static string Label(this RequestStatus value) => Statuses[value];
}
