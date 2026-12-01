using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Tests;

public class KeywordQueryParserTests
{
    /// <summary>"Now" is fixed to 2025-06-15 so relative years are deterministic.</summary>
    private static readonly KeywordQueryParser Parser =
        new(TestKeywords.Default, new FixedTimeProvider(new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero)));

    public static TheoryData<string, ApplicantType?, SupportField?, RequestStatus?, int?> Cases => new()
    {
        // Required by the nl-query-parser skill.
        { "הצג בקשות שאושרו לעמותות בספורט ב-2025", ApplicantType.NonProfit, SupportField.Sport, RequestStatus.Approved, 2025 },
        { "בקשות של מוסדות תרבות שנדחו ב-2023", ApplicantType.CulturalInstitution, null, RequestStatus.Rejected, 2023 },
        { "ספריות בבדיקה", null, SupportField.Libraries, RequestStatus.InReview, null },
        { "רשויות מקומיות מוזיאונים 2024", ApplicantType.LocalAuthority, SupportField.Museums, null, 2024 },
        { "שלום", null, null, null, null },

        // Additional cases.
        { "ב2025", null, null, null, 2025 },
        { "בקשות שהוגשו לספריות", null, SupportField.Libraries, RequestStatus.Submitted, null },
        { "אגודות ספורט שנדחו 2024", ApplicantType.Association, SupportField.Sport, RequestStatus.Rejected, 2024 },
        { "מוזיאונים בבדיקה של רשויות מקומיות", ApplicantType.LocalAuthority, SupportField.Museums, RequestStatus.InReview, null },
        { "בקשות ספורט שאושרו ב-2019", null, SupportField.Sport, RequestStatus.Approved, null },
        { "מוסד תרבות בבדיקה", ApplicantType.CulturalInstitution, null, RequestStatus.InReview, null },
        { "בקשות תרבות של רשות מקומית", ApplicantType.LocalAuthority, SupportField.Culture, null, null },
        { "עמותות שהוגשו השנה", ApplicantType.NonProfit, null, RequestStatus.Submitted, 2025 },
        { "מוזיאונים שנדחו בשנה שעברה", null, SupportField.Museums, RequestStatus.Rejected, 2024 },
        { "בקשות דחויות של עיריית חיפה", ApplicantType.LocalAuthority, null, RequestStatus.Rejected, null },
        { "2019 2024", null, null, null, 2024 },
        { "בקשות משנת 20255", null, null, null, null },
        { "   ", null, null, null, null },
        { "?!", null, null, null, null },
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task ParsesFilters(
        string text, ApplicantType? applicantType, SupportField? field, RequestStatus? status, int? year)
    {
        var result = await Parser.ParseAsync(text, CancellationToken.None);

        Assert.Equal(applicantType, result.ApplicantType);
        Assert.Equal(field, result.Field);
        Assert.Equal(status, result.Status);
        Assert.Equal(year, result.Year);
        Assert.Equal(applicantType is not null || field is not null || status is not null || year is not null,
            result.IsRecognized);
        Assert.Equal("keyword", result.Provider);
    }

    [Fact]
    public async Task UnrecognizedWords_AreReportedAsHints()
    {
        var result = await Parser.ParseAsync("הצג בקשות שאושרו", CancellationToken.None);

        Assert.Equal(["הצג", "בקשות"], result.UnrecognizedHints);
    }

    [Fact]
    public async Task RelativeYear_OutsideSupportedYears_IsIgnored()
    {
        var parser = new KeywordQueryParser(TestKeywords.Default, new FixedTimeProvider(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)));

        var thisYear = await parser.ParseAsync("ספורט השנה", CancellationToken.None);
        var lastYear = await parser.ParseAsync("ספורט בשנה שעברה", CancellationToken.None);

        Assert.Null(thisYear.Year);
        Assert.Equal(2025, lastYear.Year);
    }

    [Theory]
    [InlineData("Keyword")]
    [InlineData("keyword")]
    public void ProviderSelection_Keyword_RegistersKeywordParser(string provider)
    {
        using var services = BuildProvider(provider);

        Assert.IsType<KeywordQueryParser>(services.GetRequiredService<INaturalLanguageQueryParser>());
    }

    [Theory]
    [InlineData("Mock")]
    [InlineData("")]
    [InlineData(null)]
    public void ProviderSelection_UnknownValue_FailsFast(string? provider)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => BuildProvider(provider));

        Assert.Contains("NaturalLanguage:Provider", ex.Message);
    }

    private static ServiceProvider BuildProvider(string? provider)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["NaturalLanguage:Provider"] = provider })
            .Build();

        return new ServiceCollection()
            .AddSingleton(TimeProvider.System)
            .AddNaturalLanguageParser(configuration)
            .BuildServiceProvider();
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
