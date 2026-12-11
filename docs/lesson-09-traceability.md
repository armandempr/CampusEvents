# CEMS Lesson 9 — Working Traceability Evidence

Date: 2026-12-11
Branch / commit: lesson-09 (commit reference to be added after the commit)
Application / test target: net10.0
Database environment: SQL Server Express LocalDB, Development database `CampusEventsDb`; tests use per-test GUID-named databases
Automated results: 100 discovered, 100 passed, 0 failed, 0 skipped (90 inherited + 10 new in `HardeningHttpTests`). About 6.5 minutes.
Manual observations: published Release build run with `ASPNETCORE_ENVIRONMENT=Production` against LocalDB; LocalDB backup restored to a separate database; NuGet audit; browser checks not executed.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `NFR-SEC-005`, `AC-009` | `HomeController.Error` sets 500, `Error.cshtml` generic page with reference id | Test via a test-only fault and `/Home/Error`: 500, generic text, no exception, password or stack text. Production run of the published build: `/Home/Error` 500 generic page, `/Events` 200, unknown Event 404 | `VERIFIED FOR LESSON SLICE` | |
| `OPS-ACCOUNT` | `AddRateLimiter` policy `account-post`, `UseRateLimiter` after routing, attribute on Login and Register POST | 3 allowed, 4th 429 with `Retry-After` and message, refused Register created no user, Register budget separate, recovery after window | `VERIFIED` | Lab budget 5 per minute, test overrides by configuration |
| `OPS-HTTP-LOG` | `AddHttpLogging` with four fields, `UseHttpLogging` before the exception handler | Captured GET 200, POST 429, fault 500 entries, no password, query value, token or cookie text | `VERIFIED` locally | Host sink and retention pending |
| `NFR-REL-001–003`, `AC-005` | `EventWriteLock` used by Register, Organizer Publish and Cancel, Administrator Cancel, participant Cancel, Edit and Delete | Five tests hold the Event row lock, wait until SQL Server shows a blocked request, change the Event, commit, and check the waiting writer refused and left state unchanged | `VERIFIED FOR LESSON SLICE` | Selected schedules only |
| `OPS-DATA` | Structured security events `OrganizerGrant`, `OrganizerRemove`, `AdminEventCancel` | Log lines hold actor id, target id, outcome and trace id, and no emails or password. Foreign roster request returned 404 with no participant email | `VERIFIED` locally | |
| `OPS-SUPPLY` | NuGet audit, publish, SHA-256 | No vulnerable packages in either project. Digest in `docs/Project1-Traceability.md` | `VERIFIED` | |
| `OPS-RECOVERY` | Backup and restore rehearsal on LocalDB | Restored copy matched the source (Events 5, Registrations 0, Categories 3, Users 3, UserRoles 2, 4 migrations) and was dropped | `VERIFIED` locally | RPO and RTO undecided |
| `AC-010` | Cumulative suite | 100 of 100 | `VERIFIED FOR LESSON SLICE` | |
| `AC-012`, `AC-013` | CI workflow, README, SOP, runbook, playbook | CI run 48900739375 on `4bb3304`: success, 100 of 100 tests, Release ZIP SHA-256 `96F523D09BDADF99E867A294FCEBB98D160B6806876E18BD56228D3C09272D13`. Failure gate demonstration not run | `PARTIAL` | Deployment in Lesson 10 |

Cleanup: the restore copy and the backup file were removed; the Development database is unchanged (5 Events, 0 Registrations).
