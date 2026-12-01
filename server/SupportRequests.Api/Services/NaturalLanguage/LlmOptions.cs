namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>Bound from <c>NaturalLanguage:Llm</c>.</summary>
public sealed class LlmOptions
{
    public const string SectionName = "NaturalLanguage:Llm";

    /// <summary>
    /// Model id. A cheaper model such as "claude-haiku-5-5" can be configured for this simple extraction task;
    /// the default stays "claude-opus-5-5".
    /// </summary>
    public string Model { get; set; } = "claude-opus-5-5";

    /// <summary>Overall time budget for one parse; on expiry the keyword parser answers instead.</summary>
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>How long a successful LLM parse is cached.</summary>
    public int CacheMinutes { get; set; } = 60;
}
