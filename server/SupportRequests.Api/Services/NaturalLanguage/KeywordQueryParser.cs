using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Infrastructure;

namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>
/// Deterministic, dictionary-based Hebrew parser (no external dependency).
/// <list type="bullet">
/// <item>Multi-word phrases are matched before single words ("מוסדות תרבות" -> CulturalInstitution, not Field=Culture).</item>
/// <item>Hebrew one-letter prefixes (ה ו ב ל מ ש כ) are stripped only when the remainder is a known keyword.</item>
/// <item>Years: explicit 20xx (only 2023-2025 count) or relative "השנה" / "שנה שעברה" via the injected <see cref="TimeProvider"/>.</item>
/// <item>For each filter the first match wins; unknown words are ignored.</item>
/// </list>
/// </summary>
public sealed partial class KeywordQueryParser(TimeProvider timeProvider) : INaturalLanguageQueryParser
{
    public const string ProviderId = "keyword";

    private const string PrefixLetters = "הובלמשכ";
    private const int MaxPrefixLength = 3;
    private const int MinStemLength = 2;

    private sealed record Keyword(
        ApplicantType? ApplicantType = null,
        SupportField? Field = null,
        RequestStatus? Status = null,
        int? RelativeYearOffset = null);

    private static readonly Keyword NonProfit = new(ApplicantType: ApplicantType.NonProfit);
    private static readonly Keyword LocalAuthority = new(ApplicantType: ApplicantType.LocalAuthority);
    private static readonly Keyword Association = new(ApplicantType: ApplicantType.Association);
    private static readonly Keyword CulturalInstitution = new(ApplicantType: ApplicantType.CulturalInstitution);
    private static readonly Keyword Culture = new(Field: SupportField.Culture);
    private static readonly Keyword Sport = new(Field: SupportField.Sport);
    private static readonly Keyword Museums = new(Field: SupportField.Museums);
    private static readonly Keyword Libraries = new(Field: SupportField.Libraries);
    private static readonly Keyword Submitted = new(Status: RequestStatus.Submitted);
    private static readonly Keyword InReview = new(Status: RequestStatus.InReview);
    private static readonly Keyword Approved = new(Status: RequestStatus.Approved);
    private static readonly Keyword Rejected = new(Status: RequestStatus.Rejected);
    private static readonly Keyword ThisYear = new(RelativeYearOffset: 0);
    private static readonly Keyword LastYear = new(RelativeYearOffset: -1);

    /// <summary>Multi-word phrases, matched before single words (longest first).</summary>
    private static readonly (string[] Words, Keyword Keyword)[] Phrases =
    [
        (["מוסד", "תרבות"], CulturalInstitution),
        (["מוסדות", "תרבות"], CulturalInstitution),
        (["רשות", "מקומית"], LocalAuthority),
        (["רשויות", "מקומיות"], LocalAuthority),
        (["שנה", "שעברה"], LastYear),
    ];

    private static readonly Dictionary<string, Keyword> Words = new(StringComparer.Ordinal)
    {
        // ApplicantType
        ["עמותה"] = NonProfit, ["עמותות"] = NonProfit, ["עמותת"] = NonProfit,
        ["רשות"] = LocalAuthority, ["רשויות"] = LocalAuthority,
        ["מקומית"] = LocalAuthority, ["מקומיות"] = LocalAuthority,
        ["עירייה"] = LocalAuthority, ["עיריה"] = LocalAuthority, ["עיריות"] = LocalAuthority, ["עיריית"] = LocalAuthority,
        ["מועצה"] = LocalAuthority, ["מועצות"] = LocalAuthority, ["מועצת"] = LocalAuthority,
        ["אגודה"] = Association, ["אגודות"] = Association, ["אגודת"] = Association,

        // SupportField
        ["תרבות"] = Culture,
        ["ספורט"] = Sport,
        ["מוזיאון"] = Museums, ["מוזיאונים"] = Museums, ["מוזאון"] = Museums, ["מוזאונים"] = Museums,
        ["ספרייה"] = Libraries, ["ספריה"] = Libraries, ["ספריות"] = Libraries,

        // RequestStatus
        ["הוגשה"] = Submitted, ["הוגשו"] = Submitted, ["הוגש"] = Submitted, ["הגשה"] = Submitted,
        ["בבדיקה"] = InReview, ["בדיקה"] = InReview, ["בטיפול"] = InReview,
        ["אושרה"] = Approved, ["אושרו"] = Approved, ["אושר"] = Approved,
        ["מאושרות"] = Approved, ["מאושרת"] = Approved, ["מאושרים"] = Approved, ["מאושר"] = Approved,
        ["נדחתה"] = Rejected, ["נדחו"] = Rejected, ["נדחה"] = Rejected,
        ["דחויות"] = Rejected, ["דחויה"] = Rejected, ["דחויים"] = Rejected,

        // Relative years
        ["השנה"] = ThisYear,
        ["אשתקד"] = LastYear,
    };

    public Task<ParsedQuery> ParseAsync(string text, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();

        ApplicantType? applicantType = null;
        SupportField? field = null;
        RequestStatus? status = null;
        int? relativeYear = null;
        var hints = new List<string>();

        var tokens = Tokenize(text ?? string.Empty);
        var i = 0;
        while (i < tokens.Count)
        {
            var (keyword, length) = MatchAt(tokens, i);
            if (keyword is null)
            {
                if (!tokens[i].Any(char.IsDigit))
                {
                    hints.Add(tokens[i]);
                }

                i++;
                continue;
            }

            applicantType ??= keyword.ApplicantType;
            field ??= keyword.Field;
            status ??= keyword.Status;
            if (keyword.RelativeYearOffset is { } offset)
            {
                relativeYear ??= timeProvider.GetLocalNow().Year + offset;
            }

            i += length;
        }

        var year = FindExplicitYear(text ?? string.Empty);
        if (year is null && relativeYear is { } relative && SupportedYears.IsSupported(relative))
        {
            year = relative;
        }

        return Task.FromResult(new ParsedQuery(applicantType, field, status, year, hints, ProviderId));
    }

    private static (Keyword? Keyword, int Length) MatchAt(IReadOnlyList<string> tokens, int index)
    {
        foreach (var (phraseWords, keyword) in Phrases)
        {
            if (index + phraseWords.Length > tokens.Count)
            {
                continue;
            }

            var all = true;
            for (var j = 0; j < phraseWords.Length && all; j++)
            {
                all = Candidates(tokens[index + j]).Contains(phraseWords[j], StringComparer.Ordinal);
            }

            if (all)
            {
                return (keyword, phraseWords.Length);
            }
        }

        foreach (var candidate in Candidates(tokens[index]))
        {
            if (Words.TryGetValue(candidate, out var keyword))
            {
                return (keyword, 1);
            }
        }

        return (null, 1);
    }

    /// <summary>The token itself, then the token with 1..3 leading prefix letters removed.</summary>
    private static IEnumerable<string> Candidates(string token)
    {
        yield return token;
        for (var p = 1; p <= MaxPrefixLength && token.Length - p >= MinStemLength; p++)
        {
            if (!PrefixLetters.Contains(token[p - 1]))
            {
                yield break;
            }

            yield return token[p..];
        }
    }

    private static int? FindExplicitYear(string text)
    {
        foreach (Match match in YearRegex().Matches(text))
        {
            var year = int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture);
            if (SupportedYears.IsSupported(year))
            {
                return year;
            }
        }

        return null;
    }

    /// <summary>Splits on anything that is not a letter or digit (spaces, punctuation, '-', quotes).</summary>
    private static List<string> Tokenize(string text)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        foreach (var c in text)
        {
            if (char.IsLetterOrDigit(c))
            {
                current.Append(c);
            }
            else if (current.Length > 0)
            {
                tokens.Add(current.ToString());
                current.Clear();
            }
        }

        if (current.Length > 0)
        {
            tokens.Add(current.ToString());
        }

        return tokens;
    }

    // Not \b: in .NET Hebrew letters are word characters, so \b would fail on "ב2025".
    [GeneratedRegex(@"(?<!\d)(20\d{2})(?!\d)", RegexOptions.CultureInvariant)]
    private static partial Regex YearRegex();
}
