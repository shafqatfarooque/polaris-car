# Polaris CAR

For a fresh teammate clone, follow [team setup and Copilot prompt](docs/TEAM-SETUP.md). It includes prerequisite installs, `scripts/setup-dev.ps1`, SQL setup, and separate HTTPS Angular/backend terminals. Local secrets and databases are not transferred by Git.

Corrective Action Request management for the supplied CAR-in-a-Day use case. Angular 22, ASP.NET Core / EF Core 10, local SQL Server. Synthetic Acme Rockets data only. No hosted deployment.

## Open the existing local application

https://localhost:7443 serves both the frontend and backend. SQL Server is `.\SQLEXPRESS`, database `PolarisCar`, Windows authentication. The VS Code connection is named **Polaris CAR Local**. Health: `/health`; SQL/storage readiness: `/health/ready`.

| Synthetic user | Login | Application role |
| --- | --- | --- |
| Alex Morgan | alex.morgan@acme.test | Car.Initiator |
| Sam Taylor | sam.taylor@acme.test | Car.Owner |
| Jordan Lee | jordan.lee@acme.test | Car.Approver |

The private generated demo password is in `.local/NAMED-USER-ACCESS.txt` on this machine; it is ignored by Git. Accounts do not self-register or choose roles. Supplied initiator-a/owner-a/approver-a aliases remain for existing seed ownership. Only Initiators create CARs. Owners work on assigned CARs. Approvers review and oversee CARs, and may perform owner work when assigned. Lists and dashboard totals are scoped to the signed-in role and record ownership.

## Prerequisites

Windows with .NET SDK 10 (pinned in global.json), Node/npm compatible with the Angular lock file, SQL Server Express with the local Windows user permitted to create/use the database, and a trusted localhost development certificate. Installed machine baseline: .NET10.0.404 and Node26/npm11. The build does not require Docker or hosted services.

## Build and run

From the repository root:

```powershell
dotnet tool restore
dotnet restore --locked-mode
npm --prefix src/Car.Ui ci
npm --prefix src/Car.Ui run build
dotnet dev-certs https --trust
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project src/Car.Api --no-launch-profile --urls https://localhost:7443
```

The Angular production output is served from Car.Api/wwwroot. There is no separate frontend server required. Browser requests use a Secure, HttpOnly session cookie with an eight-hour sliding inactivity timeout. Refreshing the page restores the session. JWT authentication remains available for API clients. Evidence uploads support up to 20 MiB (20,971,520 bytes) per file and 20 active files per CAR.

## First database setup and secrets

Configure a random `Jwt:SigningKey` of at least 32 bytes using local .NET User Secrets or environment variables. Do not commit it. The connection string defaults to the local SQL Express PolarisCar database; configure `ConnectionStrings:CarDb` privately if a different local instance is needed.

Apply the reviewed migration explicitly; startup does not change the schema:

```powershell
dotnet tool run dotnet-ef database update --project src/Car.Infrastructure --startup-project src/Car.Api
```

Set `CAR_BOOTSTRAP_PASSWORD` privately in the current process and import the supplied snapshots:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project src/Car.Api --no-launch-profile -- --bootstrap
```

Bootstrap is Development-only. It provisions the supplied aliases, preserves the original 20 numbers/values, reconciles the sequence, records SeedImport history, and generates no notifications. Existing snapshots and passwords are preserved. Field-level conflict reporting still needs improvement. New CAR numbers continue beyond CAR-2026-0020.

To provision the three named accounts separately, set `CAR_DEMO_PASSWORD` privately and run:

```powershell
dotnet run --project src/Car.Api --no-launch-profile -- --provision-demo-users
```

This Development-only command preserves existing matching users/passwords and refuses unexpected existing roles; it does not expose registration through HTTP. Never paste passwords or User Secrets output into issues or PRs.

## Verify

```powershell
dotnet test tests/Car.Tests/Car.Tests.csproj
npm --prefix src/Car.Ui run build
```

Close an app process using the same build configuration before rebuilding locked DLLs, or test using the other configuration. The latest run passed 154 tests with none skipped. Tests use fake senders/no live provider sends. See [slide-by-slide acceptance](docs/SLIDE-BY-SLIDE-ACCEPTANCE.md) for evidence and the remaining gaps.

## Storage and integrations

Evidence is private, GUID-named and authenticated/encrypted at rest, with soft-delete metadata and role-checked API download. Windows DPAPI protects persisted DataProtection keys. Configuration and paths are in the local run guide. Keep keys and evidence together when backing up the local app.

Email uses Azure Communication Services with mandatory test-mailbox redirect. Teams uses Microsoft 365 Agents SDK with a configured test conversation. Neither has approved resources on this machine. Application Insights is enabled only with its approved connection string. Delivery and telemetry are not claimed. See [external setup](docs/EXTERNAL-SERVICE-SETUP.md).

## Current limits

Deeper file-content validation, broader SQL endpoint/outbox/reminder tests, external delivery/telemetry checks, full demo rehearsal, and human review/merge are incomplete. The offline login checkbox is a demonstration UI control, not server-side bot detection. Server rate limiting, account lockout, authentication and role checks remain enforced.

See [run guide](RUN-LOCAL.md), [local services](docs/LOCAL-SERVICES.md), and [actual status](docs/IMPLEMENTATION-STATUS.md). Sensitive changes require actual second-person review. This repository contains AI-assisted implementation; no approval or merge is fabricated.

Account administration is now available to the separately provisioned `admin@acme.test` account. See [account management](docs/ACCOUNT-MANAGEMENT.md). Local readable demo passwords are in the ignored access files, not this repository.

Source layout and dependency boundaries: [monolithic architecture](docs/ARCHITECTURE.md). The dashboard now fills the browser window and uses larger, consistent typography.

Database table/column alignment is applied through `AlignDatabaseWithDesign`; original data was backed up and verified unchanged. See [database design alignment](docs/DATABASE-DESIGN-ALIGNMENT.md). Identity tables retain their documented AspNet naming.
