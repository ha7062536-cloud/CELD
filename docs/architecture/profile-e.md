# Profile E: Data-First CRUD

The API endpoint files adapt HTTP requests. `ItemData` owns catalogue reads, `ReservationData` owns reservation reads and explicit authorized lifecycle commands, and `HistoryData` owns history-event creation. `ReservationData` uses one scoped `CeldDbContext` and transaction when it changes reservation state and appends the corresponding event.

The database, not an availability check alone, is authoritative for competing reservations. A filtered unique index permits only one Reserved or CheckedOut row per equipment item. The reservation version is an EF Core concurrency token so repeated or stale transitions fail rather than silently overwrite state.

Local development uses SQLite `EnsureCreated` to keep setup short. The Render blueprint configures the same SQLite provider on a persistent disk at `/var/data/celd.db`; first-run account passwords are supplied through secure configuration, not source. This persistent-disk target is proposed pending instructor approval and live restart verification. Schema changes still require a planned migration/recovery process.

Cookie-authenticated mutations require ASP.NET Core antiforgery validation. The browser obtains a request token from `/api/auth/csrf-token` and sends it in `X-CSRF-TOKEN`.