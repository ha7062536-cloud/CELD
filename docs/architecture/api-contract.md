# CELD API Contract

The API is implemented with ASP.NET Core minimal APIs. Responses use JSON. Cookie-authenticated mutations require both the `celd-session` cookie and a matching antiforgery cookie/request token pair.

## Session and CSRF

| Method | Path | Access | Behavior |
|---|---|---|---|
| `GET` | `/api/auth/csrf-token` | Public | Sets the antiforgery cookie and returns `{ "requestToken": "..." }`. Responses are not cacheable. |
| `POST` | `/api/auth/sign-in` | Public + CSRF | Accepts `{ "email": "...", "password": "..." }`; returns the signed-in actor or a generic `401` error. |
| `GET` | `/api/auth/me` | Authenticated | Returns the current session's ID, display name, and role. |
| `POST` | `/api/auth/sign-out` | Authenticated + CSRF | Ends the browser session; returns `204`. |

Send the token from `/api/auth/csrf-token` in the `X-CSRF-TOKEN` header on every `POST`, `PUT`, `PATCH`, or `DELETE` request under `/api`. The frontend obtains a fresh token before each mutation. A missing or invalid token returns `400`.

## Catalog and lending

| Method | Path | Access | Behavior |
|---|---|---|---|
| `GET` | `/api/equipment?q=&category=` | Public | Lists items and current availability; supports name/asset-code search and category filtering. |
| `GET` | `/api/equipment/{id}` | Public | Returns item details or `404`. |
| `POST` | `/api/reservations` | Student + CSRF | Accepts `{ "equipmentItemId": 1 }`; creates a reservation and returns `201`. |
| `GET` | `/api/reservations/mine` | Student | Lists the current Student's reservations and events. |
| `GET` | `/api/reservations/mine/{id}` | Student | Returns only the current Student's reservation or `404`. |
| `POST` | `/api/reservations/{id}/cancel` | Student + CSRF | Cancels the owner's `Reserved` reservation; returns the updated record. |
| `GET` | `/api/staff/reservations?status=Reserved` | Staff | Lists reservations and lifecycle events; optional case-insensitive status filter accepts `Reserved`, `CheckedOut`, `Cancelled`, or `Returned`. |
| `GET` | `/api/staff/reservations/{id}` | Staff | Returns one reservation or `404`. |
| `POST` | `/api/staff/reservations/{id}/pickup` | Staff + CSRF | Records `Reserved → CheckedOut`. |
| `POST` | `/api/staff/reservations/{id}/return` | Staff + CSRF | Records `CheckedOut → Returned`. |
| `GET` | `/api/health` | Public | Returns service health. |

Errors use a JSON object with an `error` message. Expected status categories are `400` (invalid request or CSRF), `401` (missing/invalid authentication), `403` (insufficient role), `404` (missing or unauthorized-to-view record), and `409` (conflict or stale lifecycle transition). API paths that do not exist return JSON `404`, not the frontend document.

## Contract limitations

This document is maintained alongside the endpoint implementation; the application does not currently generate an OpenAPI document. The test scripts and requirements traceability matrix are the executable and evidence links for the supported workflows.
