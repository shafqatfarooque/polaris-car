param(
    [string]$SqlInstance = '.\SQLEXPRESS',
    [string]$Database = 'PolarisCar',
    [switch]$CheckOnly,
    [switch]$SkipSeed
)

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

function Invoke-Checked {
    param([string]$Command, [string[]]$Arguments)
    & $Command @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Command failed (exit $LASTEXITCODE). Fix the error above before continuing." }
}

foreach ($command in @('dotnet', 'node', 'npm.cmd')) {
    if (-not (Get-Command $command -ErrorAction SilentlyContinue)) {
        throw "Missing $command. Follow docs/TEAM-SETUP.md, install prerequisites, then reopen PowerShell."
    }
}
Invoke-Checked 'dotnet' @('--version')
if ((dotnet --version) -notmatch '^10\.0\.') { throw 'Install the .NET SDK required by global.json.' }
$nodeVersion = [version]((node --version).TrimStart('v'))
if (-not (($nodeVersion.Major -eq 22 -and $nodeVersion -ge [version]'22.22.3') -or
    ($nodeVersion.Major -eq 24 -and $nodeVersion -ge [version]'24.15.0') -or $nodeVersion.Major -ge 26)) {
    throw 'Angular requires Node 22.22.3+, 24.15.0+, or 26+. Install a supported Node release.'
}
Write-Host "Node $nodeVersion; SQL target $SqlInstance / $Database (Windows authentication)."
if ($CheckOnly) { Write-Host 'Tool checks passed. SQL connectivity is verified when migrations run.'; return }

foreach ($port in @(7443, 4200)) {
    if (Get-NetTCPConnection -LocalPort $port -State Listen -ErrorAction SilentlyContinue) {
        throw "Port $port is in use. Stop your CAR backend and Angular dev server before setup to avoid locked DLLs/npm files. Do not stop unrelated processes."
    }
}

if ($SqlInstance.StartsWith('(localdb)\', [StringComparison]::OrdinalIgnoreCase)) {
    $localDb = Get-Command SqlLocalDB.exe -ErrorAction SilentlyContinue
    if (-not $localDb) {
        $localDbPath = Get-ChildItem 'C:\Program Files\Microsoft SQL Server\*\Tools\Binn\SqlLocalDB.exe' -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
    } else { $localDbPath = $localDb.Source }
    if (-not $localDbPath) { throw 'LocalDB is missing. Install SQL Server Express LocalDB using the Microsoft installer.' }
    $instanceName = $SqlInstance.Substring(10)
    & $localDbPath info $instanceName *> $null
    if ($LASTEXITCODE -ne 0) { Invoke-Checked $localDbPath @('create', $instanceName) }
    Invoke-Checked $localDbPath @('start', $instanceName)
}

$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__CarDb = "Server=$SqlInstance;Database=$Database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
Invoke-Checked 'dotnet' @('tool', 'restore')
Invoke-Checked 'dotnet' @('restore', '--locked-mode')

# Capture secrets in memory; never print the output or put credentials in command arguments.
$secretOutput = & dotnet user-secrets list --project src/Car.Api --json
if ($LASTEXITCODE -ne 0) { throw 'Cannot read local User Secrets.' }
$jsonLines = $secretOutput | Where-Object { $_ -notmatch '^\s*//' }
$existing = ($jsonLines -join "`n") | ConvertFrom-Json
$settings = @{ 'ConnectionStrings:CarDb' = $env:ConnectionStrings__CarDb }
if (-not $existing.'Jwt:SigningKey') {
    $random = New-Object byte[] 64
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($random) } finally { $rng.Dispose() }
    $settings['Jwt:SigningKey'] = [Convert]::ToBase64String($random)
}
$settings | ConvertTo-Json -Compress | & dotnet user-secrets set --project src/Car.Api
if ($LASTEXITCODE -ne 0) { throw 'Cannot configure local User Secrets.' }

New-Item -ItemType Directory -Path .local/https -Force | Out-Null
Invoke-Checked 'dotnet' @('dev-certs', 'https', '--trust')
Invoke-Checked 'dotnet' @('dev-certs', 'https', '--export-path', (Join-Path (Get-Location) '.local/https/localhost.pem'), '--format', 'Pem', '--no-password')
Invoke-Checked 'npm.cmd' @('--prefix', 'src/Car.Ui', 'ci')
Invoke-Checked 'npm.cmd' @('--prefix', 'src/Car.Ui', 'run', 'build')
Invoke-Checked 'dotnet' @('build', 'Car.sln', '--no-restore')
# Runtime migration uses the same User Secrets/environment configuration as the application.
Invoke-Checked 'dotnet' @('run', '--no-build', '--project', 'src/Car.Api', '--no-launch-profile', '--', '--migrate')

if (-not $SkipSeed) {
    Write-Host 'Choose a LOCAL demo password: 12+ characters, uppercase, lowercase, digit and symbol.'
    Write-Host 'Existing accounts retain their passwords. Use the same password on repeated setup.'
    $securePassword = Read-Host 'Local demo password (hidden)' -AsSecureString
    $plainPassword = [Net.NetworkCredential]::new('', $securePassword).Password
    try {
        $env:CAR_BOOTSTRAP_PASSWORD = $plainPassword
        $env:CAR_DEMO_PASSWORD = $plainPassword
        Invoke-Checked 'dotnet' @('run', '--no-build', '--project', 'src/Car.Api', '--no-launch-profile', '--', '--bootstrap')
        Invoke-Checked 'dotnet' @('run', '--no-build', '--project', 'src/Car.Api', '--no-launch-profile', '--', '--provision-demo-users')
    } finally {
        Remove-Item Env:CAR_BOOTSTRAP_PASSWORD -ErrorAction SilentlyContinue
        Remove-Item Env:CAR_DEMO_PASSWORD -ErrorAction SilentlyContinue
        $plainPassword = $null
        $securePassword = $null
    }
}
Write-Host 'Setup complete. Start backend and frontend in two terminals using docs/TEAM-SETUP.md.'
Write-Host 'No administrator was provisioned. Existing accounts and passwords were preserved.'
