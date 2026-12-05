# Profile E: Data-First CRUD

The API endpoint files adapt HTTP requests. `ItemData` owns catalogue reads, `ReservationData` owns reservation reads and explicit authorized lifecycle commands, and `HistoryData` owns history-event creation. `ReservationData` uses one scoped `CeldDbContext` and transaction when it changes reservation state and appends the corresponding event.

The database, not an availability check alone, is authoritative for competing reservations. A filtered unique index permits only one Reserved or CheckedOut row per equipment item. The reservation version is an EF Core concurrency token so repeated or stale transitions fail rather than silently overwrite state.

Local development uses SQLite `EnsureCreated` to keep setup short. The current Render deployment uses the same SQLite provider on the Free plan, but it does not configure a persistent disk. Its database is stored on the service's ephemeral filesystem, so reservation records can be lost after a service restart. A persistent disk mounted at `/var/data` with the database at `/var/data/celd.db` is a proposed production improvement, pending instructor approval and deployment verification. First-run account passwords are supplied through secure configuration, not source. Schema changes still require a planned migration and recovery process.

Cookie-authenticated mutations require ASP.NET Core antiforgery validation. The browser obtains a request token from `/api/auth/csrf-token` and sends it in `X-CSRF-TOKEN`.

## Implemented architecture and component responsibilities

CELD follows the assigned Profile E: Data-First CRUD architecture. The implementation separates the browser interface, HTTP endpoint adapters, data operations, and persistence responsibilities.

### Architecture diagram

```mermaid
flowchart TD
    U["Student / Staff"]
    FE["React Frontend<br/>src/client"]
    HTTP["HTTP JSON API"]
    MW["ASP.NET Core Middleware<br/>Error handling · Authentication<br/>Authorization · CSRF"]
    API["Minimal API Endpoint Groups"]
    AUTH["AuthEndpoints"]
    EQUIP["EquipmentEndpoints"]
    RES["ReservationEndpoints"]
    LEND["LendingEndpoints"]
    DI["Dependency Injection"]
    ITEM["ItemData"]
    RDATA["ReservationData"]
    HIST["HistoryData"]
    EF["CeldDbContext<br/>Entity Framework Core"]
    DB[("SQLite Database")]

    U --> FE
    FE --> HTTP
    HTTP --> MW
    MW --> API
    API --> AUTH
    API --> EQUIP
    API --> RES
    API --> LEND
    AUTH --> DI
    EQUIP --> DI
    RES --> DI
    LEND --> DI
    DI --> ITEM
    DI --> RDATA
    DI --> HIST
    ITEM --> EF
    RDATA --> EF
    HIST --> EF
    EF --> DB
```

### Component responsibilities

| Component | Responsibility |
|---|---|
| React Frontend | Presents the catalog, authentication, reservations, and staff workflows. |
| Program.cs | Configures the application, database, authentication, dependency injection, middleware, and endpoint registration. |
| API endpoint groups | Adapt HTTP requests, enforce access requirements, and return JSON responses. |
| ItemData | Handles equipment catalog data operations. |
| ReservationData | Handles reservation queries and authorized lifecycle commands. |
| HistoryData | Creates reservation lifecycle history events. |
| CeldDbContext | Defines the EF Core database model, relationships, indexes, and concurrency configuration. |
| SQLite | Stores equipment, user accounts, reservations, and history records. |

### Architectural decisions and trade-offs

- Minimal APIs provide direct HTTP endpoint mapping without introducing unnecessary controller layers.
- Data responsibilities are separated into ItemData, ReservationData, and HistoryData to improve organization and maintainability.
- EF Core provides database access and transaction support.
- A filtered unique database index protects against competing active reservations for the same equipment item.
- Reservation state changes and corresponding history events are saved within a transaction.
- Cookie authentication and antiforgery validation protect state-changing browser requests.
- SQLite keeps local setup simple, but the current Render Free deployment does not provide durable storage across service restarts.

### Known maintainability limitation

`Program.cs` still contains several startup responsibilities, including path discovery, service configuration, middleware registration, endpoint mapping, database initialization, and development browser launch. Extracting these responsibilities into focused extension methods or startup components is a future maintainability improvement. The current implementation is documented as it exists; this refactoring is not claimed as completed.
