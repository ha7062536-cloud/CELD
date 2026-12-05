
# Operations

## Database locations

- Local development: `src/server/celd.db` (ignored by Git).
- Current Render deployment: SQLite database on the service filesystem.
- Current Render plan: Free.
- Persistent disk: Not configured on the live service.

The current Render Free service does not provide the persistent database storage required for reservation retention across service restarts or replacement. During manual deployment verification, reservation records were lost after a service restart. This is a known open limitation.

## Environment configuration

The Render service uses the following secret environment variables to provision accounts when initializing an empty database:

- `CELD_SEED_STUDENT_PASSWORD`
- `CELD_SEED_STUDENT2_PASSWORD`
- `CELD_SEED_STAFF_PASSWORD`

The service also requires:

- `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`

Do not commit passwords or other secrets to the repository.

## Proposed persistent storage

A persistent Render disk mounted at `/var/data`, with SQLite stored at `/var/data/celd.db`, is a proposed configuration only. It is not active on the current Free service.

Do not enable or purchase a paid plan or change the deployment storage configuration until the instructor approves the hosting target and associated cost.

If approval is granted, configure the persistent disk, verify the database connection string, deploy the approved revision, and perform an actual service restart. Confirm that existing reservations and lifecycle history remain available afterward.

See [ADR-001](../architecture/decisions/adr-001-persistent-sqlite.md) for the architecture decision and its acceptance conditions.

## Database initialization and recovery

The application currently initializes the schema with EF Core `EnsureCreated`. It does not yet have a checked-in migration history. Schema changes that could be incompatible with existing data require a planned migration and recovery procedure.

Backups and restoration must be planned before moving to a persistent production database. The current ephemeral deployment must not be treated as durable storage.

## Verification limitations

The automated local acceptance checks cover authentication, CSRF rejection, role enforcement, reservation transitions, duplicate and concurrent reservation attempts, and local SQLite history behavior.

A successful local test does not prove deployed data retention. For each release, record:

- The Git commit SHA deployed on Render.
- The corresponding successful GitHub Actions run.
- Manual Student and Staff sign-in results.
- Reservation, pickup, and return verification.
- Whether deployed records survive an actual service restart.

The current deployment has passed the reported sign-in and reservation lifecycle checks, but deployed persistence remains unverified and is known to fail after restart on the Free service.
