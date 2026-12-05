# Local startup

For a fresh teammate clone, follow [team setup and Copilot prompt](docs/TEAM-SETUP.md). It includes prerequisite installs, `scripts/setup-dev.ps1`, SQL setup, and separate HTTPS Angular/backend terminals. Local secrets and databases are not transferred by Git.

Run from C:\Projects\hackathon\polaris-car:

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
dotnet run --project src/Car.Api --no-launch-profile --urls https://localhost:7443
```

Open https://localhost:7443 . The compiled Angular UI is served by the API.

Trust the local certificate through the standard developer command if your browser reports it untrusted:

```powershell
dotnet dev-certs https --trust
```

Named logins: alex.morgan@acme.test (Initiator), sam.taylor@acme.test (Owner), jordan.lee@acme.test (Approver). Their private password is in `.local/NAMED-USER-ACCESS.txt`. Original seed aliases remain available. The generated demo password is stored locally as Bootstrap:Password in User Secrets, not Git. To view it on your own terminal:

```powershell
dotnet user-secrets list --project src/Car.Api
```

That command also displays the signing key: do not share the output or screenshots. No registration is exposed.

## Repeat setup

```powershell
dotnet tool restore
dotnet restore
dotnet tool run dotnet-ef database update --project src/Car.Infrastructure --startup-project src/Car.Api
```

Bootstrap is developer-only and requires CAR_BOOTSTRAP_PASSWORD supplied locally. Do not change the existing seeded password by re-running import; existing users are preserved.

```powershell
$env:ASPNETCORE_ENVIRONMENT='Development'
# Set CAR_BOOTSTRAP_PASSWORD locally without committing it.
dotnet run --project src/Car.Api --no-launch-profile -- --bootstrap
```

Build frontend: cd src/Car.Ui; npm ci; npm run build. Output goes to Car.Api/wwwroot and is ignored by Git. Run tests from root: dotnet test.

## Verified on this machine

- .NET10.0.404 solution builds without warnings/errors.
- 132 automated tests pass (Release).
- SQL Server PolarisCar migration applied; 20 snapshots imported with seed-import history and no notification sends.
- HTTPS login returns JWT; protected me/list/dashboard return 200.
- Anonymous existing and unknown /api paths return 401.

## Current local access

Frontend and backend: https://localhost:7443 . SQL Server: `.\SQLEXPRESS`, Windows authentication, database `PolarisCar`. See [local services](docs/LOCAL-SERVICES.md).

The HTTPS development certificate is now trusted. The clean login uses the official Polaris logo. Named demo access is in the ignored local files `.local/NAMED-USER-ACCESS.txt` and `.local/DEMO-ACCESS.txt`; this avoids displaying the JWT signing key. CAR creation stays behind sign-in.

## Remaining verification

Teams SDK adapter is implemented but disabled without approved resources. ACS, Teams and Application Insights require approved configuration and real provider verification; the user confirmed resources are unavailable. See [external setup](docs/EXTERNAL-SERVICE-SETUP.md). Deeper file-content validation and broader attachment/reminder/outbox integration tests remain. Upload rollback cleanup is implemented and encrypted stream boundary/tamper/seek tests pass. See [actual implementation status](docs/IMPLEMENTATION-STATUS.md).

PRs contain AI-assisted code and require human review. No fabricated timestamps/reviews. Deployment remains local.

Database table/column alignment is applied through `AlignDatabaseWithDesign`; original data was backed up and verified unchanged. See [database design alignment](docs/DATABASE-DESIGN-ALIGNMENT.md). Identity tables retain their documented AspNet naming.
