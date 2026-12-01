# Support Requests System - Implementation Plan

POC for the Culture & Sport Administration: search support requests by filters, ask in free Hebrew text, view results in a table, and save frequent queries. Time box: ~3 hours.

## 1. Stack

| Layer | Choice | Why |
|---|---|---|
| Backend | .NET 8 Web API (C#) | Installed SDK 8.0.302 (LTS), clean layering, built-in ProblemDetails/Swagger |
| Data access | EF Core 8 + SQLite | Zero-install DB, single file, easy seed |
| Frontend | Angular 20 (`@angular/cli@20`, standalone, signals) + Angular Material 20 | Required version; supports installed Node 26 (needs ^20.19 / ^22.12 / >=24); Material gives table/paginator/select out of the box |
| Free text -> filters | Anthropic LLM parser (official C# SDK, structured JSON output) behind `INaturalLanguageQueryParser`, with the keyword parser as automatic fallback and a parse cache; `NaturalLanguage:Provider` = `Keyword` \| `Llm` | Real AI when `ANTHROPIC_API_KEY` is set; works offline and deterministically without it; tests never touch the network; a new provider is one class + one config value |
| Tests | xUnit (server) | Focus on the parser and filter service |

## 2. Repository layout
```
/
  .claude/agents/       architect, backend-dotnet, frontend-angular, database-sqlite, git-publisher
  .claude/skills/       dotnet-api-conventions, angular-conventions, sqlite-efcore, nl-query-parser, git-workflow
  docs/                 PLAN.md, API.md
  server/
    SupportRequests.sln
    SupportRequests.Api/   Controllers, Services, Data, Domain, Contracts, Infrastructure
    SupportRequests.Tests/
  client/                  Angular app
  README.md                setup, tech choices, answers to the 3 design questions
```

## 3. Domain

Enums (stored as strings, labels in Hebrew via `/api/lookups`):

| Enum | Values (Hebrew label) |
|---|---|
| ApplicantType | NonProfit (עמותה), LocalAuthority (רשות מקומית), Association (אגודה), CulturalInstitution (מוסד תרבות) |
| SupportField | Culture (תרבות), Sport (ספורט), Museums (מוזיאונים), Libraries (ספריות) |
| RequestStatus | Submitted (הוגשה), InReview (בבדיקה), Approved (אושרה), Rejected (נדחתה) |
| Year | 2023, 2024, 2025 |

Tables: `SupportRequests` (~180 seeded rows) and `SavedQueries` (2-3 seeded rows). Full schema in `.claude/skills/sqlite-efcore/SKILL.md`.

## 4. API (summary - full contract in docs/API.md)

| Method | Route | Purpose |
|---|---|---|
| GET | /api/lookups | enum options with Hebrew labels + years |
| GET | /api/support-requests?applicantType&field&status&year&page&pageSize | filtered, paged search (order: submittedAt desc, id asc; pageSize 1..100, default 20) |
| POST | /api/search/natural `{ text, pageSize? }` | parse free text -> filters + page 1 of results (`recognized: false` -> no search, empty results) |
| GET | /api/saved-queries | list saved queries (newest first) |
| POST | /api/saved-queries `{ name, filters, freeText? }` | save current filters + optional original question (name required, unique -> 409) |
| DELETE | /api/saved-queries/{id} | delete (204 / 404) |

Running a saved query = the client loads its filters into the form and calls `GET /api/support-requests` (no separate "run" endpoint; `freeText` is display-only and never re-parsed).

## 5. UI (single page, Hebrew, RTL)
```
+------------------------------------------------------------------+
| מערכת תמיכות - מינהל התרבות והספורט                                |
+---------------------------------------------+--------------------+
| [ שאלה חופשית ............................ ] [חפש]  | שאילתות שמורות  |
|   הובן כ: (אושרה) (עמותה) (ספורט) (2025)              |  - עמותות ספורט |
| סוג גוף [v]  תחום [v]  סטטוס [v]  שנה [v]  [חפש][נקה] |    2025  [הרץ][x]|
|                                    [שמור שאילתה]      |  - ...          |
+---------------------------------------------+--------------------+
| מס' בקשה | שם הגוף | סוג גוף | תחום | סטטוס | שנה | סכום מבוקש | סכום מאושר |
| ...                                                              |
|                                              < 1 2 3 ... >  20/page |
+------------------------------------------------------------------+
```
- Free-text search fills the filter form with the parsed values (shown as chips), so the user can refine them.
- The table shows Hebrew labels (from `/api/lookups`), never raw enum values, and amounts formatted as ₪.
- Loading bar during requests; snackbar for errors; empty state when no results.

## 6. Phases & owners

| # | Phase | Agent | Output / exit criteria |
|---|---|---|---|
| 0 | Repo init, .gitignore, commit agents/skills/docs | git-publisher | `git log` shows first commit |
| 1 | Finalize API contract (`docs/API.md`) | architect | Contract reviewed |
| 2 | Scaffold solution: `dotnet new webapi`, xunit, sln; `ng new client` + Material + proxy | backend-dotnet, frontend-angular | Both build empty |
| 3 | Entities, DbContext, configurations, indexes, `Data/DbSeeder.cs` (the seed script) | database-sqlite | Fresh run creates DB with seed |
| 4 | Services, controllers, lookups, error middleware, Swagger, CORS | backend-dotnet | All endpoints work in Swagger |
| 5 | Keyword NL parser + provider switch + unit tests | backend-dotnet | `dotnet test` green |
| 6 | Client: models, API services, search page, filter form, results table, free text, saved queries | frontend-angular | E2E flow works in browser |
| 7 | Consistency review (enums, DTOs, labels, errors) | architect | Findings fixed |
| 8 | README: prerequisites (.NET 8 SDK, Node ^20.19 / ^22.12 / >=24 for Angular 20), run steps for server and client, where the seed script is and how to reset the DB, technologies + why, 3 design answers (2-4 sentences each) | architect | README complete |
| 9 | Final commit(s) + push to remote (fallback: `git archive` ZIP without node_modules/bin/obj) | git-publisher | Remote shows `main` or ZIP created |

Scaffold the client with `npx @angular/cli@20 new client` (pinned major, not the global/latest CLI). Phases 3 and 6 can run in parallel once phase 2 is done (client works against the contract).

## 7. Requirements traceability

| Assignment requirement | Covered by |
|---|---|
| Filter by applicant type / field / status / year (list 2023-2025) | `GET /api/support-requests`, `filter-form`, years from `/api/lookups` |
| Free text -> search parameters -> results | `POST /api/search/natural`, `KeywordQueryParser`, `free-text-query` + chips |
| LLM / Mock / keyword parser allowed | `LlmQueryParser` (Anthropic SDK, validated output, cached) + `KeywordQueryParser` (fallback / no-key mode) behind `INaturalLanguageQueryParser`; response `provider` = `keyword` \| `llm` |
| Results in a clear table | `results-table` (mat-table, Hebrew labels, paging) |
| Save frequent queries | `SavedQueries` table, `/api/saved-queries` (list/save/delete), `saved-queries` panel (run = load into form + search) |
| REST API with Controllers / Services / data access | `Controllers/`, `Services/`, `Data/` |
| Basic error handling | Global `IExceptionHandler` -> ProblemDetails; client interceptor -> snackbar |
| DB with support-requests table + seed data | `SupportRequests` + `Data/DbSeeder.cs` (runs on startup, idempotent) |
| DB with saved-queries table | `SavedQueries` |
| UI shows filter form, free-text box, results table, saved queries | Single search page (section 5) |
| Server code incl. seed file/script | `server/`, `Data/DbSeeder.cs` |
| Client code | `client/` |
| README: install & run, technologies, 3 answers | Phase 8 |
| Repository link or ZIP | Phase 9 |
| ~3 hours, no complex infra / metadata engine / multi-office | Section 8 |

## 8. Out of scope (per the assignment)
Authentication, multi-office/tenant support, dynamic metadata engine, complex infrastructure, Docker/CI.

## 9. Design questions (to be answered in README)
1. **Avoid re-running identical queries** - response caching keyed by normalized filters (`IMemoryCache` / output caching with short TTL, invalidated on data change); client-side `shareReplay` for lookups; cache parsed free-text results by normalized text. Implemented: `CachedSupportRequestService` (TTL `Caching:SearchTtlSeconds`, no invalidation needed because the API is read-only) and `CachingQueryParser` (successful LLM parses only).
2. **Swap AI providers** - `INaturalLanguageQueryParser` abstraction + provider chosen in configuration (strategy/factory via DI), shared validation of the returned filters, fallback to keyword parser. Implemented as `IClaudeJsonClient` (SDK seam) + `LlmQueryParser` + `KeywordQueryParser`.
3. **Large data volumes** - server-side paging (keyset for deep pages), indexes on filter columns, projection to DTOs, `AsNoTracking`; in UI: server-side paging/sorting, virtual scroll, debounced search, total-count estimates; for real scale move to PostgreSQL.
