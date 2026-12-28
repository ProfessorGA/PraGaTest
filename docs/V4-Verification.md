# PraGa Test V4 verification

V3 baseline 94b8f07, integration branch v2. The isolated rerun passed 16 existing journeys. The local probe found absent requested roles and reproduced the average-of-averages defect (72.22% instead of 50%). The V4 feature branch is covered by the existing GitHub Actions push and pull request jobs. This report documents the isolated checks. Hosted acceptance is a separate release step.

| Requirement | Implementation and observed verification | Outstanding or conditional |
|---|---|---|
| 1. Preserve V3 | Existing Angular, .NET, Identity, PostgreSQL, SignalR, PWA and hosting integrations retained. The complete local suite now passes 21 journeys. Private-room timing uses its actual question count. | Provider-dependent features still require credentials. |
| 2. Progress | Shared scoped status, reconnect lookup, page counts and marking milestones. Verified during baseline, import and save flows. | Single waits are indeterminate. Reload is offered for interrupted reads. Some failures require retrying from the source form. No exhaustive cold-start or interrupted-worker matrix. |
| 3. Immediate access | Tested pending registration, Entry profile, double start, refresh, ten graded questions, provisional evidence, preserved XP after approval, revocation, separate username, mixed-case duplicate prevention, protected support, code reuse, cutoff and suspended or rejected access. | External delivery is unconfigured. Identity verification is an operator responsibility. |
| 4. Career coverage | All 112 enabled roles passed the structural inventory on the upgraded fixture. Tests cover Gaming, Medical, IT, industry switches, exact token distinctions and Bengaluru. | Several tasks share evaluation patterns. Structural availability does not establish independent industry or clinical review of every question or path. |
| 5. Daily content | Regional and local-date logic, persisted checkpoints, privacy, provider mocks and fallback. Admin preview, retry, corrections and reversals available. | No live hiring-data comparison, unattended midnight restart or exhaustive concurrent reversal test. External outages limit freshness. |
| 6. Evidence | xUnit covers zero, 1/1, stale, 280 sessions, conflicting evidence, threshold changes, repeated attempts, delayed recall and fully evidenced 100%. Browser tests cover answer review, analytics, report downloads and pending history. | Older evidence lacks immutable provenance. Legacy high scores are retained separately. No independent psychometric calibration or exhaustive per-cell export comparison. |
| 7. Standings | Verified 1, 1, 3 ties, private rooms, spending, opt-out, scoped ranks, filter retention and two connected learners within three seconds on loopback. | No load or synthetic enrollment on production. Production multi-learner latency is unmeasured. |
| 8. Documents | Tested two columns, overlapping dates (36 distinct months), mixed local English OCR, 16 pages over 16,000 characters, last-page qualification, DOCX header/table, original comparison and explicit acceptance. Rendered the PDF and Word DOCX and independently extracted both confirmed fields in both outputs. | English OCR only. Atypical columns, embedded images, unclear headings, date ambiguities and role transitions require manual review. DOCX parsing runs in the API with bounds, without a dedicated process sandbox. Summary rewrites depend on AI. |
| 9. Communication | SQL, coordinator, follow-up, retry, comparison and eight-round tests passed. Checklist and Malayalam guidance available without providers. | Local hints use examples and templates. They cannot establish technical correctness or verify employment claims. |
| 10. Coding | All 18 editors discoverable. Editor-only status, draft separation and fail-closed behavior tested. Python provider simulation verifies the chosen ID and limits. | No authorized live Judge0 runtime. Zero languages externally executed. SQLite and API exercises use disposable synthetic fixtures. API validation uses request data, not an HTTP server. |
| 11. Release | npm ci, Angular production build, .NET Release tests (25 passed), dotnet publish, no pending EF changes, isolated Playwright suite, database checks and load checks passed. | Accessibility, true browser zoom, installed PWA variants and both themes were not exhaustively tested in every combination. |

## Migration rehearsal

- Applied docs/schema.sql twice to an empty PostgreSQL database. Both passes returned 3 migrations, 36 tables and 94 indexes.
- Started from a populated local V3 template. Upgraded to EvidenceV4, reversed to WorkspaceV3 and upgraded again in a disposable database. All stages retained 19 accounts, 1 role assignment, 230 attempts, 986 answers and 39,412 XP equal to ledger credits. The fixture had zero positive consent flags and zero issued certificates. Four historic score rows at or above 90 remained legacy. Before cutover they were numeric records. After cutover they do not establish V4 expertise. No XP adjustments.
- Use the authenticated administrator reconciliation endpoint to inspect the cutover snapshot and current totals. Keep hosted totals private. Preserve original records and use a compatible code rollback if needed.

## Security and capacity

The client audit reported zero vulnerabilities and the configured .NET package sources reported no vulnerable packages including transitive dependencies. The functional checks exercise authorization, session revocation, account isolation, invalid uploads, privacy and request limits. These checks do not constitute an independent penetration test. The build retains CommonJS optimization warnings for browser libraries.

Localhost only, 12 disposable users per run, deleted after each run. The burst ramp issued 900 requests without errors. At 12 concurrent clients p95 was 38 ms and p99 was 54 ms. The 61-second run issued 1,440 requests without errors, p95 18 ms and p99 23 ms. These figures describe the local server and database only.

## Synthetic evidence

[First steps](v4/fresher.png) · [CV review](v4/cv.png) · [Interview retry](v4/interview.png) · [Rendered PDF](v4/pdf.png) · [Rendered DOCX](v4/docx.png)

Both accepted fields, the bilingual project and final-page qualification, survived both renderings. No missing or invented fact among those two fields. No population-wide field accuracy is inferred from that sample. See [catalog coverage](CatalogCoverage.md) and [scoring specification](Scoring.md).

## Engineering references

- [ASP.NET Core Identity](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.identity.usermanager-1?view=aspnetcore-10.0)
- [OWASP recovery](https://cheatsheetseries.owasp.org/cheatsheets/Forgot_Password_Cheat_Sheet.html)
- [OWASP uploads](https://cheatsheetseries.owasp.org/cheatsheets/File_Upload_Cheat_Sheet.html)
- [Accessible progress](https://developer.mozilla.org/en-US/docs/Web/Accessibility/ARIA/Reference/Roles/progressbar_role)
- [SignalR reconnection](https://learn.microsoft.com/en-us/aspnet/core/signalr/javascript-client?view=aspnetcore-10.0)
- [PostgreSQL window functions](https://www.postgresql.org/docs/17/functions-window.html)
- [Render service constraints](https://render.com/docs/free)
- [Judge0 API](https://ce.judge0.com/)
