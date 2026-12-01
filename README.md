# Support Requests System - Culture & Sport Administration (POC)

A small full-stack proof of concept for searching support (grant) requests. A user can filter requests by applicant type, support field, status and year, or type a free-text question in Hebrew (e.g. "הצג בקשות שאושרו לעמותות בספורט ב-2025") that is converted into the same filters. Results appear in a paged Hebrew (RTL) table, and frequent searches can be saved and run again with one click.

| Assignment requirement | Where |
|---|---|
| Filter search (applicant type, field, status, year 2023-2025) | `GET /api/support-requests`, `filter-form` component |
| Free-text query -> search parameters -> results | `POST /api/search/natural`, `KeywordQueryParser`, `free-text-query` component (recognized filters shown as chips) |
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
| Server tests | xUnit 2.5 + `WebApplicationFactory` | Parser unit tests and end-to-end API tests against a real SQLite database |
| Client tests | Karma + Jasmine (Angular CLI default) | Unit tests for the API service and the error interceptor |

The free-text conversion uses a **keyword-based parser**, one of the options the assignment allows. It runs offline and always gives the same output for the same input. It sits behind the `INaturalLanguageQueryParser` interface, so a Mock or LLM provider can replace it through configuration (see [Free-text query](#free-text-query)).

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

**Tests**
```bash
cd server && dotnet test                  # xUnit: parser, seed and API tests
cd client && npm test -- --watch=false    # Karma/Jasmine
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
      NaturalLanguage/    INaturalLanguageQueryParser, KeywordQueryParser, provider registration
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

**What is recognized**
- Hebrew keywords and their common forms for every applicant type, field and status (e.g. עמותות, עירייה, מועצה, אושרו, מאושרות, נדחו, דחויות, בטיפול).
- Multi-word phrases are matched before single words, so "מוסדות תרבות" means the applicant type CulturalInstitution, not the field Culture.
- One-letter Hebrew prefixes (ה ו ב ל מ ש כ) are removed when the rest of the word is a known keyword: "לעמותות", "בספורט", "שאושרו".
- Years: an explicit `20xx` (only 2023-2025 counts) or relative words: "השנה" (this year), "שנה שעברה" / "אשתקד" (last year).
- Words that do not match anything are ignored, so partial recognition is normal.

**When nothing is recognized** (e.g. "שלום"), the API returns `recognized: false` and does not run a search. The UI keeps the current form and results and shows a hint: "לא זוהו פרמטרי חיפוש בשאלה. נסו לציין סוג גוף, תחום, סטטוס או שנה."

**When something is recognized**, the parsed values fill the filter form and appear as chips ("הובן כ:"). The user can then refine them and search again.

**Switching provider:** `server/SupportRequests.Api/appsettings.json`
```json
"NaturalLanguage": { "Provider": "Keyword" }
```
`NaturalLanguageServiceCollectionExtensions.AddNaturalLanguageParser` reads this value and registers the matching implementation. `Keyword` is the only implementation in this POC. An unknown value stops the API at startup with a clear error.

## Answers to the design questions

**1. How would you prevent unnecessary repeated execution of the same queries against the database?**
Lookups are already static on the server and fetched only once by the client (`shareReplay`). For searches, I would add `IMemoryCache` (or ASP.NET Core output caching) inside `SupportRequestService`. The cache key would be the normalized `SearchFilters` + page + pageSize, with a short TTL, and the cache would be cleared when request data changes. Natural-language parsing can be cached the same way, keyed by the normalized text, which matters most once an LLM provider (slow and paid per call) is used. With several server instances, the in-memory cache would be replaced by a distributed cache (Redis). Adding HTTP `ETag`/`Cache-Control` headers would also let the browser reuse responses it already has.

**2. How would you enable easy switching between AI providers in the future (e.g. from Mock or one provider to another)?**
This is already built in. `NaturalSearchService` depends only on `INaturalLanguageQueryParser`, and `AddNaturalLanguageParser` chooses the implementation from `NaturalLanguage:Provider` in configuration. A new provider (`MockQueryParser`, `ClaudeQueryParser`, `OpenAiQueryParser`) is one class plus one `case`. Its API key comes from environment variables or user-secrets. An LLM provider would ask for strict JSON containing only the allowed enum values. The service already rejects unsupported years (`SupportedYears`), and that check could be extended to validate all returned values against the enums. On a timeout or invalid output, the provider would fall back to the keyword parser.

**3. What adjustments are needed to handle a large number of support records in the table (performance and UX)?**
The basics are already in place: server-side paging, an index on every filter column plus `(Year, Status)`, `AsNoTracking`, and projection to DTOs. With much more data I would add a composite index that matches the sort order (`SubmittedAt DESC, Id`), use keyset (cursor) paging instead of `Skip/Take` for deep pages, and cache or estimate `COUNT(*)`. I would also move from SQLite to SQL Server or PostgreSQL. On the client: server-side sorting, debounced filter changes, virtual scrolling (CDK `cdk-virtual-scroll`) or "load more" instead of very large pages, and CSV export for bulk needs instead of rendering everything.

## Assumptions and out of scope

- No authentication or authorization, and a single office (no multi-tenant support), as the assignment allows.
- No dynamic metadata engine: the enums and the supported years (2023-2025) are fixed in code and exposed through `/api/lookups`.
- No LLM provider is implemented. The keyword parser is the only `INaturalLanguageQueryParser` (the design for adding one is in answer 2).
- No migrations, Docker or CI. CORS is enabled for `http://localhost:4200` in Development only, because the client normally goes through the dev proxy.
- Saved queries store the four filters plus the original question (display only, never parsed again). Saved query names must be unique.

## About `.claude/`

The `.claude/` folder holds the Claude Code **agents** (architect, backend-dotnet, frontend-angular, database-sqlite, git-publisher) and **skills** (API, Angular, SQLite/EF Core, NL parser and git conventions) used to plan and build this project.
