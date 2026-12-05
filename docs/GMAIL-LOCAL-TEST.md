# Gmail notification testing

The optional `GmailSmtp` email provider uses `smtp.gmail.com:587` with required STARTTLS and a Google App Password. It runs only in Development, is disabled unless explicitly enabled, and redirects **every email to one approved test inbox**. ACS remains the default provider. Teams is unchanged. No additional NuGet package is required.

Google requires 2-Step Verification for App Passwords. Managed accounts, Advanced Protection or security-key-only configurations may not offer them. Use [Google's App Password instructions](https://support.google.com/accounts/answer/185833) and [official SMTP setup](https://knowledge.workspace.google.com/admin/gmail/send-email-from-a-printer-scanner-or-app). Quotas vary by account; do not assume an exact daily allowance. This adapter uses port 587 only; .NET's built-in client supports STARTTLS, not implicit TLS on 465.

## Configure privately

From the repo root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/configure-gmail.ps1
```

Enter your Gmail address, approved test inbox and App Password in the local terminal. The script saves them in .NET User Secrets without printing the password or putting it in process arguments. Do not paste it into chat or commit it. The app does not automatically read `.env` files.

Configuration keys: `Notifications:EmailProvider=GmailSmtp`, `Notifications:Smtp:Username`, `Notifications:Smtp:AppPassword`, `Notifications:TestEmail`, and `Notifications:Smtp:Enabled=false`.

## Enable only when ready to send

Stop the backend first. Enabling the worker can send **eligible existing queued email notifications**, not just new ones. Notifications with eight failed attempts are exhausted and will not automatically retry. Do not reset attempts or delete queue records without reviewing them.

When you intend to send to the configured inbox, run:

```powershell
dotnet user-secrets set 'Notifications:Smtp:Enabled' 'true' --project src/Car.Api
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project src/Car.Api --no-launch-profile --urls https://localhost:7443
```

Opening a CAR, submitting for verification, closing, returning, cancellation, reassignment and due-date reminders generate email events. Ordinary draft edits do not. All event recipients resolve to application users, but SMTP delivery goes only to `Notifications:TestEmail`; synthetic `@acme.test` users are not emailed. Multiple logical recipients can produce separate messages in the same test inbox. Check Inbox/Spam and the relevant outbox row; `SentAtUtc` means SMTP accepted the message, not proof of inbox delivery. Retried SMTP delivery can duplicate a message if acceptance occurred before a disconnect.

Disable and restart the backend when finished:

```powershell
dotnet user-secrets set 'Notifications:Smtp:Enabled' 'false' --project src/Car.Api
```

To return to ACS, set `Notifications:EmailProvider` to `Acs` and supply approved ACS configuration. No live Gmail delivery has been verified merely by building or running tests. Unit tests do not connect to Google or send messages.
