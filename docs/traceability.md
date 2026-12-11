# CEMS Requirements Traceability

Working record of implementation and verification evidence. Planned work and observed results are kept separate.

## Lesson 01

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| SRS §3.1‑3.2 | `Program.cs`, MVC project, `wwwroot/css/site.css`, `tests/CampusEvents.Tests`, Git repository | `dotnet build` 0 warnings, `dotnet test` 1 passed (2026-12-11) | **PARTIAL** | MVC architecture contributes to the broader design constraints; remaining SRS work continues in later lessons |
| SRS §9.2 | `GET /Events` → controller → Razor → HTML | `GET /Events` returned 200, `Content-Type: text/html; charset=utf-8` (curl, 2026-12-11) | **IMPLEMENTED—UNVERIFIED** | Update to `VERIFIED` after the browser Network panel check |

## Lesson 02

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| UC-001 | `EventsController.Index`, `Details`; Events Razor Views | Catalog and Details browser scenarios | PARTIAL | Public catalog and Details retrieval are implemented. Remaining acceptance behavior: search, Category filtering, pagination, and registration availability. |
| FR-SRH-001 / BR-EVT-005 | `EventsController.Index`; `Views/Events/Index.cshtml` | migrated SQL Server catalog test output and public-list browser observation. | IMPLEMENTED—UNVERIFIED | The public catalog query uses the Published/upcoming predicate. |
| FR-SRH-002 | `EventsController.Index` | ordering assertion output and visible order. | IMPLEMENTED—UNVERIFIED | chronological order and ID tie-breaker are implemented. |
| FR-SRH-003 | `EventsController.Details`; `Views/Events/Details.cshtml` | Required manual Published Details browser scenario; authored automated Draft/missing-ID 404 test. Positive Details automated test is optional. | IMPLEMENTED—UNVERIFIED | Details and controlled missing-resource response are implemented. |
| FR-SRH-004 | `Views/Events/Details.cshtml` | Displayed Event fields and configured capacity | PARTIAL | Current availability requires the active-registration count. |
| FR-SRH-008 | Published-only `Details` query | Direct-link Cancelled Event scenario | DEFERRED | Remaining acceptance behavior: direct Details access to previously Published Cancelled Events with their cancelled status visible. |
| BR-EVT-001 / BR-EVT-003 / BR-EVT-004 | `ApplicationDbContext`; `InitialCemsCatalog` migration | Required applied-schema check-constraint and FK inspection; optional invalid-write integration test. | IMPLEMENTED—UNVERIFIED | Date, capacity, and Category constraints are mapped in the initial migration. |
| BR-CAT-001 | Category relational mapping | Category-name uniqueness scenario | DEFERRED | Remaining acceptance behavior: case-insensitive Category-name uniqueness. |
| BR-CAT-002 | Event–Category restricted-delete mapping | Required migration FK inspection; optional rejected-delete test. | IMPLEMENTED—UNVERIFIED | Restricted Category deletion is configured. |
| NFR-SEC-004–005 / NFR-ACC-002–003 / NFR-COM-002 | Configuration and 404 handling; `Views/Events`; `wwwroot/css/site.css` | safe-config review, keyboard/focus inspection, error-page observation, and viewport checks. | PARTIAL | Security, accessibility, and responsive behavior require environment-specific observations. |
| NFR-PER-001–002 | Composed public query in `EventsController.Index` | generated SQL and executed database-command logs. | PARTIAL | eligibility is evaluated in SQL, but result count remains unbounded in this lesson. |
| AC-001 / AC-005 / AC-008–011 / AC-013 | Relational models, queries, migrations, tests, and setup workflow | actual migration/restart observations, test output, browser checks, and setup/repository references. | PARTIAL | Record requirements individually as their related workflows and checks are completed. |

### Observed evidence, Lesson 02

Environment: Windows 11, .NET SDK 10.0.405, SQL Server Express LocalDB `(localdb)\MSSQLLocalDB` (17.0.1000.7), Development. Date: 2026-12-11.

- `dotnet build`: succeeded, 0 warnings, 0 errors.
- `dotnet test`: 2 discovered, 2 passed, 0 failed, 0 skipped (`Index_ReturnsPublishedUpcomingEventsInChronologicalOrder`, `Details_DraftOrMissing_ReturnsEventNotFoundWith404`). No `CemsL02Test_*` databases remained afterwards.
- `dotnet ef database update`: applied `InitialCemsCatalog` to `CampusEventsDb`.
- Seed: first run and after a restart both gave 1 AspNetUsers row, 3 Categories, 5 Events (no duplicates).
- `GET /Events` (HTTP 200): Library Research Night, then Career Networking Lunch.
- `GET /Events/Details/1` and `/2`: 200 with title, Category, location, start, end, Organizer, configured capacity.
- `GET /Events/Details/3` (Draft), `/4` (Cancelled), `/999999`: 404 with the Event Not Found page, no stack trace.
- `GET /Events/Details/5` (past Published): 200, because the lesson's Details query only filters on Published status.
- EF Core command log shows `WHERE [e].[Status] = 1 AND [e].[StartDateTime] > @now` and `ORDER BY [e].[StartDateTime], [e].[Id]`.

Not yet observed: browser keyboard, narrow-viewport and Network panel checks.

**Evidence context:** Run `dotnet build` and `dotnet test`, record the test results, and compare the manual inspector output with the expected scenarios. Both are necessary to evidence that requirements have been implemented and verified.
