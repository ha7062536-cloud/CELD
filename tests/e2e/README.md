# End-to-End Checks

Run `tests/server/smoke-check.ps1` for the repeatable API workflow, including two concurrent Student reservation requests, authentication/role/ownership failures, CSRF failures, cancellation, pickup, return, and SQLite restart retention.

For browser acceptance, start the app as described in the root README and verify keyboard operation, visible loading/empty/error states, equipment search/category filters, role-appropriate navigation, and the complete lifecycle. Attach the browser/environment details and commit SHA to the requirements traceability matrix. No deployed browser workflow has been executed yet.