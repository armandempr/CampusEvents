# CEMS production-readiness register

Date: 2026-12-11. These are operating decisions and evidence, kept separate from the SRS acceptance record in `docs/Project1-Traceability.md`. No secret values appear here. Owner "student" means the student maintainer of this course project. Anything that needs the real host stays pending for Lesson 10.

## Operational control register

| Control ID | Owner | Environment and artifact | Check / observation | Status | Decision or next action |
| --- | --- | --- | --- | --- | --- |
| OPS-ACCOUNT | Application maintainer (student) | Login and Register POST, `account-post` limiter, local test host | HTTP test: 3 allowed posts, 4th refused with 429 plus `Retry-After` and the generic message, 3 accounts created and the refused account absent, Register has its own budget, form works again after the 3 second test window. Attribute check shows the policy is only on the two account POSTs, not on `RegistrationsController.Register` | VERIFIED | Lab budget is 5 per minute per path and address, read from `RateLimiting:AccountPost:*` so tests can change it. Production budget needs real traffic numbers. Second-partition and shared-NAT behavior not tested because the test server has no client address |
| OPS-ACCOUNT-LOCKOUT | Application maintainer (student) | `AccountController.Login` | Reviewed `PasswordSignInAsync(..., lockoutOnFailure: false)` | VERIFIED (decision) | Kept as is. Failed passwords do not lock an account, so the 429 limit is the only guessing control. Reason: lockout would let someone lock out a known student and the lesson says not to change the Boolean without new tests and UX. Revisit with MFA and recovery decisions |
| OPS-HTTP-LOG | Application/host operator | `AddHttpLogging` allowlist (method, path, status, duration), `UseHttpLogging` before the exception handler | Test captured entries for GET 200, POST 429 and a handled 500 with the method, path, status and duration, and found none of the distinctive password, query value, anti-forgery token, cookie text or connection text | VERIFIED locally. Host part BLOCKED—HOST NOT SPECIFIED | Host must choose the sink, who can read it and how long it is kept. Paths can still hold ids, so access must be restricted |
| OPS-PRIV | Deployment operator / DBA | Runtime and migration SQL identities | Privilege matrix below written. Not tested against a least-privilege login | BLOCKED—HOST NOT SPECIFIED | Test the runtime login against real CEMS requests in Lesson 10 |
| OPS-SECRETS | Host operator | Connection string, cookie, key ring, proxy, TLS | Inventory below written. Source reviewed: no connection string or seed password in tracked files | NOT VERIFIED for the host | Check the real host in Lesson 10 |
| OPS-DATA | Data/privacy owner | Data inventory below, security events | Security events log ids only. Test with fictional users showed no emails or password in the captured logs or in the foreign-roster refusal | VERIFIED locally. Retention BLOCKED—POLICY UNDECIDED | Institution must set retention and who can read logs |
| OPS-SUPPLY | Release maintainer (student) | NuGet audit, release inputs, SHA-256 | See `docs/Project1-Traceability.md` evidence record | see that record | |
| OPS-RECOVERY | DBA/backup operator | Local LocalDB backup and restore rehearsal | Backup of the Development database restored to a separate database. Source and restored copy matched on Events 5, Registrations 0, Categories 3, Users 3, UserRoles 2, migration rows 4, last migration `EnforceCategoryNameUniqueness`. Restored copy dropped afterwards | VERIFIED locally (LocalDB only) | RPO and RTO not chosen, BLOCKED—POLICY UNDECIDED. Real host restore needs the DBA and host in Lesson 10 |
| OPS-TIME | Policy owner | Event times | The app stores wall clock times and compares them with `TimeProvider.GetLocalNow()`. No campus time zone or daylight saving rule has been approved | BLOCKED—POLICY UNDECIDED | No zone was invented. Not implemented in Lesson 9 |
| OPS-WRITE-LOCK | Application maintainer (student) | `EventWriteLock` | Publish, Organizer Cancel, Administrator Cancel, participant Cancel and Register all lock the Event row first. Tests hold the same row lock, wait until SQL Server shows a blocked request, change the Event, commit, and check the waiting writer saw the new state | VERIFIED for the five selected schedules | Not every possible interleaving, and Edit is not tested in the opposite order |

## Configuration inventory

| Configuration or asset | Development source | Production owner or source | Required review |
| --- | --- | --- | --- |
| `ConnectionStrings:DefaultConnection` | User secrets | Hosting secret store or managed identity | Correct target, encrypted transport, least privilege account |
| `SeedAccounts:*` | User secrets, Development only | Not deployed | Seeding only runs in the Development environment |
| `ASPNETCORE_ENVIRONMENT` | Launch profile | Host settings | Production must show the generic error page |
| `RateLimiting:AccountPost:PermitLimit` and `WindowSeconds` | Not set, defaults 5 and 60 | Host settings if the budget changes | Budget fits real traffic |
| Application time zone | None | Policy owner | Not approved yet, see OPS-TIME |
| Identity cookie | `ConfigureApplicationCookie` (paths only) | App and deployment owner | Secure transport, HttpOnly, lifetime. Not yet configured beyond the default |
| Data Protection key ring | Local user profile | Protected persistent storage and a named custodian | Must survive restarts. Not configured |
| Proxy, TLS, ports, SQL network access | Local | Infrastructure operator | Trust only known proxies. Not configured |

## SQL privilege matrix

| Authority | CEMS responsibility | Belongs elsewhere |
| --- | --- | --- |
| Application runtime SQL principal | Queries and writes for normal requests | Schema changes, `db_owner`, `sa` |
| Migration/deployment SQL principal | Applies reviewed EF Core migrations during a release | Everyday requests |
| SQL Server instance administrator / DBA | Instance, logins, backups and restores | Being the application's login |
| Identity/security authority | Approves who gets privileged roles | Is not the same as the CEMS Organizer or Administrator role |
| Data/privacy owner | Access, retention and disclosure decisions for registration data | Not granted by knowing a database password |

## Key and cookie policy (to apply on the host)

- The Identity cookie is protected by ASP.NET Core Data Protection. If the key ring is replaced on restart, existing sign-ins stop working. The host needs protected persistent key storage, a key custodian, backup and rotation.
- Cookies must be HTTPS only and HttpOnly with a deliberate SameSite and lifetime. Forwarded headers are only trusted from known proxies. HSTS and TLS are checked on the real host.
- Role changes only reach a signed-in user after they sign in again.

## Data inventory

| Data | Used for | Ordinary audience | Exposure and retention question | Owner |
| --- | --- | --- | --- | --- |
| `DisplayName`, `Email` | Account, sign in, roster | Account holder, the Organizer of an Event they registered for, the dual-role exception | Screenshots or exports of a roster | Data/privacy owner |
| Role membership | Authorization | Server, Administrators | Who reviews grants | Security authority |
| `Event.OrganizerId` | Ownership | Server | Not in debug output or exports | Application maintainer |
| `Registration` and its time | Capacity, My Registrations, roster | The participant, the Event's Organizer | Retention after an Event is not decided | Data/privacy owner |
| Organizer grant and removal | Governance | Administrators, reviewers | Self grant is allowed, see the limitation below | Security authority |
| Backups, logs, screenshots | Recovery, operations, evidence | Named operators | Where stored, encrypted and deleted | DBA and data owner |

Security events written by the app (UTC time comes from the log provider): `OrganizerGrant`, `OrganizerRemove`, `AdminEventCancel`, each with the acting user id from the signed-in principal, the target id, the outcome and the request trace id. Denied attempts are not logged as security events yet.

## Known limitation, independent roles are not independent authority

`GrantOrganizer` does not stop an Administrator from granting Organizer to their own account. After signing in again that account holds both roles and may use the Lesson 8 dual-role roster read exception. This is correct composable roles, but it is not enforced separation of duties. This semester's CEMS documents the limitation and does not add a self-grant block, a second approver or a Super-Administrator, because those would need their own requirements and tests.

## Readiness decision (Lesson 9)

Local controls are verified where noted. The host-dependent controls (SQL principals, secrets, key ring, proxy and TLS, log sink, retention, RPO and RTO, time zone) stay pending or blocked and must be resolved or accepted before the Lesson 10 deployment.

## Lesson 10 host decisions (MonsterASP.NET, 2026-12-12)

- Host: MonsterASP.NET free plan, approved by the professor in place of Azure. One website, one MSSQL database, EU data centre, no backups on the free plan, shared servers for testing and learning.
- OPS-PRIV: DEVIATION. The free plan gives one database login that owns the database. The app runs with it, so runtime and migration authority are not separated. Accepted limit, not VERIFIED.
- OPS-SECRETS: the runtime connection string is a GitHub secret written into the deployed files at deploy time (the panel has no environment variable setting). Web Deploy credentials are GitHub secrets. Both are readable by repository admins. Only runs on `main` use them. No Azure credentials exist.
- Transport: the internal database link uses `Encrypt=False` and the public link `TrustServerCertificate=True`, as given by the host. Browser HTTPS is requested through MonsterASP support on the free plan and checked on the real URL.
- OPS-TIME: still BLOCKED—POLICY UNDECIDED. The host's time zone is not controlled by the app.
- OPS-RECOVERY: free plan has no backups. Only the LocalDB rehearsal exists.
- Sessions: observed 2026-12-12 that a redeploy signs users out. Data Protection keys are not persisted on this host. Known limitation, not fixed.
- HTTPS: enabled by host support and verified on the live URL. HTTP redirects to HTTPS.
