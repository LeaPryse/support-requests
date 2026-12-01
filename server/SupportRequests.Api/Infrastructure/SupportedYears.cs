namespace SupportRequests.Api.Infrastructure;

/// <summary>The support years exposed by the API (docs/API.md: 2023, 2024, 2025).</summary>
public static class SupportedYears
{
    public const int Min = 2023;
    public const int Max = 2025;
    public const string ErrorMessage = "year must be 2023, 2024 or 2025.";

    public static IReadOnlyList<int> All { get; } = [2023, 2024, 2025];

    public static bool IsSupported(int year) => year is >= Min and <= Max;
}
