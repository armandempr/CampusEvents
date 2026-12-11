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
