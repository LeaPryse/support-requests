using System.Text.RegularExpressions;
using Microsoft.Extensions.Caching.Memory;

namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>
/// Caches successful LLM parses by normalized question text. Results from any other provider (keyword fallback
/// after an error) are NOT cached, so the next identical request retries the model. Concurrent identical
/// requests may both reach the model; that is acceptable here.
/// </summary>
public sealed partial class CachingQueryParser(
    INaturalLanguageQueryParser inner, IMemoryCache cache, TimeSpan ttl) : INaturalLanguageQueryParser
{
    public async Task<ParsedQuery> ParseAsync(string text, CancellationToken ct)
    {
        var key = Normalize(text);
        if (key.Length == 0)
        {
            return await inner.ParseAsync(text, ct);
        }

        if (cache.TryGetValue(key, out ParsedQuery? cached) && cached is not null)
        {
            return cached;
        }

        var result = await inner.ParseAsync(text, ct);
        if (result.Provider == LlmQueryParser.ProviderId && ttl > TimeSpan.Zero)
        {
            cache.Set(key, result, new MemoryCacheEntryOptions { Size = 1, AbsoluteExpirationRelativeToNow = ttl });
        }

        return result;
    }

    internal static string Normalize(string? text) =>
        Whitespace().Replace((text ?? string.Empty).Trim(), " ").ToLowerInvariant();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
