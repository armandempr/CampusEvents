# CEMS Lesson 6 — Working Traceability Evidence

Date: 2026-12-11
Branch / commit: lesson-06 (commit reference to be added after the commit)
Application / test target: net10.0
Database environment: SQL Server Express LocalDB `(localdb)\MSSQLLocalDB`, Development database `CampusEventsDb`; tests use per-test GUID-named LocalDB databases
Automated results: 56 discovered, 56 passed, 0 failed, 0 skipped (inherited suite plus the lifecycle cases: Publish 1+4, Cancel 4, Delete 1+3, Published Edit 1, Cancelled Edit 1, role/antiforgery 4, foreign owner 2, updated inherited Edit 2). No test databases left behind.
Manual observations: HTTP requests with curl and cookie jars on 2026-12-11 against the seeded Organizer and three labeled test events (`LC ...`); browser checks (keyboard, narrow viewport, Network panel) not yet executed.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-005`, `FR-EVT-007`, `BR-EVT-002` | `EventsController.Publish`, Manage POST form, injected clock | Automated: valid Publish, already Published, Cancelled, exact-start and past-start refusals (rows unchanged). HTTP: future Draft became Published with success message and appeared in public search; second Publish refused; past Draft had no Publish button and a direct POST was refused. | `VERIFIED FOR LESSON SLICE` | Browser check pending |
| `FR-EVT-008`, `BR-EVT-005`, `FR-SRH-001–002`, `FR-SRH-009` | Inherited Index query | Automated: search + Category + page size 25 before and after Publish and Cancel. HTTP: published event found by search, gone after Cancel. | `VERIFIED FOR LESSON SLICE` | 10/25/50 behavior unchanged |
| `FR-EVT-009`, `BR-EVT-006` | `EventsController.Cancel`, Manage POST form | Automated: Draft, Cancelled, exact-start and past-start refusals. HTTP: future Published cancelled with message; repeat Cancel refused; started seed Event 5 refused and unchanged. | `VERIFIED FOR LESSON SLICE` | |
| `FR-EVT-010`, `FR-SRH-008`, `BR-EVT-007` | Cancelled state; Details accepts Published and Cancelled | Automated Publish→Cancel→Details test. HTTP: cancelled Details 200 with "This Event has been cancelled"; absent from `/Events`; Draft Details 404; republish refused. | `VERIFIED FOR LESSON SLICE` | Cancelled is terminal |
| `FR-EVT-011`, `BR-EVT-008` | Delete confirmation GET; guarded `DeleteConfirmed` POST | Automated: GET does not write, POST deletes the Draft, Published, Cancelled and foreign refused. HTTP: confirmation page showed warning and Keep Event; GET `DeleteConfirmed` returned 404; Draft deleted by POST; Published refused. | `PARTIAL` | The zero-current-registrations condition needs Registrations (Lesson 7) |
| `FR-EVT-004`, `FR-EVT-006`, `BR-EVT-009–010` | Draft/Published Edit GET/POST; Cancelled rejection | Automated: Published edit saves approved fields only, invalid Category rejected, Cancelled GET/POST redirect and unchanged. HTTP: Published edit saved; forged `Status=Cancelled` ignored. | `PARTIAL` | Capacity floor against current registrations needs Lesson 7 |
| `FR-EVT-005`, `FR-ACC-006`, `BR-AUT-001–002`, `BR-AUT-004` | Owned Manage and per-action role/ownership checks | Automated: anonymous goes to Login, Participant to AccessDenied, missing token 400, foreign owner 404 on Publish and Cancel. | `PARTIAL` | Organizer endpoints done; Participant and Administrator endpoints remain |
| `NFR-SEC-001`, `NFR-SEC-003` | Role and owner guards; POST antiforgery | Missing-token, anonymous, non-Organizer and foreign-id tests | `VERIFIED FOR LESSON SLICE` | |
| `NFR-USA-003–004`, `NFR-ACC-001–003` | Confirmation View; status/error messages; semantic controls and CSS | Feedback messages observed over HTTP; keyboard, focus and viewport checks: Not executed | `IMPLEMENTED—UNVERIFIED` | |
| `NFR-REL-001–002`, `AC-003`, `AC-005`, `AC-009–010` | Guarded mutations, cumulative suite | 56 of 56 passed; every refusal left the row unchanged | `PARTIAL` | Registration and capacity coverage arrives in Lesson 7 |

Cleanup: the labeled test events (ids 61, 62, 63) were removed by exact id and title; the Development database is back to its 5 seed Events.
