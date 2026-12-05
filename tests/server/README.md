# Server Checks

Run the provider-backed tests and HTTP acceptance flow from the repository root:

```powershell
dotnet test tests/server/CELD.Server.Tests.csproj
./tests/server/smoke-check.ps1
```

The smoke check generates temporary seed passwords and uses a temporary SQLite database. It verifies missing/invalid CSRF tokens, cookie authentication, role/ownership enforcement, staff status filtering, legal and repeated transitions, two simultaneously submitted Student reservations for one Item, persistence of history, re-reservation after return, and retention across an application restart. It deletes its temporary database when complete.

The unit/integration test deliberately rejects a History Event insert and verifies that the preceding status change was rolled back. The performance test creates 50 Items and 100 historical Reservations, warms up the queries, and checks that catalog and staff-list queries each complete within two seconds. Test output is local evidence only; attach it to the relevant source revision before claiming release acceptance.