---
name: nl-query-parser
description: Design and rules for converting a free-text Hebrew question into search filters - the INaturalLanguageQueryParser abstraction, the keyword-based default implementation, the LLM implementation, and how to test it. Use when working on the free-text query feature.
---

# Natural-language -> search filters

## Contract
```csharp
public interface INaturalLanguageQueryParser
{
    Task<ParsedQuery> ParseAsync(string text, CancellationToken ct);
}

public record ParsedQuery(
    ApplicantType? ApplicantType,
    SupportField? Field,
    RequestStatus? Status,
    int? Year,
    IReadOnlyList<string> UnrecognizedHints,   // optional: tokens we could not map
    string Provider);                           // "keyword" | "llm"
```
The endpoint `POST /api/search/natural` returns the parsed filters AND the first page of results, so the UI can show "understood as: ..." chips and let the user edit them in the filter form.

## Provider selection
`appsettings.json`:
```json
"NaturalLanguage": {
  "Provider": "Llm",                       // Keyword | Llm (case-insensitive)
  "Llm": { "Model": "claude-opus-5-5", "TimeoutSeconds": 10, "CacheMinutes": 60 }
}
```
`AddNaturalLanguageParser` switches on the value; unknown/missing fails fast ("Supported values: Keyword, Llm").
- `Keyword`: `KeywordQueryParser` only.
- `Llm` **without** `ANTHROPIC_API_KEY` (read via `IConfiguration`, i.e. env var): keyword parser only + one startup WARNING. The project always works offline.
- `Llm` **with** a key: `CachingQueryParser( LlmQueryParser( IClaudeJsonClient -> AnthropicClaudeJsonClient, fallback KeywordQueryParser ) )`.
Adding a provider = new class + one case. The key is never logged or returned. Tests force `Provider=Keyword` and blank the key (`TestWebApplicationFactory`).

## Keyword parser (default, no external dependency)
- Normalize: trim, remove Hebrew prefixes ה/ו/ב/ל/מ/ש/כ when the rest of the word matches a known keyword (e.g. "לעמותות" -> "עמותות", "בספורט" -> "ספורט", "שאושרו" -> "אושרו").
- Keyword dictionaries (include singular/plural/verb forms):
  - ApplicantType: עמותה/עמותות -> NonProfit; רשות/רשויות/מקומית/עירייה/מועצה -> LocalAuthority; אגודה/אגודות -> Association; מוסד/מוסדות תרבות -> CulturalInstitution
  - Field: תרבות -> Culture; ספורט -> Sport; מוזיאון/מוזיאונים -> Museums; ספרייה/ספריות -> Libraries
  - Status: הוגשה/הוגשו/הגשה -> Submitted; בבדיקה/בדיקה/בטיפול -> InReview; אושרה/אושרו/מאושרות -> Approved; נדחתה/נדחו/דחויות -> Rejected
  - Year: regex `(?<!\d)(20\d{2})(?!\d)` (not `\b`: in .NET Hebrew letters are word characters, so `\b` fails on "ב2025"); also "השנה"/"שנה שעברה" relative to current year. A year outside the supported list (2023-2025) is ignored (treated as not recognized).
- Ambiguity: "מוסד תרבות" must map to ApplicantType=CulturalInstitution and must NOT also set Field=Culture. Match multi-word phrases before single words.
- If nothing is recognized, return all-null filters. The API then returns 200 with `recognized: false`, does NOT run the search, and returns an empty page; the client shows its own Hebrew hint (see `docs/API.md`). `UnrecognizedHints` is internal (logging/tests) and not exposed by the API.
- `Provider` is the lowercase provider id (`"keyword"`), returned as `provider` in `NaturalSearchResponse`.

## LLM parser (implemented)
Files in `Services/NaturalLanguage/`: `IClaudeJsonClient` (one method returning the raw JSON text + stop reason + token usage), `AnthropicClaudeJsonClient` (the ONLY class touching the `Anthropic` NuGet SDK), `LlmQueryParser`, `CachingQueryParser`, `LlmOptions`.
- **Request**: system prompt (English; domain, the 4 filters, allowed enum names with Hebrew labels from `EnumLabels` + synonyms, today's date from `TimeProvider`, rules) + the user text as the user message (data, never instructions). Structured output via `OutputConfig.Format = JsonOutputFormat` with a schema of 4 required nullable fields, `additionalProperties:false`. Model `claude-opus-5-5` by default (configurable; a cheaper model such as `claude-haiku-5-5` suits this extraction task), `Effort.Low`, `MaxTokens=4096`, SDK timeout + `MaxRetries=1`, overall budget enforced with a linked `CancelAfter(TimeoutSeconds)`. Opus 5.5 rules: no temperature/top_p/top_k, no thinking config, no prefill, no forced tool_choice. No `cache_control` (prompt is far below the caching minimum).
- **Extraction rules** (in the prompt): only what is explicitly stated; null when absent/ambiguous; null for negated values or several values of one filter; relative years only from the injected date and only 2023-2025.
- **Validation (never trust the model)**: `JsonDocument`; enums must be defined names (case-insensitive; numeric strings and unknown names rejected); year must be an integer passing `SupportedYears.IsSupported`; unknown properties ignored; any invalid value invalidates the whole answer. A valid all-null answer is trusted (provider `llm`, no second pass).
- **Fallback**: ANY failure (HTTP, auth, rate limit, timeout, refusal, `max_tokens`, bad JSON, invalid values, empty text) -> `KeywordQueryParser` result with `Provider="keyword"`; logged at Warning with reason + exception TYPE. Only caller cancellation (`ct`) propagates.
- **Provider id**: `ParsedQuery.Provider` is `"llm"` when the model's answer was used, `"keyword"` otherwise; `UnrecognizedHints` is empty for llm.
- **Cache**: `CachingQueryParser` (own bounded `MemoryCache`, 1000 entries, TTL `NaturalLanguage:Llm:CacheMinutes`), key = trimmed, whitespace-collapsed, lower-cased text; caches ONLY `Provider=="llm"` results so a failure is retried next time.
- **Logging**: Information = provider, latency ms, token usage; Warning = fallback reason. Never the question text or the raw model output.
- **Live test**: `LiveLlmTests` (custom `LiveLlmFactAttribute`) is skipped unless `RUN_LIVE_LLM_TESTS=1` and `ANTHROPIC_API_KEY` are set, e.g. `RUN_LIVE_LLM_TESTS=1 ANTHROPIC_API_KEY=... dotnet test --filter LiveLlmTests`. All other tests fake `IClaudeJsonClient` and never use the network.

## Tests (xUnit `[Theory]`)
Keyword parser cases below; LLM parser, caching and provider-selection tests live in `LlmQueryParserTests`, `CachingTests`, `ProviderSelectionTests` (fake client).
Must include at least:
- "הצג בקשות שאושרו לעמותות בספורט ב-2025" -> Approved, NonProfit, Sport, 2025
- "בקשות של מוסדות תרבות שנדחו ב-2023" -> Rejected, CulturalInstitution, Field=null, 2023
- "ספריות בבדיקה" -> InReview, Libraries
- "רשויות מקומיות מוזיאונים 2024" -> LocalAuthority, Museums, 2024
- "שלום" -> all null
