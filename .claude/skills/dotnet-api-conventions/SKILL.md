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
- Controllers: `[ApiController]`, `[Route("api/[controller-name]")]`, return `ActionResult<T>`. No EF calls in controllers.
- Services: one interface per service (`ISupportRequestService`, `ISavedQueryService`), registered as `Scoped` in `Program.cs`. Async all the way (`...Async`, pass `CancellationToken`).
- DTOs are `record` types in `Contracts/`. Never return EF entities from controllers.
- Queries: use `AsNoTracking()`, apply filters only when the value is provided, order deterministically (e.g. by `SubmittedAt desc, Id`), always page (`page` >= 1, `pageSize` 1..100, default 20).
- Validation: DataAnnotations on request DTOs; `[ApiController]` returns 400 automatically. Unknown enum values -> 400.
- Errors: one global handler (`IExceptionHandler` + `AddProblemDetails()`) mapping `NotFoundException` -> 404, `ValidationException`/`ArgumentException` -> 400, everything else -> 500 without leaking stack traces outside Development.
- JSON: enums serialized as strings (`JsonStringEnumConverter`), camelCase.
- CORS: allow `http://localhost:4200` in Development only (the dev proxy normally makes this unnecessary, keep it anyway for Swagger-less testing).
- Swagger enabled in Development at `/swagger`.
- Port: `http://localhost:5080` (set in `Properties/launchSettings.json`).
- Config via `appsettings.json`; secrets (e.g. LLM API key) only via environment variables / user-secrets, never committed.

## Testing
- xUnit. Unit-test the natural-language parser thoroughly (table-driven `[Theory]`).
- Service tests may use EF Core SQLite in-memory (`DataSource=:memory:` with an open connection).
- Commands: `dotnet build`, `dotnet test` from `server/`.
