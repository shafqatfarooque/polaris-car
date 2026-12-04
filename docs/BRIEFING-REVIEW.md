# Briefing deck review

Reviewed all 14 slides by text extraction and rendered-page inspection. Source: briefing-deck/CAR-in-a-Day-Briefing-Deck.pdf. Compared with six Markdown documents, all 20 seed CSV records and the supplied verbal transcript. This records requirements, not completed implementation.

| Slide | Subject | Consequence for our design |
| --- | --- | --- |
| 1 | Product and stack | CAR is manufacturing Corrective Action Request management; .NET 10, Angular 20+, local run, synthetic data. |
| 2 | Delivery goal | Integrated guarded workflow, evidence, email/Teams, audit and dashboard; three parallel streams. Local app does not mean external integrations are forbidden. |
| 3 | Ten MVP capabilities | Include owner/approver assignment, filters, sign-in, roles, repeatable setup and protected import of 20 snapshots. Hosted deployment, CI/CD and full 8D are out of scope. |
| 4 | Roles and transitions | Match T1–T8; final states cannot reopen; stale edits rejected. Roles inherit capabilities but resource ownership remains relevant. Signed-in users with no CAR role get 403. |
| 5 | Attachments | Written baseline: 25 MB each, 20 per CAR; JPG/PNG/HEIC/PDF/DOCX/XLSX/PPTX/TXT/CSV. Check extension and contents. GUID storage, encrypted at rest, authorised API download, soft deletion, audit and final-state read-only. Clarify verbal simplification. |
| 6 | Notifications | Open: owner/approver; verification: approver; reject: owner; close/cancel: initiator/owner; reassignment: new owner. Teams cards for open/close/cancel. Due-soon once 3 days before; overdue daily at plant time, High/Critical also approver, plus Teams digest. Same-transaction outbox, retry, dedup, safe content, test redirect. At-least-once delivery, not exactly once. |
| 7 | Seed import | All 20 status counts match parsed CSV. Preserve numbers through 0020; protected developer bootstrap, not public API. Re-import overwrites nothing, reports conflicts, creates no notifications. Audit initial field values as seed import, no invented history. Plant-local due dates, UTC timestamps and controllable clock. Users/credentials provisioned separately. |
| 8 | Fixed and flexible rules | Authenticate all /api routes; public login outside /api. Server role and workflow checks, accessibility, tests. Layout and endpoint shapes are flexible. Boundary tests include 25 MB, 20 files and due date today. |
| 9 | AI accountability | Approved-tool decision, second-person review for sensitive changes, AI disclosure, explain generated code. No credentials or real operational data in prompts. |
| 10 | Done and scope reduction | HTTPS, roles, history, attachment validation, outbox/redirect, tests, Application Insights, health endpoint, seed importer and README are completion evidence. Ordered cuts: charts, filters, Teams digest, due-soon, Teams posts, reject path. Do not cut auth, audit, file validation, dev redirect or local run. Record cuts honestly; they are not full compliance. |
| 11 | Live demo | Initiator creates/attaches/opens; reject invalid uploads; owner works; approver rejects then closes; show audit/dashboard/reminders/telemetry/health/tests. PDF evidence example conflicts with verbal image/CSV simplification: ask SME. |
| 12 | Evaluation evidence | Provide read-only repository access as directed. Deadline code, tests, PRs and live local demo are evidence. Judges confirm scores; do not deploy just for evaluation. |
| 13 | Seven gates | Auth/secrets/synthetic data caps 40; audit/recipient safety caps 50; build/tests cap 60; repeatable local setup cap 70. Lowest failed cap applies. No weakened tests or special evaluation behaviour. |
| 14 | Scoring | Product/workflow 25, security/data 25, testing 20, delivery/operations 15, demo 15. The transcript's 70/30 shorthand is not the precise written breakdown. Individuals must explain implementation, trade-offs and tests. |

## Verified seed baseline

20 unique CAR numbers; 7 user aliases; 2 plants. Draft 2, Open 3, Containment 3, RootCauseAnalysis 3, CorrectiveAction 3, Verification 2, Closed 2, Cancelled 2. On 4 December 2026, 6 nonfinal records are overdue. Seed timestamps and snapshot states must be preserved; no historical transitions or evidence files are supplied.

## Changes incorporated into the initial design

- Draft owner, approver and due date may be null until opening.
- Preserve cancellation reason and UTC timestamps; attachment metadata includes hash and deletion audit details.
- Add protected, idempotent snapshot import with allocator reconciliation and no notifications.
- Include Application Insights, liveness/readiness checks and explicit migration setup in delivery design.
- Keep the main HTML paper-ready; put source comparison details here.

## Decisions still requiring confirmation

1. Attachments: exact allowed image types and count after the verbal simplification.
2. Teams scope and approved ACS/Teams/Application Insights resources; logging simulated messages does not prove delivery.
3. Role inheritance interpretation for work-stage transitions when an Approver is not the assigned owner.
4. Plant timezone and byte interpretation of the 25 MB limit; record and test the agreed boundaries.

The exact supplied slide deck is now reviewed. A separate Excel workbook was not present in the extracted package; the seed is data/car-seed.csv.
