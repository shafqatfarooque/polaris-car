# Briefing deck acceptance review

Reviewed 4 December 2026 against the actual 14-page briefing-deck/CAR-in-a-Day-Briefing-Deck.pdf, including extracted text and rendered pages. This is an implementation audit, not an organiser approval or score.

## Accounts requested by the user

All three are synthetic Acme Rockets identities, use the required @acme.test domain, and were created through ASP.NET Core Identity with hashed passwords and administrator-assigned roles. Actual HTTPS login and /api/v1/me were verified for each.

| Name | Login | Role | Purpose |
| --- | --- | --- | --- |
| Alex Morgan | alex.morgan@acme.test | Car.Initiator | Create and edit own Drafts; open; view CARs |
| Sam Taylor | sam.taylor@acme.test | Car.Owner | Initiator capabilities plus work on assigned CARs |
| Jordan Lee | jordan.lee@acme.test | Car.Approver | Inherited capabilities plus verify, close, reject, cancel, reassign |

The generated password is only in ignored .local/NAMED-USER-ACCESS.txt and .local/DEMO-ACCESS.txt. The supplied seed aliases remain unchanged so seeded ownership/history is preserved. Sam initially has no assigned seed CARs; assign a newly created CAR to Sam for the demo. No public registration or role-selection endpoint was added. There is no fourth administrator business role in the PDF; provisioning is an explicit Development-only command.

## Every slide

| Slide | Requirement | Current evidence | What remains |
| --- | --- | --- | --- |
| 1 | Local .NET 10, Angular 20+, synthetic CAR product | .NET 10 / EF Core 10; Angular 22; local HTTPS and SQL Server; synthetic data | Overall completion depends on the gaps below |
| 2 | Integrated workflow, evidence, audit, dashboard, demonstrated email/Teams | Working API/UI and SQL role-flow checks; local private encrypted evidence; outbox and adapters | Approved external resources are unavailable; actual email and Teams delivery cannot be demonstrated |
| 3 | Ten MVP features, repeatable local import | CAR fields, assignments, workflow, evidence endpoints, audit, list/dashboard filters, sign-in, local run, 20 supplied snapshots | Notification/reminder delivery and comprehensive acceptance tests remain; importer conflict reporting needs improvement |
| 4 | T1-T8, role inheritance, required fields, final states, concurrency | Domain matrix covers all 64 status pairs, wrong roles and missing fields; real Draft-to-Closed HTTP run; optimistic rowversion and reload errors | Real HTTP reject/cancel/reassign and concurrent-write/race scenarios need complete automated integration coverage. Assigned-owner checks now follow the user-selected DESIGN-PHASE.html baseline; the superseded override is recorded in the decision log |
| 5 | 25 MB, 20 files, type+content checks, encrypted GUID storage, authorised download, soft deletion, audit, progress | Allowed formats and size/count enforcement; private authenticated encrypted chunks; stream boundary/tamper/seek tests; UI upload progress; authorised API; final-state guards | JPEG/PNG/HEIC/PDF validation is still largely signature-based. Office checks ZIP entries and XML but needs deeper package validation. Full endpoint 20/21-file, upload rollback/race and 25 MB under-60-second acceptance tests remain |
| 6 | Correct event recipients, safe content/link, atomic outbox, dedup, retry, test redirect, timed reminders | Recipient and payload unit tests; mandatory email redirect; configured test Teams conversation; official Agents SDK; retry worker; TimeProvider reminder job. Teams cards now include CAR links | Real ACS/Teams delivery unavailable. Full database tests for atomic rollback, dedup/retry/reminders and plant-time boundaries remain; exhausted rows need an explicit safe admin recovery procedure |
| 7 | Exactly 20 supplied snapshots, number reconciliation, protected repeat import, conflicts, seed audit, UTC/plant dates, separately provisioned users | SQL contains original 20 snapshots plus 2 synthetic workflow checks; seed-import history; protected Development bootstrap; number sequence starts beyond seed; named users provision separately with repeat preservation | Existing importer reports preservation without actual field-level conflict comparison. Isolated repeat-import/no-notification tests and clearer separation of seed-user provisioning from import remain |
| 8 | Application-managed roles, no anonymous /api, server rules, audit, synthetic data, accessibility, unit+integration tests | Anonymous API and no-role tests; domain workflow tests; JWT auth; OpenAPI; labelled forms; keyboard focus styles; text status labels; local-only | Authenticated attachment-denial cases and endpoint transaction/concurrency tests need expansion; broader keyboard/screen-reader checks remain. The requested offline checkbox is only a demo UI check, not real bot protection |
| 9 | AI disclosure, author ownership, second-person sensitive review, small PRs, approved tooling | Existing draft PRs and decision log; no automated merges | Latest local work is uncommitted. Must split into reviewable changes with AI disclosure and obtain real second-person review. Organiser approval of the chosen AI tool is not established; do not invent it |
| 10 | Eleven definition-of-done items | Local HTTPS, three-role flow, history, encrypted evidence, outbox, tests, health and supplied seed import work | Application Insights live evidence unavailable. Full tests and current implementation are not on main. Root README was incomplete and is updated with local setup. File validation and integration-test gaps prevent full completion |
| 11 | Eight-step live demo | Sign-in, workflow, history/dashboard, local health, build/tests verified | Rehearse photo/PDF uploads, reject-and-rework, cancel/reassign, oversize/disallowed uploads, fake-clock reminders. Actual test-mailbox/channel and Application Insights steps remain blocked by missing resources |
| 12 | Evidence from deadline commit, repo access, local demo and tests | Source, test suite, existing draft PRs and local app are available | Latest changes need commits/review; deadline and evaluation access are organiser-controlled. No deadline/score/approval is fabricated |
| 13 | Seven gates; no hidden evaluation behaviour or leaked secrets | Authentication and synthetic-data controls exist; local readiness returns 200 | Cannot certify every gate: comprehensive audit/notification checks remain, Git-history secret review is not completed, and latest working code/tests are not merged to main |
| 14 | Product25/security25/testing20/delivery15/demo15; individual explain-the-code | Implementation and this evidence review support discussion | Judges assign scores. Remaining file checks, tests, delivery/telemetry evidence, reviewed PRs and rehearsal affect readiness; no score is claimed |

## Slide 11 rehearsal checklist

1. Alex creates the synthetic weld-porosity CAR, assigns Sam and Jordan, uploads a synthetic photo, opens it. Core creation/role flow is verified; photo-upload rehearsal and real messages pending.
2. Reject a 30 MB file and an executable through the upload endpoint. Stream size/type unit tests pass; full HTTP demo still to be recorded.
3. Sam records containment, root cause and action plan, attaches a synthetic PDF, submits to verification. Work-stage HTTP flow verified using original seed-role accounts; new named-account end-to-end rehearsal pending.
4. Jordan rejects with a comment, Sam updates, Jordan verifies and closes. Reject is domain-tested; full HTTP reject-and-rework rehearsal pending.
5. Show history and dashboard. Both work locally; browser dashboard check passes.
6. Advance a controlled clock in tests to show due-soon/overdue dedup and plant-time rules. Worker exists; integration test coverage pending.
7. Show readiness and documented setup. Health passes; Application Insights and provider dependencies require approved resources.
8. Run tests. Latest run: 121 passed, zero failed, zero skipped; .NET Debug, 4 December 2026. This count includes unit and endpoint/security tests, not complete acceptance coverage.

## Gates: evidence, not a passing declaration

| Gate | Evidence / limit |
| --- | --- |
| G1 Auth and roles | Anonymous API/no-role tests and real role-denial checks pass; expand attachment endpoint cases |
| G2 No committed secrets | User Secrets and ignored local credential files used; full history scan still outstanding |
| G3 Synthetic data | Supplied Acme Rockets snapshots and fictional named @acme.test users; official Polaris branding is presentation only |
| G4 Every change audited | Atomic SaveChanges and append-only history guard; comprehensive rollback/concurrency tests remain |
| G5 Test-only recipients | Mandatory email redirect and configured Teams test conversation; no real sends attempted |
| G6 main builds/tests | Working branch tests pass; main has not received reviewed implementation, so gate cannot be claimed |
| G7 Repeatable local run | Existing machine works and docs cover setup; clean-machine setup has not been independently verified |

## Prioritised remaining work

1. Strengthen image/document validation, then verify real upload/count/size/final-state/concurrency endpoint boundaries.
2. Add isolated SQL Server tests for atomic audit/outbox/idempotency, notification retries/dedup and fake-clock reminders.
3. Complete seed conflict comparison and repeat-import tests without altering supplied snapshots.
4. Rehearse all slide-11 paths with the named accounts, including reject/rework/cancel/reassign and evidence.
5. Configure approved ACS, Teams and Application Insights resources when available; demonstrate delivery and telemetry honestly.
6. Split/push reviewed PRs with AI disclosure; merge only after actual human review; rerun build/tests on main.

The app is a working local implementation. It is not yet fully compliant with every briefing acceptance item.

Subsequent design verification: user selected DESIGN-PHASE.html as the publication baseline. JWT negative/positive cases and stricter assigned-owner tests bring the suite to132passing tests. See DESIGN-CONFORMANCE.md for current conformance and publication status.
