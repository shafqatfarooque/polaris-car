# Teammate setup: Windows / PowerShell

Run commands from your own clone of `shafqatfarooque/polaris-car`. Each developer gets a separate local database. `localhost` and `.\SQLEXPRESS` refer to the computer executing the command, not another teammate's computer.

## Why a clone alone does not work

- `global.json` requires .NET SDK 10.0.404 (or a compatible patch). Having only the runtime, .NET 8, or .NET 9 is insufficient.
- Angular 22 requires Node 22.22.3+, 24.15.0+, or 26+. Use the lock file and local Angular CLI; a global `ng` installation is unnecessary.
- Installing SSMS or the VS Code SQL extension does not install the SQL Server database engine.
- SQL databases, User Secrets, passwords, HTTPS certificates, `.local`, `node_modules`, and compiled frontend files are intentionally absent from Git.
- Migrations must run before login. Seed import and named-user provisioning are separate steps.
- The API expects HTTPS on 7443. Angular runs on HTTPS 4200 and proxies `/api/**`, `/auth/**`, and health endpoints to it. HTTP Angular cannot reliably use the Secure login cookie.
- Older source did not enable the proxy in `npm start`, and the EF design-time factory hardcoded SQLEXPRESS. Use the source containing this runbook and its fixes.

## 1. Install missing prerequisites

Run only the commands for tools you lack. Installers may request Windows administrator approval. Do not uninstall a working installation. A corporate proxy may require your IT-approved proxy/certificate configuration.

```powershell
winget install --id Git.Git --exact --source winget
winget install --id Microsoft.DotNet.SDK.10 --exact --source winget
winget install --id OpenJS.NodeJS.LTS --exact --source winget
winget install --id Microsoft.SQLServer.2022.Express --exact --source winget --interactive
```

For SQL Express, finish the installer and create the `SQLEXPRESS` instance with Windows authentication and your Windows account as a SQL administrator. The download launcher alone is not a running SQL instance. If SQL is already installed under another instance name, use that name in setup instead. SSMS is optional:

```powershell
winget install --id Microsoft.SQLServerManagementStudio --exact --source winget
```

Close and reopen PowerShell / VS Code after installation so PATH refreshes. Clone if needed, then enter the repository:

```powershell
git clone https://github.com/shafqatfarooque/polaris-car.git
cd polaris-car
dotnet --version
node --version
npm.cmd --version
Get-Service -Name 'MSSQL$SQLEXPRESS'
```

If that existing service is stopped, start it from an Administrator PowerShell:

```powershell
Start-Service -Name 'MSSQL$SQLEXPRESS'
```

## 2. Set up the local app

Stop the CAR backend and Angular dev server before setup; Windows locks backend DLLs and npm's esbuild executable while they run. From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-dev.ps1 -CheckOnly
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-dev.ps1
```

`-ExecutionPolicy Bypass` applies to this child PowerShell process; it does not change machine policy. Organization policy can still prohibit execution; follow your IT policy if blocked.

The script restores .NET tools/packages and npm packages, creates a random signing key only if missing, stores the selected SQL connection in local User Secrets, trusts/exports the local development certificate, builds both apps, applies existing migrations, imports the 20 synthetic records and creates the three named users. It asks for a hidden local demo password. Choose 12+ characters with uppercase, lowercase, number and symbol. Remember it privately; do not send it to Copilot. Existing users retain their existing passwords on rerun. The script does not provision an administrator or enable external integrations.

Alternate SQL instance:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-dev.ps1 -SqlInstance 'localhost' -Database 'PolarisCar'
```

LocalDB alternative, **only if SQL Server Express LocalDB is installed**:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\scripts\setup-dev.ps1 -SqlInstance '(localdb)\MSSQLLocalDB'
```

LocalDB is a per-Windows-user development engine. Run setup, migrations, backend and SQL tools as the same Windows user. Install it using Microsoft's SQL Server Express installer (Download Media > LocalDB); the script locates the utility, creates the selected instance if absent and starts it. See [Microsoft LocalDB instructions](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb).

## 3. Start the backend: terminal A

Alternatively, start both with one command from the root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/start-dev.ps1
```

This waits for backend readiness before starting Angular. Keep the terminal open. Backend logs are in ignored `.local/logs`; it reuses an existing ready backend and does not stop unrelated processes.

Repository root:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Car.Api --no-launch-profile --urls https://localhost:7443
```

Leave it running. Open https://localhost:7443/health/ready; expect `{"status":"ready"}`. This checks SQL connectivity and writable evidence storage. The compiled Angular app is also available at https://localhost:7443.

## 4. Start Angular with live reload: terminal B

```powershell
cd src/Car.Ui
npm.cmd start
```

Open **https://localhost:4200**, using `localhost` consistently rather than mixing it with `127.0.0.1`. The checked-in serve options use the exported trusted certificate and proxy file. Do not bypass the proxy or hardcode API URLs in Angular. See [Angular's development proxy documentation](https://angular.dev/tools/cli/serve).

Login with the password you chose during setup:

| Username | Role |
| --- | --- |
| alex.morgan@acme.test | Initiator |
| sam.taylor@acme.test | Owner |
| jordan.lee@acme.test | Approver |

Named users start with no assigned CARs: the imported records belong to seed aliases. Alex must create a new CAR and assign Sam and Jordan. An empty scoped dashboard is expected for a fresh named account.

## 5. Connect a SQL tool

SSMS or VS Code SQL Server extension:

| Setting | Value |
| --- | --- |
| Server | `.\SQLEXPRESS`, or the instance selected in setup |
| Authentication | Windows / Integrated |
| Database | `PolarisCar` |
| Encryption | Enabled |
| Trust server certificate | Enabled for this local development instance |

Confirm the actual target with this read-only query:

```sql
SELECT @@SERVERNAME AS ServerName, DB_NAME() AS DatabaseName;
SELECT COUNT(*) AS Cars FROM dbo.Cars;
```

The initial seed contains 20 CARs. Do not copy another developer's database, passwords or DPAPI-protected evidence keys as a setup shortcut.

## 6. Build, migrate and test manually

Stop the backend before these builds:

```powershell
dotnet tool restore
dotnet restore --locked-mode
npm.cmd --prefix src/Car.Ui ci
npm.cmd --prefix src/Car.Ui run build
dotnet build Car.sln --no-restore
dotnet test tests/Car.Tests/Car.Tests.csproj --no-restore
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --no-build --project src/Car.Api --no-launch-profile -- --migrate
```

The runtime migration command reads the same User Secrets connection as the backend. For EF tooling against a non-default instance, explicitly set its environment override in that terminal:

```powershell
$env:ConnectionStrings__CarDb = 'Server=(localdb)\MSSQLLocalDB;Database=PolarisCar;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;'
dotnet tool run dotnet-ef database update --project src/Car.Infrastructure --startup-project src/Car.Api
```

Do not generate new migrations to fix an unconfigured machine. All existing migrations must apply in order.

## Troubleshooting

| Symptom | Check / fix |
| --- | --- |
| SDK not found / NETSDK1045 | Install the SDK specified in global.json, reopen terminal, run `dotnet --version` from repo root. |
| npm.ps1 execution denied | Use `npm.cmd`; no global policy change needed. |
| Angular unsupported Node | Use one of the supported Node versions above; reopen terminal and rerun `npm.cmd ci`. |
| SQL error 26 / instance not found | Confirm engine installation, exact instance name and running service. SSMS alone is insufficient. |
| SQL login failed / CREATE DATABASE denied | Run as the Windows user granted access during SQL installation; ask your local SQL administrator to grant local development access. |
| Invalid object name Cars | Run setup / `--migrate` against the same database as the backend. |
| Missing Jwt:SigningKey | Run setup; User Secrets belong to each Windows user and are not cloned. Never paste `user-secrets list` output into chat. |
| Angular login 404 / HTML instead of JSON | Use the updated serve/proxy settings and restart `npm.cmd start`. |
| Login loses cookie / certificate error | Use HTTPS localhost:4200, run setup's certificate export/trust, and keep backend on HTTPS7443. |
| 403 after login | Check role/assignment; do not remove role guards. Owners cannot create, and admins have no implicit business access. |
| MSB3021 / MSB3027 / DLL locked | Stop the CAR backend in its terminal with Ctrl+C, then build again. |
| npm ci EPERM / esbuild.exe locked | Stop Angular with Ctrl+C before rerunning setup or npm ci. |
| 7443 / 4200 already in use | Stop your previous CAR process; do not kill unrelated processes. |
| npm / NuGet download fails | Verify network and company proxy/CA setup; keep package lock files. |
| Provider warnings | Email/Teams are unconfigured locally; delivery is not required for local builds. |

## Copilot prompt to paste

```text
Set up and run this Polaris CAR repository on my Windows development machine.
Read docs/TEAM-SETUP.md, scripts/setup-dev.ps1, global.json, README.md,
src/Car.Ui/package.json, angular.json and proxy.conf.json first.

1. Inspect my current tool versions and SQL instances. This is my machine:
   localhost is not another teammate's database. Never assume their local
   secrets, certificate, .local files or database are present here.
2. Identify missing prerequisites. Give/run only necessary official winget
   installs: Git.Git, Microsoft.DotNet.SDK.10, OpenJS.NodeJS.LTS and
   Microsoft.SQLServer.2022.Express. Explain when the SQL installer needs
   interaction or Windows elevation; verify the engine/instance afterward.
   SSMS/VS Code SQL tools alone do not install the database engine.
3. Use the existing SQLEXPRESS instance with Windows authentication, or my
   selected existing instance. If only LocalDB is installed, use
   (localdb)\MSSQLLocalDB and pass -SqlInstance to the setup script.
4. Run scripts/setup-dev.ps1 -CheckOnly, then setup with the correct instance.
   Let me enter the hidden demo password myself in the local terminal.
   Never read/print passwords, signing keys, access files or User Secrets
   into chat. Never commit secrets. Preserve existing accounts/passwords.
5. Apply existing migrations to the configured database. Do not delete or
   reset any database, create replacement migrations, change SDK pins, or
   remove authentication/role guards to bypass setup errors.
6. Start the Development backend on https://localhost:7443 in one terminal.
   Start npm.cmd start from src/Car.Ui in another. Use HTTPS4200 and the
   configured proxy/certificate so Secure HttpOnly login cookies work.
7. Verify /health/ready, Angular login/session restoration, and SQL instance,
   database and Cars count. Fresh named-user dashboards may be empty because
   seed records belong to seed aliases. Create a synthetic CAR as Alex and
   assign Sam/Jordan if a role-flow demonstration is needed.
8. Stop the backend before builds to avoid locked DLLs; run dotnet build,
   dotnet test and the Angular production build. Report actual results and
   precise remaining errors. Do not claim external notification delivery.

If something fails, diagnose the first actual error and fix that cause.
Use npm.cmd instead of weakening PowerShell machine execution policy.
Do not kill unrelated processes or overwrite existing machine configuration.
```
