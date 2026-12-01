using System.Text;
using System.Text.Json;
using Anthropic;
using Anthropic.Models.Messages;
using Microsoft.Extensions.Options;

namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>The only class that touches the Anthropic SDK. The API key comes from configuration/environment only.</summary>
public sealed class AnthropicClaudeJsonClient : IClaudeJsonClient
{
    public const string ApiKeyConfigKey = "ANTHROPIC_API_KEY";
    private const int MaxTokens = 4096; // room for (always-on) thinking + a tiny JSON answer

    private readonly AnthropicClient _client;
    private readonly string _model;

    public AnthropicClaudeJsonClient(IConfiguration configuration, IOptions<LlmOptions> options)
    {
        var llm = options.Value;
        _model = llm.Model;
        _client = new AnthropicClient
        {
            ApiKey = configuration[ApiKeyConfigKey],
            Timeout = TimeSpan.FromSeconds(Math.Max(1, llm.TimeoutSeconds)),
            MaxRetries = 1,
        };
    }

    public async Task<LlmCompletion> CompleteJsonAsync(
        string systemPrompt,
        string userText,
        IReadOnlyDictionary<string, JsonElement> jsonSchema,
        CancellationToken ct)
    {
        // Opus 5.5: no temperature/top_p/top_k, no thinking config, no prefill, no forced tool_choice.
        var response = await _client.Messages.Create(new MessageCreateParams
        {
            Model = _model,
            MaxTokens = MaxTokens,
            System = systemPrompt,
            Messages = [new UserMessageParam { Content = userText }],
            OutputConfig = new OutputConfig
            {
                Effort = Effort.Low,
                Format = new JsonOutputFormat { Schema = new Dictionary<string, JsonElement>(jsonSchema) },
            },
        }, ct);

        var text = new StringBuilder();
        foreach (var block in response.Content.Select(b => b.Value).OfType<TextBlock>())
        {
            text.Append(block.Text);
        }

        return new LlmCompletion(
            text.ToString(), response.StopReason?.ToString(), response.Usage.InputTokens, response.Usage.OutputTokens);
    }
}
