# Local services

| Component | Address / name | Access |
| --- | --- | --- |
| Frontend | https://localhost:7443 | Angular production build served by ASP.NET Core |
| Backend | https://localhost:7443/api/v1 | JWT required; public login at /auth/login |
| Health | https://localhost:7443/health | Liveness; /health/ready checks SQL and file storage |
| Database | .\SQLEXPRESS | Windows authentication |
| Database name | PolarisCar | Separate from Bankerr |

In VS Code SQL Server, add a connection with server `.\SQLEXPRESS`, Windows authentication, database `PolarisCar`, Encrypt enabled and Trust Server Certificate enabled for this local SQL Express instance. Expand Tables to inspect Cars, History, Attachments, Outbox, AspNetUsers, AspNetRoles, and Idempotency.

Verified 4 December 2026: SQL connection succeeded; 22 CARs, 12 users, 42 audit rows. Includes the 20 supplied snapshots and 2 synthetic workflow checks.

The development HTTPS certificate has been trusted using `dotnet dev-certs https --trust`. Reload the browser after trust. The app uses HTTPS throughout.

Local demo account details are in `.local/DEMO-ACCESS.txt` (ignored by Git). This contains only synthetic usernames and their provisioned password. It does not expose the JWT signing key. Keep it private.

Only login is public. CAR creation, workflow, evidence, and audit require sign-in, as confirmed by the user. The offline checkbox is a demonstration control and does not provide server-side bot detection. Server login rate limiting and account lockout remain enforced.
