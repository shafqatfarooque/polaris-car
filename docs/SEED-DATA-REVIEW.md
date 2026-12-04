# Seed data verification

Source: data/car-seed.csv. Reviewed all 20 rows and 20 columns on 4 December 2026.

## Verified counts

| Status | Count |
| --- | ---: |
| Draft | 2 |
| Open | 3 |
| Containment | 3 |
| RootCauseAnalysis | 3 |
| CorrectiveAction | 3 |
| Verification | 2 |
| Closed | 2 |
| Cancelled | 2 |

Severity: Low 5, Medium 8, High 5, Critical 2. No duplicate CAR numbers. Seven distinct synthetic user aliases. Two plants. Overdue nonfinal records on 4 December 2026: 0005, 0006, 0007, 0008, 0009, 0014 (6 total). Closed and Cancelled are excluded even with past due dates.

## Model and import consequences

- Draft 0019 has no owner, approver or due date: these columns must be nullable until opening.
- Empty current-stage fields are legitimate while work is in progress; require the stage evidence when leaving that stage, not simply because the snapshot has reached it.
- Preserve CancellationComment, CreatedAt and ClosedAt, plus every other supplied field.
- Map synthetic Initiator/Owner/Approver aliases to application users and roles. Aliases are not credentials or deliverable mailboxes.
- Credentials are provisioned separately through approved local setup; no committed passwords.
- These rows are snapshots, not a historical event log. Do not invent prior changes, attachment evidence or notification deliveries.
- Import is repeatable: unique Number, insert missing records, skip existing without overwriting, add seed-import audit entry, no notifications.
- Number generation must reserve imported numbers through 0020 and remain safe under concurrent creates. Never use MAX + 1 for normal requests.
- Use a controllable date/time source for overdue and reminder tests. Today is not the CSV creation date.
- CSV is seed/bootstrap input. A user-facing import screen is not required. Evidence CSV uploads are a separate feature.
- Attachment rows need content hash, private storage reference, upload/deletion metadata and per-CAR limits.

## Remaining source questions

- Build plan references ../README.md seed notes, but that README was not included in the archive. Import behaviour above follows the build-plan Definition of Done and preserves snapshots conservatively.
- Live briefing reduces attachments to images/CSV and specifies JWT login. Confirm exact image formats and file count (written 20; transcript sounded like 25).
- Written requirements include Teams and Application Insights. Verbal silence does not remove them; obtain an explicit approved scope change if they are deferred.
- Clarify Approver inheritance versus transition-table assigned-owner wording.

Verification scope: six Markdown documents have been consulted; CSV parsed and all rows read. All 14 briefing PDF slides have now been extracted and visually inspected; see BRIEFING-REVIEW.md. Design is proposed, not SME-approved or implemented.

