using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SupportRequests.Api.Domain;
using SupportRequests.Api.Services.NaturalLanguage;

namespace SupportRequests.Tests;

/// <summary>Skipped unless RUN_LIVE_LLM_TESTS=1 and ANTHROPIC_API_KEY are set in the environment.</summary>
public sealed class LiveLlmFactAttribute : FactAttribute
{
    public LiveLlmFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("RUN_LIVE_LLM_TESTS") != "1")
        {
            Skip = "Live LLM test: set RUN_LIVE_LLM_TESTS=1 and ANTHROPIC_API_KEY to run.";
        }
        else if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")))
        {
            Skip = "Live LLM test: ANTHROPIC_API_KEY is not set.";
        }
    }
}

public class LiveLlmTests
{
    private static LlmQueryParser CreateParser()
    {
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        var options = Options.Create(new LlmOptions());
        var client = new AnthropicClaudeJsonClient(configuration, options);
        return new LlmQueryParser(client, new KeywordQueryParser(TestKeywords.Default, TimeProvider.System), TestKeywords.Default, TimeProvider.System,
            options, NullLogger<LlmQueryParser>.Instance);
    }

    [LiveLlmFact]
    public async Task CanonicalSentence_Approved_NonProfit_Sport_2025()
    {
        var r = await CreateParser().ParseAsync("הצג בקשות שאושרו לעמותות בספורט ב-2025", CancellationToken.None);

        Assert.Equal("llm", r.Provider);
        Assert.Equal((ApplicantType.NonProfit, SupportField.Sport, RequestStatus.Approved, 2025),
            (r.ApplicantType!.Value, r.Field!.Value, r.Status!.Value, r.Year!.Value));
    }

    [LiveLlmFact]
    public async Task CanonicalSentence_CulturalInstitution_Rejected_2023()
    {
        var r = await CreateParser().ParseAsync("בקשות של מוסדות תרבות שנדחו ב-2023", CancellationToken.None);

        Assert.Equal("llm", r.Provider);
        Assert.Equal(ApplicantType.CulturalInstitution, r.ApplicantType);
        Assert.Null(r.Field);
        Assert.Equal(RequestStatus.Rejected, r.Status);
        Assert.Equal(2023, r.Year);
    }

    [LiveLlmFact]
    public async Task CanonicalSentence_Libraries_InReview()
    {
        var r = await CreateParser().ParseAsync("ספריות בבדיקה", CancellationToken.None);

        Assert.Equal("llm", r.Provider);
        Assert.Equal(SupportField.Libraries, r.Field);
        Assert.Equal(RequestStatus.InReview, r.Status);
    }
}
