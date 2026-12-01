# Support Requests System - Culture & Sport Administration (POC)

A small full-stack proof of concept for searching support (grant) requests. A user can filter requests by applicant type, support field, status and year, or type a free-text question in Hebrew (e.g. "הצג בקשות שאושרו לעמותות בספורט ב-2025") that is converted into the same filters. Results appear in a paged Hebrew (RTL) table, and frequent searches can be saved and run again with one click.

| Assignment requirement | Where |
|---|---|
| Filter search (applicant type, field, status, year 2023-2025) | `GET /api/support-requests`, `filter-form` component |
| Free-text query -> search parameters -> results | `POST /api/search/natural`, `KeywordQueryParser` + optional `LlmQueryParser`, `free-text-query` component (recognized filters as chips + provider badge) |
| Results in a clear table | `results-table` (Angular Material table, Hebrew labels, ₪ amounts, server-side paging) |
| Saved queries | `SavedQueries` table, `/api/saved-queries` (list / save / delete), `saved-queries` panel |
| Seed data | `server/SupportRequests.Api/Data/DbSeeder.cs` |

## Tech stack

| Layer | Technology | Why |
|---|---|---|
| API | .NET 8 (LTS), ASP.NET Core Web API (controllers) | Clean Controllers -> Services -> Data layering, built-in DI, ProblemDetails and Swagger |
| Data | EF Core 8.0.34 + SQLite | Zero-install, single-file database; LINQ queries projected straight to DTOs |
| API docs | Swashbuckle 6.4 (Swagger UI) | Try every endpoint from the browser |
| Client | Angular 20.3 (standalone components, signals) + Angular Material 20.2 | Typed reactive forms; Material gives table, paginator, select, chips, dialog and RTL support out of the box |
| AI (optional) | Official Anthropic C# SDK, Claude with structured JSON output | Extracts filters from free text; validated server-side, with fallback to the keyword parser |
| Server tests | xUnit 2.5 + `WebApplicationFactory` | Parser, caching and provider-selection tests plus end-to-end API tests against a real SQLite database |
| Client tests | Karma + Jasmine (Angular CLI default) | Unit tests for the API service, the error interceptor and the free-text component |

The free-text conversion has **two providers** behind the `INaturalLanguageQueryParser` interface, selected by configuration: a **keyword parser** (offline, deterministic) and an **LLM parser** (Claude) that falls back to the keyword parser on any failure. **The project runs fully without an API key**: without `ANTHROPIC_API_KEY` it uses the keyword parser automatically. Enabling the AI is optional (see [Free-text query](#free-text-query)).

## Prerequisites

- **.NET 8 SDK**: `server/global.json` pins `8.0.302` with `rollForward: latestFeature`, so any 8.0.3xx or later 8.0 feature band works.
- **Node.js** `^20.19`, `^22.12` or `>=24` (required by Angular 20), plus **npm**.
- Google Chrome, only for the client unit tests (Karma).

## Run locally

**1. API** (terminal 1):
```bash
cd server
dotnet run --project SupportRequests.Api
```
- Listens on **http://localhost:5080** (Development environment from `launchSettings.json`).
- Swagger UI: http://localhost:5080/swagger
- The SQLite file `supportrequests.db` is created and seeded automatically the first time the API starts.

**2. Client** (terminal 2):
```bash
cd client
npm install
npm start
```
- Open **http://localhost:4200**. The dev server forwards `/api` to `http://localhost:5080` (`client/proxy.conf.json`), so start the API first.
- If port 4200 is busy, run `npm start -- --port 4300` and open http://localhost:4300 (the proxy works on any port).

**Tests** (no API key or network needed)
```bash
cd server && dotnet test                  # xUnit: parsers, caching, seed and API tests
cd client && npm test -- --watch=false    # Karma/Jasmine
```
- Server: 115 passed + 3 live tests skipped by default (118 total). The LLM tests use a fake `IClaudeJsonClient`, so they never touch the network.
- Client: 12 specs.
- **Optional live tests** (`LiveLlmTests`, real Anthropic call, run from `server/`):
  ```bash
  RUN_LIVE_LLM_TESTS=1 ANTHROPIC_API_KEY=<key> dotnet test --filter LiveLlmTests
  ```
  ```powershell
  $env:RUN_LIVE_LLM_TESTS='1'; $env:ANTHROPIC_API_KEY='<key>'; dotnet test --filter LiveLlmTests
  ```

## Seed data

- **Seed script:** `server/SupportRequests.Api/Data/DbSeeder.cs`. It is the only seed source (there is no separate `.sql` file).
- **Contents:** 180 support requests across 2023-2025. The data includes all 64 combinations of applicant type x field x status, plus random rows whose status mix depends on the year. Organization names are realistic Hebrew names, and request numbers follow `TR-{year}-{seq}`. It also creates 3 sample saved queries.
- **Deterministic and idempotent:** the random generator uses a fixed seed (`new Random(2025)`), so every run gives the same data. Each table is seeded only when it is empty.
- **Schema:** created at startup with `Database.EnsureCreated()`. This POC has no migrations.
- **Reset:** stop the API, delete `supportrequests.db` (plus `-wal` / `-shm` if they exist) from `server/SupportRequests.Api/`, and start the API again. The connection string is `Data Source=supportrequests.db` in `appsettings.json`.

## Project structure and architecture

```
.claude/                  Claude Code agents and skills used to build the project
docs/                     PLAN.md (plan), API.md (API contract - single source of truth)
server/
  SupportRequests.sln
  SupportRequests.Api/
    Controllers/          thin HTTP layer, no logic
    Services/             business logic behind interfaces (ISupportRequestService, ISavedQueryService,
                          INaturalSearchService, ILookupService)
                          CachedSupportRequestService (search-result cache decorator)
      NaturalLanguage/    INaturalLanguageQueryParser, KeywordQueryParser, LlmQueryParser, CachingQueryParser,
                          IClaudeJsonClient + AnthropicClaudeJsonClient (only class using the SDK),
                          LlmOptions, provider registration
    Data/                 AppDbContext, entity configurations, DbSeeder (seed script)
    Domain/               entities and enums
    Contracts/            request/response DTOs (records) and entity -> DTO projections
    Infrastructure/       global exception handler, Hebrew enum labels, strict enum binder, validation helpers
  SupportRequests.Tests/  xUnit tests
client/src/app/
  core/                   models (TS mirrors of the DTOs), API services, error interceptor, pipes, utils
  features/search/        search-page (container) + filter-form, free-text-query, results-table,
                          saved-queries (presentational)
```

- **Server layering:** Controllers -> Services -> Data (EF Core `DbContext`; there is no extra repository layer). Controllers only bind input and return results. Services hold the logic and are injected through interfaces. Queries use `AsNoTracking` and project directly to DTOs.
- **Errors:** one global `IExceptionHandler` maps `NotFoundException` -> 404, `ConflictException` (including a unique-index violation) -> 409 and anything unexpected -> 500. Every response is RFC 7807 ProblemDetails. Model validation returns 400 `ValidationProblemDetails`. Enums travel as English names, and unknown values are rejected with 400.
- **Client:** `search-page` is the only stateful (container) component. It holds the state in signals and calls the API services. The child components receive inputs and emit outputs only. A functional HTTP interceptor shows every API error in a Hebrew snackbar. Hebrew labels for enum values always come from `GET /api/lookups`, never from hard-coded strings.

## API overview

Full contract (DTOs, validation, ordering, error format): [`docs/API.md`](docs/API.md).

| Method | Route | Purpose |
|---|---|---|
| GET | `/api/lookups` | Enum options with Hebrew labels + supported years |
| GET | `/api/support-requests?applicantType&field&status&year&page&pageSize` | Filtered, paged search (newest first; `pageSize` 1-100, default 20) |
| POST | `/api/search/natural` `{ text, pageSize? }` | Free text -> filters + first page of results |
| GET | `/api/saved-queries` | List saved queries (newest first) |
| POST | `/api/saved-queries` `{ name, filters, freeText? }` | Save the current filters (unique name, 409 on duplicate) |
| DELETE | `/api/saved-queries/{id}` | Delete (204, or 404 if missing) |

Running a saved query has no endpoint of its own. The client loads the saved filters into the form and calls `GET /api/support-requests`.

## Free-text query

Two providers sit behind `INaturalLanguageQueryParser`, chosen by `NaturalLanguage:Provider`:

| Provider | What it does | Needs |
|---|---|---|
| `Keyword` | Our own offline dictionary parser. Deterministic. | Nothing |
| `Llm` (default setting) | Claude extracts the filters as structured JSON, the server validates it, and any failure falls back to `Keyword`. | `ANTHROPIC_API_KEY` |

The default in `appsettings.json` is `Llm`, but **without an API key the app logs one warning at startup and uses the keyword parser**, so everything runs offline with no setup. The response field `provider` (`"keyword"` or `"llm"`) says which one answered, and the UI shows it as a badge next to the recognized chips: "נותח באמצעות AI" (AI) or "זוהה לפי מילות מפתח" (keyword). After an LLM failure the badge shows the keyword label, because the keyword parser produced the answer.

### Optional: enable the AI parser

Not required to run or review the project. Set the key in the shell that starts the API, then restart it.

```bash
# bash
export ANTHROPIC_API_KEY=<your key>
cd server && dotnet run --project SupportRequests.Api
```
```powershell
# PowerShell
$env:ANTHROPIC_API_KEY = '<your key>'
cd server; dotnet run --project SupportRequests.Api
```

- **Force keyword mode** even when a key exists: set the env var `NaturalLanguage__Provider=Keyword` (PowerShell: `$env:NaturalLanguage__Provider='Keyword'`) or change `NaturalLanguage:Provider` in `appsettings.json`.
- **Model:** `NaturalLanguage:Llm:Model`, default `claude-opus-5-5`. A cheaper model such as `claude-haiku-5-5` is enough for this extraction task.
- **Privacy / cost:** when the AI provider is active, the text of the user's question (and nothing else) is sent to Anthropic's API. One question is a few hundred tokens, and repeated questions are served from the cache (`CacheMinutes`). The question text and raw model output are not logged.

### Known limits

| | Keyword parser | LLM parser |
|---|---|---|
| Negation ("שלא אושרו") | Not understood; the word "אושרו" still matches Approved | Returns null for that filter |
| Several values of one filter ("ספורט ותרבות") | The first value wins | Returns null for that filter |
| Words outside the dictionary | Ignored | Understood by meaning (synonyms, other phrasing) |

### How the free-text parser works

- **It is our own class, not a library.** `KeywordQueryParser.cs` (in `server/SupportRequests.Api/Services/NaturalLanguage/`) holds hand-written word lists that map Hebrew words to enum values.
- **Matching order:** multi-word phrases first ("מוסדות תרבות"), then single words. One-letter Hebrew prefixes (ה ו ב ל מ ש כ, up to 3) are stripped when the remainder is a known keyword. Years come from a regex or the relative words listed below.
- **LLM path:** the model gets a system prompt with the allowed values and today's date, and the question as data. Its answer must match a JSON schema (four nullable fields). The server then checks it again and trusts nothing: enum values must be defined names, the year must be 2023-2025, and a single invalid value discards the whole answer. Refusals, timeouts (`TimeoutSeconds`, default 10), HTTP errors and bad JSON all fall back to the keyword parser. Only successful LLM answers are cached (`CacheMinutes`, default 60), so a failure is retried next time.
- **Adding words:** add the word to the `Words` dictionary (or a phrase to `Phrases`) in `KeywordQueryParser.cs` and a test case in `KeywordQueryParserTests.cs`. For the LLM path, edit the synonym lists in `LlmQueryParser.cs`.

### Keyword parser examples

Examples covered by `server/SupportRequests.Tests/KeywordQueryParserTests.cs`:

| Question | Recognized filters |
|---|---|
| הצג בקשות שאושרו לעמותות בספורט ב-2025 | NonProfit, Sport, Approved, 2025 |
| בקשות של מוסדות תרבות שנדחו ב-2023 | CulturalInstitution, Rejected, 2023 |
| ספריות בבדיקה | Libraries, InReview |
| רשויות מקומיות מוזיאונים 2024 | LocalAuthority, Museums, 2024 |
| אגודות ספורט שנדחו 2024 | Association, Sport, Rejected, 2024 |
| בקשות דחויות של עיריית חיפה | LocalAuthority, Rejected |
| מוזיאונים שנדחו בשנה שעברה | Museums, Rejected, previous year |

**What the keyword parser recognizes**
- Hebrew keywords and their common forms for every applicant type, field and status (e.g. עמותות, עירייה, מועצה, אושרו, מאושרות, נדחו, דחויות, בטיפול).
- Multi-word phrases are matched before single words, so "מוסדות תרבות" means the applicant type CulturalInstitution, not the field Culture.
- One-letter Hebrew prefixes (ה ו ב ל מ ש כ) are removed when the rest of the word is a known keyword: "לעמותות", "בספורט", "שאושרו".
- Years: an explicit `20xx` (only 2023-2025 counts) or relative words: "השנה" (this year), "שנה שעברה" / "אשתקד" (last year).
- Words that do not match anything are ignored, so partial recognition is normal.

**When nothing is recognized** (e.g. "שלום"), the API returns `recognized: false` and does not run a search. The UI keeps the current form and results and shows a hint: "לא זוהו פרמטרי חיפוש בשאלה. נסו לציין סוג גוף, תחום, סטטוס או שנה."

**When something is recognized**, the parsed values fill the filter form and appear as chips ("הובן כ:") with the provider badge. The user can then refine them and search again.

`NaturalLanguageServiceCollectionExtensions.AddNaturalLanguageParser` reads `NaturalLanguage:Provider` (case-insensitive) and registers the matching implementation. An unknown or missing value stops the API at startup with a clear error.

### Configuration

Set in `server/SupportRequests.Api/appsettings.json`; any key can be overridden by an environment variable (`:` becomes `__`).

| Key | Default | Meaning |
|---|---|---|
| `ConnectionStrings:Default` | `Data Source=supportrequests.db` | SQLite file |
| `NaturalLanguage:Provider` | `Llm` | `Keyword` or `Llm` (`Llm` without a key uses keyword) |
| `NaturalLanguage:Llm:Model` | `claude-opus-5-5` | Claude model id |
| `NaturalLanguage:Llm:TimeoutSeconds` | `10` | Time budget for one AI parse, then fallback |
| `NaturalLanguage:Llm:CacheMinutes` | `60` | How long a successful AI parse is cached |
| `Caching:SearchTtlSeconds` | `60` | Search-result cache TTL; `0` disables it |
| `ANTHROPIC_API_KEY` (env var only) | not set | Enables the AI parser; never put it in a committed file |

## Answers to the design questions

**1. How would you prevent unnecessary repeated execution of the same queries against the database?**
Implemented: `CachedSupportRequestService` is a decorator with an in-memory cache keyed by filters + page + pageSize and a short TTL (`Caching:SearchTtlSeconds`, default 60; 0 disables it). It needs no invalidation because the API never writes support requests. LLM parse results are cached too, and the client fetches lookups once (`shareReplay`). For several instances I would move to a distributed cache (Redis), add `ETag`/`Cache-Control` headers, and invalidate on writes once they exist.

**2. How would you enable easy switching between AI providers in the future (e.g. from Mock or one provider to another)?**
Already built: `NaturalSearchService` depends only on `INaturalLanguageQueryParser`, `AddNaturalLanguageParser` picks the implementation from `NaturalLanguage:Provider` (`Keyword` or `Llm`), and any LLM failure or invalid output falls back to the keyword parser. Adding a provider (a `MockQueryParser`, or another vendor) is one class plus one `case`, and only the Anthropic-specific code (`AnthropicClaudeJsonClient`) would be replaced. API keys come from environment variables or user-secrets and are never logged or returned.

**3. What adjustments are needed to handle a large number of support records in the table (performance and UX)?**
Already in place: server-side paging, an index on every filter column plus `(Year, Status)`, `AsNoTracking` and projection to DTOs. With much more data I would add a composite index matching the sort order (`SubmittedAt DESC, Id`), use keyset (cursor) paging for deep pages, cache or estimate `COUNT(*)`, and move from SQLite to SQL Server or PostgreSQL. On the client: server-side sorting, debounced filter changes, virtual scrolling or "load more" instead of very large pages, and CSV export for bulk needs.

## Assumptions and out of scope

- No authentication or authorization, and a single office (no multi-tenant support), as the assignment allows.
- No dynamic metadata engine: the enums and the supported years (2023-2025) are fixed in code and exposed through `/api/lookups`.
- The AI provider is optional and off unless `ANTHROPIC_API_KEY` is set. Only Anthropic Claude is implemented; other vendors would be one more class (see answer 2).
- Search-result caching is in-memory and per instance (no Redis). It is safe only because the API never writes support requests.
- No migrations, Docker or CI. CORS is enabled for `http://localhost:4200` in Development only, because the client normally goes through the dev proxy.
- Saved queries store the four filters plus the original question (display only, never parsed again). Saved query names must be unique.

## About `.claude/`

The `.claude/` folder holds the Claude Code **agents** (architect, backend-dotnet, frontend-angular, database-sqlite, git-publisher) and **skills** (API, Angular, SQLite/EF Core, NL parser and git conventions) used to plan and build this project.
