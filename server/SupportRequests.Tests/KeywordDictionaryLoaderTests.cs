using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Tests;

public sealed class KeywordDictionaryLoaderTests : IDisposable
{
    private const string TestPath = "test-keywords.json";
    private readonly string _dir = Directory.CreateTempSubdirectory("keywords-tests-").FullName;

    public void Dispose() => Directory.Delete(_dir, recursive: true);

    private static JsonObject DefaultJson() =>
        JsonNode.Parse(File.ReadAllText(KeywordDictionaryLoader.DefaultPath()),
            documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!
            .AsObject();

    private static InvalidOperationException Fails(string json)
    {
        var ex = Assert.Throws<InvalidOperationException>(() => KeywordDictionaryLoader.Parse(json, TestPath));
        Assert.Contains(TestPath, ex.Message);
        return ex;
    }

    private static InvalidOperationException Fails(JsonObject json) => Fails(json.ToJsonString());

    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero));

    [Fact]
    public void DefaultFile_Loads_AndEveryEnumValueIsReachable()
    {
        var d = TestKeywords.Default;

        foreach (var v in Enum.GetValues<ApplicantType>()) Assert.NotEmpty(d.WordsFor(v));
        foreach (var v in Enum.GetValues<SupportField>()) Assert.NotEmpty(d.WordsFor(v));
        foreach (var v in Enum.GetValues<RequestStatus>()) Assert.NotEmpty(d.WordsFor(v));
        Assert.Equal(5, d.Phrases.Count);
    }

    [Fact]
    public void DefaultFile_IsUtf8WithoutBom()
    {
        var bytes = File.ReadAllBytes(KeywordDictionaryLoader.DefaultPath());

        Assert.False(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
    }

    [Fact]
    public void CommentsAndTrailingCommas_AreAccepted()
    {
        var json = File.ReadAllText(KeywordDictionaryLoader.DefaultPath())
            .Replace("\"עמותות\", \"עמותת\"]", "\"עמותות\", \"עמותת\", ]")
            .Replace("\"Sport\":", "// note\n    \"Sport\":");

        var d = KeywordDictionaryLoader.Parse(json, TestPath);

        Assert.True(d.TryGetWord("עמותת", out _));
    }

    [Fact]
    public void MissingFile_NamesTheExpectedPath()
    {
        var path = Path.Combine(_dir, "nope.json");

        var ex = Assert.Throws<InvalidOperationException>(() => KeywordDictionaryLoader.Load(path));

        Assert.Contains(path, ex.Message);
    }

    [Fact]
    public void InvalidJson_Fails() => Assert.Contains("not valid JSON", Fails("{ nope").Message);

    [Fact]
    public void UnknownEnumName_FailsWithJsonPath()
    {
        var json = DefaultJson();
        json["applicantType"]!.AsObject()["NonProfitt"] = new JsonArray { "עמותה" };

        var ex = Fails(json);

        Assert.Contains("NonProfitt", ex.Message);
        Assert.Contains("$.applicantType.NonProfitt", ex.Message);
    }

    [Fact]
    public void EnumValueWithoutWordsOrPhrases_Fails()
    {
        var json = DefaultJson();
        json["phrases"]!.AsArray().Clear(); // CulturalInstitution was reachable only through phrases

        Assert.Contains("CulturalInstitution", Fails(json).Message);
    }

    [Fact]
    public void EmptyOrBlankWord_Fails()
    {
        var json = DefaultJson();
        json["field"]!["Sport"]!.AsArray().Add("   ");

        Assert.Contains("$.field.Sport[1]", Fails(json).Message);
    }

    [Fact]
    public void SameWordWithTwoMeanings_AcrossCategories_Fails()
    {
        var json = DefaultJson();
        json["status"]!["Approved"]!.AsArray().Add("ספורט");

        var ex = Fails(json);

        Assert.Contains("ambiguous", ex.Message);
        Assert.Contains("ספורט", ex.Message);
    }

    [Fact]
    public void ExactDuplicate_IsTolerated()
    {
        var json = DefaultJson();
        json["field"]!["Sport"]!.AsArray().Add(" ספורט ");

        var d = KeywordDictionaryLoader.Parse(json.ToJsonString(), TestPath);

        Assert.Single(d.WordsFor(SupportField.Sport));
    }

    [Fact]
    public void Phrase_NeedsTwoWords_AndExactlyOneTarget()
    {
        var oneWord = DefaultJson();
        oneWord["phrases"]!.AsArray().Add(JsonNode.Parse("""{"words":["x"],"field":"Sport"}"""));
        Assert.Contains("at least 2", Fails(oneWord).Message);

        var noTarget = DefaultJson();
        noTarget["phrases"]!.AsArray().Add(JsonNode.Parse("""{"words":["x","y"]}"""));
        Assert.Contains("exactly one target", Fails(noTarget).Message);

        var twoTargets = DefaultJson();
        twoTargets["phrases"]!.AsArray().Add(JsonNode.Parse("""{"words":["x","y"],"field":"Sport","relativeYear":0}"""));
        Assert.Contains("exactly one target", Fails(twoTargets).Message);
    }

    [Fact]
    public void RelativeYear_KeyAndPhraseValue_MustBeIntegers()
    {
        var badKey = DefaultJson();
        badKey["relativeYear"]!.AsObject()["last"] = new JsonArray { "אתמול" };
        Assert.Contains("$.relativeYear.last", Fails(badKey).Message);

        var badValue = DefaultJson();
        badValue["phrases"]!.AsArray().Add(JsonNode.Parse("""{"words":["x","y"],"relativeYear":"one"}"""));
        Assert.Contains("must be an integer", Fails(badValue).Message);
    }

    [Fact]
    public async Task NewWordInDataFile_IsRecognized_WithoutCodeChange()
    {
        var json = DefaultJson();
        json["applicantType"]!["LocalAuthority"]!.AsArray().Add("שגרירות");
        var file = Path.Combine(_dir, "custom.json");
        File.WriteAllText(file, json.ToJsonString());

        var custom = new KeywordQueryParser(KeywordDictionaryLoader.Load(file), Clock);
        var stock = new KeywordQueryParser(TestKeywords.Default, Clock);

        Assert.Equal(ApplicantType.LocalAuthority,
            (await custom.ParseAsync("בקשות של שגרירות", CancellationToken.None)).ApplicantType);
        Assert.Null((await stock.ParseAsync("בקשות של שגרירות", CancellationToken.None)).ApplicantType);
    }

    [Fact]
    public async Task LlmPrompt_UsesDictionaryWords_AndCapsThem()
    {
        var json = DefaultJson();
        json["applicantType"]!["Association"]!.AsArray().Add("מילתבדיקה");
        var many = json["field"]!["Libraries"]!.AsArray();
        for (var i = 0; i < 20; i++)
        {
            many.Add($"מילה{(char)('א' + i)}");
        }

        var dictionary = KeywordDictionaryLoader.Parse(json.ToJsonString(), TestPath);
        var client = FakeClaudeClient.Returning("{}");
        var parser = new LlmQueryParser(client, new KeywordQueryParser(dictionary, Clock), dictionary, Clock,
            Options.Create(new LlmOptions()), NullLogger<LlmQueryParser>.Instance);

        await parser.ParseAsync("שלום", CancellationToken.None);

        var prompt = client.LastSystemPrompt!;
        Assert.Contains("מילתבדיקה", prompt);
        Assert.Contains("CulturalInstitution =", prompt);
        Assert.DoesNotContain("מילהט", prompt); // beyond the per-value cap
    }
}
