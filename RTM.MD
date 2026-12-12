# CEMS Requirements Traceability Matrix (RTM)

Consolidated record of how each SRS requirement is implemented and verified. Planned work, implemented behavior, automated test results and manual observations are kept separate. Rows are updated lesson by lesson; detailed evidence lives in `docs/`.

**Status values:** `PLANNED`, `IMPLEMENTED—UNVERIFIED`, `VERIFIED FOR LESSON SLICE`, `PARTIAL`, `DEFERRED`, `FAILED`, `NOT EXECUTED`.

**Evidence so far (through Lesson 09), 2026-12-11:** Windows 11, .NET SDK 10.0.405, SQL Server LocalDB. `dotnet build` 0 warnings; `dotnet test` 100 of 100 passed. Browser checks (keyboard, narrow viewport, Network panel) have not been executed, so rows that depend on them stay below `VERIFIED`.

Detailed evidence: `docs/traceability.md` (Lessons 01–02), `docs/lesson-03-traceability.md`, `docs/lesson-04-traceability.md`, `docs/lesson-05-traceability.md`, `docs/lesson-06-traceability.md`, `docs/lesson-07-traceability.md`, `docs/lesson-08-traceability.md`, `docs/lesson-09-traceability.md`, `docs/Project1-Traceability.md`, `docs/Production-Readiness.md`.

## Use cases

| Requirement | Implementation / Artifact | Verification / Evidence | Status | Lesson | Notes |
| --- | --- | --- | --- | --- | --- |
| UC-001 Browse, search, view events | `EventsController.Index/Details`, `Views/Events/*` | Catalog, search, filter, paging and Details tests; HTTP checks | PARTIAL | 2–3 | Registration availability and Cancelled-event Details still open |
| UC-002 Account and authenticate | `AccountController`, Identity, `Views/Account/*` | 8 HTTP tests; curl scenarios | VERIFIED FOR LESSON SLICE | 4 | Browser UI check pending |
| UC-003 Register for an event | `RegistrationService`, `RegistrationsController.Register`, Details form | Service, HTTP and race tests; curl; SQL lock experiment | VERIFIED FOR LESSON SLICE | 7 | Browser check pending |
| UC-004 Review and cancel own registrations | `RegistrationsController.Mine/Cancel`, `Mine.cshtml` | Scope, forged-id and cancellation tests; curl | VERIFIED FOR LESSON SLICE | 7 | Browser check pending |
| UC-005 Create and manage owned event | `EventsController.Manage/Create/Edit/Publish/Cancel/Delete`, `Views/Events/*` | Organizer HTTP/persistence tests; curl scenarios | PARTIAL | 5–6 | Full lifecycle done; draft delete and capacity floor still need the registration count (Lesson 7) |
| UC-006 Review registrations for owned event | `EventsController.Registrations`, `Registrations.cshtml` | Owner, foreign, Participant and dual-role tests; HTTP | VERIFIED FOR LESSON SLICE | 8 | Browser check pending |
| UC-007 Manage categories and organizer access | `AdminUsersController`, `AdminCategoriesController` | Role, category and delete tests; HTTP | VERIFIED FOR LESSON SLICE | 8 | Browser check pending |
| UC-008 Administrative event oversight | `AdminController.Events/CancelEvent` | Paging, boundary and cancellation tests; HTTP | VERIFIED FOR LESSON SLICE | 8 | CR-005 |

## Functional requirements

| Requirement | Implementation / Artifact | Verification / Evidence | Status | Lesson | Notes |
| --- | --- | --- | --- | --- | --- |
| FR-ACC-001–002 Register, unique identity | `AccountController.Register`, `RequireUniqueEmail` | Duplicate-registration test; curl duplicate returned "is already taken." | VERIFIED FOR LESSON SLICE | 4 | |
| FR-ACC-003–004 Login, generic failure | `AccountController.Login`, `SignInManager` | Same-error test; curl unknown email vs wrong password | VERIFIED FOR LESSON SLICE | 4 | |
| FR-ACC-005 Logout | `AccountController.Logout` (POST, antiforgery) | Logout token test; curl | VERIFIED FOR LESSON SLICE | 4 | |
| FR-ACC-006 Protected operations | `[Authorize]` on controllers | Anonymous redirect test; curl | PARTIAL | 4 | Extends to registration, Organizer and Admin actions in later lessons |
| FR-ACC-007 Login return flow | Local `ReturnUrl` check | Local and external return tests; curl | VERIFIED FOR LESSON SLICE | 4 | |
| FR-SRH-001–002 Browse upcoming, ordering | `EventsController.Index` | Catalog ordering tests; HTTP | IMPLEMENTED—UNVERIFIED | 2–3 | Browser observation pending |
| FR-SRH-003–004 Details and information | `EventsController.Details`, `EventDetailsViewModel`, `Details.cshtml` | Details tests; HTTP shows current and remaining capacity | VERIFIED FOR LESSON SLICE | 2, 7 | Browser check pending |
| FR-SRH-005–006 Search and Category filter | Optional `Where` conditions | Combined filter test; HTTP | IMPLEMENTED—UNVERIFIED | 3 | Browser check pending |
| FR-SRH-007 No-results feedback | Empty-state branch in `Index.cshtml` | Zero-match test; HTTP | IMPLEMENTED—UNVERIFIED | 3 | |
| FR-SRH-008 Cancelled event visibility | `Details` accepts Published and Cancelled | Publish→Cancel→Details test; curl 200 with cancelled notice | VERIFIED FOR LESSON SLICE | 6 | Draft Details still 404 |
| FR-SRH-009 Public pagination | Count, `Skip/Take`, navigation links | 14 controller + 3 HTTP cases; 54-event HTTP check | IMPLEMENTED—UNVERIFIED | 3 | Keyboard check pending |
| FR-EVT-001–006 Create, draft, validate, list, edit | `EventInputModel`, Create/Edit/Manage actions | R1–R5 tests; curl scenarios, owner and Draft status server-assigned | VERIFIED FOR LESSON SLICE | 5 | Browser form checks pending |
| FR-EVT-007–010 Publish, cancel, cancelled state | `Publish`, `Cancel`, Manage forms | Lifecycle tests; curl | VERIFIED FOR LESSON SLICE | 6 | Browser check pending |
| FR-EVT-011 Delete draft | `Delete` GET, `DeleteConfirmed` POST with registration check | Delete tests and registration guard test; curl | VERIFIED FOR LESSON SLICE | 6–7 | |
| FR-REG-001–005 Register, confirm, duplicates, capacity, eligibility | `RegistrationService` | Service and HTTP tests; curl for Draft, Cancelled, started, duplicate and full | VERIFIED FOR LESSON SLICE | 7 | |
| FR-REG-006–008 View, cancel, release capacity | `Mine`, `Cancel` | Tests and curl; release verified by a follow-up registration | VERIFIED FOR LESSON SLICE | 7 | |
| FR-REG-009–010 Organizer registration list and count | `EventsController.Registrations` | Owner/foreign/dual-role tests; HTTP | VERIFIED FOR LESSON SLICE | 8 | |
| FR-ADM-001 Administrative access | Class-level Administrator role on three controllers | Four-route denial tests; HTTP anonymous, Organizer and Administrator | VERIFIED FOR LESSON SLICE | 4, 8 | |
| FR-ADM-002 Manage Organizer access | `AdminUsersController` | Grant/remove membership test; HTTP | VERIFIED FOR LESSON SLICE | 8 | |
| FR-ADM-003 Event oversight list (10/25/50) | `AdminController.Events` | Boundary and 57-Event paging tests; HTTP | VERIFIED FOR LESSON SLICE | 8 | Distinct from public `FR-SRH-009` |
| FR-ADM-004 Cancel any eligible event | `AdminController.CancelEvent` | Cross-owner, token and ineligible-state tests; HTTP | VERIFIED FOR LESSON SLICE | 8 | |
| FR-ADM-005–007 Category create, edit, delete | `AdminCategoriesController` | Conflict, index and delete tests; HTTP | VERIFIED FOR LESSON SLICE | 8 | |

## Business rules

| Requirement | Implementation / Artifact | Verification / Evidence | Status | Lesson | Notes |
| --- | --- | --- | --- | --- | --- |
| BR-AUT-001, BR-AUT-003–004 Auth, admin-only, server enforcement | `[Authorize]`, role checks | Anonymous and role-probe tests | PARTIAL | 4 | Completes with Lessons 5–8 |
| BR-AUT-002 Owner-scoped Organizer actions | Owner predicate on Manage/Edit/Publish/Cancel/Delete | Foreign-owner tests return 404 and leave rows unchanged | VERIFIED FOR LESSON SLICE | 5–6 | Dual-role Administrator read exception tested in Lesson 8 |
| BR-EVT-001, 003, 004 Dates, capacity, category | `EventInputModel`, Category lookup, check constraints and foreign key | Invalid Create tests (time, capacity, category) | VERIFIED FOR LESSON SLICE | 2, 5 | Form-level rejection tested; database constraints still not directly written to |
| BR-EVT-005 Public shows Published upcoming only | `Index` predicate | Catalog tests | IMPLEMENTED—UNVERIFIED | 2–3 | |
| BR-REG-001–006 Registration rules | `RegistrationService`, unique index, `Cancel` ownership and time checks | Service, HTTP and race tests; curl | VERIFIED FOR LESSON SLICE | 7 | |
| BR-EVT-002, 006, 007 Publish future only, cancel before start, no republish | `Publish`, `Cancel` guards | Boundary tests (exact and past start); curl | VERIFIED FOR LESSON SLICE | 6 | |
| BR-EVT-008–010 Draft delete, capacity floor, cancelled not editable | `DeleteConfirmed`, Edit guards under the Event lock | Delete, floor and ordered/competing tests; curl | VERIFIED FOR LESSON SLICE | 6–7 | |
| BR-REG-001–006 Registration rules | Registration service | — | PLANNED | 7 | |
| BR-CAT-001 Case-insensitive unique names | Collation `SQL_Latin1_General_CP1_CI_AS`, unique `IX_Categories_Name`, pre-check | HTTP and direct SQL duplicate tests; curl | VERIFIED FOR LESSON SLICE | 8 | |
| BR-CAT-002 Protect referenced categories | `DeleteBehavior.Restrict`, in-use check | In-use refused and unused deleted tests; HTTP | VERIFIED FOR LESSON SLICE | 2, 8 | |

## Non-functional requirements and acceptance criteria

| Requirement | Implementation / Artifact | Verification / Evidence | Status | Lesson | Notes |
| --- | --- | --- | --- | --- | --- |
| NFR-SEC-001 Server-side authorization | Endpoint attributes | Role probe test | PARTIAL | 4 | |
| NFR-SEC-002 Managed password storage | ASP.NET Core Identity | Identity configuration | VERIFIED FOR LESSON SLICE | 4 | |
| NFR-SEC-003 Antiforgery on state changes | `[ValidateAntiForgeryToken]`, form tag helpers | Tokenless POST returned 400 | VERIFIED FOR LESSON SLICE | 4 | Applies to new POST forms in later lessons |
| NFR-SEC-004 No secrets in source | User secrets | Source scan | PARTIAL | 4, 10 | Production settings in Lesson 10 |
| NFR-SEC-005 Safe error responses | `UseExceptionHandler`, `HomeController.Error`, `Error.cshtml` | Fault test (500, generic page); Production run of the published build | VERIFIED FOR LESSON SLICE | 9 | Deployed check in Lesson 10 |
| NFR-PER-001–002 Performance and DB-side paging | Composed queries | Generated SQL reviewed | PARTIAL | 3 | No measured performance evidence |
| NFR-USA / NFR-ACC / NFR-COM | Razor, `site.css` | — | PARTIAL | 1–10 | Browser keyboard and viewport checks pending |
| NFR-REL-001–003 Persistence and capacity integrity | Transactions with `UPDLOCK, HOLDLOCK`, unique index | Race tests; two-session lock experiment | VERIFIED FOR LESSON SLICE | 7 | LocalDB only; no load test |
| AC-001 Public browse acceptance | Catalog | Automated + HTTP | PARTIAL | 3 | |
| AC-002 Account acceptance | Identity | Automated + HTTP | VERIFIED FOR LESSON SLICE | 4 | |
| AC-003 Organizer workflow acceptance | Create, Edit, Publish, Cancel, Delete | Automated + HTTP | PARTIAL | 5–6 | Registration-dependent rules remain |
| AC-004 Registration acceptance | Register, Mine, Cancel | Automated + HTTP | VERIFIED FOR LESSON SLICE | 7 | |
| AC-005 Server-enforced capacity, duplicates, status, ownership | Service, guards, category index | Automated + HTTP | VERIFIED FOR LESSON SLICE | 7–8 | |
| AC-006–007 Organizer registration view, admin acceptance | Lesson 8 pages | Automated + HTTP | VERIFIED FOR LESSON SLICE | 8 | Browser check pending |
| AC-008 Data persists | SQL Server | Restart check on LocalDB | PARTIAL | 2, 10 | Redeployment check in Lesson 10 |
| AC-009 Controlled failure feedback | Expected refusals plus the generic 500 page | Existing refusal tests plus fault test | VERIFIED FOR LESSON SLICE | 9 | |
| AC-010 Automated critical tests | xUnit projects | 100 of 100 passing, including registration eligibility, capacity and an authorization-sensitive workflow | PARTIAL | 2–9 | Final acceptance after Lessons 9–10 |
| AC-011 Quality attributes | — | — | PARTIAL | 9 | |
| AC-012 Deployed and demonstrated | Azure | Deployed to https://cems-armando.runasp.net by GitHub Actions; registration persisted across a redeploy. Remaining actor workflows to be demonstrated | PARTIAL | 9–10 | |
| AC-013 Setup documentation | `README.md` | — | PARTIAL | 1, 10 | |
