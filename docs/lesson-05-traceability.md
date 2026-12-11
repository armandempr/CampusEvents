# CEMS Lesson 5 — Working Traceability Evidence

Date: 2026-12-11
Branch / commit: lesson-05 (commit reference to be added after the commit)
Application / test target: net10.0
Database environment: SQL Server Express LocalDB `(localdb)\MSSQLLocalDB`, Development database `CampusEventsDb`; tests use per-test GUID-named LocalDB databases
Automated results: 36 discovered, 36 passed, 0 failed, 0 skipped (25 inherited + 11 new Organizer cases: R1 1, R2 1, R3 5, R4 3, R5 1). No test databases left behind.
Manual observations: HTTP requests with curl and cookie jars on 2026-12-11 against the seeded Organizer, a registered Participant and a temporary foreign-owned Draft; browser checks (keyboard, narrow viewport, Network panel) not yet executed.

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| `UC-005`, `FR-EVT-001–003` | `EventsController.Create`, `EventInputModel`, `Create.cshtml` | Automated R2 passed. HTTP: valid Create redirected to `/Events/Manage`; database row 59 had `Status = Draft`, `OrganizerId = seed-organizer-001`, server `CreatedAt`, even though the request forged `OrganizerId` and `Status=Published`. Refresh showed the Event once. | `PARTIAL` | Draft creation and server-assigned ownership implemented; publish, cancel and delete remain for Lesson 6 |
| `FR-EVT-005`, `BR-AUT-002` | `Manage`, `Manage.cshtml` | Automated R1 passed. HTTP: anonymous redirected to Login, Participant redirected to AccessDenied, Organizer saw its 5 Events (Draft, Published, Cancelled) and not the foreign Draft; only the Draft row had an Edit link. | `IMPLEMENTED—UNVERIFIED` | Owner-scoped query and role restriction; browser check pending |
| `FR-EVT-004`, `BR-EVT-001`, `BR-EVT-003–004` | `EventInputModel`, Category lookup, Create/Edit POST | Automated R3 (5 cases) passed. HTTP: blank title, end before start, end equal to start, capacity 0 and Category 9999 each redisplayed the form with the specific message, kept the other values and added no row. | `PARTIAL` | Field, time, capacity and Category validation implemented for Draft Create/Edit. MVC skips the cross-field chronology rule when a field rule already failed. |
| `FR-EVT-006`, `BR-AUT-004` | Edit GET/POST with ownership and Draft predicates | Automated R4 (3 cases) and R5 passed. HTTP: owned Draft edit saved only approved fields; an invalid edit kept values in the form but not in the database; GET and POST of a foreign Draft (60), a Published (1) and a Cancelled (4) Event all returned 404 and left rows unchanged. | `PARTIAL` | Owned-Draft Edit implemented; the wider FR-EVT-006 lifecycle scope remains tracked |
| `NFR-SEC-003`, `NFR-REL-001–002` | Antiforgery, guarded assignments and save | Create POST without a token returned 400; rejected requests left stored rows unchanged. | `IMPLEMENTED—UNVERIFIED` | Cross-feature security and reliability remain continuing obligations |
| `NFR-USA-002`, `NFR-ACC-001–003`, `NFR-COM-002` | Organizer Razor views and stylesheet | Keyboard focus, responsive layouts, labels, error feedback: Not executed in a browser | `IMPLEMENTED—UNVERIFIED` | Retained input confirmed over HTTP |
| `FR-SRH-009`, `FR-ACC-001–007`, `AC-010` | Inherited catalog, Identity and cumulative test suite | 36 of 36 tests passed; `/Events` showed `Showing 1–2 of 2 events.`, the new Draft was not public, `pageSize=11` gave 400, Details 1 gave 200, Details of the Draft gave 404, Login still worked | `PARTIAL` | Retained catalog and account contracts |

Cleanup: the two temporary Events used for manual checks (ids 59 and 60) were deleted by exact id and title; the Development database is back to its 5 seed Events.
