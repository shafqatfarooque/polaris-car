#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
$config = Get-Content (Join-Path $repoRoot '.local/lan/config.json') -Raw | ConvertFrom-Json
$statusFile = Join-Path $repoRoot '.local/lan/firewall-status.json'
try {
    if (-not (Get-NetIPAddress -InterfaceAlias $config.InterfaceAlias -AddressFamily IPv4 | Where-Object IPAddress -eq $config.Address)) {
        throw 'Configured Wi-Fi address is no longer assigned. Run setup-lan.ps1 again.'
    }
    $ruleName = 'PolarisCar-LanHttps7443'
    if (Get-NetFirewallRule -Name $ruleName -ErrorAction SilentlyContinue) {
        Remove-NetFirewallRule -Name $ruleName
    }
    New-NetFirewallRule -Name $ruleName -DisplayName 'Polaris CAR - local Wi-Fi HTTPS 7443' -Direction Inbound -Action Allow -Protocol TCP -LocalPort 7443 -LocalAddress $config.Address -RemoteAddress LocalSubnet -InterfaceAlias $config.InterfaceAlias -Profile Any -EdgeTraversalPolicy Block | Out-Null
    @{ Success = $true; Address = $config.Address } | ConvertTo-Json | Set-Content $statusFile -Encoding UTF8
} catch {
    @{ Success = $false; Error = $_.Exception.Message } | ConvertTo-Json | Set-Content $statusFile -Encoding UTF8
    throw
}
