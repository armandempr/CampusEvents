# CEMS Lesson 10 — Working Traceability Evidence

Date: 2026-12-12
Branch: lesson-10
Host: MonsterASP.NET free plan (instructor approved alternative to Azure)
Live URL: https://cems-armando.runasp.net
Database: MonsterASP MSSQL, migrated with the four migrations from a developer machine
Deployment path executed: hybrid (resources made by hand in the host panel, GitHub Actions deploys). Azure, Bicep, OIDC and AI agent paths were not executed.

## Release record

- Workflow run: https://github.com/armandempr/CampusEvents/actions/runs/48997543988 (success, about 11 minutes)
- Deployed commit: `b1afe1370fa25e9dc5c7517b8a8598430dd640e4`
- Tests in that run: 100 passed, 0 failed
- Release ZIP SHA-256: `C355D16948F8B6481FED3ED6E9745F2F807DF70746239B327D7CE77FCEC9B3C9`

## Observed on the live site

| Scenario | Observation | Status |
| --- | --- | --- |
| HTTPS | Certificate valid (enabled by host support), HTTP redirects to HTTPS | `VERIFIED` |
| Public catalog | `/Events` 200, two Published events listed, Draft event not listed | `VERIFIED` |
| Administrator bootstrap | Roles created by SQL, Administration menu appeared after sign in | `VERIFIED` |
| Category management | Categories created, one typo renamed | `VERIFIED` |
| Organizer role grant | Two accounts granted Organizer by the Administrator | `VERIFIED` |
| Organizer create and publish | Two events published, one left as Draft | `VERIFIED` |
| Participant registration | Registration confirmed and listed in My Registrations | `VERIFIED` |
| Redeploy persistence | Registration still listed after a redeploy | `VERIFIED` |
| Session across redeploy | User had to sign in again | Known limitation, see below |
| Browser checks (student reported) | Keyboard use, narrow window and a second browser worked. Microsoft Edge 159.0.4402.55 and Google Chrome 158.0.8127.108 | `VERIFIED` (student observation) |

## Still to observe

Foreign Organizer refusal, dual role roster read, Administrator cancellation, cancellation of own registration, last seat refusal and timing measurements on the live site.

## Known limitations

- A redeploy or restart signs users out. The cookie encryption (Data Protection) keys are not kept across restarts on this host and no persistent key storage was configured.
- One database login owns the database and is used by the running app. The runtime and migration authority are not separated.
- No backups on the free plan.
- Time zone policy not approved.
