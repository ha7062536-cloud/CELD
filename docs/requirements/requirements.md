# CELD Requirements

The current implementation is being aligned with the proposed CELD SRS v1.1.1. The repository-owned [Requirements Traceability Matrix](traceability.md) is the source for requirement-to-code mappings, test identifiers, observed results, and revision status.

The core lifecycle behavior is implemented as explicit operations:

- Students may reserve available equipment and view/cancel only their own reservations.
- Staff may inspect the lending queue, filter by status, and record pickup/return.
- The only successful transitions are `Reserved → Cancelled`, `Reserved → CheckedOut`, and `CheckedOut → Returned`.
- Items are unavailable while Reserved or CheckedOut; SQLite's filtered unique index enforces one active reservation per physical item.
- Reservation state and corresponding actor/time history events persist in a single transaction.
- State-changing cookie-authenticated API requests require an antiforgery token.

The SRS identifies additional completion evidence that is not yet available: instructor approval, live deployment and release SHA verification, GitHub Actions run evidence (including a deliberate failure demonstration), accessibility/clean-checkout review, and full HTTP performance results in the approved environment. These are explicitly marked in the matrix rather than reported as passed.