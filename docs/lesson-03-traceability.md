# CEMS Lesson 3 — Working Traceability Evidence

| Requirement / Reference | Implementation / Artifact | Verification / Evidence | Status | Notes |
| --- | --- | --- | --- | --- |
| UC-001 | Events Index and retained Details | HTTP catalog and Details checks (curl, 2026-12-11); browser scenarios: Not executed | PARTIAL | Registration availability and Cancelled Details remain open |
| FR-SRH-001–002 | EventsController.Index | SQL Server eligibility and ordering regression: 17 of 17 tests passed (2026-12-11) | IMPLEMENTED—UNVERIFIED | Retained baseline; browser observation pending |
| FR-SRH-003 | Details action and View | Details 404 test passed; `/Events/Details/1` 200, `/3` (Draft) 404 over HTTP | IMPLEMENTED—UNVERIFIED | Link walk in the browser pending |
| FR-SRH-004 / FR-SRH-008 | Details scope | Availability and Cancelled direct-link behavior pending | PARTIAL | Complete availability calculations and previously Published Cancelled-event Details visibility |
| FR-SRH-005–006 | Index predicates and GET form | Combined-filter test passed; HTTP: `search=Library` 1 result, `categoryId=3` 1 result, `search=Library&categoryId=3` none, `search=Library&categoryId=1` 1 result | IMPLEMENTED—UNVERIFIED | Browser criteria check pending |
| FR-SRH-007 | Index empty state | Zero-match test passed; `?search=unmatched-value` and `?categoryId=2` HTTP 200 with the no-results message and no page links | IMPLEMENTED—UNVERIFIED | Visual check pending |
| FR-SRH-009 | Count, bounds, and navigation | Page cases passed; HTTP with 54 matches: size 10 six pages (last page 4), size 25 three pages, size 50 two pages; links and range text as expected | IMPLEMENTED—UNVERIFIED | Keyboard check pending |
| SRS §11 | Page normalization | Boundary tests passed; `page=0`, `-3`, `abc` gave page 1, `page=999` gave the last page, `pageSize=0/-10/37/abc/1000000` gave HTTP 400 | IMPLEMENTED—UNVERIFIED | Matches policy |
| NFR-PER-002 | Database query | Query shape reviewed: Count, then OrderBy, Skip, Take in SQL; no measured performance evidence | PARTIAL | No measured performance evidence yet |
| NFR-ACC-001–003 / NFR-COM-002 | Razor and site.css | Keyboard and narrow-viewport inspection: Not executed | PARTIAL | Record actual accessibility and responsive observations |
| AC-001 / AC-010 | Catalog and automated checks | 17 automated cases passed; full acceptance evidence not available | PARTIAL | Final-system acceptance remains open |

## Observed evidence, Lesson 03

Environment: Windows 11, .NET SDK 10.0.405, SQL Server Express LocalDB `(localdb)\MSSQLLocalDB`, Development. Date: 2026-12-11.

- `dotnet build`: 0 warnings, 0 errors.
- `dotnet test`: 17 discovered, 17 passed, 0 failed, 0 skipped (14 controller cases, 3 HTTP cases). No `CemsL02Test_*` databases remained afterwards.
- Practice dataset: 2 seed events plus 52 temporary events gave 54 matches. `Showing 1–10 of 54`, `51–54 of 54` on page 6 of size 10, `26–50 of 54` on page 2 of size 25, `51–54 of 54` on page 3 of size 25 and page 2 of size 50.
- First and Previous appeared only past page 1. Next and Last appeared only before the last page.
- Page links carried `search`, `categoryId` and `pageSize`. Clear kept `pageSize` and removed the filters.
- `GET /Events?pageSize=abc` returned HTTP 400 with "Invalid Page Size", the message and a "Return to Events" link.
- The 52 practice events were removed with the exact-count cleanup. The catalog returned to `Showing 1–2 of 2 events.` and the Events table to 5 rows.

Not yet observed: browser keyboard, narrow-viewport and Network panel checks.

**Evidence context:** Run `dotnet build` and `dotnet test`, record the test results, and compare the manual inspector output with the expected scenarios. Both are necessary to evidence that requirements have been implemented and verified.
