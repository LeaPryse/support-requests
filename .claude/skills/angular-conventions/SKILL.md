---
name: angular-conventions
description: Conventions for the Angular 20 client in client/ - standalone components, signals, typed reactive forms, HttpClient services, dev proxy, RTL Hebrew UI, Angular Material. Use whenever creating or changing client code.
---

# Angular 20 client conventions

## Layout
```
client/src/app/
  core/
    models/        # TS interfaces mirroring docs/API.md DTOs
    services/      # SupportRequestsApi, SavedQueriesApi, LookupsApi (HttpClient)
  features/search/
    search-page/          # container: owns state (signals), composes children
    filter-form/          # typed reactive form: applicantType, field, status, year
    free-text-query/      # textarea + "search" button, shows parsed filters as chips
    results-table/        # mat-table + mat-paginator
    saved-queries/        # list, run, delete, "save current search" dialog
  app.config.ts, app.routes.ts, app.ts
```

## Rules
- Standalone components only, `ChangeDetectionStrategy.OnPush`, new control flow (`@if`, `@for`, `@switch`).
- State with signals (`signal`, `computed`); `input()` / `output()` functions instead of decorators.
- Container/presentational split: only `search-page` talks to services; children get data via inputs and emit events.
- Typed reactive forms (`FormGroup<{...}>`, `nonNullable` where useful). "All" option = `null`.
- HTTP: `provideHttpClient(withFetch())`; services return `Observable<T>`; build query params with `HttpParams`, skipping null values.
- Models: interface/type names identical to `docs/API.md` (`SupportRequestDto`, `PagedResult<T>`, `SearchFilters`, `NaturalSearchRequest`, `NaturalSearchResponse`, `SavedQueryDto`, `CreateSavedQueryRequest`, `LookupsDto`, `LookupOption<T>`); enums as string-literal union types.
- Errors: a functional `HttpInterceptorFn` that shows a snackbar with ProblemDetails `detail`, else the first message in `errors`, else `title`.
- Free text with `recognized: false`: keep the form unchanged and show an inline hint, not the empty-results state.
- UI library: Angular Material (form fields, select, table, paginator, snackbar, chips, progress bar). Keep custom CSS minimal.
- RTL + Hebrew: `<html lang="he" dir="rtl">`; UI text in Hebrew; code and comments in English.
- Lookup labels come from `GET /api/lookups`; never hard-code Hebrew enum labels.
- Dev proxy: `proxy.conf.json` maps `/api` -> `http://localhost:5080`; services use relative `/api/...` URLs.

## Version
Angular **20** exactly (required by the user). Scaffold with `npx @angular/cli@20 new client --style=scss --routing=false --ssr=false` and add Material with `npx ng add @angular/material@20`. Never use the global/latest CLI (it would generate v22). Keep all `@angular/*` packages on `^20`.

## Commands (from client/)
- `npm start` (ng serve with proxy), `npm run build`, `npm test -- --watch=false`.
