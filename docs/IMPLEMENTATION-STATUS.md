# Delivery tracker

All items below are pending until verified. Use the PDF and docs/02 requirements as acceptance sources.

1. Foundation: .NET 10 solution, SQL provider, Angular shell, test projects.
2. Domain: complete T1-T8 matrix, role/ownership checks, notification rules and evidence validation tests.
3. Persistence: SQL migrations, append-only audit, concurrency, numbering and seed import.
4. Identity/API: JWT sign-in, default authentication, DTOs/OpenAPI, CAR/list/dashboard/history.
5. Evidence: streamed private encrypted storage, upload/download/remove rules and integration tests.
6. Notifications: transactional deduplication, retries/reminders, safe content, test redirect, provider adapters.
7. Angular: login, dashboard, list/filters, create/detail/stage edits, evidence/progress, history and errors.
8. Verification: builds, required automated tests, seed repeatability, HTTPS browser flow, runbook/demo and PRs.

External dependencies: approved ACS Email resource, Teams bot/channel configuration and Application Insights resource. No live notification tests. Human review required before sensitive changes are merged.
