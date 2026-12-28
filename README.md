# PraGa Test V4.0

PraGa Test helps learners select a target role, assess their current skills and practice against an adaptive study plan. This repository contains the Angular 21 client, ASP.NET Core 10 API, EF Core PostgreSQL migrations, background worker and automated tests.

[Live app](https://praga-test.vercel.app) · [Administrator](https://praga-test.vercel.app/admin) · [API health](https://praga-test-api.onrender.com/health) · [Database readiness](https://praga-test-api.onrender.com/ready) · [CI](https://github.com/ProfessorGA/PraGaTest/actions)

**Release status** — Hosted pilot. Sign up and study immediately. Manual approval is separate from email ownership. Generate a one-time recovery code under Settings and store it privately. Email recovery needs a sender. AI generation, live job research and isolated code evaluation require provider credentials. See [deployment](DEPLOYMENT.md) and [the release checks](docs/V4-Verification.md) before inviting learners.

## Start learning

New to work? Use zero experience and Entry level. Try a sample from the dashboard and use course projects in interviews. No CV is required.

Select an industry and role, then take a baseline. Complete all daily questions on five distinct days in your time zone. The comprehensive weekly exam is separate. Explore skills on the dashboard, compare future roles in Career Intelligence, paste a job description or prepare for a text interview. Notes, flashcards, private matches, rewards and learning certificates are available after onboarding.

- [Install on desktop or mobile](docs/INSTALL.md) and [native wrapper](Mobile/)
- [Changes and limitations](V4_CHANGELOG.md) and [prior release](V3_CHANGELOG.md)
- Source lives on v3-development. The existing production integrations follow v2.

Healthcare activities are educational simulations. Never enter patient information. Certificates confer no professional qualification. There is no payment collection.

© PraGa Test · Powered by Alen Mathew Zachariah

## Run locally

Use Node 22.12+ on the Node 22 line, npm, the .NET 10 SDK, Chrome and a dedicated PostgreSQL database. Tests ran on PostgreSQL 17.12. The database login must be able to create schema objects. Keep development and production databases separate.

1. Set the process variable `ConnectionStrings__Forge` to your development Npgsql connection string. The existing workstation script can also use the project-local PostgreSQL cluster if it has already been initialized.
2. In PowerShell run `.\Start-Dev.ps1` from the repository root. This builds the Angular files into Server/wwwroot and starts [localhost on port 5190](http://localhost:5190). Development applies migrations and installs the catalog. Use a fresh browser to verify signup. In Development only, local reset links appear directly in the app.
3. The Windows development script generates private credentials locally if no administrator pair is set. See DevAdmin.ps1 for the local account and storage location. Never run that helper on a public host.
4. Set `$env:DEMO_MODE='true'` before starting only for isolated demos and browser tests. Use the demo selector to switch between the five sample profiles. Each creates a separate development identity. Clear the variable and restart for normal signup.

On other systems, set ASPNETCORE_ENVIRONMENT to Development and ASPNETCORE_URLS to http://localhost:5190. Supply a private development Admin__Email and Admin__Password. Run the following from the repository root.

```sh
npm ci --prefix Client
npm --prefix Client run build
dotnet run --project Server --no-launch-profile
```

For Angular live reload use `npm --prefix Client start` with the backend running. The client uses relative API paths and Client/proxy.json.

## Verify

Run the following in a second PowerShell terminal against a private demo-enabled development database. The browser suite creates local data. Use a disposable database, particularly for repeated runs.

```powershell
dotnet test Tests -c Release
dotnet list Server package --vulnerable --include-transitive
npm.cmd audit --prefix Client
. .\DevAdmin.ps1
npm.cmd --prefix Client test
node Client/load.mjs
node Client/load.mjs --soak
```

Run load tests separately from browser tests. Allow a minute between repeated runs if the development authentication budget has been consumed. The load harness is restricted to localhost and deletes its temporary learners. Never aim these tests at live accounts or a shared production database.

## Reference

- [Administrator guide](ADMIN_GUIDE.md) and [release audit](V3_CHANGELOG.md)
- [Deployment, migration and rollback](DEPLOYMENT.md) and [environment template](.env.example)
- [HTTP and SignalR API](docs/API.md), [OpenAPI](docs/openapi.json), [relational model](docs/ER.md) and [generated SQL](docs/schema.sql)
- [Testing evidence and limitations](docs/Verification.md)
