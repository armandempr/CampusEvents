# CEMS outage runbook and incident playbook

Decisions about notification, retention and deadlines belong to the institution. Nothing here invents recipients or deadlines.

## Runbook: HTTP 500, lost SQL connection, migration mismatch, catalog unavailable

1. Check the symptom without changing anything. Request the home page and `/Events`. A generic "Something went wrong" page with a Reference id means an unexpected fault was handled. Note the Reference id.
2. Find the same trace id in the restricted application logs. HTTP logging gives method, path, status and duration. The security events and errors carry the trace id. Do not copy full logs into tickets.
3. Check the database: is SQL Server reachable, is this the intended database, and does `__EFMigrationsHistory` match the deployed release (last migration `EnforceCategoryNameUniqueness` at Lesson 8).
4. Check the artifact: is the running build the approved commit and digest.
5. If the cause is a bad release, roll the application back to the previous approved artifact. If data or schema is damaged, stop and call the DBA.
6. Restore (only the DBA or host operator, to a separate database first): restore the backup to a new database, then check Events, Registrations, Categories, Identity users and roles, and `__EFMigrationsHistory` against what is expected. Treat the restored data as sensitive.
7. Rehearsal done on 2026-12-11 with LocalDB: backup of `CampusEventsDb` restored to a separate database, counts and last migration matched, restored copy removed. Real host restore access, RPO and RTO are still undecided.

## Playbook: an Administrator grants themselves Organizer and reads a foreign roster

Scenario: an Administrator-only account uses `GrantOrganizer` on itself, signs in again, and opens `/Events/Registrations/{id}` for an Event it does not own.

| Step | Owner | Action |
| --- | --- | --- |
| Detect | Application operator | Look for an `OrganizerGrant` security event where the actor id and target id are the same, followed by requests to `/Events/Registrations/*` by that user. The log has ids and the trace id only |
| Contain | Identity/security authority | Remove Organizer from the account (`RemoveOrganizer`), then disable or lock the account and invalidate its sessions. Role removal only affects new sign ins |
| Preserve | Application operator | Keep the limited security events, request paths and statuses. Do not export rosters |
| Investigate | Security authority | Decide whether the account was misused or compromised and which Events were opened |
| Decide on credentials | Security authority and host operator | Rotate that account's credentials. Rotate the cookie key ring only if a wider compromise is suspected |
| Escalate | Data/privacy owner | Decides if participant information was disclosed and whether anyone must be told, under institutional policy |
| Recover | Application operator | Confirm role membership is correct, sessions are reset, and the Administrator list is reviewed |
| Review | All | Compare a self grant block, a second approver, and external identity governance. A second login is not an independent person if the requester controls it |

CEMS today allows self grant on purpose and records the limitation in `docs/Production-Readiness.md`.

## Targets

RPO and RTO: not chosen. Owner to decide: the institution's data/privacy owner with the DBA. Until then the recovery control stays at local rehearsal only.
