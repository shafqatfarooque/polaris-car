# Implementation status

Verified 4 December 2026 (latest:154tests; schema alignment applied):

- .NET 10 backend: 136 automated tests pass (Release), including workflow, role security, login throttling, encrypted file roundtrip, tamper/truncation rejection, exact 20 MiB and oversized streams, encrypted seeks, Office validation, Teams safe card and destination checks.
- Angular production build passes without warnings. Official Polaris logo stored locally. Clean standalone login; dashboard navigation is rendered only after authentication.
- Browser checks pass in headless Microsoft Edge with the trusted development certificate: login, dashboard, status filtering, creation form, mobile overflow, and no runtime exceptions.
- Live SQL Server role workflow passed again: create, idempotent repeat, Open through Closed, work fields, history, no-role and wrong-role denials, final-state rejection. Latest synthetic CAR is CAR-2026-0022.
- SQL Server `.\SQLEXPRESS`, database `PolarisCar`: 22 CARs, 12 users, 42 audit rows.
- Frontend and backend share https://localhost:7443 . Certificate trust completed.
- Upload rollback discards stored objects on rejection or failed database persistence. Office ZIP validation reads seekable encrypted chunks without plaintext staging or whole-upload buffering in the API path.
- Official Microsoft 365 Agents SDK Teams adapter implemented, disabled until approved test resources are configured. ACS and Application Insights adapters remain configuration-dependent.
- Floating backend packages pinned; NuGet lock files generated.

External resources are unavailable, as confirmed by the user. No actual email, Teams delivery, or telemetry claimed. See EXTERNAL-SERVICE-SETUP.md and LOCAL-SERVICES.md.

Remaining acceptance gaps: deeper image/PDF/HEIC content parsing; comprehensive attachment endpoint/count/concurrency testing; reminder/outbox database integration tests; live SDK authentication/provider verification; human review and merge. This is a working local application, not full briefing compliance or a production release.

Account administrator screen implemented and verified through browser user creation. Three named users now have readable local demo passwords. Administrator cannot grant its own permission through HTTP; ordinary CAR roles receive403 on account-management routes.

Publication update: owner-authorised implementation pushed to main at e9e5d1d. Post-publication main tests136passed,0failed,0skipped and production Angular build passed. Human review and external-delivery acceptance remain pending; publication does not certify full compliance.

Architecture refactor: backend now has Domain/Application/Infrastructure libraries plus the single API host.146tests pass, production UI build passes, EF model has no pending changes and migration SQL is identical. See REFACTOR-REVIEW.md for detailed audit, moves, dependency checks and retained concerns. Latest SQL smoke CAR:CAR-2026-0023.

Database alignment migration applied: History->CarHistory, Outbox->NotificationOutbox, Idempotency->IdempotencyRecords. Added planned audit/event/idempotency/IsActive fields, renamed safe payload/recipient/storage key columns and enforced enum/stage text rules. SQL backup verified; every original row value preserved before resumed activity. New structured audit browser and liveSQLworkflow checks pass for CAR-2026-0024.154tests and warning-free backend/frontend builds pass; EF no pending model changes. See DATABASE-DESIGN-ALIGNMENT.md.


### Session and access corrections (4 December 2026)

- Secure HttpOnly cookie restores browser login after reload; eight-hour sliding inactivity expiry. Account deactivation, password/security-stamp changes and role changes invalidate the session. JWT remains available to API clients.
- Initiators create and see their own CARs; owners see assigned CARs and perform assigned work; approvers retain review/oversight; account administrators have no implicit CAR permission. Aggregate counts use the same record scope. Direct history and attachment URLs enforce it too.
- New request and CAR details use a native modal dialog with keyboard focus containment and Escape dismissal.
- Evidence limit is 20 MiB (20,971,520 bytes), maximum 20 active files. Streaming MVC form binding is disabled; upload feedback remains visible inside the dialog.
- 158 automated tests passed; real browser/SQL acceptance passed session reload, modal, upload/download, exact limit/over-limit, logout, cross-origin denial and unrelated-user access denial. External integration configuration and deeper content validation gaps documented above remain outstanding.
