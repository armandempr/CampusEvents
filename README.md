# Campus Events Management System (CEMS)

Course Project #1. CEMS is a server-rendered ASP.NET Core MVC/Razor application with Identity, EF Core, SQL Server, project-owned CSS and an xUnit test project.

**Deployment URL:** https://cems-armando.runasp.net (MonsterASP.NET free plan, used instead of Azure with the professor's approval)

## Repository layout

- `CampusEvents.slnx`: solution file
- `src/CampusEvents/`: MVC application
- `tests/CampusEvents.Tests/`: relational and authenticated HTTP tests
- `RTM.MD`: requirements traceability matrix
- `docs/Project1-Traceability.md`: requirements and acceptance record, with per lesson evidence in `docs/lesson-0N-traceability.md`
- `docs/Production-Readiness.md`: operational control register, privilege matrix, data inventory
- `docs/Operations-SOP.md`: deployment procedure
- `docs/Recovery-and-Incident-Response.md`: outage runbook and incident playbook
- `.github/workflows/cems-ci.yml`: GitHub Actions CI (build, tests on SQL Server LocalDB, Release ZIP and SHA-256)
- `.github/workflows/cems-deploy-monsterasp.yml`: CD, runs CI, checks the ZIP digest, deploys with Web Deploy and checks the live site

## Prerequisites

- .NET SDK 10.0.405, target framework `net10.0`
- SQL Server Express LocalDB (`(localdb)\MSSQLLocalDB`) for Development and for the tests
- `dotnet-ef` 10.0.13 as a local tool (`dotnet tool restore`, manifest `dotnet-tools.json`)

## Development configuration

From the solution root, store the connection string and the Development seed accounts in user secrets (they are never committed):

```cmd
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<your LocalDB connection string>" --project src/CampusEvents
dotnet user-secrets set "SeedAccounts:Organizer:Email" "<email>" --project src/CampusEvents
dotnet user-secrets set "SeedAccounts:Organizer:Password" "<password>" --project src/CampusEvents
dotnet user-secrets set "SeedAccounts:Administrator:Email" "<email>" --project src/CampusEvents
dotnet user-secrets set "SeedAccounts:Administrator:Password" "<password>" --project src/CampusEvents
```

The seed accounts and sample Events are only created when the environment is Development.

## Database and application

```cmd
dotnet tool restore
dotnet ef migrations list -p src/CampusEvents -s src/CampusEvents
dotnet ef database update -p src/CampusEvents -s src/CampusEvents -- --environment Development
dotnet run --project src/CampusEvents
```

For HTTPS run `dotnet dev-certs https --trust` once, then `dotnet run --project src/CampusEvents --launch-profile https`.

## Automated tests

```cmd
dotnet test
```

The tests create a GUID-named database on LocalDB for each test and drop it afterwards. To use another approved test server set `CEMS_TEST_SQLSERVER` to a connection string for its `master` database. Never point it at a real application database.

## Roles, error handling and quality checks

Any signed in user is a Participant. Organizer and Administrator are separate roles, and Administrators grant Organizer in the Administration area. Protected actions check the role and the owner on the server and every POST validates an anti-forgery token. Unexpected faults show a generic error page with HTTP 500 and a reference id. Login and Register POSTs are rate limited (HTTP 429 when exceeded). Request logging records only method, path, status and duration. Browser, accessibility, security and performance checks are recorded in the traceability files.

## Release and deployment

Publish with `dotnet publish src/CampusEvents/CampusEvents.csproj -c Release -o artifacts/CampusEvents-Release`. The CI workflow builds, tests and produces `cems-release.zip` with its SHA-256. Merging to `main` runs the deploy workflow, which publishes that ZIP to MonsterASP.NET. Migrations are applied separately from a developer machine, never by the pipeline. See `docs/Operations-SOP.md`.

## Lesson history

Each lesson is one commit on its own branch (`lesson-01` to `lesson-10`):

| Lesson | Commit message |
| --- | --- |
| 01 | Lesson 01: Implemented and Verified |
| 02 | Lesson 02: Implemented and Verified |
| 03 | Lesson 03: Implemented and Verified |
| 04 | Lesson 04: Implemented and Verified |
| 05 | Lesson 05: Implemented and Verified |
| 06 | Lesson 06: Implemented and Verified |
| 07 | Lesson 07: Implemented and Verified |
| 08 | Lesson 08: Implemented and Verified |
| 09 | Lesson 09: Implemented and Verified |
| 10 | Lesson 10: MonsterASP.NET deployment workflow and docs |
