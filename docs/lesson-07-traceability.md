# CEMS Lesson 7 — Working Traceability Evidence

Date: 2026-12-11
Branch / commit: lesson-07 (commit reference to be added after the commit)
Application / test target: net10.0
Database environment: SQL Server Express LocalDB `(localdb)\MSSQLLocalDB`, Development database `CampusEventsDb`; tests use per-test GUID-named LocalDB databases
Automated results: 69 discovered, 69 passed, 0 failed, 0 skipped (56 inherited + 13 new: 3 `RegistrationServiceTests`, 1 Details availability model, 9 registration/capacity HTTP cases including the two competing-request tests). No test databases left behind.
Manual observations: HTTP requests with curl and cookie jars on 2026-12-11 with two Participant accounts and the seeded Organizer; a two-session SQL Server lock experiment; browser checks (keyboard, narrow viewport, Network panel) not yet executed.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-003`, `FR-REG-001–005`, `BR-REG-001–004` | `Registration` entity and migration `AddParticipantRegistrations`, `RegistrationService.TryRegisterAsync`, `RegistrationsController.Register`, Details Register form | Automated: Draft unavailable, duplicate refused with one row, valid Register persists and confirms, anonymous and tokenless POST refused, last-seat race gives one Success and one Full. HTTP: Register confirmed with count 1 and remaining 59; duplicate refused; Draft (3), Cancelled (4) and started (5) events gave "Registration is unavailable", unknown id 404; capacity-1 event accepted one participant and told the second "No places are currently available." | `VERIFIED FOR LESSON SLICE` | Browser check pending |
| `UC-004`, `FR-REG-006–008`, `BR-REG-005–006` | `RegistrationsController.Mine`, `Cancel`, `Mine.cshtml` | Automated: forged foreign registration id returns 404 and leaves the row, own cancel removes it. HTTP: Mine showed only the owner's rows; cancelling a started event's registration refused; cancelling a registration on a Cancelled event with a future start allowed; cancelling released the seat and another user then registered. | `VERIFIED FOR LESSON SLICE` | |
| `FR-SRH-004` | `EventDetailsViewModel`, `Details.cshtml` | Automated Details model test; HTTP: Current registrations and Remaining capacity derived from rows | `VERIFIED FOR LESSON SLICE` | Counts are derived, not stored |
| `FR-SRH-008` | `Details` accepts Published and Cancelled | Inherited tests still pass; Register unavailable on a cancelled event | `VERIFIED FOR LESSON SLICE` | |
| `FR-EVT-011`, `BR-EVT-008` | `DeleteConfirmed` with registration check inside a transaction | Automated `DraftDelete_WithRegistration_IsRefused`; HTTP: draft with a registration refused with the message, rows kept | `VERIFIED FOR LESSON SLICE` | Draft deletion without registrations still works (Lesson 6 tests) |
| `FR-EVT-004`, `FR-EVT-006`, `BR-EVT-009` | Edit POST capacity floor in a transaction | Automated: capacity below count rejected with row unchanged, ordered Register/Edit cases. HTTP: capacity 1 with 2 registrations returned "Capacity cannot be lower than the current registration count (2)." | `VERIFIED FOR LESSON SLICE` | |
| `NFR-REL-001–003`, `AC-005` | Event-row `UPDLOCK, HOLDLOCK` transaction, unique `(UserId, EventId)` index | Automated: two independent contexts for one seat (1 Success, 1 Full, count 1); Register and capacity Edit started together leave count ≤ capacity. Manual: while a SQL session held the Event lock, a Register POST stayed pending for 6+ seconds, then completed with 302 to Details and exactly one row once the lock was released. | `VERIFIED FOR LESSON SLICE` | One SQL Server LocalDB instance; not a production-scale load test |
| `BR-AUT-001`, `BR-AUT-004`, `NFR-SEC-001`, `NFR-SEC-003` | `[Authorize]`, user derived from the signed-in principal, antiforgery on POSTs | Anonymous POST redirected to Login; tokenless POST 400; foreign id 404 | `VERIFIED FOR LESSON SLICE` | |
| `AC-004`, `AC-009`, `AC-010` | Registration and capacity tests | 69 of 69 passing | `PARTIAL` | Participant, Organizer and Administrator coverage completes with Lessons 8–9 |

Cleanup: all test registrations, the temporary capacity-1 event, and the second test account were deleted; the Development database is back to its 5 seed Events and 0 Registrations.
