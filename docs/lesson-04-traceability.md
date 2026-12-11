# CEMS Lesson 4 — Working Traceability Evidence

Date: 2026-12-11
Branch / commit: lesson-04 (commit reference to be added after the commit)
Application / test target: net10.0
Database environment: SQL Server Express LocalDB `(localdb)\MSSQLLocalDB`, Development database `CampusEventsDb`; tests use per-test GUID-named LocalDB databases
Automated results: 25 discovered, 25 passed, 0 failed, 0 skipped (17 inherited + 8 new authentication HTTP tests). No test databases left behind.
Manual observations: HTTP requests with curl and cookie jars on 2026-12-11; browser checks (keyboard, narrow viewport, Network panel) not yet executed.

| SRS reference | Implementation | Check | Result |
| --- | --- | --- | --- |
| UC-002, FR-ACC-001–002 | Register action and Identity store | Registration and duplicate email | New account created and redirected to `/Events` with "Account created. Sign in to continue."; duplicate email returned 200 with "is already taken."; automated test confirmed only one account row. Weak password, mismatched confirmation and empty fields were rejected with field/model messages and no account created. |
| FR-ACC-003–004 | Login and SignInManager | Valid and invalid credentials | Valid login returned 302 and a cookie; unknown email and wrong password both showed the same `Invalid login attempt.` message. |
| FR-ACC-005, NFR-SEC-003 | Logout POST | Logout and CSRF protection | Logout POST without a token returned 400 and the session stayed active; with a token it returned 302 and the next `/Participant` request redirected to Login. Login POST without a token returned 400. |
| FR-ACC-006, BR-AUT-001, BR-AUT-004 | Protected endpoints | Anonymous and role access | Anonymous `/Participant` redirected to `/Account/Login?ReturnUrl=%2FParticipant`; signed-in Participant, Organizer and Administrator all reached it; the test-only Organizer endpoint returned 403 for a user without the role and 200 after role assignment (automated). |
| FR-ACC-007 | Local return URL processing | Local and external return URL | `ReturnUrl=/Participant` returned to `/Participant`; `ReturnUrl=https://attacker.example/` fell back to `/Events`. |
| NFR-SEC-001–002 | Identity configuration and roles | Migration and protected access | Identity manages password hashes; `AddIdentityAuthentication` applied without destructive operations. |
| NFR-SEC-004–005 | Secrets and safe error responses | Source review and UI errors | Seed accounts and connection string are only in user secrets; a scan of changed source files found no passwords or connection strings. |
| AC-002, AC-010 | Account and regression suites | HTTP, database and browser checks | 25 of 25 automated tests passed; browser checks pending. |

Migration upgrade: Before and after the migration, `AspNetUsers` held the same single row `seed-organizer-001` ("Campus Events Office"), all 5 Events had `OrganizerId = seed-organizer-001`, and counts were 1 user, 5 Events, 3 Categories. The migration only added columns to `AspNetUsers`, created `AspNetRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens` and indexes; `Down` drops only those. After seeding, the Organizer had normalized email/username, a password hash, a security stamp and the Organizer role; the Administrator `seed-administrator-001` had the Administrator role; the registered student had no role.

Legacy-email conflict (disposable database `CampusEventsDb_conflict`, since dropped): with a legacy account holding the Administrator email, startup failed with "Administrator identity conflicts with an existing account." and 0 role assignments were created.
