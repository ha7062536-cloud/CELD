# CELD

Small campus equipment lending demo using ASP.NET Core, EF Core with SQLite, and React with TypeScript. The server follows Profile E (Data-First CRUD): item data handles catalogue reads, reservation data exposes explicit lifecycle operations, and history data appends events as part of the same database save.

## Run locally

Install the .NET SDK version in [`global.json`](global.json) and Node.js version in [`.nvmrc`](.nvmrc). From this folder, provision first-run seed passwords through .NET user-secrets:

```powershell
dotnet user-secrets set "CELD_SEED_STUDENT_PASSWORD" (Read-Host "Student password") --project CELD.csproj
dotnet user-secrets set "CELD_SEED_STUDENT2_PASSWORD" (Read-Host "Second student password") --project CELD.csproj
dotnet user-secrets set "CELD_SEED_STAFF_PASSWORD" (Read-Host "Staff password") --project CELD.csproj
dotnet run
```

The first run creates `src/server/celd.db`, 16 sample equipment items, and two Student and one Staff account. Existing databases are topped up with any missing sample items without changing existing equipment or reservations. Passwords are read only when provisioning an empty database. Seed accounts are `student@celd.edu`, `student2@celd.edu`, and `staff@celd.edu`; the passwords are the values you entered into user-secrets. Keep them private. The app opens in your default browser at `http://127.0.0.1:5000`. CELD uses standard web APIs and supports current Chrome, Edge, Firefox, and Safari; glass blur is progressive, so unsupported browsers still get readable panels. Press `Ctrl+C` in the terminal to stop it.

For an existing database, no seed passwords are needed. To run the server and client checks:

```powershell
npm ci
npm run typecheck
dotnet test tests/server/CELD.Server.Tests.csproj
./tests/server/smoke-check.ps1
```

Students can browse, reserve, view and cancel their own reservations. Staff can view all reservations and record pickup and return. Every state-changing API request, including sign-in, requires a CSRF token obtained from `/api/auth/csrf-token`. SQLite has a filtered unique index that prevents two active reservations for the same item.

## Deployment and operations

Render is configured to mount a 1 GB persistent disk at `/var/data` and store SQLite at `/var/data/celd.db`. This requires a paid Render service plan. Configure the three `CELD_SEED_*_PASSWORD` values using Render's secret environment-variable settings before the first deployment; do not put account passwords in source control or public documentation. Back up the persistent disk before destructive changes and before recovery operations.

The local database uses the same schema initialization path as deployment. There is no migration history yet; schema upgrades should be planned before making incompatible data-model changes. Deployment branch and source revision still need to be verified against the instructor-approved release.

See the [API contract](docs/architecture/api-contract.md), [architecture decisions](docs/architecture/decisions/), [requirements traceability matrix](docs/requirements/traceability.md), and [operations notes](docs/operations/README.md).

## Project map

- `src/client`: React TypeScript UI.
- `src/server`: Profile E API, data operations, EF Core model, and SQLite setup.
- `tests`: provider-backed reservation tests and repeatable API acceptance checks.
- `docs`: requirements, architecture, quality and operations notes.
- `.github/workflows`: client type-check, server tests, build, and API acceptance gates.