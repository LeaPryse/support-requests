# API Contract

Base URL (dev): `http://localhost:5080`. JSON, camelCase, enums as strings. Errors use RFC 7807 ProblemDetails.

## Enums
- `ApplicantType`: `NonProfit` | `LocalAuthority` | `Association` | `CulturalInstitution`
- `SupportField`: `Culture` | `Sport` | `Museums` | `Libraries`
- `RequestStatus`: `Submitted` | `InReview` | `Approved` | `Rejected`

## GET /api/lookups
```json
{
  "applicantTypes": [{ "value": "NonProfit", "label": "עמותה" }],
  "fields":         [{ "value": "Sport", "label": "ספורט" }],
  "statuses":       [{ "value": "Approved", "label": "אושרה" }],
  "years":          [2023, 2024, 2025]
}
```

## GET /api/support-requests
Query: `applicantType?`, `field?`, `status?`, `year?`, `page=1`, `pageSize=20` (max 100).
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
    "submittedAt": "2025-02-14"
  }],
  "page": 1,
  "pageSize": 20,
  "totalCount": 37
}
```
400 on invalid enum / paging values.

## POST /api/search/natural
Request: `{ "text": "הצג בקשות שאושרו לעמותות בספורט ב-2025", "page": 1, "pageSize": 20 }` (`text` required, 2-500 chars)
```json
{
  "filters": { "applicantType": "NonProfit", "field": "Sport", "status": "Approved", "year": 2025 },
  "recognized": true,
  "provider": "keyword",
  "results": { "items": [], "page": 1, "pageSize": 20, "totalCount": 0 }
}
```
`recognized: false` when no filter could be extracted (results then contain all requests, page 1).

## GET /api/saved-queries
```json
[{ "id": 1, "name": "עמותות ספורט שאושרו 2025",
   "filters": { "applicantType": "NonProfit", "field": "Sport", "status": "Approved", "year": 2025 },
   "freeText": null, "createdAt": "2026-12-01T10:00:00Z" }]
```

## POST /api/saved-queries
Request: `{ "name": "...", "filters": { ... }, "freeText": "..." | null }` -> `201 Created` with the saved item. 400 if name empty/too long; 409 if name already exists.

## DELETE /api/saved-queries/{id}
`204 No Content`; 404 if not found.
