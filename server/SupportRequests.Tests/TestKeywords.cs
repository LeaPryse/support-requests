using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Tests;

/// <summary>The real shipped keyword file, loaded once.</summary>
internal static class TestKeywords
{
    public static KeywordDictionary Default { get; } = KeywordDictionaryLoader.Load(KeywordDictionaryLoader.DefaultPath());
}
