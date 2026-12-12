# Project 1 — CEMS traceability and acceptance evidence

## Requirement status legend

- PLANNED: requirement-related implementation is scheduled.
- DEFERRED: requirement-related work has an explicit approved deferral.
- PARTIAL: only part of the required scope is complete or supported by observed results.
- IMPLEMENTED—UNVERIFIED: implementation exists; the relevant observed check is outstanding.
- VERIFIED FOR LESSON SLICE: a bounded behavior has been observed successfully.
- FAILED: an executed check did not meet its expected result.

The full per requirement matrix is `RTM.MD` in the repository root (kept up to date every lesson). Per lesson evidence with dates is in `docs/traceability.md` (Lessons 1–2) and `docs/lesson-03-traceability.md` to `docs/lesson-09-traceability.md`. Operational controls are separate, in `docs/Production-Readiness.md`.

## Requirement and acceptance records (state after Lesson 09, 2026-12-11)

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| AC-001, FR-SRH-001–009 | `EventsController.Index/Details`, 10/25/50 paging | Catalog tests, 54-event HTTP check (Lesson 3), query composed in the database before `Skip/Take` | PARTIAL | Browser and deployed checks pending |
| AC-002, FR-ACC-* | Identity, `AccountController` | Identity HTTP tests, 429 limit tests | VERIFIED FOR LESSON SLICE | Lockout stays off, see `OPS-ACCOUNT-LOCKOUT` |
| AC-003, UC-005 | Organizer actions, now all locking the Event row | Lifecycle tests plus five lock-wait schedules | PARTIAL | Browser pending |
| AC-004, UC-003/004 | Registration service and controller, cancel now locks the Event | Service, HTTP, race and lock-wait tests | VERIFIED FOR LESSON SLICE | |
| AC-005 | Unique indexes, transactions, `EventWriteLock` | Race tests, lock-wait tests | VERIFIED FOR LESSON SLICE | Selected schedules only |
| AC-006, AC-007 | Organizer roster, Administrator pages | Lesson 8 tests, still passing | VERIFIED FOR LESSON SLICE | Browser pending |
| AC-009, NFR-SEC-005 | `HomeController.Error` (HTTP 500), `Error.cshtml`, `UseExceptionHandler` | Test: fault and `/Home/Error` give 500 with a generic page and no exception text. Published build run in Production: `/Home/Error` gave 500 with the generic page; `/Events` 200; unknown Event 404 | VERIFIED FOR LESSON SLICE | The lesson's temporary source fault was replaced by a test-only fault endpoint, so no source was edited and reverted |
| AC-010 | `tests/CampusEvents.Tests/` | 2026-12-11, `dotnet test`: 100 discovered, 100 passed, 0 failed, 0 skipped, about 6.5 minutes, LocalDB | VERIFIED FOR LESSON SLICE | Includes eligibility, capacity and authorization-sensitive cases |
| NFR-SEC-001, BR-AUT-* | Role and owner checks | Lesson 8 matrix, still passing | VERIFIED FOR LESSON SLICE | |
| NFR-SEC-003 | Anti-forgery on every POST | Missing token tests (Lessons 4, 6, 8) | VERIFIED FOR LESSON SLICE | No new POST without a token |
| NFR-SEC-004 | User secrets, no credentials in tracked files | Scan of changed files and docs for passwords and connection strings, none found | VERIFIED FOR LESSON SLICE | Host secrets pending |
| NFR-PER-001 | — | Not measured (no 500 Event and 2,000 Registration dataset or timing run) | PARTIAL | NOT EXECUTED |
| NFR-PER-002 | Database-side filter, count, order, `Skip/Take` | Source review of public and Administrator queries (both materialize only the page) | IMPLEMENTED—UNVERIFIED | No SQL capture taken this lesson |
| NFR-USA/ACC/COM | Razor, `site.css` | Browser, keyboard, two browsers and viewport checks | PARTIAL | NOT EXECUTED, to be done by the student |
| AC-011 | All quality checks | Browser quality checks outstanding | PARTIAL | |
| AC-012 | `cems-ci.yml`, Release package | Local publish, and a green GitHub Actions run (100 of 100 tests, Release ZIP with SHA-256), see the CI run record below | PARTIAL | Deployment is Lesson 10 |
| AC-013 | `README.md` | Rewritten with real paths, SDK and commands. Commands not re-run from a clean clone | IMPLEMENTED—UNVERIFIED | |

## Evidence context (Lesson 09)

Date: 2026-12-11 | Environment / dataset: Windows 11, .NET SDK 10.0.405, SQL Server LocalDB, disposable GUID databases for tests | Commands: `dotnet build` (0 warnings), `dotnet test` (100 of 100), `dotnet package list --vulnerable --include-transitive` for both projects, `dotnet publish -c Release`, `tar` plus `certutil -hashfile ... SHA256` | Commit: Lesson 09 working tree on top of `c9b17d8` (Lesson 08), commit id added after the commit.

### Dependency and release inputs

- SDK 10.0.405, `net10.0`, feed `https://api.nuget.org/v3/index.json`.
- Vulnerability audit of `CampusEvents` and `CampusEvents.Tests` with transitive packages: no vulnerable packages found. Nothing to patch or except.
- Release publish: `artifacts/CampusEvents-Release` (ignored by git). Archive `CampusEvents-Release.tar` SHA-256 `a514ca1591237f93dc5700b546e0c7d0f14c9394c570c7df68806029d9b2f616`, built from the working tree after Lesson 8 commit `c9b17d8` plus the Lesson 9 changes. This is a local tar for the handoff record. The CI workflow produces its own ZIP and digest on GitHub.
- No secrets, database dumps or exports were found in the changed files. `artifacts/`, `publish/` and `test-results/` are ignored.

### New tests

`tests/CampusEvents.Tests/HardeningHttpTests.cs`, 10 cases: policy attribute placement (1), 429 allow, refuse, create nothing, recover (1), generic 500 page (1), HTTP log metadata only for 200, 429 and 500 (1), security events with ids only and foreign roster leaks nothing (1), five lock-wait schedules (5: Publish, Organizer Cancel, Administrator Cancel, Registration Cancel, Register).

### GitHub Actions CI run (observed 2026-12-11)

- Workflow: CEMS CI, pull request #2 (`lesson-09` into `main`), run URL https://github.com/armandempr/CampusEvents/actions/runs/48900739375, result success, about 10 minutes.
- Source commit tested: `4bb330431bb91a47de68b61c47a7e1ce5445d454` (Lesson 09 commit). GitHub built the pull request merge commit `18275bc03b426c19e062160649296b771383c3ee`.
- Tests on the runner (real SQL Server LocalDB): Passed 100, Failed 0, Skipped 0, Total 100.
- Release ZIP SHA-256 from the run: `96F523D09BDADF99E867A294FCEBB98D160B6806876E18BD56228D3C09272D13`. Artifacts uploaded: `cems-release-18275bc03b426c19e062160649296b771383c3ee` and `cems-test-results-48900739375`.
### CI failure gate demonstration (observed 2026-12-12)

- Throwaway branch `ci-gate-demo`, pull request "Temporary CI failure test", run https://github.com/armandempr/CampusEvents/actions/runs/48902844829, result failure. One assertion in `RateLimitPolicy_IsOnAccountPostsOnly` was flipped to `Assert.False`.
- Runner result: Failed 1, Passed 99, Total 100. The test step failed, test results still uploaded, and Publish, Package and Upload Release steps were skipped. No release artifact was produced.
- The pull request was closed without merging and the branch deleted.

### Not done or not possible here

- Reverse order lock tests (command first, then Edit) and Edit blocked behind each command were not written. The Register/Edit pair keeps its Lesson 7 ordered tests.
- Application time zone and daylight saving policy: BLOCKED—POLICY UNDECIDED.
- Browser, keyboard, two browser, viewport and timing checks: NOT EXECUTED.
- Host controls (SQL principals, secrets, key ring, proxy, TLS, log sink, retention, RPO and RTO): pending Lesson 10.

## Lesson 10 deployment record (2026-12-12)

Live URL https://cems-armando.runasp.net (MonsterASP.NET, approved alternative to Azure). Run https://github.com/armandempr/CampusEvents/actions/runs/48997543988, commit `b1afe1370fa25e9dc5c7517b8a8598430dd640e4`, 100 of 100 tests, ZIP SHA-256 `C355D16948F8B6481FED3ED6E9745F2F807DF70746239B327D7CE77FCEC9B3C9`. Observed scenarios and limitations are in `docs/lesson-10-traceability.md`. `AC-008` persistence observed after a redeploy. `AC-012` stays PARTIAL until all actor workflows are demonstrated on the live site. Browser checks: keyboard, narrow window and second browser reported working on Edge 159.0.4402.55 and Chrome 158.0.8127.108, so the earlier "NOT EXECUTED" browser notes are superseded. Timing (`NFR-PER-001`) is still not measured.
