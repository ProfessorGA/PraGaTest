# PraGa Test V4.0 administrator guide

Open [Administration](https://praga-test.vercel.app/admin) and sign in with your private operator account. No public default password exists. Use **System → Change administrator password** to replace the bootstrap password. Store the replacement in a password manager and securely remove the one-time local copy after verifying access. Changing the password revokes other sessions.

## Review new registrations

1. Open **Account approvals**. Filter by status or search for a learner. Check profile, current industry, target, sign-in history and completed work. A new account can study before review.
2. Add an internal note as needed. Choose Approve for a single account or select up to 100 visible pending accounts for bulk approval. The learner receives an approval badge. Email ownership remains separate.
3. Reject or suspend to revoke access. Reactivating a rejected account returns it to pending. Lifting a suspension restores its previous approval decision. Check Audit logs. Keep private notes minimal.
4. A learner can generate a single-use recovery code with their current password in Settings. A replacement invalidates the old code. The optional email reset needs a sender. Never request a code from a learner.

## Configure V3

- **Assessments** sets 3–5 daily questions. **System** sets capability bands and languages. Five days complete a Monday–Sunday week. The separate exam still uses its configured section counts.
- Use **Industry**, **Profession**, **Role**, **Skill** and **Mappings** to maintain the new tracks. Review new content with a qualified local educator. Current materials cover safety and ethics with examples from the [WHO](https://www.who.int/news-room/fact-sheets/detail/patient-safety), the [UK NMC](https://www.nmc.org.uk/standards/code/) and [UK HCPC](https://www.hcpc-uk.org/standards/standards-of-conduct-performance-and-ethics/). They do not constitute a clinical curriculum or professional credential.
- **V3 management** filters cohort activity by industry, profession, role, level and date. Counts reflect saved records updated in the range and coaching requests. A completed week needs five dates within the filter. PWA installation records depend on browser event support. Room and certificate actions apply to the selected cohort across dates. Closing or revoking is permanent. QR verification stops reporting revoked certificates.
- Set coaching limits and disabled modules for Free, Pro and Premium here. Assign the tier under **Account approvals**. Billing is disabled. **Reward** entries use a positive integer XP price. Built-in cosmetics have app behavior. Additional catalog entries require a fulfillment process.
- **Notifications** controls announcements. Browser push needs individual permission and a supported provider. The worker respects quiet hours for reminder delivery. Never include private details in broadcasts.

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

For stale metrics, verify [readiness](https://praga-test-api.onrender.com/ready), the last worker run, the UTC range and the selected cohort. A free host may take time to wake. Use [the recovery runbook](DEPLOYMENT.md) before making any database changes.

## V4 operating notes

- In Users, open Sign-in help after independent identity verification. Confirm the reason and reauthenticate. Alias changes leave login unchanged. Usernames are unique case-insensitive alternatives to email. Corrected email addresses must be verified separately. Privileged changes revoke sessions. Hand a reset code to the verified learner privately. The operator code expires after 15 minutes and is shown once. Never copy it into audit notes.
- Approval and email verification are separate. Rejecting or suspending stops access. Approval retains learning history. Unlocking credentials does not restore approval.
- Under V4 management, check source freshness and coverage before opening a new role. Save new roles disabled, map skills, provide reviewed material, then enable. Use the impact preview before confirming any correction. Record the revision number for reversal.
- Use the scoring specification for interpretation. Insufficient data does not establish weakness. The administrator reconciliation endpoint reports aggregate before and current values and never awards XP.
