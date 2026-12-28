# PraGa Test V4.0 deployment and recovery

## Current environment

| Component | Verified configuration |
| --- | --- |
| GitHub | [ProfessorGA/PraGaTest](https://github.com/ProfessorGA/PraGaTest/tree/v2), production branch v2, development branch v4-development |
| UI | [Vercel](https://praga-test.vercel.app), project praga-test, repository root, compiled output Server/wwwroot |
| Admin | [Protected sign-in](https://praga-test.vercel.app/admin) |
| API | [Render service](https://praga-test-api.onrender.com/health), base URL https://praga-test-api.onrender.com/api, root Server, Docker, Singapore |
| Database | Neon PostgreSQL, praga-test-v2, Singapore. [Readiness](https://praga-test-api.onrender.com/ready) checks connectivity and the catalog |
| Deployment | Vercel and Render follow v2 via Git. Render uses server changes. GitHub Actions tests the build separately and checks the public endpoints. |

Use a feature branch or v4-development and open a pull request to v2. Wait for the checks before merging. Provider builds can start independently of Actions. A successful smoke job alone cannot identify which build is live. Compare the commit in both provider dashboards and run the acceptance checks below. Restrict write access to v2 and enforce checks in repository settings before adding contributors.

## Configuration

Use the Render service environment for backend secrets. The [.env.example](.env.example) file documents names only. .NET reads process variables, with double underscores denoting nested configuration. Never put secrets in client code, Vercel build variables, CLI history, screenshots or git. Vercel needs no integration secrets for this build.

| Capability | Required inputs | Current state |
| --- | --- | --- |
| Optional password reset email | Resend API key with sending permission in `Mail__ApiKey`, address on an authorized sending domain in `Smtp__From` and the configured `PublicUrl` | Sender and key absent. Signup, login and recovery codes work without mail |
| AI tutor, assessments, grading and insights | `AI__Key` with access to the selected JSON-capable chat model. Optional `AI__Url` for a compatible HTTPS endpoint. Set `AI__CostPerMillion` for a blended estimate | Key absent. Model defaults to gpt-4.1-mini, editable under AI and sources |
| Job postings | Adzuna `Jobs__Id` and `Jobs__Key`. Set `Jobs__Country` to the deployment's market code | Absent. Unknown regions use editorial material |
| Coding exercises | Dedicated isolated Judge0 service over HTTPS in `Judge__Url`, its `Judge__Token` for X-Auth-Token and per-language runtime IDs as documented below | Absent. Never execute submissions in the web process |
| Reading updates | Approved HTTPS RSS URLs `Feeds__0`, `Feeds__1` and so on | [Microsoft .NET](https://devblogs.microsoft.com/dotnet/feed/) and [Azure SDK](https://devblogs.microsoft.com/azure-sdk/feed/) configured and imported. No API key needed |
| Browser alerts | Matched VAPID pair in `Push__PublicKey` and `Push__PrivateKey`, HTTPS PublicUrl | Provisioned in Render. Rotating the pair requires users to resubscribe |
| Hosting | Git integration, `ConnectionStrings__Forge` and `Protection__Certificate` | Already configured. No hosting credentials are needed for normal pushes |

On Render Free, outbound SMTP ports 25, 465 and 587 are blocked. Use the HTTPS delivery option above. Other hosts may use Smtp__Host, Smtp__Port, Smtp__User, Smtp__Password and Smtp__From with TLS. See [Render free service restrictions](https://render.com/docs/free). A populated mail setting only indicates configuration. Verify delivery with a controlled inbox before sending invitations.

## Recreate the deployment

1. Create a dedicated Neon PostgreSQL database. Configure an Npgsql connection string in the secret manager with the project host, database, username, password, SSL Mode=VerifyFull, Pooling=true and Maximum Pool Size=15. Use a migration-capable direct database connection for startup migrations. Match the deployed database to the running environment.
2. Configure ASPNETCORE_ENVIRONMENT=Production, DEMO_MODE=false, LocalMail=false, the canonical HTTPS PublicUrl with no trailing slash, and allowed hostnames. Generate a private X.509 certificate with an RSA key and store the Base64 of its PKCS#12 export with an empty export password as Protection__Certificate. Restrict secret access and back it up separately. Changing it without retaining the old key material invalidates access to protected cookies and outstanding reset links.
3. For an empty database only, set Admin__Email to an operator-controlled address and Admin__Password to a unique generated secret. The seed creates a confirmed admin only when that identity is absent. It never promotes an existing learner by matching an email. Verify sign-in, remove both bootstrap settings and redeploy. Rotate the password from System. No bootstrap password remains in the current Render settings.
4. Connect Render to v2, root Server. The Dockerfile publishes .NET 10 and starts the application as a non-root user. The process binds PORT, persists data protection keys in PostgreSQL and logs structured events. Set the health check to /ready. Set Migrate=true after reviewing pending migrations.
5. Connect Vercel to v2 at the repository root. vercel.json runs npm ci and the Angular production build and rewrites /api and /board to Render. Update those destinations if the service moves. Use same-origin requests. Keep the production origin fixed for CORS, cookies and email links. The frontend uses SignalR long polling.
6. Check /health, /ready and the Vercel /api/auth/status endpoint. Confirm demo is false, verify /admin login and refresh, confirm the overview and SignalR connect, verify logout and check a mobile viewport. A direct request for protected API data while signed out must return 401. Check the worker timestamp and feed counts. Test real provider connections separately with consenting, controlled accounts.

The free service sleeps after idle periods. The worker runs at startup and hourly while awake. Due reminders and maintenance can be delayed. A strict schedule needs an always-on worker or an authorized scheduler. The current service has in-memory presence and per-process rate limits. Before running multiple replicas, add shared presence, distributed limits and worker coordination. No subscription change was made.

## Database migration

The current [SQL](docs/schema.sql) is generated from Server/Migrations. The SQL Server archive under docs/sqlserver-v1 is for history only. Never run that SQL on PostgreSQL. Use the .NET 10 SDK and matching dotnet-ef 10 tooling. Use a private staging connection and set the environment only for that terminal.

```sh
dotnet ef migrations list --project Server
dotnet ef migrations has-pending-model-changes --project Server
dotnet ef migrations script --idempotent --project Server --output reviewed.sql
dotnet ef database update --project Server
```

Save generated SQL as UTF-8 without a byte order mark before running it in a raw PostgreSQL client. Inspect generated SQL and take a database backup before any production migration. Test on a restored copy, compare row counts, constraints and application behavior. In production the server applies pending migrations when Migrate is enabled, checks the model migration history and serializes seed work with a PostgreSQL transaction lock. With Migrate=false the service refuses to start with pending migrations. Use compatible, additive migrations for rolling updates. Move destructive operations to a separate maintenance window.

The inspected V1 database contained no genuine learner histories to import. Its separate SQL Server COPY_ONLY backup passed RESTORE VERIFYONLY. Keep the original database and backup private. If a different V1 instance contains real data, restore it into isolated staging. Inventory confirmed identities, profiles, preferences, goals, catalog IDs, assessment evidence, awards and other dependent records. Reconcile identities and map IDs before copying in dependency order inside a transaction. Validate unique active goals, period constraints, ownership and XP totals against the source. Exclude only confirmed demo rows, issue fresh sessions and preserve the original until sign-off. This release does not include a general cross-engine data importer.

## Backup and rollback

- Before each release and on a regular schedule, use an encrypted backup target with restricted access. Configure pg_service.conf and a protected password file outside the repository. Use the direct endpoint, compatible PostgreSQL tools, a read-capable backup identity and separate isolated restore credentials. Example commands assume two local service definitions and an empty restore database.

```sh
pg_dump --dbname=service=praga_backup --format=custom --no-owner --no-acl --file=praga-release.dump
pg_restore --list praga-release.dump
pg_restore --dbname=service=praga_restore --exit-on-error --no-owner --no-acl --single-transaction praga-release.dump
```

- Compare restored counts and migration history. Validate startup, login and a saved assessment on the restored copy with outbound providers disabled. Protect backup contents, the data protection certificate and recovery credentials separately. A listing alone does not establish recoverability. A production Neon restore drill and scheduled independent dumps remain operational work.
- For a code-only incident, revert the offending commit on v2 through review or select compatible previous builds in Vercel and Render. Pause automatic promotion during incident response to avoid redeploying a broken revision. Confirm /ready, sign-in and an authenticated reload after reversal.
- For a database incident, pause writes, snapshot current state and restore into a separate database. Reconcile any newer genuine writes before switching the Render connection. Deploy the compatible code and key material together, recheck counts and permissions, and invalidate sessions if integrity is in doubt. Never drop the live schema as a rollback shortcut.


## V3 release and limits

An additive WorkspaceV3 migration adds learner review state, tier, time zone, private files, certificates and rooms. No existing identity needs to verify email. The server initializes new catalog data once under a transaction lock. Test the SQL on an isolated database first. The V2 baseline was 54cec72. The production provider branch stays v2 for continuity.

A pre-upgrade copy named pre-v3-20261227 was created in the existing Neon project without an attached compute endpoint. Keep it private. Check [Neon allowances](https://neon.com/docs/introduction/plans) for branch, storage and restore limits. Also retain encrypted independent backups using the procedure above. Never restore over subsequent learner writes. For rollback use an isolated copy and reconcile later activity. Returning directly to V2 would deny login to unconfirmed V3 learners.

[Render Free](https://render.com/docs/free) can sleep during inactivity. Reminders run on startup and hourly while awake. SignalR presence and long polling depend on an available instance, and cold starts can delay matches. Check [Vercel Hobby restrictions](https://vercel.com/docs/plans/hobby) before commercial use. Monitor data transfer, active database time, storage and API usage. No paid plan or payment flow is enabled.

Use a dedicated Judge0 deployment that enforces sandboxing, time, memory and network isolation. Map installed runtime IDs using Judge__Languages__Python and other language keys. The client has no local execution fallback. Validate model output, token limits, sender delivery and job access with controlled data before rollout. Provider charges and quotas are independent of web hosting.

## V4 promotion and providers

1. Use a fresh PostgreSQL 17 database and a separate populated V3 clone. Test the idempotent SQL twice and rehearse EvidenceV4, WorkspaceV3 and EvidenceV4 on the disposable clone only. Tests/Upgrade.ps1 is restricted to a loopback rehearsal database. Compare accounts, roles, consent, attempts, answers, XP, ledger and certificates before and after. Never run Down on production.
2. Run CI on the feature branch and PR, check the isolated application and back up the main Neon branch before merging into v2. Use the configured Vercel frontend and Render API. Verify both revisions, readiness, no demo access and the protected administrator reconciliation results. For a regression, restore compatible application revisions first. A database restore requires a separate reviewed plan to preserve writes after cutover.
3. Keep API and sender keys in Render. AI needs the JSON-capable model key above. Listings need the Adzuna pair and a supported country. No third party processes uploaded CVs for extraction. English OCR uses bundled browser assets. Rewriting a summary requires separate consent.
4. For execution, verify a dedicated Judge0 service with no outbound network, ephemeral per-run storage, isolated processes, no application secrets or database credentials, enforced time, memory and file limits and a clean SQLite database for each run. Set Judge__Url and Judge__Token. Inspect the authorized provider's GET /languages response. Explicitly set Judge__Languages__Python, Judge__Languages__CSharp, Judge__Languages__Cpp, Judge__Languages__SQL or the exact registry name for each approved ID. An absent setting disables execution. Check the detected version and run a passing case, failing case, diagnostic and timeout per language on staging before allowing learner access. Never assume public provider IDs. The old single Judge__Language setting has no effect.
5. No external scheduler is required for the built-in wake-and-catch-up worker. Free service sleep can delay publication. Verify the source status and date in the dashboard. A daily checkpoint does not imply an external listing was available.
