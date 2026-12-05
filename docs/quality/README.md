# Quality and Verification

## Automated checks

Run the following commands from the repository root:

```powershell
npm ci
npm run typecheck
dotnet restore tests/server/CELD.Server.Tests.csproj --locked-mode
dotnet test tests/server/CELD.Server.Tests.csproj --configuration Release --no-restore
./tests/server/smoke-check.ps1 -Configuration Release
```

The smoke check validates authentication, CSRF rejection, role and ownership enforcement, staff reservation operations, invalid lifecycle transitions, concurrent reservation attempts, availability refresh, lifecycle history, and local SQLite retention after an application restart.

The server test project includes atomic history-write failure verification and performance tests using file-backed SQLite.

## Verified GitHub Actions run

- Workflow: CELD quality gates.
- Latest verified run: #33.
- Result: successful.
- Verified commit SHA: `0c02c45460d068b1cbf2076373c8988712e52fb3`.
- Frontend dependency installation (`npm ci`): passed.
- TypeScript type-check (`npm run typecheck`): passed.
- Locked .NET dependency restore: passed.
- Server tests: passed.
- API acceptance checks: passed.
- All workflow steps completed successfully.
- Total workflow result: success.

Workflow evidence: https://github.com/ha7062536-cloud/CELD/actions/runs/47546349884

## Deployment verification

- Platform: Render.
- Service: `celd-demo`.
- Deployment status: Live.
- Deployed commit: `0c6266f`.
- Manual checks: Student and Staff sign-in, catalog access, and the reservation, pickup, and return workflow were confirmed.

## Performance evidence and limitations

The existing performance fixture uses 50 equipment items and 100 historical reservations. Previously recorded warm file-backed SQLite data-operation measurements were 1 ms for the catalog query and 3 ms for the staff reservation-list query.

These measurements represent provider-backed data operations, not full HTTP response latency. They have not been accepted by the instructor as the official performance environment.

Local SQLite restart persistence passed in the automated acceptance check. However, the current Render Free deployment did not retain reservation records after a service restart. Deployed persistence remains an open limitation because the current service does not have a persistent disk.

## Remaining verification work

- Verify anonymous Visitor behavior and catalog no-match states.
- Complete UI loading, empty, failure, keyboard, and screen-reader review.
- Perform an independent clean-checkout setup review.
- Demonstrate a deliberately failing CI check followed by a corrected passing run.
- Obtain instructor approval for the Render target and paid persistent-disk plan.
- Verify deployed record retention after restart if persistent storage is approved.

See the [requirements traceability matrix](../requirements/traceability.md) for requirement-level evidence and outstanding acceptance criteria.
