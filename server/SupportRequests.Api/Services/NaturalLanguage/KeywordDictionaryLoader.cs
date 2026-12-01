using System.Globalization;
using System.Text.Json;
using SupportRequests.Api.Domain;

namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>
/// Reads and validates the keyword data file. Every problem throws <see cref="InvalidOperationException"/>
/// naming the file and the exact JSON path, so a bad edit stops the API at startup with a clear message.
/// </summary>
public static class KeywordDictionaryLoader
{
    public const string DefaultFileName = "keywords.he.json";

    private static readonly JsonDocumentOptions JsonOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    private static readonly string[] TopLevelProperties = ["applicantType", "field", "status", "relativeYear", "phrases"];
    private static readonly string[] PhraseProperties = ["words", "applicantType", "field", "status", "relativeYear"];

    public static string DefaultPath() => Path.Combine(AppContext.BaseDirectory, "Keywords", DefaultFileName);

    public static KeywordDictionary Load(string path)
    {
        if (!File.Exists(path))
        {
            throw new InvalidOperationException(
                $"Keywords file not found: '{path}'. Create it, or point '{NaturalLanguageServiceCollectionExtensions.KeywordsFileConfigKey}' at an existing file.");
        }

        string json;
        try
        {
            json = File.ReadAllText(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException($"Keywords file '{path}' could not be read: {ex.Message}", ex);
        }

        return Parse(json, path);
    }

    /// <param name="path">Used only in error messages.</param>
    public static KeywordDictionary Parse(string json, string path)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw Error(path, $"not valid JSON ({ex.Message})");
        }

        using (document)
        {
            return Build(document.RootElement, path);
        }
    }

    private static InvalidOperationException Error(string path, string problem) =>
        new($"Invalid keywords file '{path}': {problem}");

    private static KeywordDictionary Build(JsonElement root, string path)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            throw Error(path, "the root must be a JSON object");
        }

        foreach (var property in root.EnumerateObject())
        {
            if (!TopLevelProperties.Contains(property.Name, StringComparer.Ordinal))
            {
                throw Error(path, $"unknown property '$.{property.Name}' (allowed: {string.Join(", ", TopLevelProperties)})");
            }
        }

        var words = new Dictionary<string, KeywordMeaning>(StringComparer.Ordinal);
        var phrases = new List<KeywordPhrase>();

        ReadEnumCategory<ApplicantType>(root, "applicantType", path, words, v => new(ApplicantType: v));
        ReadEnumCategory<SupportField>(root, "field", path, words, v => new(Field: v));
        ReadEnumCategory<RequestStatus>(root, "status", path, words, v => new(Status: v));
        ReadRelativeYears(root, path, words);
        ReadPhrases(root, path, phrases);

        EnsureReachable<ApplicantType>("applicantType", path, words, phrases, m => m.ApplicantType);
        EnsureReachable<SupportField>("field", path, words, phrases, m => m.Field);
        EnsureReachable<RequestStatus>("status", path, words, phrases, m => m.Status);

        return new KeywordDictionary(words, phrases);
    }

    private static void ReadEnumCategory<T>(
        JsonElement root, string category, string path,
        Dictionary<string, KeywordMeaning> words, Func<T, KeywordMeaning> meaningOf) where T : struct, Enum
    {
        if (!root.TryGetProperty(category, out var section))
        {
            throw Error(path, $"missing required property '$.{category}'");
        }

        if (section.ValueKind != JsonValueKind.Object)
        {
            throw Error(path, $"'$.{category}' must be an object mapping {typeof(T).Name} names to arrays of words");
        }

        foreach (var entry in section.EnumerateObject())
        {
            var jsonPath = $"$.{category}.{entry.Name}";
            if (!Enum.GetNames<T>().Contains(entry.Name, StringComparer.Ordinal))
            {
                throw Error(path,
                    $"unknown {typeof(T).Name} name '{entry.Name}' at '{jsonPath}' (allowed: {string.Join(", ", Enum.GetNames<T>())})");
            }

            var meaning = meaningOf(Enum.Parse<T>(entry.Name));
            AddWords(entry.Value, jsonPath, path, words, meaning);
        }
    }

    private static void ReadRelativeYears(JsonElement root, string path, Dictionary<string, KeywordMeaning> words)
    {
        if (!root.TryGetProperty("relativeYear", out var section))
        {
            return;
        }

        if (section.ValueKind != JsonValueKind.Object)
        {
            throw Error(path, "'$.relativeYear' must be an object mapping integer offsets to arrays of words");
        }

        foreach (var entry in section.EnumerateObject())
        {
            var jsonPath = $"$.relativeYear.{entry.Name}";
            if (!int.TryParse(entry.Name, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var offset))
            {
                throw Error(path, $"relativeYear key '{entry.Name}' at '{jsonPath}' is not an integer");
            }

            AddWords(entry.Value, jsonPath, path, words, new KeywordMeaning(RelativeYearOffset: offset));
        }
    }

    private static void AddWords(
        JsonElement array, string jsonPath, string path,
        Dictionary<string, KeywordMeaning> words, KeywordMeaning meaning)
    {
        if (array.ValueKind != JsonValueKind.Array)
        {
            throw Error(path, $"'{jsonPath}' must be an array of strings");
        }

        var index = 0;
        foreach (var item in array.EnumerateArray())
        {
            var itemPath = $"{jsonPath}[{index++}]";
            var word = ReadWord(item, itemPath, path);

            if (words.TryGetValue(word, out var existing))
            {
                if (existing != meaning)
                {
                    throw Error(path,
                        $"ambiguous word '{word}' at '{itemPath}': it is already mapped to a different meaning ({Describe(existing)}), now {Describe(meaning)}");
                }

                continue; // exact duplicate: tolerated
            }

            words[word] = meaning;
        }
    }

    private static string ReadWord(JsonElement item, string itemPath, string path)
    {
        var word = item.ValueKind == JsonValueKind.String ? item.GetString()?.Trim() : null;
        if (string.IsNullOrEmpty(word))
        {
            throw Error(path, $"'{itemPath}' must be a non-empty string");
        }

        return word;
    }

    private static void ReadPhrases(JsonElement root, string path, List<KeywordPhrase> phrases)
    {
        if (!root.TryGetProperty("phrases", out var section))
        {
            return;
        }

        if (section.ValueKind != JsonValueKind.Array)
        {
            throw Error(path, "'$.phrases' must be an array");
        }

        var index = 0;
        foreach (var item in section.EnumerateArray())
        {
            var jsonPath = $"$.phrases[{index++}]";
            if (item.ValueKind != JsonValueKind.Object)
            {
                throw Error(path, $"'{jsonPath}' must be an object");
            }

            foreach (var property in item.EnumerateObject())
            {
                if (!PhraseProperties.Contains(property.Name, StringComparer.Ordinal))
                {
                    throw Error(path,
                        $"unknown property '{jsonPath}.{property.Name}' (allowed: {string.Join(", ", PhraseProperties)})");
                }
            }

            if (!item.TryGetProperty("words", out var wordsElement) || wordsElement.ValueKind != JsonValueKind.Array)
            {
                throw Error(path, $"'{jsonPath}.words' must be an array of at least 2 strings");
            }

            var phraseWords = new List<string>();
            var w = 0;
            foreach (var wordElement in wordsElement.EnumerateArray())
            {
                phraseWords.Add(ReadWord(wordElement, $"{jsonPath}.words[{w++}]", path));
            }

            if (phraseWords.Count < 2)
            {
                throw Error(path, $"'{jsonPath}.words' must contain at least 2 words (use the single-word arrays for one word)");
            }

            var targets = PhraseProperties.Skip(1).Where(p => item.TryGetProperty(p, out _)).ToList();
            if (targets.Count != 1)
            {
                throw Error(path,
                    $"'{jsonPath}' must have exactly one target property (applicantType, field, status or relativeYear), found {targets.Count}");
            }

            phrases.Add(new KeywordPhrase(phraseWords, ReadPhraseMeaning(item, targets[0], jsonPath, path)));
        }
    }

    private static KeywordMeaning ReadPhraseMeaning(JsonElement phrase, string target, string jsonPath, string path)
    {
        var value = phrase.GetProperty(target);
        var valuePath = $"{jsonPath}.{target}";

        return target switch
        {
            "applicantType" => new(ApplicantType: ReadEnumName<ApplicantType>(value, valuePath, path)),
            "field" => new(Field: ReadEnumName<SupportField>(value, valuePath, path)),
            "status" => new(Status: ReadEnumName<RequestStatus>(value, valuePath, path)),
            _ => new(RelativeYearOffset: value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var offset)
                ? offset
                : throw Error(path, $"'{valuePath}' must be an integer")),
        };
    }

    private static T ReadEnumName<T>(JsonElement value, string valuePath, string path) where T : struct, Enum
    {
        var name = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (name is null || !Enum.GetNames<T>().Contains(name, StringComparer.Ordinal))
        {
            throw Error(path,
                $"unknown {typeof(T).Name} name '{(name ?? value.ToString())}' at '{valuePath}' (allowed: {string.Join(", ", Enum.GetNames<T>())})");
        }

        return Enum.Parse<T>(name);
    }

    private static void EnsureReachable<T>(
        string category, string path, Dictionary<string, KeywordMeaning> words, List<KeywordPhrase> phrases,
        Func<KeywordMeaning, T?> select) where T : struct, Enum
    {
        foreach (var value in Enum.GetValues<T>())
        {
            var reachable = words.Values.Any(m => Equals(select(m), value))
                            || phrases.Any(p => Equals(select(p.Meaning), value));
            if (!reachable)
            {
                throw Error(path,
                    $"{typeof(T).Name} '{value}' has no words: add at least one word at '$.{category}.{value}' or a phrase that targets it");
            }
        }
    }

    private static string Describe(KeywordMeaning m) =>
        m.ApplicantType is { } a ? $"applicantType {a}"
        : m.Field is { } f ? $"field {f}"
        : m.Status is { } s ? $"status {s}"
        : $"relativeYear {m.RelativeYearOffset}";
}
