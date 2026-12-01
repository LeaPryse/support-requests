using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Tests;

internal sealed class FakeClaudeClient(Func<string, string, CancellationToken, Task<LlmCompletion>> handler) : IClaudeJsonClient
{
    public int Calls { get; private set; }
    public string? LastSystemPrompt { get; private set; }
    public string? LastUserText { get; private set; }
    public IReadOnlyDictionary<string, JsonElement>? LastSchema { get; private set; }

    public static FakeClaudeClient Returning(string json, string? stopReason = "end_turn") =>
        new((_, _, _) => Task.FromResult(new LlmCompletion(json, stopReason, 10, 5)));

    public Task<LlmCompletion> CompleteJsonAsync(
        string systemPrompt, string userText, IReadOnlyDictionary<string, JsonElement> jsonSchema, CancellationToken ct)
    {
        Calls++;
        LastSystemPrompt = systemPrompt;
        LastUserText = userText;
        LastSchema = jsonSchema;
        return handler(systemPrompt, userText, ct);
    }
}

public class LlmQueryParserTests
{
    private const string Canonical = "הצג בקשות שאושרו לעמותות בספורט ב-2025";
    private static readonly FixedTimeProvider Clock = new(new DateTimeOffset(2025, 6, 15, 12, 0, 0, TimeSpan.Zero));

    private static LlmQueryParser Create(FakeClaudeClient client, int timeoutSeconds = 10) =>
        new(client, new KeywordQueryParser(TestKeywords.Default, Clock), TestKeywords.Default, Clock,
            Options.Create(new LlmOptions { TimeoutSeconds = timeoutSeconds }), NullLogger<LlmQueryParser>.Instance);

    [Fact]
    public async Task ValidAnswer_IsUsed_WithLlmProvider()
    {
        var client = FakeClaudeClient.Returning(
            """{"applicantType":"NonProfit","field":"Sport","status":"Approved","year":2025}""");

        var result = await Create(client).ParseAsync(Canonical, CancellationToken.None);

        Assert.Equal(ApplicantType.NonProfit, result.ApplicantType);
        Assert.Equal(SupportField.Sport, result.Field);
        Assert.Equal(RequestStatus.Approved, result.Status);
        Assert.Equal(2025, result.Year);
        Assert.Equal("llm", result.Provider);
        Assert.Empty(result.UnrecognizedHints);
    }

    [Fact]
    public async Task EnumNames_AreCaseInsensitive_AndUnknownPropertiesIgnored()
    {
        var client = FakeClaudeClient.Returning("""{"status":"approved","extra":1}""");

        var result = await Create(client).ParseAsync(Canonical, CancellationToken.None);

        Assert.Equal(RequestStatus.Approved, result.Status);
        Assert.Equal("llm", result.Provider);
    }

    [Fact]
    public async Task AllNullAnswer_IsTrusted_NoFallback()
    {
        var client = FakeClaudeClient.Returning(
            """{"applicantType":null,"field":null,"status":null,"year":null}""");

        // The keyword parser would recognize this text, so provider "llm" + all-null proves no double processing.
        var result = await Create(client).ParseAsync(Canonical, CancellationToken.None);

        Assert.False(result.IsRecognized);
        Assert.Equal("llm", result.Provider);
    }

    [Theory]
    [InlineData("""{"applicantType":"Bogus","field":null,"status":null,"year":null}""")]
    [InlineData("""{"applicantType":"1","field":null,"status":null,"year":null}""")]
    [InlineData("""{"applicantType":1,"field":null,"status":null,"year":null}""")]
    [InlineData("""{"applicantType":null,"field":null,"status":"Approved,Rejected","year":null}""")]
    [InlineData("""{"applicantType":null,"field":null,"status":null,"year":2019}""")]
    [InlineData("""{"applicantType":null,"field":null,"status":null,"year":"2024"}""")]
    [InlineData("""{"applicantType":null,"field":null,"status":null,"year":2024.5}""")]
    [InlineData("not json")]
    [InlineData("")]
    [InlineData("[]")]
    public async Task InvalidAnswer_FallsBackToKeyword(string answer)
    {
        var result = await Create(FakeClaudeClient.Returning(answer)).ParseAsync(Canonical, CancellationToken.None);

        AssertKeywordResult(result);
    }

    [Fact]
    public async Task Refusal_FallsBack()
    {
        var client = FakeClaudeClient.Returning("""{"status":"Rejected"}""", stopReason: "refusal");

        AssertKeywordResult(await Create(client).ParseAsync(Canonical, CancellationToken.None));
    }

    [Fact]
    public async Task MaxTokens_FallsBack()
    {
        var client = FakeClaudeClient.Returning("""{"status":"Rejected"}""", stopReason: "max_tokens");

        AssertKeywordResult(await Create(client).ParseAsync(Canonical, CancellationToken.None));
    }

    [Fact]
    public async Task ClientThrows_FallsBack()
    {
        var client = new FakeClaudeClient((_, _, _) => throw new HttpRequestException("boom"));

        AssertKeywordResult(await Create(client).ParseAsync(Canonical, CancellationToken.None));
    }

    [Fact]
    public async Task ClientTimeoutException_FallsBack()
    {
        var client = new FakeClaudeClient((_, _, _) => throw new TaskCanceledException("sdk timeout"));

        AssertKeywordResult(await Create(client).ParseAsync(Canonical, CancellationToken.None));
    }

    [Fact]
    public async Task SlowClient_IsCutOffByConfiguredTimeout_AndFallsBack()
    {
        var client = new FakeClaudeClient(async (_, _, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return new LlmCompletion("{}", "end_turn", 0, 0);
        });

        var result = await Create(client, timeoutSeconds: 1).ParseAsync(Canonical, CancellationToken.None);

        AssertKeywordResult(result);
    }

    [Fact]
    public async Task EmptyText_FallsBack_WithoutCallingTheModel()
    {
        var client = FakeClaudeClient.Returning("""{"status":"Approved"}""");

        var result = await Create(client).ParseAsync("   ", CancellationToken.None);

        Assert.Equal(0, client.Calls);
        Assert.Equal("keyword", result.Provider);
        Assert.False(result.IsRecognized);
    }

    [Fact]
    public async Task CallerCancellation_Propagates()
    {
        using var cts = new CancellationTokenSource();
        var client = new FakeClaudeClient(async (_, _, ct) =>
        {
            await cts.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return new LlmCompletion("{}", "end_turn", 0, 0);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create(client).ParseAsync(Canonical, cts.Token));
    }

    [Fact]
    public async Task AlreadyCancelled_Propagates_WithoutCallingTheModel()
    {
        var client = FakeClaudeClient.Returning("{}");

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Create(client).ParseAsync(Canonical, new CancellationToken(true)));
        Assert.Equal(0, client.Calls);
    }

    [Fact]
    public async Task Prompt_ContainsTodayAndAllEnumNames_AndUserTextIsSentAsData()
    {
        var client = FakeClaudeClient.Returning("{}");

        await Create(client).ParseAsync(Canonical, CancellationToken.None);

        var prompt = client.LastSystemPrompt!;
        Assert.Contains("2025-06-15", prompt);
        foreach (var name in Enum.GetNames<ApplicantType>().Concat(Enum.GetNames<SupportField>()).Concat(Enum.GetNames<RequestStatus>()))
        {
            Assert.Contains(name, prompt);
        }

        Assert.Equal(Canonical, client.LastUserText);
        Assert.DoesNotContain(Canonical, prompt);
    }

    [Fact]
    public async Task Schema_RequiresAllFourFilters_AndForbidsAdditionalProperties()
    {
        var client = FakeClaudeClient.Returning("{}");

        await Create(client).ParseAsync(Canonical, CancellationToken.None);

        var schema = client.LastSchema!;
        var required = schema["required"].EnumerateArray().Select(e => e.GetString()).ToArray();
        Assert.Equal(["applicantType", "field", "status", "year"], required);
        Assert.False(schema["additionalProperties"].GetBoolean());
        Assert.Contains("NonProfit", schema["properties"].GetRawText());
    }

    private static void AssertKeywordResult(ParsedQuery result)
    {
        // The keyword parser's answer for the canonical sentence.
        Assert.Equal("keyword", result.Provider);
        Assert.Equal(ApplicantType.NonProfit, result.ApplicantType);
        Assert.Equal(SupportField.Sport, result.Field);
        Assert.Equal(RequestStatus.Approved, result.Status);
        Assert.Equal(2025, result.Year);
    }
}
