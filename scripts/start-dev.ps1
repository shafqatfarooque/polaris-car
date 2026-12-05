$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repoRoot
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$startedBackend = $null
$startedFrontend = $false

function Test-Ready {
    try {
        $health = Invoke-RestMethod 'https://localhost:7443/health/ready' -TimeoutSec 3
        return $health.status -eq 'ready'
    } catch { return $false }
}

if (-not (Test-Path '.local/https/localhost.pem') -or -not (Test-Path 'src/Car.Ui/node_modules')) {
    throw 'Run scripts/setup-dev.ps1 first to install dependencies and configure the HTTPS certificate.'
}
try {
    if (-not (Test-Ready)) {
        if (Get-NetTCPConnection -LocalPort 7443 -State Listen -ErrorAction SilentlyContinue) {
            throw 'Port 7443 is occupied but the CAR backend is not ready. Check SQL Server and the existing backend terminal; do not start a second backend.'
        }
        New-Item -ItemType Directory -Path '.local/logs' -Force | Out-Null
        $stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
        $startedBackend = Start-Process dotnet -ArgumentList @('run', '--no-launch-profile', '--project', 'src/Car.Api', '--urls', 'https://localhost:7443') -WorkingDirectory $repoRoot -WindowStyle Hidden -PassThru -RedirectStandardOutput ".local/logs/backend-$stamp.out.log" -RedirectStandardError ".local/logs/backend-$stamp.err.log"
        Write-Host 'Starting backend. Logs: .local/logs'
        $deadline = (Get-Date).AddSeconds(45)
        while (-not (Test-Ready)) {
            $startedBackend.Refresh()
            if ($startedBackend.HasExited -or (Get-Date) -gt $deadline) {
                throw 'Backend did not become ready. Inspect .local/logs and confirm SQL Server is running.'
            }
            Start-Sleep -Seconds 1
        }
    }
    if (Get-NetTCPConnection -LocalPort 4200 -State Listen -ErrorAction SilentlyContinue) {
        Write-Host 'Port 4200 is already in use. Backend is ready; open https://localhost:4200 if that is your Angular server.'
        return
    }
    Set-Location (Join-Path $repoRoot 'src/Car.Ui')
    Write-Host 'Backend ready. Opening Angular development server on https://localhost:4200. Keep this terminal open.'
    $startedFrontend = $true
    & npm.cmd start
    if ($LASTEXITCODE -ne 0) { throw 'Angular stopped with an error. Check the terminal output above.' }
} finally {
    # Never stop an existing backend that this script did not start.
    if ($startedBackend -and ($startedFrontend -or -not (Test-Ready))) {
        $startedBackend.Refresh()
        if (-not $startedBackend.HasExited) {
            & taskkill.exe /PID $startedBackend.Id /T /F *> $null
        }
    }
    Set-Location $repoRoot
}
