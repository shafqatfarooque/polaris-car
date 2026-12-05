# External service setup

The user confirmed that approved resources are not yet available. External delivery and telemetry have not been verified. The app runs locally without these resources.

## Email

Configure locally through User Secrets or environment variables:

- `Notifications:AcsEndpoint`: approved Azure Communication Services HTTPS endpoint.
- `Notifications:SenderAddress`: approved verified sender.
- `Notifications:TestEmail`: mandatory approved test recipient. All mail is redirected here.

The sender uses Azure.Identity DefaultAzureCredential. Sign in locally with the approved Azure identity and grant the ACS email send permission. Never commit credentials. A successful provider response marks an outbox message sent; local queueing alone does not.

## Microsoft Teams

The official Microsoft 365 Agents SDK 1.9.205 adapter is implemented. It remains disabled until configured. Configure:

- `Notifications:Teams:Enabled`: true only after approved test resources exist.
- `Notifications:Teams:TenantId`: approved tenant.
- `Notifications:Teams:TestConversationId`: conversation reference ID captured from an installed bot in the approved test channel. This must be a valid bot conversation reference, not a channel display name.
- `Notifications:Teams:ServiceUrl`: captured public Azure Bot Service URL, HTTPS on smba.trafficmanager.net.
- `Connections:ServiceConnection:Settings:AuthType`: ClientSecret for local development, or an approved supported credential type.
- `Connections:ServiceConnection:Settings:ClientId`: bot application ID.
- `Connections:ServiceConnection:Settings:ClientSecret`: secret stored only locally when applicable.
- `Connections:ServiceConnection:Settings:AuthorityEndpoint`: https://login.microsoftonline.com/YOUR-TENANT-ID.
- `Connections:ServiceConnection:Settings:Scopes:0`: https://api.botframework.com/.default.

Register the bot in the approved tenant and install it in the test team. Capture the conversation reference through approved bot administration. No public inbound bot endpoint is exposed by CAR. All CAR notifications are sent to the configured test conversation; the outbox recipient never controls the destination. Safe summary Adaptive Cards support individual events and overdue digests. Bot authentication and provider delivery still need live verification.

SDK guidance: https://learn.microsoft.com/en-us/microsoft-365/agents-sdk/configure-authentication-msal and https://learn.microsoft.com/en-us/microsoft-365/agents-sdk/proactive-overview .

## Application Insights

Set `APPLICATIONINSIGHTS_CONNECTION_STRING` locally to the approved resource connection string. Azure Monitor OpenTelemetry is registered only when this is configured. Verify actual traces in the approved resource before claiming telemetry acceptance.

## Retry verification

Outbox rows retry with exponential backoff, up to 8 attempts. Unconfigured services fail closed. After configuration, inspect unsent rows and provider diagnostics. Exhausted rows require an administrator to reset Attempts and NextAttemptAtUtc after checking the destination; do not reset SentAtUtc on delivered rows. Delivery is at least once; provider success followed by database failure may cause a retry.
# Optional local Gmail testing

An optional Development-only Gmail SMTP adapter is now available alongside ACS. Follow [Gmail local testing](GMAIL-LOCAL-TEST.md) to enter credentials privately using `scripts/configure-gmail.ps1`. Configuration leaves delivery disabled. No live Gmail send has been verified. Production email remains on the existing ACS path unless explicitly configured otherwise; Gmail test sends are rejected outside Development.
