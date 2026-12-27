# Deployment guide

## Release

Use a clean checkout, .NET 10 SDK, SQL Server and Node 22.12 or newer on the Node 22 line. The server serves Angular static files, API requests, and SignalR on one origin. Run the following in PowerShell from the repository root.

```powershell
dotnet restore
dotnet test Tests -c Release
Push-Location Client
npm.cmd ci
npm.cmd run build
Pop-Location
dotnet publish Server -c Release -o .artifacts/release
```

The Angular production build writes Server/wwwroot. Build it before publishing the web application. A failed Angular compilation can remove existing assets, so build in staging and switch the release atomically. Keep the previous artifact for rollback.

## SQL Server and secrets

1. Provision an empty application database with automated backups. Use a deployment identity to review and apply [schema.sql](schema.sql) against the intended database. The script checks EF migration history. The runtime identity needs read and write access to application tables and does not need to own the database.
2. Set environment variables on the service using [.env.example](../.env.example) as a template. ASP.NET Core reads the environment directly. There is no automatic .env loader. Use a secret store for credentials. Override the local connection string with an encrypted, certificate-validated connection. Leave Migrate, Demo and LocalMail false and set ASPNETCORE_ENVIRONMENT to Production.
3. Set AllowedHosts and the HTTPS PublicUrl to your public host. Configure SMTP with an authenticated TLS account and verified sender. Use an administrative email and a strong one-time Admin__Password for the first launch. The bootstrapper creates a new account only if the email is unused. Remove the bootstrap credentials after initialization. Use an authenticated reset email to rotate that password.
4. Mount a protected, durable ASP.NET Core data-protection key directory for the service identity. Protect keys at rest and back them up. Review HSTS, TLS certificates, secure cookies and WebSocket upgrades. If terminating TLS on a proxy, configure trusted forwarded headers for that proxy or forward HTTPS through to Kestrel. Do not trust arbitrary forwarding headers.
5. Start the release from its publish directory with `dotnet CareerForge.dll`. Use a service manager to restart failed processes. Check that /api/auth/status reports demo false, unauthorized state requests return 401, and the sign-in page loads. Smoke-test email verification, role access, an assessment and a report in staging.

## External services

| Configuration | Operation |
| --- | --- |
| AI__Url, AI__Key | Set the full HTTPS URL of a compatible chat completions endpoint that accepts bearer credentials and JSON object responses. Select the model in Administration → AI and sources. The default model identifier is gpt-4.1-mini. The model must support the configured JSON response format. |
| AI__CostPerMillion | Blended cost per million tokens in USD. The usage view is an estimate. Zero disables the cost estimate. |
| Jobs__Id, Jobs__Key, Jobs__Country | Adzuna application ID and key and a country code supported by the account. The role and location are sent only for consenting users. A match requires an actual listing and recognized catalog skills. Check permitted uses, attribution and storage requirements under your provider agreement before enabling. |
| Feeds__0, Feeds__1, … | Approved HTTPS RSS 2.0 sources. Items must include title, HTTPS link and publication date. Matching uses catalog skill names. Schedule checks run hourly. Keep the feed allowlist in deployment configuration. |
| Judge__Url, Judge__Token, Judge__Language | Base URL of a separately operated HTTPS Judge0 service supporting synchronous submissions. Token is sent in X-Auth-Token. Select the service’s C# language ID. The default is 51. |
| Smtp__Host, Smtp__Port, Smtp__User, Smtp__Password, Smtp__From | Confirmation and password reset emails. PublicUrl is the base of all links. |

The worker checks for stale market snapshots hourly. The default age threshold is 24 hours. Invocations without new matching evidence retain the last dated snapshot. Failed provider calls fall back to local material. When no market snapshot exists, the client labels the mapping as demonstration data. The model reviews its proposed answers in a separate request. A second model call is not independent factual verification. Review generated material before public reuse.

## Production acceptance gates

- Validate real mail delivery, AI output quality and cost, job query coverage, RSS permissions and deletion/retention policy in the chosen environment. No paid credentials are included.
- Operate the code runner on separate hardened infrastructure with network denial, disposable unprivileged workers, resource limits and audited isolation. Confirm the runner enforces its policy independently of request fields. Leave Judge__Url blank until that verification is complete. No learner code runs inside the web host.
- Verify content quality with practitioners. The local bank, historical scores, synthetic competitors and keyword grading are illustrative. Disable demo sign-in outside local development. Add role-specific content for new fields before using their scores for decisions.
- Load-test large catalogs, account populations, long histories and simultaneous submissions. The included setup assumes one web process. Multiple replicas require shared key storage, a SignalR backplane, coordinated background jobs and shared rate limits. The standings computation and activity filters operate on bounded client results or in-memory aggregates and need scale testing.
- Schedule retention of private generated content, research history, audit records and provider usage logs. Review upstream retention contracts. The service does not store raw résumé files. Scan untrusted uploads and consider moving document parsing into a resource-isolated worker for a public deployment.
- Verify accessible keyboard and screen-reader behavior, run dependency scans and independent security testing, and rehearse restore from backup. Apply customer-specific consent, data export, incident response and operations policies before launch.

