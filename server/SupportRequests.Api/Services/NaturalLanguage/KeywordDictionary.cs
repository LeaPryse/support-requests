using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>What a keyword means: exactly one of the four properties is set.</summary>
public readonly record struct KeywordMeaning(
    ApplicantType? ApplicantType = null,
    SupportField? Field = null,
    RequestStatus? Status = null,
    int? RelativeYearOffset = null);

/// <summary>A multi-word phrase (each word compared after prefix stripping) with its meaning.</summary>
public sealed record KeywordPhrase(IReadOnlyList<string> Words, KeywordMeaning Meaning);

/// <summary>
/// Immutable, compiled Hebrew keyword dictionary. Built and validated by <see cref="KeywordDictionaryLoader"/>;
/// shared by <see cref="KeywordQueryParser"/> and the <see cref="LlmQueryParser"/> prompt.
/// </summary>
public sealed class KeywordDictionary
{
    private readonly Dictionary<string, KeywordMeaning> _words;
    private readonly Dictionary<KeywordMeaning, List<string>> _display;

    internal KeywordDictionary(
        Dictionary<string, KeywordMeaning> words, IReadOnlyList<KeywordPhrase> phrases)
    {
        _words = words;
        Phrases = phrases;

        // Display lists for prompts: single words in file order, then phrases joined with a space.
        _display = [];
        foreach (var (word, meaning) in words)
        {
            Add(meaning, word);
        }

        foreach (var phrase in phrases)
        {
            Add(phrase.Meaning, string.Join(' ', phrase.Words));
        }
    }

    /// <summary>Phrases in file order (first match wins).</summary>
    public IReadOnlyList<KeywordPhrase> Phrases { get; }

    public int WordCount => _words.Count;

    public bool TryGetWord(string word, out KeywordMeaning meaning) => _words.TryGetValue(word, out meaning);

    public IReadOnlyList<string> WordsFor(ApplicantType value) => Display(new(ApplicantType: value));

    public IReadOnlyList<string> WordsFor(SupportField value) => Display(new(Field: value));

    public IReadOnlyList<string> WordsFor(RequestStatus value) => Display(new(Status: value));

    private IReadOnlyList<string> Display(KeywordMeaning key) =>
        _display.TryGetValue(key, out var list) ? list : [];

    private void Add(KeywordMeaning meaning, string text)
    {
        if (!_display.TryGetValue(meaning, out var list))
        {
            _display[meaning] = list = [];
        }

        list.Add(text);
    }
}
