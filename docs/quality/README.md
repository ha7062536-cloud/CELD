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
- Latest verified run: #38.
- Result: successful.
- Documentation revision SHA: `f1e86f715b641050aba75ea7a6a7675f475a2f3f`.
- Workflow evidence: https://github.com/ha7062536-cloud/CELD/actions/runs/47550498377
- Frontend dependency installation (`npm ci`): passed.
- TypeScript type-check (`npm run typecheck`): passed.
- Locked .NET dependency restore: passed.
- Server tests: passed.
- API acceptance checks: passed.
- All workflow steps completed successfully.

This run verifies the documentation revision. It does not represent a new application deployment.

## Deployment verification

- Platform: Render.
- Service: `celd-demo`.
- Deployment URL: https://celd-demo.onrender.com
- Deployment status: Live, as last confirmed by the team.
- Last team-confirmed deployed application revision: `1e879e4abe1df865b3002c4029c149232dcb7b0f`.
- Manual checks previously confirmed: Student and Staff sign-in, catalog access, and the reservation, pickup, and return workflow.
- The later commits `969f852` and `f1e86f7` update documentation only; they must not be reported as deployed application revisions.

The current Render Free service does not have a persistent disk. Reservation records were lost after a service restart. Deployed persistence remains an open limitation and requires instructor approval before any paid storage change.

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
