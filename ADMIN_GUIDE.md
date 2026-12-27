# PraGa Test V2.0 administrator guide

Open [Administration](https://praga-test.vercel.app/admin) and sign in with your private operator account. No public default password exists. Use **System → Change administrator password** to replace the bootstrap password. Store the replacement in a password manager and securely remove the one-time local copy after verifying access. Changing the password revokes other sessions.

## Monitor learners

- **Overview** shows registration and activity counts, learning evidence and service health. The user totals exclude admins and demos. API timing and connection counters are process-local and reset after a restart. The live feed shows recent learner activity.
- **Live users** and **Users** support name, email and ID search, status, industry, profession, role and skill filters. Logged in means a valid server session. Online means recent interaction plus a current connection. The default idle threshold is five minutes. Heartbeats are sent about every 22 seconds and stale connections expire after 75 seconds. Multiple tabs count once per learner. Device counts represent active sign-ins, not a hardware inventory. The dashboard refreshes every 15 seconds while visible.
- **AI analytics** uses UTC date ranges and cohort filters. Live status and current totals stay current when a historical learning period is selected. Missing evidence appears separately from a score of zero. Confidence describes sample size. It is not a statistical confidence interval. Period comparisons use first and latest scores within the range. A correct answer meets the 70-point threshold. Retention uses repeated identical questions, and time per answer divides elapsed session time by answered items.
- The AI request button sends measured metrics. External cohort analysis requires at least five assessed learners. Individual analysis requires consent. Review recommendations and the number of assessments before acting. Do not use study scores as employment decisions.
- **Excel, CSV and PDF** download a summary for the current report or learner. Exports create audit entries. Keep reports in approved private storage. CSV and Excel preserve Unicode. The compact PDF uses a limited font and truncates long labels.

## Review an account

Open a learner to see Profile, Learning progress, Task history, Performance, Activity, Devices, Rewards and AI insights. Individual history spans all time. The profile may be empty until onboarding completes. The rewards ledger lists individual credit sources. On Devices, expand a session to see its reference, status, module and available device data. Unknown values are expected when browsers limit details. Behind a proxy the masked address may identify an intermediary. No precise location or keystrokes are captured.

Use Revoke session for a single sign-in or Revoke all sessions to end all access. Suspend invalidates current access. Reactivation permits a fresh login. A password reset sends a private link through the configured sender. Never request credentials from a learner. Review login outcomes under Activity and sensitive operator actions under Audit logs. Sign-in events are trimmed after 90 days and session records 90 days after expiration by the worker.

## Manage content and operations

Maintain industries, professions, roles, mappings, skills, concepts, levels, articles and badges before assigning dependent content. Review AI drafts and reported questions, check the linked sources and keep versioned questions for historical integrity. Configure assessment sizes, scoring weights, daily XP cap, roadmap volume and ranking availability in their respective tabs. XP has no monetary value and never contributes to readiness.

AI and sources controls model selection, daily token budget, market research and refresh settings. Usage shows recorded attempts and the estimated blended token cost. A zero cost without a configured rate is not evidence of free usage. Check the provider invoice. Job and AI access also depend on learner consent. Never paste access tokens into catalog or prompt fields. Use [Render environment settings](DEPLOYMENT.md) for keys.

If signup is paused, check the approved sender and mail key. For stale metrics, verify [readiness](https://praga-test-api.onrender.com/ready), the last worker run, the UTC range and the selected cohort. A free host may take time to wake. Use [the recovery runbook](DEPLOYMENT.md) before making any database changes.
