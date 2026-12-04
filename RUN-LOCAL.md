# Local startup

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

Synthetic usernames: initiator-a@acme.test, owner-a@acme.test, approver-a@acme.test (also b/c aliases from seed). The generated demo password is stored locally as Bootstrap:Password in User Secrets, not Git. To view it on your own terminal:

```powershell
dotnet user-secrets list --project src/Car.Api
```

That command also displays the signing key: do not share the output or screenshots. No registration is exposed.

## Repeat setup

```powershell
dotnet tool restore
dotnet restore
dotnet tool run dotnet-ef database update --project src/Car.Api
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
- 101 domain tests pass.
- SQL Server PolarisCar migration applied; 20 snapshots imported with seed-import history and no notification sends.
- HTTPS login returns JWT; protected me/list/dashboard return 200.
- Anonymous existing and unknown /api paths return 401.

## Remaining gaps — not full PDF completion

Teams SDK sender is not implemented; messages stay queued. ACS email adapter and Application Insights need approved configuration and actual delivery/telemetry verification. Certificate trust requires user approval. Automated API/browser, comprehensive file-content and boundary testing remain incomplete. Invalid content may leave inaccessible encrypted orphan files; cleanup needs completion before claiming full attachment acceptance. Do not treat a prefix check as full file validation or use this as a production release.

PRs contain AI-generated code and require human review. No fabricated timestamps/reviews. All deployment remains local.
