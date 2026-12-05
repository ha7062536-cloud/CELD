# Requirements Traceability Matrix

This matrix maps the proposed CELD SRS v1.1.1 to implementation and repeatable checks. A local pass on an uncommitted working tree is not a release result: the verified-revision field must be updated to the commit SHA after the change is committed. A requirement without executed evidence remains unverified.

**Latest automated verification evidence**

- Verified repository revision: `9e795c98f6114c7361fd5bf0d0edce5482fbabb2`.
- GitHub Actions: CELD quality gates, run #42 — successful.
- Run URL: https://github.com/ha7062536-cloud/CELD/actions/runs/47552198500
- The workflow completed frontend dependency installation, TypeScript type-checking, locked .NET restore, server tests, and API acceptance checks successfully.
- This revision contains a documentation-only update. The last team-confirmed deployed application revision remains `1e879e4abe1df865b3002c4029c149232dcb7b0f`. Do not interpret the documentation commit as a new application deployment.
- Individual requirements marked pending or partial remain pending or partial until their specific manual or deployed verification is completed.


**Verification identifiers**

- `SMOKE`: `tests/server/smoke-check.ps1` exercises the HTTP API, CSRF, role checks, lifecycle operations, duplicate conflicts, and concurrent reservation attempts.
- `ATOMIC`: `History_insert_failure_rolls_back_reservation_status_change` forces the SQLite history insert to fail.
- `PERF`: `Catalog_and_reservation_queries_meet_two_second_warm_bound` uses 50 Items and 100 historical Reservations.
- `MANUAL`: UI, documentation, accessibility, and deployed-release procedures described in the SRS.
- `CI`: GitHub Actions workflow run for the source revision.

| Requirement | Implementation | Verification | Result / evidence | Verified revision |
|---|---|---|---|---|
| FR-AUT-001 | `src/server/Api/AuthEndpoints.cs`; `src/server/Data/UserAccount.cs` | SMOKE valid and invalid sign-in | Pass locally: valid role sign-in and generic invalid-account `401` | Pending commit SHA |
| FR-AUT-002 | `src/server/Api/AuthEndpoints.cs` | SMOKE sign-out/session check | Pass locally: protected request after sign-out returns `401` | Pending commit SHA |
| FR-AUT-003 | `src/client/src/App.tsx` | MANUAL authenticated navigation/role display | Pending execution | Pending commit SHA |
| FR-CAT-001 | `src/server/Api/EquipmentEndpoints.cs`; `src/server/Data/Items/ItemData.cs` | SMOKE catalog | Partial: authenticated list/details exercised; anonymous Visitor check pending | Pending commit SHA |
| FR-CAT-002 | `src/server/Data/Items/ItemData.cs`; `src/client/src/App.tsx` | `Catalog_name_search_is_case_insensitive`; MANUAL category/empty state | Partial: mixed-case name search passes; category/no-match UI review pending | Pending commit SHA |
| FR-CAT-003 | `src/server/Api/EquipmentEndpoints.cs`; `src/server/Data/Items/ItemData.cs` | MANUAL details and missing Item | Pending execution | Pending commit SHA |
| FR-RES-001 | `src/server/Api/ReservationEndpoints.cs`; `src/server/Data/Reservations/ReservationData.cs` | SMOKE reserve + history | Pass locally: creates `Reserved` record and initial event | Pending commit SHA |
| FR-RES-002 | `src/server/Api/ReservationEndpoints.cs`; `src/server/Data/Reservations/ReservationData.cs` | MANUAL own reservation list/detail | Pending execution | Pending commit SHA |
| FR-RES-003 | `src/server/Api/ReservationEndpoints.cs`; `src/server/Data/Reservations/ReservationData.cs` | SMOKE cancellation | Pass locally: cancellation persists and item becomes available | Pending commit SHA |
| FR-RES-004 | `src/server/Api/LendingEndpoints.cs`; `src/server/Data/Reservations/ReservationData.cs` | SMOKE staff list and status filter | Pass locally: status filter and invalid filter rejection exercised | Pending commit SHA |
| FR-RES-005 | `src/server/Api/LendingEndpoints.cs`; `src/server/Data/Reservations/ReservationData.cs` | SMOKE pickup | Pass locally: `Reserved → CheckedOut` with history | Pending commit SHA |
| FR-RES-006 | `src/server/Api/LendingEndpoints.cs`; `src/server/Data/Reservations/ReservationData.cs` | SMOKE return | Pass locally: `CheckedOut → Returned`; item becomes available | Pending commit SHA |
| FR-RES-007 | `src/server/Data/Reservations/ReservationData.cs`; `src/server/Contracts/ReservationResponse.cs` | SMOKE lifecycle event counts | Pass locally: event counts verified for reserve, pickup, return, cancel, and rejected repeated return | Pending commit SHA |
| FR-ERR-001 | `src/server/Infrastructure/ErrorHandling.cs`; `src/server/Program.cs`; `src/server/Api/AuthEndpoints.cs` | SMOKE expected 400/401/403/404/409 cases | Pass locally: invalid CSRF/body, invalid login, role/owner denial, and state conflict categories | Pending commit SHA |
| FR-ERR-002 | `src/client/src/App.tsx` | MANUAL loading/empty/success/failure states | Loading state and browser review pending | Pending commit SHA |
| BR-AUT-001 | `src/server/Infrastructure/SessionSecurity.cs`; `src/server/Api/ReservationEndpoints.cs`; `src/server/Api/LendingEndpoints.cs` | Code review + SMOKE actor/role checks | Pass locally: actor identity comes from authenticated claims; roles enforced by API | Pending commit SHA |
| BR-AUT-002 | `src/server/Api/ReservationEndpoints.cs`; `src/server/Data/Reservations/ReservationData.cs` | SMOKE cross-owner get/cancel attempts | Pass locally: both requests return `404` | Pending commit SHA |
| BR-AUT-003 | `src/server/Api/LendingEndpoints.cs` | SMOKE role tests | Pass locally: Student denied staff queue and pickup; Staff denied Student reservation | Pending commit SHA |
| BR-RES-001 | `src/server/Data/Reservations/ReservationData.cs` | SMOKE reserve available/unavailable item | Pass locally: available reserve succeeds; competing reserve conflicts | Pending commit SHA |
| BR-RES-002 | `src/server/Data/CeldDbContext.cs` | SMOKE simultaneous Student requests | Pass locally: simultaneous responses were `201` and `409` | Pending commit SHA |
| BR-RES-003 | `src/server/Data/Reservations/ReservationData.cs` | SMOKE legal and repeated transitions | Pass locally: legal path succeeds; repeated return is rejected | Pending commit SHA |
| BR-RES-004 | `src/server/Data/Reservations/ReservationData.cs`; `src/server/Data/History/HistoryData.cs` | ATOMIC failed history insert rollback | Pass locally: forced insert failure leaves `Reserved` and one original event | Pending commit SHA |
| BR-RES-005 | `src/server/Data/CeldDbContext.cs`; reservation lifecycle | SMOKE reserve after return/cancel | Pass locally: item is available after return/cancel and can be reserved again | Pending commit SHA |
| BR-RES-006 | `src/server/Data/Reservations/ReservationData.cs` | SMOKE repeated return and conflict response | Pass locally: rejected repeated return leaves status and event count unchanged | Pending commit SHA |
| BR-RES-007 | `src/server/Data/Items/ItemData.cs`; `src/client/src/App.tsx` | SMOKE/API re-read after operation | Pass locally: authoritative availability checked after reserve, return, and cancel | Pending commit SHA |
| BR-RES-008 | Reservation API exposes no delete/reactivate operation | API contract review | No delete/reactivate route found; verify on release | Pending commit SHA |
| DR-001 | `src/server/Data/Items/EquipmentItem.cs`; `src/server/Data/CeldDbContext.cs` | ATOMIC/PERF schema setup | Pass locally: schema and 50 distinct items exercised | Pending commit SHA |
| DR-002 | `src/server/Data/UserAccount.cs`; `src/server/Data/SeedData.cs` | SMOKE seeded accounts/password verification | Pass locally: two Student and one Staff accounts authenticate using generated secrets | Pending commit SHA |
| DR-003 | `src/server/Data/Reservations/Reservation.cs` | SMOKE reservation workflow | Pass locally: reserve, return, cancellation, and retained records | Pending commit SHA |
| DR-004 | `src/server/Data/History/HistoryEvent.cs`; `src/server/Data/History/HistoryData.cs` | SMOKE + ATOMIC | Pass locally: actor/status events persist; failed event insert rolls back | Pending commit SHA |
| DR-005 | `src/server/Data/CeldDbContext.cs`; `render.yaml` | SMOKE local restart; MANUAL deployed restart | Local file-backed restart pass; Render deployment not run | Pending commit SHA |
| DR-006 | `src/server/Data/Items/ItemData.cs`; `src/server/Data/CeldDbContext.cs` | SMOKE availability refresh | Pass locally: availability re-read after reserve/return/cancel | Pending commit SHA |
| NFR-SEC-001 | Endpoint role policies and owner-scoped reservation queries | SMOKE role and cross-owner checks | Pass locally: forbidden roles receive `403`; another Student's records return `404` | Pending commit SHA |
| NFR-SEC-002 | `src/server/Program.cs`; `src/server/Infrastructure/CsrfProtection.cs`; secret-based seeding | SMOKE missing/invalid token; deploy HTTPS review | Local missing/invalid-token pass; deployed Secure-cookie/HTTPS verification pending | Pending commit SHA |
| NFR-REL-001 | SQLite filtered unique index in `src/server/Data/CeldDbContext.cs` | SMOKE concurrent two-Student HTTP requests | Pass locally: exactly one `201` and one controlled `409` | Pending commit SHA |
| NFR-REL-002 | EF transactions; `render.yaml` persistent disk | ATOMIC + SMOKE local restart + MANUAL deployed restart | Atomic rollback and local restart pass; deployed retention unverified | Pending commit SHA |
| NFR-USAB-001 | `src/client/src/App.tsx`; `src/client/src/styles.css` | MANUAL keyboard and screen-reader review | Pending execution | Pending commit SHA |
| NFR-PERF-001 | `tests/server/ReservationDataTests.cs` | PERF warm catalog and reservation-list data operations | Partial local result: 50 Items/100 history; 1 ms and 3 ms; HTTP latency and instructor-approved environment pending | Pending commit SHA |
 | NFR-TEST-001 | Server tests and HTTP smoke script | CI + ATOMIC + SMOKE | Pass: GitHub Actions run #31 completed the locked restore, 4 server tests, and API acceptance checks successfully. | Final release SHA to be recorded after documentation changes are complete |
| NFR-TEST-002 | `tests/server/smoke-check.ps1`; `tests/e2e/README.md` | SMOKE full workflow + negative path | Pass locally: Reserve → Pickup → Return and negative paths executed | Pending commit SHA |
| NFR-TRC-001 | This matrix | Review every row against SRS v1.1.1 | Matrix populated; unverified obligations and SHA binding explicitly open | Pending commit SHA |
| NFR-DOC-001 | `README.md`; `docs/architecture/api-contract.md`; ADRs; operations docs | MANUAL clean-checkout review | Partial: setup, contract, ADR, and operations docs added; independent clean-checkout review pending | Pending commit SHA |
| NFR-CI-001 | `.github/workflows/build.yml`; `global.json`; `.nvmrc`; npm and NuGet lockfiles | CI passing and deliberately failing workflow run | Pass: GitHub Actions run #46 intentionally failed after a controlled `exit 1` check was added on branch `demo/ci-failure-recovery`. The check was removed in the next commit, and run #47 completed successfully, including frontend type-check, locked .NET restore, server tests, and API acceptance checks. | Failure commit `5f426a76270047067f76893d7a5ce351bd160cd7`; recovery commit `d700f509998b99089a11ca748f46c46e885bb298` | run #31. A deliberately failing check followed by a corrected passing run remains to be demonstrated. | Final release SHA to be recorded |
| NFR-DEP-001 | `Dockerfile`; `render.yaml`; operations docs | MANUAL deployed auth/workflow/SHA/recovery | Partial: application is deployed on Render and Student/Staff sign-in plus reserve/pickup/return were manually confirmed. Deployed reservation retention fails after restart on the current Free service. | Final deployment SHA to be confirmed |
| AC-01 | Equipment API and catalog UI | MANUAL anonymous search/detail/no-match | Pending execution | Pending commit SHA |
| AC-02 | Authentication API and cookie configuration | SMOKE sign-in/sign-out + session checks | Pass locally; deployed cookie behavior pending | Pending commit SHA |
| AC-03 | Reservation API | SMOKE reserve and unavailable state | Pass locally: item becomes unavailable and duplicate is refused | Pending commit SHA |
| AC-04 | Filtered unique index | SMOKE concurrent reservation requests | Pass locally: simultaneous responses `201` and `409` | Pending commit SHA |
| AC-05 | Owner-scoped reservation endpoints | SMOKE cross-owner read/cancel | Pass locally: both cross-owner operations refused without details | Pending commit SHA |
| AC-06 | Cancellation operation | SMOKE cancel and retained history | Pass locally: status/event retained and item released | Pending commit SHA |
| AC-07 | Staff pickup endpoint | SMOKE pickup and role rejection | Pass locally: Staff pickup succeeds; Student pickup and Staff reserve refused | Pending commit SHA |
| AC-08 | Staff return endpoint | SMOKE return and re-reservation | Pass locally: returned item available and re-reserved | Pending commit SHA |
| AC-09 | Lifecycle validation and error middleware | SMOKE repeated/out-of-order operation | Pass locally: repeated return conflicts without new event | Pending commit SHA |
| AC-10 | EF transaction and history persistence | ATOMIC forced insert failure | Pass locally: status and event remain at prior state | Pending commit SHA |
| AC-11 | Client UI and error handling | MANUAL loading/empty/failure/accessibility review | Pending execution | Pending commit SHA |
| AC-12 | Test suite and this matrix | CI + documented source-revision results | Pass for automated checks: GitHub Actions run #31 completed successfully, including 4 server tests and API acceptance checks. Final documentation-to-release SHA binding remains pending. | Final release SHA to be recorded |
| AC-13 | README, API contract, ADRs, setup docs | Clean-checkout setup by an independent reviewer | Pending execution | Pending commit SHA |
| AC-14 | GitHub Actions required checks | Failed required check followed by corrected passing run | Pass: controlled failure detected in run #46; corrective commit removed the deliberate failure and run #47 passed all workflow checks. Both runs were executed on `demo/ci-failure-recovery`, without changing `main` or the deployed application. | Failure: `5f426a76270047067f76893d7a5ce351bd160cd7`; recovery: `d700f509998b99089a11ca748f46c46e885bb298` |
| AC-15 | Render deployment configuration | Live reserve/pickup/return and restart-retention check | Partial: deployed Student/Staff workflows were confirmed; reservation records were lost after service restart on Render Free. Persistent storage remains open and requires instructor approval. | Final deployment SHA to be confirmed |
| AC-16 | Performance test | PERF with 50 Items / 100 history records | Partial local result: data operations meet bound; HTTP timing/approved environment pending | Pending commit SHA |

## Release evidence and remaining limitations

### Verified release

- Repository: https://github.com/ha7062536-cloud/CELD
- Deployment URL: https://celd-demo.onrender.com
- Deployment platform: Render (`celd-demo`).
- Deployment status: Live.
- GitHub branch: `main`.
- Final verified commit SHA: `1e879e4abe1df865b3002c4029c149232dcb7b0f`.
- GitHub Actions workflow: CELD quality gates, run #35 — successful.
- CI run evidence: https://github.com/ha7062536-cloud/CELD/actions/runs/47547922047
- Frontend dependency installation and TypeScript type-check: passed.
- Locked .NET dependency restore: passed.
- Server tests: passed.
- API acceptance checks: passed.
- All workflow steps completed successfully.
- Render deployment: the team confirmed that the Live service is running the matching revision `1e879e4`.
- Manual deployed verification previously confirmed Student and Staff sign-in, catalog access, and the reserve, pickup, and return workflow.

### Remaining limitations and evidence

- Deployed reservation retention after a Render service restart is not satisfied on the current Free instance. Reservation records were lost after restart.
- The current Render service does not have a persistent disk. A paid persistent-disk plan requires instructor approval before implementation.
- Anonymous Visitor behavior, full UI loading/empty/failure review, keyboard and screen-reader accessibility, and independent clean-checkout setup remain to be verified.
- A deliberately failing CI check followed by a corrected passing run remains to be demonstrated.
- Performance measurements currently cover provider-backed data operations, not full HTTP latency. An instructor-approved performance environment remains pending.
- Deployed record retention must be re-tested if persistent storage is approved and configured.

### Release decision

The application is deployed and Live on Render. The last application release verified before this documentation update was commit `1e879e4abe1df865b3002c4029c149232dcb7b0f`, for which GitHub Actions run #35 completed successfully. The team confirmed that Render was running that application revision.

The documentation update does not change the application source code. The current release evidence must be rechecked against the latest `main` commit and its corresponding CI run before final submission.

The release has documented limitations, particularly data retention on Render Free and outstanding manual acceptance criteria. These items remain open and must not be represented as fully satisfied.
