# Profile E: Data-First CRUD

The API endpoint files adapt HTTP requests. `ItemData` owns catalogue reads, `ReservationData` owns reservation reads and explicit authorized lifecycle commands, and `HistoryData` owns history-event creation. `ReservationData` uses one scoped `CeldDbContext` and transaction when it changes reservation state and appends the corresponding event.

The database, not an availability check alone, is authoritative for competing reservations. A filtered unique index permits only one Reserved or CheckedOut row per equipment item. The reservation version is an EF Core concurrency token so repeated or stale transitions fail rather than silently overwrite state.

Local development uses SQLite `EnsureCreated` to keep setup short. The current Render deployment uses the same SQLite provider on the Free plan, but it does not configure a persistent disk. Its database is stored on the service's ephemeral filesystem, so reservation records can be lost after a service restart. A persistent disk mounted at `/var/data` with the database at `/var/data/celd.db` is a proposed production improvement, pending instructor approval and deployment verification. First-run account passwords are supplied through secure configuration, not source. Schema changes still require a planned migration and recovery process.

Cookie-authenticated mutations require ASP.NET Core antiforgery validation. The browser obtains a request token from `/api/auth/csrf-token` and sends it in `X-CSRF-TOKEN`.
