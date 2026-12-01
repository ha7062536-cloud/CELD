# Profile E: Data-First CRUD

The API endpoint files adapt HTTP requests. `ItemData` owns catalogue reads, `ReservationData` owns reservation reads and explicit authorized lifecycle commands, and `HistoryData` owns history-event creation. `ReservationData` uses one scoped `CeldDbContext` and transaction when it changes reservation state and appends the corresponding event.

The database, not an availability check alone, is authoritative for competing reservations. A filtered unique index permits only one Reserved or CheckedOut row per equipment item. The reservation version is an EF Core concurrency token so repeated or stale transitions fail rather than silently overwrite state.

The demo uses SQLite `EnsureCreated` at development startup to keep setup short. Its `Data/Migrations` note explains how to replace this for a deployed application.