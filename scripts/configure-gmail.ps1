$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)
Write-Host 'Configure Gmail for LOCAL testing. This does not send mail or enable delivery.'
$email = Read-Host 'Your Gmail / Google Workspace email'
$inbox = Read-Host 'Approved test inbox (Enter to use the same email)'
if ([string]::IsNullOrWhiteSpace($inbox)) { $inbox = $email }
foreach ($address in @($email, $inbox)) {
    if ($address -match '[,;\r\n]' -or [string]::IsNullOrWhiteSpace($address)) { throw 'Enter one email address per field.' }
    $parsed = [System.Net.Mail.MailAddress]::new($address)
    if ($parsed.Address -ne $address) { throw 'Enter a plain email address without a display name.' }
}
$securePassword = Read-Host '16-character Google App Password (hidden; not your Gmail login password)' -AsSecureString
try {
    $appPassword = [Net.NetworkCredential]::new('', $securePassword).Password.Replace(' ', '')
    if ($appPassword.Length -ne 16) { throw 'Expected a 16-character Google App Password.' }
    @{
        'Notifications:EmailProvider' = 'GmailSmtp'
        'Notifications:Smtp:Enabled' = 'false'
        'Notifications:Smtp:Username' = $email
        'Notifications:Smtp:AppPassword' = $appPassword
        'Notifications:TestEmail' = $inbox
    } | ConvertTo-Json -Compress | & dotnet user-secrets set --project src/Car.Api
    if ($LASTEXITCODE -ne 0) { throw 'Saving local User Secrets failed.' }
} finally {
    $appPassword = $null
    $securePassword = $null
}
Write-Host 'Saved locally. Delivery remains disabled. See docs/GMAIL-LOCAL-TEST.md before enabling.'
