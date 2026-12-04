# Phase 4 database alignment

Audit before changes, 4 December 2026: live SQL has23 CARs,53 history rows,14 users,32 outbox rows and3 idempotency rows. Original20 seed snapshots remain. Source baseline is DESIGN-PHASE.html Phase 4 and audit design in Phase 6, not a rewritten diagram.

## Findings and planned correction

| Design item | Before | Correction |
| --- | --- | --- |
| Users/Roles/UserRoles | AspNetUsers/AspNetRoles/AspNetUserRoles plus support tables | Keep Identity naming, explicitly permitted in Phase 4. Never replace password/role tables merely for display |
| Identity key | GUID-form strings in nvarchar450 | Preserve existing Identity keys and references; .NET Identity string-key representation is a documented implementation choice, not a new user identity |
| IsActive | Missing | Add true by default; deny inactive account login without deleting referenced users |
| CARs | Cars with expected business fields/FKs/rowversion | Preserve name; add planned enum check constraints and4000 character stage-field limits |
| CarHistory | History; full snapshots only, no field/status columns | Rename to CarHistory; add FieldName, FromStatus, ToStatus and field-diff auditing for new edits; preserve original snapshot rows |
| Attachments | StorageKey column | Map private GUID storage key to planned StoredKey column; bytes and API contract unchanged |
| NotificationOutbox | Outbox; Recipient/PayloadJson; no EventId/EventType | Rename, map RecipientKey/SafePayloadJson; add event fields and derive existing metadata from stored safe payload/dedup keys |
| IdempotencyRecords | Idempotency; implicit create-only operation | Rename; add Operation/CreatedAtUtc/StoredOutcome and unique(UserId,Operation,Key); preserve current create/retry behavior |

Use a reviewed additive/rename EF migration, never drop/recreate business tables or reset users. Take a SQL backup and record original rows before applying. Existing aliases/accounts/roles, IDs, password hashes, CAR numbers, rowversions, historical payloads and evidence files must remain intact. The exact ER names Users/Roles are logical names; the source design itself permits AspNet* tables. SQL Server matching is case insensitive, so Cars and CARs identify the same table.

## Applied result

Migration `20261204084546_AlignDatabaseWithDesign` was reviewed and applied to the existing PolarisCar database. The initial scaffold attempted drop/create for renamed entities; it was replaced before execution with explicit table/column/index/constraint renames plus additive columns. The upgrade contains no DROP TABLE, CREATE TABLE, TRUNCATE or DELETE. It checks stage-field lengths and existing idempotency CAR references before changing anything. Downgrade preserves tables and refuses incompatible operation-scoped keys; as usual, it removes the newly added metadata columns, so backup is required before downgrade.

A native SQL COPY_ONLY backup with CHECKSUM was completed and RESTORE VERIFYONLY succeeded before migration. The private backup path and original row fingerprints are in ignored .local/database-design-baseline.json. No backup, hashes, credentials or private payload files are committed.

After applying, a complete ordered-JSON comparison of all original columns proved unchanged values in:23 Cars,53 CarHistory,14 AspNetUsers,4 AspNetRoles,12 AspNetUserRoles,0 Attachments,32 NotificationOutbox and3 IdempotencyRecords. This includes original IDs, CAR fields, rowversions, audit snapshots, password hashes, role grants, retry state and request hashes. The worker was stopped during migration/preservation verification. A later workflow smoke check intentionally created CAR-2026-0024 and new audit/outbox rows.

Current business tables:

```text
dbo.Cars
dbo.CarHistory
dbo.Attachments
dbo.NotificationOutbox
dbo.IdempotencyRecords
```

Identity remains:

```text
dbo.AspNetUsers          = Users
dbo.AspNetRoles          = Roles
dbo.AspNetUserRoles      = UserRoles
dbo.AspNetUserClaims / AspNetRoleClaims / AspNetUserLogins / AspNetUserTokens
```

The extra Identity tables support the framework; `__EFMigrationsHistory` records applied schema versions. They are expected and are not extra business modules. The design's Users/Roles labels are explicitly logical, not instructions to remove framework tables.

## Columns and behavior

- CarHistory now includes FieldName/FromStatus/ToStatus. New edits write actual field old/new JSON values, sharing actor/time/ChangeSetId across one business action. Transitions capture previous/next status. Attachments/comments use labelled event metadata. Creation and original seed/import history retain complete initial snapshots. Existing historical snapshot rows are labelled Snapshot and are not rewritten into invented historical field events.
- NotificationOutbox now includes EventId/EventType, RecipientKey and SafePayloadJson. Existing event IDs/types are derived from existing dedup keys and safe payloads; no notifications are newly queued by migration. New CAR events and daily digest populate explicit event metadata.
- IdempotencyRecords now includes Operation, CreatedAtUtc and StoredOutcome; the unique key is UserId+Operation+Key. Existing records retain their CAR references; historical CreatedAtUtc is taken from the referenced CAR and historical StoredOutcome contains that existing CAR ID, not a fabricated old HTTP body. New creates store the actual creation response after SQL assigns rowversion, inside the same transaction. Retry semantics remain 200 for the same request and 409 for a changed payload.
- Attachments.StoredKey maps the same private GUID key; no files were renamed or exposed.
- AspNetUsers.IsActive defaults true. Inactive accounts cannot obtain a new token. Existing JWTs expire normally; this is not an immediate token-revocation system. Referenced users are retained, not deleted.
- CAR stage texts are bounded to4000 characters; enum CHECK constraints enforce Source, Severity and Status. Existing data passed the preflight and no stage text was truncated.

## Key representation decision

The design illustrates Users.Id as uniqueidentifier. ASP.NET Core Identity currently stores GUID-form IDs as string keys (`nvarchar(450)`) and all existing foreign keys use the same type. This implementation choice is retained deliberately; converting every Identity/actor key would add risk without changing identity semantics. It is documented rather than described as an exact physical match. Cars/history/attachment/outbox/idempotency row IDs are SQL uniqueidentifier. User/role junction keys remain composite as designed.

## Verification

- 154 automated tests pass,0 failed,0 skipped, including schema mappings, operation-scoped uniqueness, restrictive FKs, no-drop migration operations, field audit/status transitions and existing workflow/security cases.
- Backend build and Angular production build pass without warnings.
- EF reports no pending model changes after the applied migration.
- Live SQL/JWT create, idempotent retry, guarded stages, closure, history and forbidden actions pass for CAR-2026-0024.
- The history API and browser show specific field/status changes. Newly persisted creation outcome contains Draft and a real rowversion; no blank EventId/EventType exists in the outbox.
- Inactive administrator login returns 401; the account was restored to its original active state afterward.
- DBCC CHECKCONSTRAINTS returned no violations, and no foreign key is disabled or untrusted.
- Desktop/mobile dashboard checks pass. No original seed/PDF/design document was edited to hide differences.

SQL inspection: docs/inspect-database.sql. Current migration commands remain in README/RUN-LOCAL. Refresh the SQL Server Tables node in VS Code to see renamed business tables.
