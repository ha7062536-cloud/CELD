# ADR-002: Protect cookie mutations and commit history atomically

- **Status:** Accepted
- **Date:** 2026-12-04

## Context

The browser uses server-validated authentication cookies. Browsers attach cookies automatically, so state-changing operations need an antiforgery proof. Reservation state and its audit event must not diverge when persistence fails.

## Decision

Require ASP.NET Core antiforgery validation for every state-changing `/api` request, including sign-in. The client requests a token and sends it in `X-CSRF-TOKEN`; the framework validates it against the antiforgery cookie. Session and antiforgery cookies are HTTP-only, SameSite Lax, and Secure in non-development environments.

Reservation creation and lifecycle changes continue to save the reservation and history event in one EF Core transaction. A provider-backed test installs a SQLite trigger that rejects history insertion and checks that the status and history remain unchanged.

## Consequences

- API clients must obtain a current token before every mutation.
- Missing and invalid token cases are exercised by the HTTP acceptance script.
- SQLite persistence-failure behavior is tested with the same provider family used by the app.
- The deployed HTTPS configuration and live workflow still require release verification.
