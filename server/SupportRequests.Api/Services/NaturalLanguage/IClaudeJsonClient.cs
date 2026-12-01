using System.Text.Json;

namespace SupportRequests.Api.Services.NaturalLanguage;

/// <summary>
/// Minimal seam over the LLM SDK: send a system prompt + user text, get back the raw JSON text the model
/// produced under a JSON schema. Tests fake this interface so they never touch the network.
/// </summary>
public interface IClaudeJsonClient
{
    Task<LlmCompletion> CompleteJsonAsync(
        string systemPrompt,
        string userText,
        IReadOnlyDictionary<string, JsonElement> jsonSchema,
        CancellationToken ct);
}

/// <param name="Text">Concatenated text blocks of the answer (expected to be a JSON document).</param>
/// <param name="StopReason">The model's stop reason, e.g. "end_turn", "refusal", "max_tokens".</param>
public sealed record LlmCompletion(string Text, string? StopReason, long InputTokens, long OutputTokens);
