$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repoRoot
$config = Get-Content '.local/lan/config.json' -Raw | ConvertFrom-Json
if ([datetime]$config.Expires -le (Get-Date)) { throw 'LAN certificate expired. Run setup-lan.ps1 again.' }
if (-not (Get-NetIPAddress -InterfaceAlias $config.InterfaceAlias -AddressFamily IPv4 | Where-Object IPAddress -eq $config.Address)) {
    throw 'Wi-Fi address changed. Run setup-lan.ps1 again and update the firewall rule.'
}
if (Get-NetTCPConnection -LocalPort 7443 -State Listen -ErrorAction SilentlyContinue) {
    throw 'Stop the existing CAR backend before start-lan.ps1. Keep one backend/outbox worker running.'
}
$securePassword = Import-Clixml '.local/lan/server-password.xml'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ASPNETCORE_URLS = "https://localhost:7443;https://$($config.Address):7443"
$env:AllowedHosts = "localhost;127.0.0.1;$($config.Address)"
$env:PublicOrigin = "https://$($config.Address):7443"
$env:Kestrel__Certificates__Default__Path = $config.CertificatePath
$env:Kestrel__Certificates__Default__Password = [Net.NetworkCredential]::new('', $securePassword).Password
Write-Host "Team URL: https://$($config.Address):7443"
Write-Host 'Local URL: https://localhost:7443. Keep this server running. Database remains local.'
try {
    & dotnet run --no-build --project src/Car.Api --no-launch-profile
    if ($LASTEXITCODE -ne 0) { throw "CAR backend exited with code $LASTEXITCODE." }
} finally {
    Remove-Item Env:Kestrel__Certificates__Default__Password -ErrorAction SilentlyContinue
}
