# CAR project conversation handoff

Last updated: 4 December 2026, Asia/Kolkata. This file contains no credentials.

## User objective and authorisation

Finish the full CAR (Corrective Action Request) hackathon project against the supplied 14-slide PDF and six requirements documents. Work ONLY in the user's repo https://github.com/shafqatfarooque/polaris-car . Do not copy from or write to https://github.com/aitechnoonly-del/CARManagement . User authorised implementation, installs, pushes and PR creation. Use genuine timestamps; do not simulate reviews, activity intervals or deadlines. Sensitive changes need human second-person review before merge. No agent delegation was authorised.

Workspace: C:\Projects\hackathon\polaris-car . Do not confuse with bankerr (practice) or hackathon-smoke (verified old setup).

## Requirements and sources

- All six docs in docs/01 through docs/06 reviewed. All 14 PDF slides were extracted AND visually inspected. Full PDF at briefing-deck/CAR-in-a-Day-Briefing-Deck.pdf.
- docs/BRIEFING-REVIEW.md has slide-by-slide comparison; docs/SEED-DATA-REVIEW.md has CSV findings.
- Written baseline: .NET 10/C#14, EF Core10, Angular20+, local SQL Server, HTTPS only, roles Car.Initiator/Owner/Approver, JWT per live briefing, no anonymous /api routes, login outside /api.
- Complete T1-T8 transitions, audit every change atomically, optimistic concurrency, idempotent creates, safe numbers.
- Evidence: 25 MiB interpretation recorded, 20 active files/CAR, JPG/PNG/HEIC/PDF/DOCX/XLSX/PPTX/TXT/CSV; private encrypted storage, stream uploads, validate content, authorised download, soft delete, immutable final CARs.
- Email ACS via approved identity; Teams via Microsoft365 Agents SDK; transactional deduplicated outbox, retries, safe payload, test-recipient/channel redirect, reminders. Do not claim delivery without actual approved provider configuration.
- App Insights/health required. No hosted deployment or CI/CD guardrails.
- Seed CSV: 20 snapshots, 7 synthetic aliases, all 8 statuses. Preserve values/numbers, protected idempotent CLI import, no notifications, seed-import audit, credentials provisioned separately. At 4 Dec: 6 overdue nonfinal CARs.
- Approver override for work stages chosen based on US-03 explicit Approver exception; creator still required to edit/open Draft. Decision recorded in docs/decisions/0001-implementation-plan.md and tests.
- Organiser AI tool list does not explicitly name Codex. Disclosed; user nevertheless explicitly directed implementation. No organiser approval invented.

## Git / tooling

.NET10.0.404 installed using verified winget Microsoft.DotNet.SDK.10. Node26.14/npm11.21/Angular22 installed earlier. SQLExpress local Windows auth works from prior tasks.
GitHub CLI installed C:\Program Files\GitHub CLI\gh.exe but not signed in. Git credential manager credential DOES allow git push and REST PR creation. Never print its value.
Repository initial main c8fad78 only README. Current branch feature/01-foundation tracking origin; commit ef74be6 pushed.
Draft PR #1: https://github.com/shafqatfarooque/polaris-car/pull/1 . Contains only foundation project files/config/decision tracker. Not merged.
Most implementation is UNTRACKED/UNCOMMITTED. Preserve it. Build outputs ignored including src/Car.Api/wwwroot (rebuild from Angular).
Local dotnet tool manifest is root dotnet-tools.json; dotnet-ef10.0.15.
Temporary tmp/create-pr.py successfully created PR with Git credential fetched into process memory. It does not store secrets. tmp/github-auth.py CLI login attempt failed, not needed for REST.

## Implemented locally so far

src/Car.Domain:
- Workflow.cs: entities, roles, actor, T1-T8 pure rules, allowed actions, evidence permissions.
- NotificationRules.cs: event-to-recipient mapping, safe payload record and test destination validation.
- EvidenceRules.cs: size/type checks, image/PDF/Office signatures and ZIP XML checks, UTF8 text checks. Needs deeper validation review (see below).

src/Car.Api:
- Persistence.cs: IdentityDbContext, CAR/history/attachment/outbox/idempotency tables, FKs/indexes/rowversion/sequence, append-only history SaveChanges guard.
- AuthController.cs: Identity password validation/lockout, JWT generation.
- CarsController.cs: me/users/list/dashboard/detail/history/create/draft edit/work/transitions/reassign/comments.
- CarService.cs: current actor, plant date, view DTO, versions, assignment checks, audit snapshots and safe outbox enqueue.
- PrivateFileStore.cs: DataProtection encrypted authenticated chunks, GUID paths, SHA256; streaming decryption.
- AttachmentsController.cs: multipart streaming, serializable count check, If-Match, validate encrypted staged data, private download, soft delete/audit.
- Notifications.cs: ACS Email sender with mandatory redirect, outbox dispatcher/backoff, reminders/digest. TEAMS SENDER NOT IMPLEMENTED: explicit fail/queue placeholder, do not describe as complete.
- Bootstrap.cs: protected Development-only CLI seed/users/password environment input; reconciles sequence with parameterised dynamic SQL.
- Program.cs: DI/Identity/JWT/fallback auth/OpenAPI/security headers/HTTPS/static UI, health, explicit --migrate/--bootstrap CLI. DataProtection DPAPI-protected local keys on Windows.
- DesignTimeFactory.cs supports EF migration generation without web JWT secret.
- appsettings.json nonsecret local settings. No real secrets configured yet.

src/Car.Ui Angular22:
- api.ts: HTTP service, bearer memory only, all current APIs.
- app.ts/html/css: login, dashboard/counts, filters/paging, Draft create/edit, stages, server allowed transitions/reasons, reassign/comments, evidence upload progress/download/remove, read-only audit timeline/errors/reload.
- app.config uses provideHttpClient(withXhr()) for progress.
- proxy.conf.json forwards /api/auth/health to HTTPS localhost7443.
- angular.json builds directly to ../Car.Api/wwwroot (browser empty string). npm build passed.

## Actual verification

- API built successfully before newest small fixes. Previous EF1002 raw interpolation warning was corrected via parameterised SQL; test build subsequently did not show it.
- dotnet test tests/Car.Tests/Car.Tests.csproj: PASSED 101, failed0, skipped0, 213ms. These are domain workflow/notification/file-rule tests, NOT API integration/endpoint security tests yet.
- Test analyzer warning Assert.Single filtering was just corrected, not rerun yet.
- Angular production build PASSED. Warnings: unused JsonPipe (just removed, not rerun) and component CSS 4.15KB over 4KB budget by152 bytes (needs small CSS reduction, not raise budget).
- No NEW PolarisCar migrations generated/applied yet; no protected bootstrap executed; new app not started/browser-tested yet. Do not confuse old Bankerr working DB with new app.

## Immediate next steps

1. Run git status; preserve existing work. Rerun dotnet test and npm build after small warning fixes.
2. Review/fix correctness/security gaps before acceptance:
   - Attachment invalid uploads currently leave encrypted orphan files after content rejection; implement cleanup/discard contract and tests. Never expose partial invalid records.
   - Multipart RequestSizeLimit27MiB at server and per-file25MiB; ensure content validation does not buffer entire Office ZIP into memory (ZipArchive on nonseekable may copy; implement bounded disk-backed seekable validation/decryption staging or equivalent).
   - Strengthen JPEG/PNG/PDF/HEIC validation beyond prefixes; evaluate document signature requirements honestly.
   - Claims mapping JWT issuer uses JwtSecurityTokenHandler outbound mapping while validation MapInboundClaims=false. Verify nameidentifier/role claims roundtrip; may require clearing outbound map or explicit claim names.
   - AllowedActions currently suppresses next stage until evidence saved, intended. Role checks verify ownership and inherited capabilities.
   - Work endpoint permits no-op updates; audit snapshot stores before/after entire entity not field rows (requirements can be represented snapshots but tests should verify accurate fields). Bootstrap conflict report currently says review differences rather than actual comparison; improve.
   - Comments force Title modified for version increment; upload/delete also force version for race protection. Test SQL server concurrency, serializable lock behaviour and final-state races.
   - Bootstrap may be blocked on SQL sequence first-use/collisions; test twice and reconcile no notifications.
   - Never fallback /api unknown routes to public index.html: MapFallbackToFile may return anonymous HTML for unknown /api path; secure /api catch-all must reject unauthenticated callers / return API404.
   - Login throttling only account lockout; add rate limiting for unknown-user brute force.
   - Roles server protected. No plain credentials committed.
3. Add API integration + endpoint security tests (WebApplicationFactory, isolated SQLite or SQL test DB, fake clock, fake senders), transaction/audit/idempotency/concurrency, upload/count25MB20file boundaries, outbox retries/redirect/longtext/dedup, reminder repeatability. Unit count is not full requirement completion.
4. Generate migration via dotnet tool run dotnet-ef migrations add InitialCreate --project src/Car.Api . Review SQL migration; user requested small reviewable PRs, not unreviewed merge.
5. Provision HTTPS cert, random JWT signing key via local User Secrets (never print or commit), synthetic password via secure local input/env (do not ask user to paste it). Apply explicit migration/CLI bootstrap only after reviewing concrete change; no startup automatic migration.
6. Implement Teams SDK adapter using approved package/docs; no fake webhook/Slack substitute. External bot/resource config unavailable, actual sends cannot be tested. Same for ACS and AppInsights live validation: clear pending dependencies.
7. Build/serve UI same-origin HTTPS backend7443; dev proxy if needed. Browser test full flow and final/no-role negatives. Browser automation tools not presently connected; can use installed/local Playwright package with approval implied by testing task if needed.
8. Pin all floating NuGet package versions to restored exact versions and lock; record licences for new packages. Add runbook README, requirement-to-test matrix, actual status and demo known gaps.
9. Commit and push small feature branches/stacked draft PRs with AI disclosure, real tests, gaps and human review. Do not manufacture reviews, timestamps or merge human-gated changes. Foundation PR base main; subsequent stacked PRs may target prior feature branch and must say so.
10. Update this memory and docs/IMPLEMENTATION-STATUS.md with actual verification.

## Presentation artefacts

DESIGN-PHASE.html is the consolidated six-phase initial design with dynamic sub-tabs, full ER SVG, audit design, what/how/why security and Member1-4 responsibilities. User wants everything there, no separate presentation files. Old ER-DIAGRAM.html/TEAM-TASKS.html/design MD and reviews still exist because cleanup commands were policy-blocked. Do not claim deletion. Original six docs/CSV/PDF always preserved.

## New conversation prompt

Read PROJECT-MEMORY.md in C:\Projects\hackathon\polaris-car and continue the authorised CAR implementation. Inspect actual files and Git status first. Work only on shafqatfarooque/polaris-car, create reviewable feature PRs with genuine times, finish required tests and disclose external-integration gaps. Do not mistake draft code for a fully verified application.

## Latest continuation update

SQL PolarisCar migration generated/applied and 20 seed snapshots imported. Random JWT signing key and Bootstrap:Password provisioned in User Secrets (not committed); bootstrap import handles Excel read sharing. Actual HTTPS JWT login succeeded; /api/v1/me, dashboard and list return200; anonymous existing and unknown API paths return401. 101 domain tests rerun and pass. Backend currently running https://localhost:7443 in exec session2244. Certificate valid but untrusted; user must run dotnet dev-certs https --trust and approve normal prompt. RUN-LOCAL.md explains private credential retrieval locally, startup and actual gaps.

Implementation committed/pushed on feature/02-car-implementation, stacked on feature/01-foundation. No merges. JWT outbound claim mapping fixed; API catch-all protected. Implementation and migration now in Git, no longer untracked. Pending full role flow integration, browser tests, evidence cleanup/validation hardening, Teams SDK and approved external service configuration. Do not claim complete.

## Latest verified delivery status

- App currently runs in Development on https://localhost:7443 (session74237).
- 110 tests pass, including seven anonymous endpoint checks, no-role denial and encrypted storage roundtrip/discard.
- Real SQLServer role workflow passed: generated CAR-2026-0021 progressed Draft to Closed with three user roles; idempotent creation returned same ID, owner closure denied403, final reopen denied409 and history recorded.
- PR2 https://github.com/shafqatfarooque/polaris-car/pull/2 (stacked on PR1).
- PR3 https://github.com/shafqatfarooque/polaris-car/pull/3 (stacked on PR2); current branch feature/03-security-verification, commit61bb0d1.
- Explicit AddUserSecrets was removed: default builder correctly loads in Development and allows environment override in Testing. Test factory uses Testing and removes hosted workers, no live sends.
- Rejected content and extra multipart parts now discard encrypted stored objects. Office validation buffering and thorough image/document validation remain review gaps.
- RUN-LOCAL.md has startup and safe local credential retrieval instructions. Certificate still needs explicit user trust.
- Do not claim full PDF compliance: Teams adapter, approved external send/telemetry checks, browser automation, full attachment boundaries/reminder integration and package pinning still pending.
