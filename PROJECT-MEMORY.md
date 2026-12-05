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

## Continuation 4 December 2026 - current local state

User prioritised UI matching the supplied dashboard reference, then requested a clean login with official company logo and no slogans or demo-role chips. Final current UI has official HCLTech SVG downloaded unchanged from hcltech.com, a standalone login with no sidebar/header dashboard DOM, email/password + show/hide, requested offline demonstration checkbox, and authenticated sidebar/dashboard/register/workflow UI. No public CAR intake: user explicitly chose to keep CAR creation behind sign-in. User confirmed NO external resources yet; finish local and document setup. Do not ask again.

Certificate trust succeeded. Frontend/backend share https://localhost:7443. New Release app runs in session97528. SQL `.\SQLEXPRESS`, database PolarisCar (not Bankerr): verified22 CARs,9users,42audit rows. Local ignored .local/DEMO-ACCESS.txt contains only synthetic demo login details; do not print its password or User Secrets.

Implemented this continuation: login IP rate limiting; upload cleanup on failed transaction; seekable encrypted attachment chunks and direct seekable Office ZIP validation; pinned NuGet versions/lock files; Microsoft365 Agents SDK1.9.205 Teams adapter (disabled without approved test configuration); destination/card safety tests. Actual external delivery remains unverified. 121 Release tests pass. Live SQL role workflow passed for CAR-2026-0022. Angular build passed; browser check passed login/no-dashboard-DOM/dashboard/filter/create-form/mobile width/no runtime errors. Browser automation at tmp/browser-check.cjs reads only local secrets into memory, never prints them. Screenshots in tmp. Playwright installed ignored .local/browser, uses existing Microsoft Edge headless. Angular production inlineCritical=false avoids CSP-blocked inline stylesheet loading; no CSP relaxation.

Uncommitted changes remain on feature/03-security-verification. Existing untracked design MD/ER/team HTML preserved. Latest docs: docs/IMPLEMENTATION-STATUS.md, docs/LOCAL-SERVICES.md, docs/EXTERNAL-SERVICE-SETUP.md, docs/BRAND-ASSETS.md. Need update RUN-LOCAL.md stale gaps before handoff. Remaining full acceptance: deep image/document parsing, attachment endpoint/count/race tests, reminder/outbox database integration tests, external live checks and human review. Do not claim fully complete.

Latest user correction: company logo is POLARIS Think Outside, not HCLTech. Exact matching PNG downloaded unchanged from Polaris ORV Media and visually checked against the provided image; used on login/dashboard/favicon. Removed incorrect HCLTech asset and generated branding. User wants clean UI, no slogans, decorative workflow cards, demo-role chips or helper marketing lines. Login now minimal branded header + sign-in card, and no dashboard DOM before auth. Added actual VS Code User settings mssql.connections entry named Polaris CAR Local -> .\SQLEXPRESS / PolarisCar using Windows authentication. Existing Bankerr connection preserved. Verified SQL access again:22CARs,9users,42audit rows. User does not need to create database. docs/inspect-database.sql provides read-only inspection queries.

## Named users and fresh 14-slide audit

User asked for normal user IDs and a check of every PDF slide. Re-extracted/rendered actual supplied14-page PDF into tmp/pdf-current and visually inspected both contact sheets. Created three synthetic named Identity users via new Development-only --provision-demo-users CLI: alex.morgan@acme.test (Alex Morgan, Car.Initiator), sam.taylor@acme.test (Sam Taylor, Car.Owner), jordan.lee@acme.test (Jordan Lee, Car.Approver). Actual HTTPS login + /api/v1/me passed for all3; repeat provisioning preserved them. Seed aliases untouched. Named password generated privately and saved only to ignored .local/NAMED-USER-ACCESS.txt and .local/DEMO-ACCESS.txt; do not print. Original Bootstrap:Password remains unchanged for seed aliases; browser-check still uses it. SQL now has12users,22CARs.

New comprehensive docs/SLIDE-BY-SLIDE-ACCEPTANCE.md covers every slide, demo step,7gates and remaining work; root README expanded with actual setup, roles/import/migrations/tests/limits. Teams cards now include required safe HTTPS CAR links; tests verify link rendering. Latest Debug tests121pass. Running Release app still predates this small Teams link change until restarted; CLI used new Debug build. User-account DB changes are live regardless. Latest changes remain uncommitted on feature/03-security-verification; no human reviews fabricated.

Latest verification: restarted app with current Debug build, running HTTPS7443 in session5773. Named-user browser check passed: Alex profile, Sam Owner selector, Jordan Approver selector. Latest Teams link fix is now live.

## User-authorised main publication and design baseline

User explicitly requested pushing the implementation to main and checking only DESIGN-PHASE.html as the baseline. Verified JWT signature/issuer/audience/expiry and memory-only bearer use; added direct invalid/valid JWT integration cases. Found earlier Approver work-stage override differed from selected design. Tightened T2-T5 and investigation fields to assigned-owner identity; Approver inherits Owner capability only when assigned. Any Approver can still verify/close/reject/cancel/reassign. Domain contract tests updated to selected baseline without removing transition coverage. Release132tests passed,0failed,0skipped; Angular production build passed without warnings. docs/DESIGN-CONFORMANCE.md records all6phases, implemented controls and genuine gaps (audit snapshots vs field columns, implicit create-only idempotency operation, enum CHECK constraints absent, content validation/tests/external setup). Source DESIGN-PHASE.html unchanged. Owner directs main publication; no second-person review fabricated.

## Account administration completed and main push requested

User requested username-based @123 passwords and admin create-user UI. Implemented separate Account.Administrator permission, admin-only GET/POST /api/v1/accounts and Angular Accounts screen. Admin is not a CAR business role and has no implicit CAR access. Only protected Development CLI can provision administrator; HTTP create only permits three business roles and synthetic @acme.test addresses. Password hashing and12character policy retained. Added --configure-local-access command with JSON credentials from environment; resets named passwords and provisions admin. Private ignored files updated, do not print secrets. Alex/Sam/Jordan logins and admin login passed browser check; admin created casey.demo@acme.test Initiator successfully. Business role/anonymous account-management negative tests added. Latest app running Release in session48593 on7443. Password files now line-per-account format, older tmp/check-named-users.cjs password parser is stale; use tmp/check-admin.cjs and ignored account-test.json. Seed passwords unchanged. Need ensure latest commits pushed to main per explicit user instruction; no human review fabricated.

Main publication completed: e9e5d1d pushed to origin/main, remote hash verified. Main checked out. Post-publication136tests passed and Angular production build passed without warnings. Windows locked seed CSV blocked ordinary branch switch; original bytes preserved, Git CRLF normalisation verified and main fast-forwarded without deleting seed. Untracked old DESIGN-PHASE.md/ER-DIAGRAM.html/TEAM-TASKS.html preserved and not added. App Release remains active session48593.

## Monolith folder layout and typography

User requested correct monolithic folder structure and rejected floating dashboard. Grouped API files into Controllers, Contracts, Application, Infrastructure/Persistence, Infrastructure/Storage, Infrastructure/Notifications and Infrastructure/Provisioning via git moves; namespaces kept Car.Api, Migrations remain root, no schema change. Program remains single host, Domain pure library, Angular compiled into host. docs/ARCHITECTURE.md explains actual tree and runtime/private folders. Removed wide-screen28pxouter margin/shadow and1800pxshell max width; dashboard now fills viewport. Typography16pxbody/14pxtable with improved hierarchy/contrast.136tests passed and Angular build passed without warnings. Browser1920pxshell bounds0,0,width1920;390pxmobile no overflow. tmp/check-full-width.cjs uses local ignored account credentials. Screenshot tmp/dashboard-full-width.png visually inspected.

## Follow-up: readable layer-wise source

User requested code structure aligned to Phase3diagram and easy explanation. API namespaces now match Controllers/Application/Contracts/Infrastructure folders; GlobalUsings imports layers for host/tests. Split combined classes into individual DTO/entity/worker/interface files. Domain split into Entities/Enums/Security/Workflow/Evidence/Notifications folders with Domain namespace kept simple. C# dotnet format whitespace and installed Prettier expanded compressed code/templates/CSS; .editorconfig added. No migration changes (formatter-only migration change reverted). docs/ARCHITECTURE.md includes actual tree,6steprequestflow and read order, and candidly states controllers still orchestrate and CarService uses EF/Identity (pragmatic layered monolith, not strict Clean Architecture).136tests and production UI build pass.

## Formal architecture review/refactor (user explicitly requested push)

Audited complete tracked source/project graph before moves; plan recorded docs/REFACTOR-REVIEW.md. Added Car.Application library referencing Domain only and Car.Infrastructure library referencing Application+Domain; API sole executable. Moved feature contracts/service into Application, retained historical namespaces for compatibility. CarService now depends on two meaningful ports ICarPersistence/IRoleDirectory, plain CarServiceOptions; no EF/Identity/ASP.NET package refs in Application. EfCarPersistence stages to same scoped CarDb, preserves caller commit. Infrastructure contains EF/model/migrations, adapters/DI, storage/provisioning; Outbox and BackgroundJobs separate. No business/route changes. EF script before/after identical, has-pending-model-changes nochanges. Migration commands now --project src/Car.Infrastructure --startup-project src/Car.Api. API UserSecrets/content root unchanged.

Angular root shell moved src/app/layout, API src/app/core/http/api.ts, models core/models/car.models.ts. No component behavior rewrite. Tests grouped Unit/Integration/Architecture within existing project;4assemblydependency+6applicationregressionchecks added.146tests pass0failed0skipped, restore locked passed, buildDebug0warnings/errors, npmci248packages0vulnerabilities and production buildpass. All4controllers compared identical tobaseline. Browser1920pxfullwidth+390pxmobilepass; realSQLJWT workflow passed CAR-2026-0023. RunningDebughost session60596 was stopped for finalbuild duefilelocks; restart before handoff. Existing outbox failures expected without approved providers. docs/ARCHITECTURE.md rewritten currenttree/diagram/flow, docs/REFACTOR-REVIEW.md covers deliverables/remaining pragmaticcoupling. No newNuGetIDs; existingversionsmoved, newlocks. Need commit/push per user and restart host.

Formal refactor final host restarted currentDebug on7443 in session48714. Staged credential scan passed for configured JWT/seed/namedlocalpasswords. BackendNuGetIDset unchanged; no new package. Exact file manifest docs/REFACTOR-FILE-MANIFEST.md. Final main push pending this command.

## Phase4 database alignment requested and applied

User compared live SQL table names to DESIGN-PHASE Phase4 and requested finish/pushmain. Audited actual model+liveDB, found real missing fields/names; source design explicitly permits AspNetIdentity names. Added migration20261204084546_AlignDatabaseWithDesign, replaced EF destructive scaffold with explicit table/column/index/constraint renames and additive columns. NativeSQLCOPY_ONLYCHECKSUMbackup+RESTOREVERIFYONLY succeeded, private path/fingerprints ignored .local/database-design-baseline.json. StoppedDebughost beforemigration. AppliedtoPolarisCar; complete original-column JSONhash comparison passed23Cars,53history,14users,4roles,12rolegrants,0attachments,32outbox,3idempotency including passwords/rowversions. No originals lost.

Actual business tables now Cars/CarHistory/Attachments/NotificationOutbox/IdempotencyRecords. AspNet securitytables retained perexplicitdesignpermission; GUIDformstringIdentitykeys preserved documentedphysicaldifference (not literaluniqueidentifierusers). Added IsActive(login401wheninactive), FieldName/FromStatus/ToStatus, EventId/EventType, Operation/CreatedAtUtc/StoredOutcome; mapped StorageKey->StoredKey,Recipient->RecipientKey,PayloadJson->SafePayloadJson. Newauditedfielddiffssharechangeset, snapshotslegacy/creationpreserved, evidence/commentmetadataexplicit. SQLstatus/severity/sourceCHECKs+stage4000limits. Existingoutboxmetadataderivedfromexistingpayload/dedup, no migrationnotifications. Historicalidempotencyoutcome=existingcarreference; newcreatesstoreactualcamelcasecreationresponseafterfirstSaveChangesassignsrowversion,sameSQLtransaction.

LatestRelease154testspass,backend/frontendwarningfreebuilds,EFnopendingchanges. LiveworkflowCAR-2026-0024passed,field/statushistoryAPI+browserverified,storedoutcomeDraft+realrowversionverified,EventId/Typeallnonempty,DBCCconstraintsnosissues+FKstrusted. Admininactivecheck401thenrestored. RunningnewReleasehostsession98622at7443. docs/DATABASE-DESIGN-ALIGNMENT.md comprehensive; docs/inspect-database.sql usesnewnames. Originaldesign/PDFunchanged. Needcommit/push peruser. Existingexternaldelivery/deeperfilevalidationgapsremain.

Schema task final checks: repeated database update reports already up to date. FinalDebug154tests passed0failed0skipped after storedoutcome/UI changes. Releasehostsession98622runningnewmigratedmodel. Mainpublication authorised by user; migration changes are backed up and applied; exact task commit identifiable in gitlog. Existing old snapshots staySnapshot withnullhistoricalstatuscolumns; do not invent field history. New records use structuredfields.


## Session, modal, evidence and role guard fixes — 4 December 2026

User requested persistent login, popup forms, working uploads at 20 MB and role isolation. Browser now uses Secure HttpOnly SameSite=Strict persistent cookie, eight-hour sliding inactivity timeout, server logout, session restoration and per-request active/security-stamp/role validation. Existing JWT API support retained. Cross-origin mutating requests rejected. Only explicit Car.Initiator may create; Owner/Approver no longer inherit initiation. Assigned-owner work and Approver oversight retained. Lists and dashboard aggregates scoped to creator/assigned owner; Approvers retain oversight. All record/history/evidence read/write paths enforce visibility, including direct downloads. Admin remains separate.

Native modal dialog for new/edit/detail with keyboard Escape, focus containment and modal alerts. Evidence limit now20MiB=20,971,520bytes in UI/domain/store, request envelope21MiB. Streaming upload bypasses MVC form value providers to avoid multipart body consumption. Upload success message no longer cleared by detail reload.

Verified:158tests pass, production Angular build pass. Actual SQL/browser acceptance: reload keeps login; new/detail modal; upload/download; exact20MiB succeeds and20MiB+1rejected; owner create403; unrelated initiator list/detail/history/attachment/download excluded404; cross-origin403; logout401. Synthetic acceptance CARs25–31created during verification with evidence retained. External providers remain unconfigured per user; do not claim live delivery/full production acceptance. No credentials printed or committed.

Final acceptance rerun passed with CAR-2026-0032. Running updated Debug host on HTTPS7443 in session16248. Source changes remain uncommitted.

## Teammate setup runbook

Added docs/TEAM-SETUP.md with install/setup/run/SQL commands and Copilot prompt; scripts/setup-dev.ps1 validates tools, persists connection/random JWT in User Secrets, exports trusted PEM, restores/builds/migrates and prompts privately for optional seed/named-user provisioning. CheckOnly and SkipSeed tested; SkipSeed complete restore/build/migration passed without warnings;158tests pass. Angular serve now HTTPS4200 with exported localhost cert and proxyConfig; proxy Vite paths use /api/**,/auth/**,/health/**. Actual4200browser login/reload/logout/readiness proxy passed. EF design-time factory now respects ConnectionStrings__CarDb environment override; runtime --migrate uses configured User Secrets. README/RUN-LOCAL link runbook. Setup guards running7443/4200to avoid locked esbuild/DLLs. Changes local/uncommitted, no fresh-machine install claimed.

Account clarity: updated ignored NAMED-USER-ACCESS.txt with per-account dashboards/forms/denials and demo order (credentials preserved privately). UI role-specific dashboard headings, scoped My requests/Assigned requests register labels, plain account-administrator label and access summary. docs/ACCOUNT-MANAGEMENT.md has public role matrix with no passwords. Production UI build passed; four-account browser checks passed headings/access summaries/create-button restrictions. No backend permissions changed in this follow-up.

Real-app workspace improvement: dashboard now server-filtered actionable queue sorted by due date with Continue draft/Continue work/Review actions, separate recently-created list and role next-step help. Register remains only on request tabs. Guide has five accountable steps, required information and completion rules plus evidence/returns reference. Removed mojibake prefix from template and standardized modified UI source UTF-8. New workspace.css keeps budgets warning-free. Global search opens request register; queue navigation applies initial status atomically to avoid response race.158tests passed; three-role live API queue/browser checks and390pxlayout passed without generating new CARs. Running backend Debug session89413.

Gmail SMTP local testing: optional GmailSmtp email provider using built-in STARTTLS smtp.gmail.com587, Development-only/explicit Enabled flag, one strictly validated approved inbox, App Password in User Secrets via scripts/configure-gmail.ps1 hidden prompt. Setup does NOT enable or send. ACS default and Teams preserved; no new packages.169tests pass including11SMTP message safety/disabled environment cases; configuration script AST passes; no credentials configured and no email sent. docs/GMAIL-LOCAL-TEST.md explains explicit enable/restart, eligible preexisting queued mail, retry exhaustion and stop. Google official SMTP/App Password docs verified.

Error recovery and presentation: new typed api-error mapper, bounded HTTP timeouts (30s normal/120s upload inactivity), clear status-specific UI, in-card login errors, Check connection/readiness recovery, safe session expiry and acknowledged logout, conflict forms preserved until explicit reload. No automatic mutation replay. Backend safe ProblemDetails with trace IDs,429Retry-After,SQL503,badrequest413 and cancelled-request handling.170backend tests+6frontend mapper tests pass, production build no warnings, browser502/400/401/429/500+recovery/conflict/logout checks pass. scripts/start-dev.ps1 waits readiness and starts/reuses backend before Angular; tested with existing Angular, backend runs hidden logs.local/logs (no exec session). Single presenter-ready text file PRESENTATION-DRAFT.txt covers12slides,techstack/roles/architecture/demo/actual gaps, no passwords. Gmail remains unconfigured/disabled; no emails sent. Changes remain local/uncommitted.

LAN sharing and dark sidebar: navy102644sidebar,white logo viaCSSfilter, readableactivehover/profile states and mobile signout. Built UI and singleAPI host now listens localhost7443 AND Wi-Fi172.20.2.143:7443; AllowedHosts/PublicOrigin set in per-process LANlauncher, no source hardcodedexposure. Existingbackend7412stopped; hiddenPowerShellstart-lan process21608 launches singlebackend with logs.local/lan. New scripts setup-lan/start-lan/enable-lan-firewall;30daylocalCArootandIPvalidleafPFXprivate under.local/lan withDPAPIencryptedpasswordxml; shareonlypublic.cer. Firewall rulePolarisCar-LanHttps7443 successfullyenabled viaUAC,Wi-Fiinterface/localaddress/LocalSubnetonly,Anyprofile currentnetworkPublic. RoottrustImport-Certificate onhost awaiting usersecuritydialog(exec35122), not bypassed; config+server prepared independently. NodeHTTPSvalidatedserverchain/SAN using providedpublicCA; browserLANlogin/reload/logout/navymobilepassed ignoringOStrust pending. Teammate device nottested; teammusttrustpublicCA. docs/LAN-SHARING.md and.local/TEAM-WIFI-ACCESS.txt. PublicURLhttps://172.20.2.143:7443; subnet guestisolation may require networkadmin.
