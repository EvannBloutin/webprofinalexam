# Campus Library (ASP.NET Core MVC)

A library website: members browse the catalogue, borrow, reserve, review and favorite books; librarians manage books,
categories, members, loans and announcements. Built with **ASP.NET Core 8 MVC (Razor views)**, **Entity Framework Core**
and **SQLite**.

Student: 5999261014 Evann Bloutin (individual project, 100%).

## Run it

1. Install the .NET SDK 8 (or newer): https://dotnet.microsoft.com/download
2. In this folder:
   - Windows: double-click `run.bat` (or `dotnet run --project src\CampusLibrary`)
   - macOS / Linux: `./run.sh`
3. Open http://localhost:5080

The first start restores the NuGet packages, creates the SQLite file `src/CampusLibrary/App_Data/campus-library.db`
and fills it with demo data. To start again from a clean database, stop the site and delete the `App_Data` folder.
With Visual Studio, open `CampusLibrary.sln` and press F5.

| Role | E-mail | Password |
|---|---|---|
| Librarian | admin@library.test | password |
| Member | member@library.test | password |

Other demo members: evann@, sari@, budi@library.test (same password).

## Put it online (free)

Publish with `dotnet publish src/CampusLibrary -c Release -r win-x64 --self-contained false -o publish` and upload the content of the
`publish` folder to a host such as MonsterASP.NET (free plan). On a shared host the site automatically stores its SQLite database and its
cookie keys in the `private` folder next to `wwwroot` (so redeploying never erases the data). Elsewhere, set the `DATA_DIR` setting
(absolute path, or relative to the application folder) to choose that folder.

## Automatic tests

With the site running on a fresh database: `./scripts/smoke-test.sh` (bash + curl; Git Bash on Windows works).
It logs in as several users and checks 170+ behaviours: access control, every CRUD feature, business rules,
validation messages, CSRF, XSS escaping and sessions.

## Structure

```
src/CampusLibrary
  Controllers/   one controller per feature (Account, Books, Loans, Reservations, Categories, Members, ...)
  Services/      business rules: CirculationService (borrow/return/renew/reserve), CatalogService, StatsService
  Models/Entities    8 EF Core entities      Models/ViewModels   form and read models
  Data/          AppDbContext (schema, indexes, constraints) and DbSeeder (demo data)
  Views/         Razor views and partials    Helpers/   tag helper, view component, formatting
  wwwroot/       CSS, JS and fonts
docs/Report.pdf  the report (data models, features, screenshots, explanations, work distribution)
```

## Business rules

Loans last 14 days, can be renewed twice for 7 days (not when overdue or when another member is waiting), at most 3 active
loans per member, fine of Rp 1,000 per late day. When no copy is free, members join a queue; a returned copy is held
(READY) for the first member in the queue.
