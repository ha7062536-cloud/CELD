# CELD Requirements

This student demo implements the logical operations from the supplied CELD guide: sign in/out, equipment search/details, student reserve/list/details/cancel, and staff list/details/pickup/return.

Core behavior:

- Only authenticated students can reserve or cancel their own reservations.
- Only staff can see the full lending queue and record pickup/return.
- The only lifecycle transitions are Reserved to Cancelled, Reserved to CheckedOut, and CheckedOut to Returned.
- Equipment is unavailable while Reserved or CheckedOut.
- Reservation state and its actor/UTC history event are saved in one EF Core unit of work and database transaction.
- SQLite enforces at most one active reservation per physical item; stale reservation updates use an EF concurrency token.
- Cookie-authenticated writes require an antiforgery token.