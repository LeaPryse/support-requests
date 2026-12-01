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
public sealed partial class KeywordQueryParser(KeywordDictionary dictionary, TimeProvider timeProvider) : INaturalLanguageQueryParser
{
    public const string ProviderId = "keyword";

    private const string PrefixLetters = "הובלמשכ";
    private const int MaxPrefixLength = 3;
    private const int MinStemLength = 2;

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
            if (keyword is not { } meaning)
            {
                if (!tokens[i].Any(char.IsDigit))
                {
                    hints.Add(tokens[i]);
                }

                i++;
                continue;
            }

            applicantType ??= meaning.ApplicantType;
            field ??= meaning.Field;
            status ??= meaning.Status;
            if (meaning.RelativeYearOffset is { } offset)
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

    private (KeywordMeaning? Keyword, int Length) MatchAt(IReadOnlyList<string> tokens, int index)
    {
        foreach (var (phraseWords, keyword) in dictionary.Phrases)
        {
            if (index + phraseWords.Count > tokens.Count)
            {
                continue;
            }

            var all = true;
            for (var j = 0; j < phraseWords.Count && all; j++)
            {
                all = Candidates(tokens[index + j]).Contains(phraseWords[j], StringComparer.Ordinal);
            }

            if (all)
            {
                return (keyword, phraseWords.Count);
            }
        }

        foreach (var candidate in Candidates(tokens[index]))
        {
            if (dictionary.TryGetWord(candidate, out var keyword))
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
