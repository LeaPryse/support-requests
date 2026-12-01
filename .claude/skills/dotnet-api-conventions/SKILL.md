---
name: dotnet-api-conventions
description: Conventions for the .NET 8 Web API in server/ - project layout, layering (Controllers/Services/Data), DTOs, validation, ProblemDetails error handling, CORS, Swagger and testing. Use whenever creating or changing server code.
---

# .NET 8 Web API conventions

## Layout
```
server/
  SupportRequests.sln
  SupportRequests.Api/
    Controllers/        # thin: bind -> call service -> return DTO
    Services/           # business logic, interfaces + implementations
      NaturalLanguage/  # INaturalLanguageQueryParser + implementations
    Data/               # AppDbContext, configurations, DbSeeder
    Domain/             # entities + enums
    Contracts/          # request/response DTOs (records)
    Infrastructure/     # exception middleware, enum label helpers
    Program.cs
  SupportRequests.Tests/  # xUnit
```

## Rules
- Controllers: `[ApiController]` with explicit kebab-case routes from `docs/API.md` (`api/lookups`, `api/support-requests`, `api/search`, `api/saved-queries`), return `ActionResult<T>`. No EF calls in controllers.
- DTO and enum names, field types, ordering, validation limits and error codes are defined in `docs/API.md` - follow it exactly.
- Services: one interface per service (`ISupportRequestService`, `ISavedQueryService`), registered as `Scoped` in `Program.cs`. Async all the way (`...Async`, pass `CancellationToken`).
- DTOs are `record` types in `Contracts/`. Never return EF entities from controllers.
- Queries: use `AsNoTracking()`, apply filters only when the value is provided, order deterministically (support requests: `SubmittedAt desc, Id asc`; saved queries: `Id desc`), always page (`page` >= 1, `pageSize` 1..100, default 20; out-of-range -> 400, never clamp).
- Validation: DataAnnotations on request DTOs; `[ApiController]` returns 400 automatically. Unknown enum values and years outside 2023-2025 -> 400.
- Errors: one global handler (`IExceptionHandler` + `AddProblemDetails()`) mapping `NotFoundException` -> 404, `ConflictException` (and `DbUpdateException` from the unique `SavedQueries.Name` index) -> 409, `ValidationException`/`ArgumentException` -> 400, everything else -> 500 without leaking stack traces outside Development.
- JSON: enums serialized as strings (`JsonStringEnumConverter(allowIntegerValues: false)`), camelCase. `DateOnly` for `SubmittedAt` (`yyyy-MM-dd`); `CreatedAt` must serialize with `Z` (UTC kind).
- CORS: allow `http://localhost:4200` in Development only (the dev proxy normally makes this unnecessary, keep it anyway for Swagger-less testing).
- Swagger enabled in Development at `/swagger`.
- Port: `http://localhost:5080` (set in `Properties/launchSettings.json`).
- Config via `appsettings.json`; secrets (e.g. LLM API key) only via environment variables / user-secrets, never committed.

## Testing
- xUnit. Unit-test the natural-language parser thoroughly (table-driven `[Theory]`).
- Service tests may use EF Core SQLite in-memory (`DataSource=:memory:` with an open connection).
- Commands: `dotnet build`, `dotnet test` from `server/`.
