# Share the app on the same Wi-Fi

The host runs the built Angular app and API together on HTTPS7443. Teammates use a browser and application accounts; they do not install SQL Server, .NET or Angular. SQL and private evidence stay on the host. This is local development sharing, not an internet deployment.

## Current address

**https://172.20.2.143:7443** — the Wi-Fi address at setup time. The Ethernet address is not the shared Wi-Fi URL. Keep the host awake and connected to the same Wi-Fi as the team.

## HTTPS trust on teammate Windows laptops

Share only `.local/lan/polaris-lan-root.cer`. It contains the public local development CA certificate. Do not share `server.pfx`, `server-password.xml`, `.local/keys`, access files or User Secrets.

Teammates should verify the certificate thumbprint with the host, then import this public certificate into their current Windows user's Trusted Root Certification Authorities. If saved under Downloads:

```powershell
Import-Certificate -FilePath "$env:USERPROFILE\Downloads\polaris-lan-root.cer" -CertStoreLocation Cert:\CurrentUser\Root
```

Windows displays a trust confirmation. Trust this certificate only for this known local development server; company-managed devices may require IT approval. Restart the browser if needed, then open the team URL and sign in. The local CA and HTTPS certificate expire after 30 days. The host's pending trust confirmation also needs acceptance to use its browser without a certificate warning.

## Restart sharing on the host

Stop the existing CAR backend first; run only one API/outbox worker. From the repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/start-lan.ps1
```

This binds to localhost and the configured Wi-Fi IP only. It sets exact allowed hostnames, uses the IP-valid HTTPS certificate, and builds notification links with the team URL. It preserves Secure/HttpOnly cookies and role checks. Angular's development server on localhost4200 remains a separate local editing option.

Rebuild the frontend before restarting if its source changed:

```powershell
npm.cmd --prefix src/Car.Ui run build
```

## First setup or changed Wi-Fi IP

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/setup-lan.ps1
```

Then run this in an Administrator PowerShell:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/enable-lan-firewall.ps1
```

The firewall rule allows TCP7443 only on the selected Wi-Fi interface, selected local IP and local subnet. It works with the current Public network profile without disabling the firewall or changing the network category. No router port forwarding is configured. Share the newly generated public certificate if setup created a new CA, and update the team URL.

The certificate uses an IP Subject Alternative Name, following [Microsoft's certificate documentation](https://learn.microsoft.com/en-us/powershell/module/pki/new-selfsignedcertificate). Private keys and the DPAPI-protected PFX password stay under ignored `.local/lan`; certificate setup is specific to the Windows user running it.

## Connectivity checks

On a teammate's laptop:

```powershell
Test-NetConnection 172.20.2.143 -Port 7443
```

After trusting the certificate, open `https://172.20.2.143:7443/health/ready`; expect `{"status":"ready"}`. A timeout can mean the devices use different networks, VPN routing, guest Wi-Fi client isolation, a changed IP, host sleep or another firewall rule. Router/client isolation must be resolved by the network owner; it cannot be verified from the host alone.

Host verification completed: IP certificate validation with the public CA, readiness, login, session restoration, logout, dark sidebar and mobile layout. A separate teammate device has not yet been tested.

To remove the host firewall allowance later, run as Administrator:

```powershell
Remove-NetFirewallRule -Name PolarisCar-LanHttps7443
```
