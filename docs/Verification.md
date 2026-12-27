# V3 validation record

## Local release checks

- Angular production build and .NET 10 Release publish passed. Angular reported CommonJS optimization warnings for the lazy QR encoder and its dependency.
- 21 .NET tests passed. Coverage includes scoring, provider contracts, local week boundaries, two rest days, skipped weeks, repeated dates, optional practice, quiet hours and push destination restrictions.
- 16 Chrome Playwright journeys passed against a dedicated PostgreSQL development database. Tests cover immediate signup, pending learning, medical and Gaming questions, account decisions and session invalidation, separate email status, recovery code reuse, job text, eight text rounds, PDF and DOCX, private notes, an isolated two-player round, duplicate spending, certificate verification, downloads, offline cache and V2 workflows.
- Checked responsive layouts across 320, 390, 768, 960, 1152, 1440, 1920 and 3840 CSS pixels. These simulate common zoom widths. This is not an exhaustive physical monitor, OS scaling, assistive technology or browser matrix.
- npm audit found zero known vulnerabilities in Client and Mobile. The transitive NuGet scan found none in Server. Browser tests exercise cookie authorization, missing mutation header, user isolation, role restrictions, answer visibility, replay prevention, rate limiting and revocation. These checks are scoped regression tests. They do not replace independent penetration testing.
- EF reported no pending model changes. The idempotent SQL applied twice on a disposable database. Both runs reported two migrations, 34 tables and 90 indexes. A separate Neon branch was created before rollout.

## Local authenticated load

Client/load.mjs uses only localhost with dedicated temporary accounts and exercises state, rankings, session reads, answer saves and device lists. The test deleted 12 accounts after each run.

| Pattern | Concurrent learners | Requests | Errors | p50 ms | p95 ms | p99 ms |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Burst | 1 | 36 | 0 | 2 | 10 | 10 |
| Burst | 6 | 216 | 0 | 3 | 17 | 31 |
| Burst | 12 | 648 | 0 | 4 | 23 | 36 |
| Paced for 61.34 s | 12 | 1,440 | 0 | 5 | 14 | 17 |

The burst lasted under a second per stage. These figures measure the local development stack. They do not establish hosted throughput, extended endurance, simultaneous match capacity or third-party latency. Load tests were kept off production. See [reproduction steps](../README.md) and the [historical V2 report](V2-verification.md).

## Outstanding validation

External AI, mail delivery, live vacancy ingestion and isolated execution need credentials. Physical-device install, OS push delivery, native signing and app-store review are outstanding. Production users should treat learning scores, matching and time budgets as estimates. Review the [release boundaries](../V3_CHANGELOG.md) before a wider launch.
