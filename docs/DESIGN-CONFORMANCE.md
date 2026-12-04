# Verification against DESIGN-PHASE.html

Baseline: the existing DESIGN-PHASE.html selected by the repository owner on 4 December 2026. It is not rewritten to match implementation. Review covers all six phases and distinguishes implementation from completed acceptance.

## JWT: verified

- Public POST /auth/login uses ASP.NET Core Identity password hashes, account lockout and per-address throttling.
- Successful login issues an HS256-signed JWT with actor ID, display name, application roles, token ID and a 30-minute expiry. Signing material comes from local secret configuration.
- JWT bearer validation checks signature, issuer polaris-car, audience polaris-car and expiry, with 30 seconds of clock tolerance. No secrets are placed in claims.
- Every /api route requires authentication; controller policies require a CAR role. The authenticated catch-all protects unknown API routes too.
- Angular stores the token only in service memory, sends Authorization: Bearer through its central API service, and clears it at logout. No localStorage or sessionStorage token persistence. The design mentions an interceptor; the implementation uses the API service for the equivalent header attachment.
- Same-origin frontend/API run over trusted localhost HTTPS. There is no Entra/AD end-user login and no public registration. SQL Windows authentication and optional Azure service credentials are backend service concerns, not user sign-in.
- Direct integration tests verify expired, wrong-issuer, wrong-audience, wrong-signature and unsigned tokens return 401. A correctly signed token preserves actor/role and returns 200; no-role access returns 403. Real database-password login is also verified with the named accounts.

## Six-phase comparison

| Phase | Matches the design | Gaps or recorded implementation differences |
| --- | --- | --- |
| 1 Scope | Local .NET10/EF10, Angular22, SQL Server; three roles; create/assign/work/verify; audit/evidence/dashboard; protected seed import | Actual email, Teams and telemetry cannot be demonstrated without approved resources. No hosted deployment or extra business roles |
| 2 Workflow | T1-T8, required fields, creator-only Draft edit/open, inherited capabilities, final-state rules, rowversion, server allowed actions | Corrected the earlier unassigned-Approver override to follow this design: investigation and T2-T5 require assigned-owner identity. Any Approver may verify/close/reject/cancel/reassign. Broader concurrent-write endpoint tests remain |
| 3 Architecture/security | Angular -> HTTPS/JWT -> API/services/domain -> EF/SQL; private encrypted store; transactional outbox; worker retries; safe test routing; OpenAPI, ProblemDetails, health and telemetry wiring | API service attaches token instead of interceptor. Stronger image/PDF/HEIC/Office validation and comprehensive outbox/reminder/attachment integration tests remain. Provider integrations are configuration-dependent |
| 4 Database | Identity users/roles/grants; CARs; history; attachment metadata; outbox; idempotency; user foreign keys; unique numbers; SQL rowversion; sequence; required indexes; private file bytes outside SQL | Identity uses string-form GUID IDs. Database alignment migration now adds FieldName/FromStatus/ToStatus and field-level change auditing, explicit operation-scoped idempotency with stored creation outcome, outbox event metadata, IsActive and SQL enum CHECK constraints. Original historical snapshot rows are preserved. Identity GUID-form string keys remain a documented physical representation choice. Seed conflict comparison needs improvement |
| 5 Screens/API | Standalone login, dashboard/list, create/edit, work/transitions, evidence panel and read-only history. /auth/login outside /api. Server input/permission/version checks, idempotent create, documented errors | Offline checkbox is a requested demo UI control, not JWT security or real bot protection. Comprehensive browser permission/keyboard/error-path checks remain |
| 6 Delivery/tests | Solution builds; production UI builds; automated domain/security/storage/Teams tests; browser smoke checks; runbook and requirement reviews | Team names/sign-off and second-person review remain pending. Full tests described by this phase are not all implemented. Direct main publication was requested by the owner; this is not a claim of human review |

## Actual verification for this publication

- dotnet test tests/Car.Tests/Car.Tests.csproj -c Release: 136 passed, zero failed, zero skipped.
- npm --prefix src/Car.Ui run build: passed without warnings.
- Named-account browser sign-in and Owner/Approver selectors: passed.
- API/database readiness: 200 on the local machine.
- No claim that every design acceptance item is complete. Remaining gaps above stay visible after publication to main.

User-requested extension after baseline verification: separate Account.Administrator permission and Accounts screen, protected by server-side role authorization. It does not alter the three CAR business roles or grant administrator rights to Approvers. Browser create-account and four-role login checks passed. Main publication is owner-authorised, not an assertion of second-person review.

Database alignment is now applied and verified; see DATABASE-DESIGN-ALIGNMENT.md for before/after findings, preservation evidence, actual Identity table mapping and154passing tests.
