# CareerForge AI

CareerForge AI is an Angular 21 application with an ASP.NET Core 10 API, SQL Server, EF Core migrations, Identity cookies, SignalR and a hosted refresh worker. Both portals run on the same origin. The development experience works without paid service credentials.

## Start on this workstation

The local service uses [localhost:5186](http://localhost:5186). A fresh development browser opens Alen’s sample dashboard. [Public page](http://localhost:5186/#/home) · [Register](http://localhost:5186/#/register) · [Sign in](http://localhost:5186/#/login) · [Administration](http://localhost:5186/#/admin)

To start again after stopping the process, run this in the project root in PowerShell.

```powershell
.\Start-Dev.ps1
```

The script uses the project-local Node installation if present. It builds the Angular assets, creates local administrator credentials if necessary, and starts ASP.NET Core. No separate frontend server is needed. Stop it with Ctrl+C. Run only one process on port 5186.

## Clean installation

1. Install the .NET 10 SDK, Node.js 22.12+ on the Node 22 release line, npm, and Microsoft SQL Server. For Windows the default connection uses integrated authentication to the default localhost instance and the database CareerForgeAI.
2. Set `ConnectionStrings__Forge` in your terminal if a different SQL Server instance or database is needed. Use a development login that can create the database and apply migrations. Prefer a dedicated database for tests.
3. Restore packages and launch the application.

```powershell
dotnet restore
Push-Location Client
npm.cmd ci
Pop-Location
.\Start-Dev.ps1
```

For an older machine-wide Node version, `npm.cmd install --prefix .runtime node@22` installs a project-local runtime. For a non-Windows launch, build with `npm ci && npm run build` under Client and run `ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5186 dotnet run --project Server --no-launch-profile` from the root. Set SQL credentials and bootstrap administrator environment variables separately. Development mode automatically migrates and seeds an empty application database. The scripts do not reset an existing database.

## Explore the portals

- **Learner demos** are disposable, independent Identity accounts. Choose Demo mode in the sidebar or Explore demo on the public page. Alen is a software engineer targeting Senior Full Stack .NET Developer. The other profiles are Maya in QA, James in accounting, Aisha in marketing, and Noah in customer support. Each selection starts a fresh sample account. These accounts have no shared login password. Sign out to leave the demo or delete it in Settings.
- **Personal account** registration requires a valid-looking email and at least ten characters with uppercase, lowercase, digit and symbol. The development mailbox displays verification and reset links locally. After verification, sign in and complete the five onboarding steps. The résumé step is optional. Confirm the draft and review the form before saving. A new career goal opens market analysis and the initial assessment.
- **Administrator** credentials for the local launch are `admin@careerforge.test` and the generated password in `.runtime/dev-admin.txt`. Read the password with `Get-Content .runtime/dev-admin.txt`. This file is ignored by version control. The password is used only on first account creation. Use the sign-in link, preferably in a separate browser profile. Role authorization is enforced on the API. Set Admin__Email and Admin__Password before the first start for a different bootstrap account.
- **New professions** can be configured from Administration. Add an industry, its profession, its current and target roles, skill records and role mappings. Add reviewed questions with matching skills, answers, sources, and optional practical tests. For choice questions use a JSON array of distinct labels. Join multiple correct labels with a vertical bar. Use the same delimiter for local free-text scoring concepts. C# tests are JSON arrays of input and expected-output pairs. Historical answers retain the original question version.
- **Market and AI** are opt-in. Configure providers on the server and enable consent under the learner's settings. Résumé sharing has independent consent. Without credentials the site uses labeled mappings and question-bank material. Without an external sandbox the code editor remains available but execution is disabled.

## Learning and scoring

Initial assessments have ten questions. The configurable daily and weekly defaults are three questions and a 15/5/1 split. The practice center also supports ten modes and timed or untimed attempts. A saved session can be resumed from history. Submit to see the answer review, score changes, resources, and the report button for disputed content. Download a filtered progress PDF under Analytics.

| Readiness dimension | Default weight |
| --- | ---: |
| Professional knowledge | 30% |
| Practical work | 25% |
| Problem solving | 15% |
| Target skill coverage | 15% |
| Scenario decisions | 10% |
| Explanation | 5% |

A skill’s first result sets the initial estimate. Later scores blend 65% prior evidence and 35% new performance. Current answers and up to 60 recent graded responses contribute to readiness. If an area was not tested within that window, its last breakdown is retained. Untested target skills contribute zero to the coverage average. Self-reports influence task prioritization but are not graded evidence. The first two attempts are labeled provisional. Age is excluded. An additional interview score gives more weight to explanation and decisions. Consistency tracks active UTC days in the trailing week.

XP uses question difficulty, correctness, improvement and completion bonuses with a configurable daily cap. A repeated question ID does not earn new XP within the rolling seven-day window. XP is independent of readiness. Achievements and roadmap completion persist across goal changes. Scores and rankings in sample accounts are illustrative.

## Development

| Location | Purpose |
| --- | --- |
| Client/src/main.ts, app.html, styles.css | Learner UI, navigation state, session queue and responsive styles |
| Client/src/admin.ts and admin.html | Admin workspace |
| Client/src/request.ts and report.ts | Shared HTTP transport and lazy-loaded PDF export |
| Client/public | Original SVG brand, avatar, mountain and challenge illustrations |
| Server/Program.cs and Accounts.cs | Host, middleware, authentication, profile and document extraction |
| Server/Domain.cs and Migrations | Models, EF configuration and schema revisions |
| Server/Routes.cs and Study.cs | Learner and admin endpoints, ranking, assessment, scoring and planning |
| Server/Mentor.cs | AI, market, RSS, isolated judge adapter and background worker |
| Server/Seed.cs and Curriculum.cs | Sample profiles, editorial questions, examples and checkpoints |
| Tests and Client/e2e | .NET unit and provider tests, Playwright browser and SQL-backed integration tests |

For live frontend edits, run the development server above, then open a second PowerShell terminal and run `npm.cmd start` under Client using Node 22. The dev proxy points to localhost:5186. Open localhost:4200. For the single-host workflow run `npm.cmd run build` after frontend edits. Stop the API before rebuilding its binaries on Windows.

## Verification

Run against a disposable development instance with demo mode, the local mailbox, the bootstrap administrator and Google Chrome available. The test suite creates temporary identities and demonstration records. It never needs production keys. Playwright can use another installed Chromium channel via CHROME_CHANNEL. BASE_URL overrides the local test URL.

```powershell
dotnet test Tests -c Release
. .\DevAdmin.ps1
if (Test-Path .runtime/node_modules/node/bin/node.exe) {
    $env:Path = "$PWD\.runtime\node_modules\node\bin;$env:Path"
}
Push-Location Client
node node_modules/@playwright/test/cli.js test --reporter=list
Pop-Location
```

The browser suite covers verification, onboarding, answer redaction, flags, reload recovery, assessment reports, learning and practice, progress PDF downloads, responsive navigation, role history, duplicate submission, privacy boundaries, admin access, password resets and score progression. Provider tests use simulated HTTP responses. Test traces can contain credentials and learner data. Keep test-results private.

## References and release status

[API guide](docs/API.md) · [OpenAPI JSON](docs/openapi.json) · [ER diagram](docs/ER.md) · [SQL Server schema](docs/schema.sql) · [Configuration](.env.example) · [Deployment and acceptance gates](docs/Deployment.md)

This is a locally verified implementation with a publishable release build. Live AI, market data, feed ingestion, email delivery, and sandbox execution need environment-specific acceptance testing. The keyword grader, static examples and generated recommendations require human validation. Current limitations include bounded history and review views, token-overlap duplicate detection instead of embedding-based similarity, one deployment-level jobs country, and single-process scheduling. The [deployment checklist](docs/Deployment.md) describes the remaining security, scaling and provider checks before public use.


[Local verification record and screenshots](docs/Verification.md)
