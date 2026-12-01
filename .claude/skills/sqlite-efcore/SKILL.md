---
name: sqlite-efcore
description: Data-layer conventions for SQLite + EF Core 8 in this project - entities, enum-as-string conversion, indexes, schema creation, deterministic idempotent seed data, and the seed.sql artifact. Use whenever touching entities, the DbContext or seed data.
---

# SQLite + EF Core conventions

## Packages
`Microsoft.EntityFrameworkCore.Sqlite` 8.x (match the net8.0 target). Add `Microsoft.EntityFrameworkCore.Design` only if migrations are used.

## Schema
**SupportRequests**
| Column | Type | Notes |
|---|---|---|
| Id | int PK | identity |
| RequestNumber | text | unique, e.g. `TR-2025-0042` |
| OrganizationName | text | Hebrew name, required, max 200 |
| ApplicantType | text (enum) | NonProfit, LocalAuthority, Association, CulturalInstitution |
| Field | text (enum) | Culture, Sport, Museums, Libraries |
| Status | text (enum) | Submitted, InReview, Approved, Rejected |
| Year | int | 2023-2025 |
| RequestedAmount | decimal | |
| ApprovedAmount | decimal? | only when Approved |
| SubmittedAt | date (`DateOnly`) | within Year |
| Description | text? | short |

Indexes: one on each of ApplicantType, Field, Status, Year, plus a composite `(Year, Status)`.

**SavedQueries**
| Column | Type | Notes |
|---|---|---|
| Id | int PK | |
| Name | text | required, max 100 (stored trimmed), unique index -> API returns 409 on duplicate |
| ApplicantType / Field / Status | text? (enum) | null = any |
| Year | int? | null = any |
| FreeText | text? | max 500; original free-text question, if the query came from one (display only, never re-parsed) |
| CreatedAt | datetime | UTC; SQLite loses `DateTimeKind`, so add a value converter that reads it back with `DateTimeKind.Utc` |

A saved query stores filters (the four nullable columns) + optional FreeText. In the API they are exposed as the shared `filters` object (`SearchFilters`), see `docs/API.md`.

## Rules
- Configure via `IEntityTypeConfiguration<T>` classes in `Data/Configurations/`.
- Enums: `.HasConversion<string>().HasMaxLength(32)`.
- decimal on SQLite: `.HasConversion<double>()` or accept EF's text storage - document the choice; sort/filter on amounts is not required.
- Schema creation: `context.Database.EnsureCreated()` at startup is acceptable for this POC (state it in the README). If migrations are chosen instead, call `Database.Migrate()`.
- Connection string in `appsettings.json`: `Data Source=supportrequests.db`. The `.db` file is git-ignored.

## Seeding
- `DbSeeder.SeedAsync(context)` runs at startup, only if `SupportRequests` is empty (idempotent).
- Deterministic: `new Random(2025)`; guarantee every ApplicantType x Field x Status appears at least once across 2023-2025, then fill to ~180 rows.
- Organization names: realistic Hebrew names per applicant type (e.g. "עמותת ספורט לכל", "עיריית חדרה", "אגודת הכדורסל בני יהודה", "מוזיאון הנגב לאמנות").
- Seed 2-3 example SavedQueries.
- `Data/DbSeeder.cs` is the single seed script (the assignment's "seed file/script"). No separate seed.sql - one source of truth. README explains: delete `supportrequests.db` and restart to reseed.
