# API Contract

Single source of truth for the server (`server/SupportRequests.Api/Contracts/`) and the client (`client/src/app/core/models/`). Any change to a route, DTO or enum goes through the architect first.

## 1. General rules

- Base URL (dev): `http://localhost:5080`. The Angular dev proxy maps `/api` to it, so the client always uses relative `/api/...` URLs.
- JSON only, `camelCase` property names. No versioning, no auth, no sorting parameters.
- Enums travel as their **English names** (strings), never as numbers. Server: `JsonStringEnumConverter(allowIntegerValues: false)`. Query-string enum values are matched case-insensitively; anything that is not a defined name -> 400.
- Hebrew labels are only exposed by `GET /api/lookups`. The client never hard-codes them.
- Nullability: every property listed below is always present in responses. A property typed `X | null` is sent as `null` (not omitted) when it has no value.
- Dates:
  - `submittedAt`: calendar date, `yyyy-MM-dd` (C# `DateOnly`, TS `string`).
  - `createdAt`: ISO-8601 UTC with `Z`, e.g. `2026-12-01T10:00:00Z` (C# `DateTime` with `Kind = Utc`, TS `string`).
- Amounts: JSON numbers in whole or decimal shekels (C# `decimal`, TS `number`). The client formats them as ₪.
- Supported years: `2023`, `2024`, `2025` (the `years` list from `/api/lookups`). Any other `year` value in a request -> 400.

## 2. Enums

| Enum (C# and TS type name) | Values (in declaration order = display order) | Hebrew labels |
|---|---|---|
| `ApplicantType` | `NonProfit`, `LocalAuthority`, `Association`, `CulturalInstitution` | עמותה, רשות מקומית, אגודה, מוסד תרבות |
| `SupportField` | `Culture`, `Sport`, `Museums`, `Libraries` | תרבות, ספורט, מוזיאונים, ספריות |
| `RequestStatus` | `Submitted`, `InReview`, `Approved`, `Rejected` | הוגשה, בבדיקה, אושרה, נדחתה |

TypeScript: string-literal unions, e.g. `export type ApplicantType = 'NonProfit' | 'LocalAuthority' | 'Association' | 'CulturalInstitution';`

## 3. DTOs

The same names are used on both sides (C# `record` in `Contracts/`, TS `interface` in `core/models/`).

### SearchFilters (shared shape - identical everywhere it appears)
| Property | C# | TS | Notes |
|---|---|---|---|
| applicantType | `ApplicantType?` | `ApplicantType \| null` | null = any |
| field | `SupportField?` | `SupportField \| null` | null = any |
| status | `RequestStatus?` | `RequestStatus \| null` | null = any |
| year | `int?` | `number \| null` | null = any; else 2023-2025 |

In request bodies a missing filter property is treated as `null`. In responses all four properties are always present.

### SupportRequestDto
| Property | C# | TS | Notes |
|---|---|---|---|
| id | `int` | `number` | |
| requestNumber | `string` | `string` | e.g. `TR-2025-0042`, unique |
| organizationName | `string` | `string` | Hebrew |
| applicantType | `ApplicantType` | `ApplicantType` | |
| field | `SupportField` | `SupportField` | |
| status | `RequestStatus` | `RequestStatus` | |
| year | `int` | `number` | |
| requestedAmount | `decimal` | `number` | |
| approvedAmount | `decimal?` | `number \| null` | non-null only when `status = Approved` |
| submittedAt | `DateOnly` | `string` | `yyyy-MM-dd` |
| description | `string?` | `string \| null` | not shown in the table |

### PagedResult&lt;T&gt;
| Property | C# | TS |
|---|---|---|
| items | `IReadOnlyList<T>` | `T[]` |
| page | `int` | `number` |
| pageSize | `int` | `number` |
| totalCount | `int` | `number` |

### LookupOption / LookupsDto
- `LookupOption`: `{ value: string, label: string }` (C# `record LookupOption(string Value, string Label)`; TS `interface LookupOption<T extends string = string> { value: T; label: string }`).
- `LookupsDto`: `applicantTypes: LookupOption<ApplicantType>[]`, `fields: LookupOption<SupportField>[]`, `statuses: LookupOption<RequestStatus>[]`, `years: number[]`.

### NaturalSearchRequest / NaturalSearchResponse
- `NaturalSearchRequest`: `text: string` (required), `pageSize?: number` (default 20).
- `NaturalSearchResponse`: `filters: SearchFilters`, `recognized: boolean`, `provider: "keyword" | "llm"` (lowercase id of the parser that actually produced the filters; `"keyword"` also when the LLM was configured but failed and the keyword parser answered as fallback), `results: PagedResult<SupportRequestDto>`.

### SavedQueryDto / CreateSavedQueryRequest
- `SavedQueryDto`: `id: number`, `name: string`, `filters: SearchFilters`, `freeText: string | null`, `createdAt: string`.
- `CreateSavedQueryRequest`: `name: string` (required), `filters: SearchFilters` (required object, its properties may be null), `freeText?: string | null`.

### Server-only query object
`GET /api/support-requests` binds to `SupportRequestSearchQuery` (`[FromQuery]` class with init properties: the four filters + `Page` + `PageSize`, DataAnnotations `[Range]`). Not a client type - the client sends `SearchFilters` + paging as query parameters.

## 4. Validation rules

| Input | Rule | On violation |
|---|---|---|
| `applicantType`, `field`, `status` | defined enum name or null/absent | 400 |
| `year` | 2023, 2024 or 2025, or null/absent | 400 |
| `page` | integer >= 1, default 1 | 400 |
| `pageSize` | integer 1..100, default 20 (not clamped) | 400 |
| `text` (natural search) | required; after trim 2..500 chars | 400 |
| `name` (saved query) | required; after trim 1..100 chars; stored trimmed | 400 |
| `name` uniqueness | exact match on the trimmed name among existing saved queries | 409 |
| `freeText` (saved query) | optional; max 500 chars; empty/whitespace stored as null | 400 |
| `{id}` route value | `{id:int}` route constraint | 404 (no match) |

A page beyond the last page is not an error: 200 with empty `items` and the real `totalCount`.

## 5. Ordering (deterministic)

- Support requests: `submittedAt` descending, then `id` ascending.
- Saved queries: `id` descending (newest first; ids are monotonic, avoids ordering on dates in SQLite).
- Lookups: enum declaration order (table in section 2); years ascending.

## 6. Endpoints

| Method | Route | Controller | Success |
|---|---|---|---|
| GET | `/api/lookups` | `LookupsController` | 200 `LookupsDto` |
| GET | `/api/support-requests` | `SupportRequestsController` | 200 `PagedResult<SupportRequestDto>` |
| POST | `/api/search/natural` | `SearchController` | 200 `NaturalSearchResponse` |
| GET | `/api/saved-queries` | `SavedQueriesController` | 200 `SavedQueryDto[]` |
| POST | `/api/saved-queries` | `SavedQueriesController` | 201 `SavedQueryDto` + `Location: /api/saved-queries/{id}` |
| DELETE | `/api/saved-queries/{id}` | `SavedQueriesController` | 204 |

### GET /api/lookups
```json
{
  "applicantTypes": [
    { "value": "NonProfit", "label": "עמותה" },
    { "value": "LocalAuthority", "label": "רשות מקומית" },
    { "value": "Association", "label": "אגודה" },
    { "value": "CulturalInstitution", "label": "מוסד תרבות" }
  ],
  "fields": [
    { "value": "Culture", "label": "תרבות" },
    { "value": "Sport", "label": "ספורט" },
    { "value": "Museums", "label": "מוזיאונים" },
    { "value": "Libraries", "label": "ספריות" }
  ],
  "statuses": [
    { "value": "Submitted", "label": "הוגשה" },
    { "value": "InReview", "label": "בבדיקה" },
    { "value": "Approved", "label": "אושרה" },
    { "value": "Rejected", "label": "נדחתה" }
  ],
  "years": [2023, 2024, 2025]
}
```

### GET /api/support-requests
Query: `applicantType?`, `field?`, `status?`, `year?`, `page=1`, `pageSize=20`. Absent filter = any; the client omits null filters (does not send empty strings).

Example: `GET /api/support-requests?field=Sport&status=Approved&year=2025&page=1&pageSize=20`
```json
{
  "items": [{
    "id": 1,
    "requestNumber": "TR-2025-0001",
    "organizationName": "עמותת ספורט לכל",
    "applicantType": "NonProfit",
    "field": "Sport",
    "status": "Approved",
    "year": 2025,
    "requestedAmount": 120000,
    "approvedAmount": 90000,
    "submittedAt": "2025-02-14",
    "description": null
  }],
  "page": 1,
  "pageSize": 20,
  "totalCount": 37
}
```

### POST /api/search/natural
Request:
```json
{ "text": "הצג בקשות שאושרו לעמותות בספורט ב-2025", "pageSize": 20 }
```
Response (always page 1):
```json
{
  "filters": { "applicantType": "NonProfit", "field": "Sport", "status": "Approved", "year": 2025 },
  "recognized": true,
  "provider": "keyword",   // "keyword" | "llm"
  "results": { "items": [ /* SupportRequestDto */ ], "page": 1, "pageSize": 20, "totalCount": 12 }
}
```
- Parser selection is server configuration (`NaturalLanguage:Provider` = `Keyword` | `Llm`). With `Llm` and an `ANTHROPIC_API_KEY` the question is parsed by an LLM; on ANY LLM failure (timeout, API error, refusal, invalid output) the keyword parser answers instead, so the endpoint never fails because of the LLM. Without a key the keyword parser is used. The response `provider` tells which one answered. The response shape is identical for both.
- The service calls `INaturalLanguageQueryParser.ParseAsync`, then runs the same search as `GET /api/support-requests` with the parsed filters, page 1.
- `recognized = true` when at least one filter was extracted. Unrecognized words are ignored silently (partial recognition is normal).
- **Nothing recognized** -> still `200`, `recognized: false`, all four filters `null`, and the search is **not** run: `results = { "items": [], "page": 1, "pageSize": <pageSize>, "totalCount": 0 }`.
  The UI keeps the current filter form unchanged, shows no chips and shows an inline hint (Hebrew, owned by the client), e.g. "לא זוהו פרמטרי חיפוש בשאלה. נסו לציין סוג גוף, תחום, סטטוס או שנה." It does not show the "no results" empty state in this case.
- When recognized, the client copies `filters` into the filter form (shown as chips). Subsequent paging/refinement uses `GET /api/support-requests` with the form values.

### GET /api/saved-queries
```json
[{
  "id": 3,
  "name": "עמותות ספורט שאושרו 2025",
  "filters": { "applicantType": "NonProfit", "field": "Sport", "status": "Approved", "year": 2025 },
  "freeText": "הצג בקשות שאושרו לעמותות בספורט ב-2025",
  "createdAt": "2026-12-01T10:00:00Z"
}]
```
No paging (small list in a POC).

### POST /api/saved-queries
Request:
```json
{
  "name": "עמותות ספורט שאושרו 2025",
  "filters": { "applicantType": "NonProfit", "field": "Sport", "status": "Approved", "year": 2025 },
  "freeText": null
}
```
- A saved query stores the **filters** (the four columns) plus an optional `freeText` (the original question, for display/tooltip only), matching the `SavedQueries` table in `.claude/skills/sqlite-efcore/SKILL.md`.
- The client sends `freeText` only when the current filters came from a natural search and were not edited afterwards; otherwise `null`.
- Saving with all filters null is allowed (means "all requests").
- `createdAt` is set by the server (UTC now).
- Response: `201 Created`, body = the created `SavedQueryDto`.

**Running a saved query** = the client loads `filters` into the form and calls `GET /api/support-requests` (page 1). `freeText` is never re-parsed. There is no "run" endpoint.

### DELETE /api/saved-queries/{id}
`204 No Content`; `404` if the id does not exist.

## 7. Errors

All errors are RFC 7807 ProblemDetails (`application/problem+json`), produced by `[ApiController]` automatic validation or by the global `IExceptionHandler`.

| Status | When | Source |
|---|---|---|
| 400 | invalid enum / year / paging / text / name / freeText; malformed JSON | `[ApiController]` model validation (`ValidationProblemDetails` with `errors`) or `ValidationException` |
| 404 | saved query id not found | `NotFoundException` |
| 409 | saved-query name already exists | `ConflictException` (also raised when the unique index on `Name` throws `DbUpdateException`) |
| 500 | anything else | unhandled exception; `detail` only in Development, no stack trace otherwise |

400 example (`GET /api/support-requests?status=Done&pageSize=500`):
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "status": ["The value 'Done' is not valid for Status."],
    "pageSize": ["pageSize must be between 1 and 100."]
  },
  "traceId": "00-..."
}
```

409 example (`POST /api/saved-queries` with an existing name):
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Conflict",
  "status": 409,
  "detail": "כבר קיימת שאילתה שמורה בשם 'עמותות ספורט שאושרו 2025'."
}
```

404 example:
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.5",
  "title": "Not Found",
  "status": 404,
  "detail": "השאילתה השמורה (42) לא נמצאה - ייתכן שכבר נמחקה."
}
```

Exact `errors` keys and message texts are not part of the contract; status codes, `title`, and the presence of `detail` / `errors` are. The client snackbar shows `detail` if present, else the first message in `errors`, else `title`.
