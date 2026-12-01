---
name: nl-query-parser
description: Design and rules for converting a free-text Hebrew question into search filters - the INaturalLanguageQueryParser abstraction, the keyword-based default implementation, the optional LLM implementation, and how to test it. Use when working on the free-text query feature.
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
    string Provider);                           // "keyword" | "llm" ...
```
The endpoint `POST /api/search/natural` returns the parsed filters AND the first page of results, so the UI can show "understood as: ..." chips and let the user edit them in the filter form.

## Provider selection
`appsettings.json`:
```json
"NaturalLanguage": { "Provider": "Keyword" }   // Keyword | Llm
```
Register the implementation in `Program.cs` by switch on this value. Only `Keyword` exists in this POC; an unknown value fails fast at startup with a clear message. Adding a provider = new class + one case; nothing else changes.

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

## LLM parser (NOT implemented in this POC - design reference for README question 2 only)
- Prompt the model to return strict JSON matching ParsedQuery's four fields with enum values from a fixed list; validate and map; on any failure fall back to the keyword parser.
- API key from environment variable only. Load the `claude-api` skill before writing this code to get current model IDs and SDK usage.

## Tests (xUnit `[Theory]`)
Must include at least:
- "הצג בקשות שאושרו לעמותות בספורט ב-2025" -> Approved, NonProfit, Sport, 2025
- "בקשות של מוסדות תרבות שנדחו ב-2023" -> Rejected, CulturalInstitution, Field=null, 2023
- "ספריות בבדיקה" -> InReview, Libraries
- "רשויות מקומיות מוזיאונים 2024" -> LocalAuthority, Museums, 2024
- "שלום" -> all null
