# PraGa Test V2.0 verification

Release code [1b89750](https://github.com/ProfessorGA/PraGaTest/commit/1b89750) · [GitHub Actions evidence](https://github.com/ProfessorGA/PraGaTest/actions/runs/52054789530) · [Reproduction steps](../README.md)

## Automated results

| Check | Result |
| --- | --- |
| Angular production build | Passed. About 131 kB estimated initial transfer, with report libraries loaded on demand |
| .NET 10 | Debug build without warnings, Release publish and 14 passing test cases |
| EF Core | No pending model changes. Generated PostgreSQL idempotent SQL, applied migration to local and hosted databases, booted again successfully |
| Browser and API | 12 passed locally in 22.2 seconds. CI also passed on Linux with an isolated PostgreSQL service |
| Runtime and build dependencies | npm audit returned zero known advisories after replacing the original Excel library and updating the lockfile. NuGet reported none for Server including transitive packages |
| Live | HTTPS frontend, admin deep link, authenticated reload, role-only API, long polling, logout, readiness, empty learner counts and worker imports verified |

The 14 .NET cases cover scoring, multi-select correctness, streaks, duplicate detection and provider contracts. Controlled HTTP responses exercise consent, linked market evidence, isolated-code settings, tutor retries, caching and rejection of unverified AI answers. These tests do not establish the accuracy or availability of an external provider.

The 12 browser journeys exercise registration, confirmation, duplicate emails, reset and session restoration, profile drafts, assessment setup, redaction before submission, history after a role change, daily work, weekly structure, practice modes, roadmap and lessons, bookmarks, notifications, account deletion, responsive navigation, administrator access and exports. The V2 journey checks two tabs and a second sign-in, counting one unique online learner, session metadata, one-device revocation, all-device logout, all eight learner tabs and report content. It also checks the 12 scope/period combinations, mismatched cohorts, privacy opt-out, duplicate XP prevention and denied external analysis without consent.

In additional local checks, an API request submitted a correct answer, the open weekly leaderboard updated through SignalR and preserved the selected target role and period. The ledger received positive XP. Suspending the learner invalidated the active session and reactivation allowed a fresh login. The temporary learner was deleted.

A raw PostgreSQL client initially rejected the encoding marker emitted by the EF script generator. The checked-in SQL is UTF-8 without that marker. Running it twice on a new isolated database yielded the same 29 tables, 76 indexes and one migration record on each pass. The temporary database was removed.

## Defensive checks

- A missing login returned 401 for learner data. A learner received 403 for admin calls. Cross-account session reads failed. A state change without the required header failed. Closed assessment changes failed. Unsupported résumé formats and invalid avatar content were rejected. The local API returned 429 after exhausting its request budget.
- Reviewed Identity password policy, lockout, server-side authorization, ownership filters, EF parameterization, production origin checks, CSP, Angular escaping, XML restrictions, size limits, cache control and filtered leaderboard fields. The production cookie had Secure, HttpOnly and SameSite=Strict flags. The production administrator session survived a Render redeploy, after which all operator sessions were revoked and a new login verified.
- One long-poll response returned 502 during the deployment transition. The refreshed browser authenticated to the new API, and subsequent SignalR negotiation and polling succeeded. A 401 from a stale poll after logout is expected.
- Dependencies had findings during the first audit. The Excel download now uses a write-only Open XML package with text cells and separately loaded compression. CSV formula prefixes are escaped. The test opens the workbook package and checks its worksheet, parses the PDF and checks the CSV content.
- This is a scoped engineering review and automated regression suite. It does not include independent penetration testing, exhaustive malicious-document testing, a privacy compliance certification or a provider security assessment. Upload parsing occurs in process. Rate limiting is per process and may group clients behind the same proxy. Use an isolated parser and verified ingress-aware limits before scaling to untrusted high-volume traffic.

## Local load results

Windows development host, PostgreSQL 17.12, loopback HTTP, demo-enabled isolated development database. Each run registered, verified and authenticated 12 temporary learners, initialized their profiles, submitted practice and opened a draft. The measured mix rotated between application state, weekly rankings, completed and open sessions, answer writes and device history. Setup and deletion are excluded from latency statistics.

| Phase | Concurrent clients | Requests | Elapsed | Requests/s | Median | p95 | p99 | Errors |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Burst | 1 | 36 | 0.31 s | 115 | 2 ms | 90 ms | 108 ms | 0 |
| Burst | 6 | 216 | 0.34 s | 643 | 3 ms | 84 ms | 95 ms | 0 |
| Burst | 12 | 648 | 0.65 s | 1,004 | 4 ms | 87 ms | 94 ms | 0 |
| Paced, 500 ms pause per client | 12 | 1,440 | 61.98 s | 23 | 4 ms | 55 ms | 96 ms | 0 |

Both runs deleted all 12 temporary learners. The final 2,340 measured requests had zero errors. Brief burst rates do not predict production throughput. These results exclude hosting latency, cold starts, high-volume admin reports, load on SignalR and external services. A longer staging test with representative data and production-like resource limits is still needed to set capacity targets. No synthetic production learner data was created.

## Deployment and display

Vercel served the signup page and protected /admin route. Render returned healthy and Neon returned connected. Production reported demo disabled, no learner accounts, zero completed assessments and a completed worker run with 27 Microsoft feed entries. The administrator could sign in after the bootstrap settings were removed. Signup, password reset and external provider calls were not tested with live credentials.

Checked widths from 320 to 1440 across journeys. WebKit iPhone 13 and iPad Pro and Chromium Pixel 7 emulation showed no horizontal document overflow or page exceptions on the public signup and local demo dashboard. Also checked 125% and 150% equivalent desktop viewport and scale factors. These are emulated checks, not physical devices or manual native zoom checks.
