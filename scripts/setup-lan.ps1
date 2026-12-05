param([string]$InterfaceAlias = 'Wi-Fi')
$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path $PSScriptRoot -Parent
Set-Location $repoRoot
$address = Get-NetIPAddress -InterfaceAlias $InterfaceAlias -AddressFamily IPv4 |
    Where-Object { $_.IPAddress -notlike '169.254.*' -and $_.AddressState -eq 'Preferred' } |
    Select-Object -First 1 -ExpandProperty IPAddress
if (-not $address) { throw "No usable IPv4 address on $InterfaceAlias." }
$lanRoot = Join-Path $repoRoot '.local/lan'
New-Item -ItemType Directory -Path $lanRoot -Force | Out-Null
$configPath = Join-Path $lanRoot 'config.json'
if (Test-Path $configPath) {
    $existing = Get-Content $configPath -Raw | ConvertFrom-Json
    if ($existing.Address -eq $address -and (Test-Path $existing.CertificatePath) -and [datetime]$existing.Expires -gt (Get-Date).AddDays(1)) {
        if (-not (Test-Path "Cert:\CurrentUser\Root\$($existing.RootThumbprint)")) {
            Import-Certificate -FilePath (Join-Path $lanRoot 'polaris-lan-root.cer') -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
        }
        Write-Host "Existing LAN certificate is valid. Share https://${address}:7443"
        return
    }
}
$expires = (Get-Date).AddDays(30)
$root = New-SelfSignedCertificate -Type Custom -Subject 'CN=Polaris CAR Local Team CA' -FriendlyName 'Polaris CAR LAN test CA' -CertStoreLocation 'Cert:\CurrentUser\My' -KeyAlgorithm RSA -KeyLength 3072 -KeyExportPolicy NonExportable -KeyUsage CertSign,CRLSign -TextExtension @('2.5.29.19={critical}{text}ca=1&pathlength=0') -NotAfter $expires
$leaf = New-SelfSignedCertificate -Type Custom -Subject "CN=$address" -FriendlyName 'Polaris CAR LAN HTTPS' -CertStoreLocation 'Cert:\CurrentUser\My' -Signer $root -KeyAlgorithm RSA -KeyLength 2048 -KeyExportPolicy Exportable -KeyUsage DigitalSignature,KeyEncipherment -TextExtension @("2.5.29.17={text}DNS=localhost&IPAddress=127.0.0.1&IPAddress=$address",'2.5.29.37={text}1.3.6.1.5.5.7.3.1','2.5.29.19={critical}{text}ca=0') -NotAfter $expires.AddMinutes(-5)
$bytes = New-Object byte[] 48
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
$password = ConvertTo-SecureString ([Convert]::ToBase64String($bytes)) -AsPlainText -Force
$pfx = Join-Path $lanRoot 'server.pfx'
Export-PfxCertificate -Cert $leaf -FilePath $pfx -Password $password | Out-Null
$password | Export-Clixml (Join-Path $lanRoot 'server-password.xml')
$publicRoot = Join-Path $lanRoot 'polaris-lan-root.cer'
Export-Certificate -Cert $root -FilePath $publicRoot | Out-Null
@{
    Address = $address; InterfaceAlias = $InterfaceAlias; CertificatePath = $pfx
    RootThumbprint = $root.Thumbprint; Expires = $expires.ToString('o')
} | ConvertTo-Json | Set-Content $configPath -Encoding UTF8
Import-Certificate -FilePath $publicRoot -CertStoreLocation 'Cert:\CurrentUser\Root' | Out-Null
Write-Host "LAN certificate ready for https://${address}:7443 (30 days)."
Write-Host 'Share only .local/lan/polaris-lan-root.cer. Never share server.pfx or server-password.xml.'
Write-Host "Public root thumbprint: $($root.Thumbprint)"
