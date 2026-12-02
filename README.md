# CELD

Small campus equipment lending demo using ASP.NET Core, EF Core with SQLite, and React with TypeScript. The server follows Profile E (Data-First CRUD): item data handles catalogue reads, reservation data exposes explicit lifecycle operations, and history data appends events as part of the same database save.

## Run locally

Install the .NET 9 SDK and Node.js 20 or newer. From this folder, run:

Make sure to have aspnetcore-runtime-9.0.23-win-x64, dotnet-runtime-9.0.23-win-x64 and dotnet-sdk-11.0.100-win-x64. Y si Microsoft es un dolor.

```powershell
dotnet run
```

The app opens in Google Chrome at `http://127.0.0.1:5000`. If Chrome is unavailable, it opens with the Windows default browser. Press `Ctrl+C` in the terminal to stop it. The first run creates `src/server/celd.db` and adds sample equipment and accounts.

Demo accounts:

| Role | Email | Password |
|---|---|---|
| Student | `student@celd.edu` | `Student123!` |
| Staff | `staff@celd.edu` | `Staff123!` |

Students can browse, reserve, view and cancel their own reservations. Staff can view all reservations and record pickup and return. State changes require the current role, a legal status transition, and a version-matched database update. SQLite has a filtered unique index that prevents two active reservations for the same item.

The frontend is React/TypeScript with HTML and CSS. Java is not required for this project. No VS Code extension is needed; install the .NET SDK and Node.js runtimes if they are not already on your computer.

## Project map

- `src/client`: React TypeScript UI.
- `src/server`: Profile E API, data operations, EF Core model, and SQLite setup.
- `tests`: repeatable API smoke check plus client and browser workflow notes.
- `docs`: requirements, architecture, quality and operations notes.
- `.github/workflows`: build checks.

For deployment, replace the demo users, development schema creation, and local SQLite file with an appropriately secured setup and checked-in EF Core migrations.
