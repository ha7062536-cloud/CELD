# Quality and Verification

## Local checks

Run `npm run typecheck`, `dotnet test tests/server/CELD.Server.Tests.csproj`, and `./tests/server/smoke-check.ps1`. The server test project builds the frontend through the main project build target.

The smoke check validates authentication, missing/invalid CSRF, role and ownership enforcement, staff status filtering, illegal transitions, concurrent reservations, availability refresh, lifecycle history, and local SQLite retention after an application restart. The server tests force a history-write failure and time warm catalog/staff-list data operations after warm-up with file-backed SQLite.

## Latest local run

- Run date: 2026-12-04.
- Server tests: 3 passed, 0 failed.
- Performance fixture: 50 Items, 100 historical Reservations; warm file-backed SQLite catalog query 1 ms and staff reservation-list query 3 ms.
- API acceptance script: passed; concurrent HTTP attempts returned `409, 201` (one controlled rejection, one reservation accepted), and local database records survived an application restart.
- Build and client type-check: passed with 0 .NET warnings and 0 errors.
- Environment: Windows; .NET SDK 9.0.321; Node.js 26.14.0; SQLite.
- Revision: uncommitted working tree; no release SHA is claimed.

The performance values measure the provider-backed data operations, not full HTTP latency, and have not been accepted by the instructor as the official environment. Local restart verification does not establish deployed persistence. See the [traceability matrix](../requirements/traceability.md) for all remaining evidence and blockers.