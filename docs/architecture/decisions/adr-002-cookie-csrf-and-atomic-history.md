ADR-002: Protect cookie mutations and commit history atomically

Status: Accepted

Date: 2026-12-04

Context

The browser uses server-validated authentication cookies. Browsers attach cookies automatically, so state-changing operations need an antiforgery proof. Reservation state and its audit event must not diverge when persistence fails.

Decision

Require ASP.NET Core antiforgery validation for every state-changing /api request, including sign-in. The client requests a token and sends it in X-CSRF-TOKEN; the framework validates it against the antiforgery cookie.

Session and antiforgery cookies are HTTP-only, SameSite Lax, and Secure in non-development environments. Render must forward its original HTTPS request information to ASP.NET Core so secure-cookie and antiforgery handling work correctly.

Reservation creation and lifecycle changes save the reservation and history event in one EF Core transaction. A provider-backed test installs a SQLite trigger that rejects history insertion and checks that the status and history remain unchanged.

Consequences

API clients must obtain a current token before every mutation.

Missing and invalid token cases are exercised by the HTTP acceptance script.

SQLite persistence-failure behavior is tested with the same provider family used by the application.

The deployed Render application successfully completed manual Student and Staff sign-in and reservation lifecycle verification.

The Render deployment requires ASPNETCORE_FORWARDEDHEADERS_ENABLED=true for correct forwarded HTTPS handling.

These checks do not establish persistent database storage on the current Render Free plan.
