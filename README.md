# CELD

Small campus equipment lending demo using ASP.NET Core, EF Core with SQLite, and React with TypeScript. The server follows Profile E (Data-First CRUD): item data handles catalogue reads, reservation data exposes explicit lifecycle operations, and history data appends events as part of the same database save.

## Run locally

Install the .NET 9 SDK and Node.js 20 or newer. From this folder, run:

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

The CELD demo is deployed on Render:

- Application URL: https://celd-demo.onrender.com
- Service: `celd-demo`
- Runtime: Docker
- Deployment branch: `main`
- Current service plan: Free
- Database provider: SQLite

The current Free service does not have a persistent disk. Its SQLite database is stored on the service filesystem, so reservation records may be lost when the service restarts or is replaced. This limitation was observed during deployment verification and is not considered resolved.

The application requires the following secret environment variables to provision the initial accounts:

- `CELD_SEED_STUDENT_PASSWORD` (Interstudent2026)
- `CELD_SEED_STUDENT2_PASSWORD` (Interstudent2206)
- `CELD_SEED_STAFF_PASSWORD` (Interstaff2026)

The Render service also uses `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true` so ASP.NET Core can correctly handle forwarded HTTPS information.

A persistent disk mounted at `/var/data` is a proposed improvement, not part of the current live configuration. It requires an eligible Render plan and instructor approval before implementation. See [ADR-001](docs/architecture/decisions/adr-001-persistent-sqlite.md) and the [operations notes](docs/operations/README.md).

The local database uses the same schema initialization path as deployment. The application currently uses `EnsureCreated`; it does not yet have an EF Core migration history. Schema upgrades should be planned before incompatible data-model changes.

See the [API contract](docs/architecture/api-contract.md), [architecture decisions](docs/architecture/decisions/), [requirements traceability matrix](docs/requirements/traceability.md), and [operations notes](docs/operations/README.md).

## Project map

- `src/client`: React TypeScript UI.
- `src/server`: Profile E API, data operations, EF Core model, and SQLite setup.
- `tests`: provider-backed reservation tests and repeatable API acceptance checks.
- `docs`: requirements, architecture, quality and operations notes.
- `.github/workflows`: build checks.

For deployment, replace the demo users, development schema creation, and local SQLite file with an appropriately secured setup and checked-in EF Core migrations.
