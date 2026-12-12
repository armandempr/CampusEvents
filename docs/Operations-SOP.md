# CEMS deployment SOP

Standard procedure for a planned change. Host names and people are not decided yet, so they are written as roles. The real values are added in Lesson 10.

| Stage | Operator action | Required handoff information |
| --- | --- | --- |
| Approve | Confirm change owner, reviewer, target and window | Approval, release commit, artifact SHA-256 |
| Preflight | Confirm the SQL target is the intended database, check `__EFMigrationsHistory`, confirm protected configuration, service identity and a recovery point | Configuration and privilege references, backup decision, recovery owner |
| Change | Apply the reviewed migration with the deployment identity, then promote the approved Release ZIP | Ordered steps, command and environment, change record |
| Verify | Check startup, the public catalog, a Participant registration, Organizer and Administrator pages, role permissions, and that data persisted | Smoke test results, schema version, request trace ids |
| Respond | If promotion fails choose rollback, redeploy, restore or escalation | Trigger, responsible operator, preserved evidence, who was told |

## Release artifact

- Built by the CI workflow `.github/workflows/cems-ci.yml`: restore, Release build, tests against real SQL Server LocalDB, publish, `cems-release.zip` and its SHA-256 in the run summary.
- Local copy for this lesson: `dotnet publish src/CampusEvents/CampusEvents.csproj -c Release -o artifacts/CampusEvents-Release`, then `tar` and `certutil -hashfile ... SHA256`. The `artifacts/` folder is ignored by git.
- CI evidence: run https://github.com/armandempr/CampusEvents/actions/runs/48900739375, source commit `4bb330431bb91a47de68b61c47a7e1ce5445d454`, 100 of 100 tests passed, Release ZIP SHA-256 `96F523D09BDADF99E867A294FCEBB98D160B6806876E18BD56228D3C09272D13`.
- The earlier local tar digest is recorded in `docs/Project1-Traceability.md`. The approved package for promotion is the CI ZIP.

## Rules

- Never run a migration against production with the runtime login. Never use `EnsureCreated` or drop and recreate a production database.
- A code rollback restores the application, not rows lost by a destructive migration. If a migration fails, stop and decide restore or fix forward with the DBA.
- Go or no go: do not promote if tests failed in CI, the digest does not match the approved one, secrets are not provisioned, or no recovery point exists.

## Lesson 10 deployment (MonsterASP.NET free plan, hybrid path)

The professor approved an alternative to Azure because of account problems. The app is hosted on MonsterASP.NET (free plan: one website, one MSSQL database, EU data centre). Resources were created by hand in its Control Panel. GitHub Actions deploys the tested ZIP with Web Deploy. Azure was not used, so the Azure OIDC, Bicep and AI agent paths were not executed.

Workflows: `.github/workflows/cems-ci.yml` (quality gate, reusable) and `.github/workflows/cems-deploy-monsterasp.yml` (runs CI, checks the ZIP digest, writes the runtime connection setting, deploys with `rasmusbuchholdt/simply-web-deploy@2.1.0`, checks `/Events`). Pull request CI has no deploy credentials.

### Authorities

| Key | Who holds it | Used for |
| --- | --- | --- |
| MonsterASP Control Panel account | Student | Create the site and database, enable Web Deploy and Remote access |
| Web Deploy login (GitHub secrets `WEBSITE_NAME`, `SERVER_COMPUTER_NAME`, `SERVER_USERNAME`, `SERVER_PASSWORD`) | GitHub Actions on `main` | Upload the site files |
| Database login (the only one the free plan gives, it owns the database) | Student, from the Control Panel | Migrations from the student's PC through Remote access, role bootstrap SQL, and the running app |

Known limit: the free plan has a single database login, so there is no separate runtime user with only read and write rights. The runtime and migration authority are the same login. This is recorded as a deviation in `docs/Production-Readiness.md`.

### Connection strings

- Remote access string (host with `.public.` in the name): only for the student's PC, set in a terminal for the migration and then removed. It is never stored in GitHub.
- Local access string (internal host, no `.public.`): stored as the GitHub secret `DB_CONNECTION_STRING`. The deploy workflow writes it into `appsettings.Production.json` in the deployed files, because the free panel has no environment variable setting. It is never printed. The environment is Production by default on IIS.
- The panel's own strings use `Encrypt=False` on the internal link and `TrustServerCertificate=True` on the public link. These come from the host and are recorded as accepted limits.

### Schema step (done 2026-12-12)

From the solution root with the Remote access string in `ConnectionStrings__DefaultConnection`: `dotnet ef database update --project src/CampusEvents --startup-project src/CampusEvents -- --environment Production`, then `dotnet ef migrations list ...`. Result: the four migrations (`InitialCemsCatalog`, `AddIdentityAuthentication`, `AddParticipantRegistrations`, `EnforceCategoryNameUniqueness`) are in `__EFMigrationsHistory` and none are pending. The variable was removed afterwards. The reviewed idempotent script (`artifacts/cems-idempotent.sql`, 11 tables, no data dropping) was the review copy only.

### Production Administrator bootstrap (proposed, needs instructor approval)

The Development seeder is not used in Production, so the roles do not exist in the new database and nobody is an Administrator. The lesson gives no code for this, so this is the smallest procedure that adds no endpoint and no secret to the app:

1. Register a normal account on the live site (this is the future Administrator).
2. Run this in the database's SQL tool (WebMSSQL in the panel, or SSMS through Remote access). Replace the email only.

```sql
IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'ADMINISTRATOR')
  INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
  VALUES (CONVERT(nvarchar(450), NEWID()), 'Administrator', 'ADMINISTRATOR', CONVERT(nvarchar(450), NEWID()));
IF NOT EXISTS (SELECT 1 FROM AspNetRoles WHERE NormalizedName = 'ORGANIZER')
  INSERT INTO AspNetRoles (Id, Name, NormalizedName, ConcurrencyStamp)
  VALUES (CONVERT(nvarchar(450), NEWID()), 'Organizer', 'ORGANIZER', CONVERT(nvarchar(450), NEWID()));

INSERT INTO AspNetUserRoles (UserId, RoleId)
SELECT u.Id, r.Id FROM AspNetUsers u CROSS JOIN AspNetRoles r
WHERE u.NormalizedEmail = UPPER('<admin-email>') AND r.NormalizedName = 'ADMINISTRATOR';
```

3. Sign out and in again. The Administrator then grants Organizer to other accounts in the Administration pages. Development seed credentials are never deployed.

### Verification record

Deployed 2026-12-12 to https://cems-armando.runasp.net, commit `b1afe1370fa25e9dc5c7517b8a8598430dd640e4`, run https://github.com/armandempr/CampusEvents/actions/runs/48997543988 (100 of 100 tests, ZIP SHA-256 `C355D16948F8B6481FED3ED6E9745F2F807DF70746239B327D7CE77FCEC9B3C9`, live check passed). A registration survived the redeploy. See `docs/lesson-10-traceability.md`.
