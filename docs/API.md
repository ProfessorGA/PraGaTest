# HTTP and real-time interface

All /api endpoints except authentication and public certificate lookup require an ASP.NET Core Identity application cookie. Send mutations from the same origin with `X-Forge: 1`. The production allowlist uses PublicUrl. Use same-origin Vercel rewrites for cookie sessions. Use JSON unless otherwise marked. Failures use HTTP 400 for invalid input, 401 for missing authentication, 403 for forbidden operations, 409 for database conflicts, and 429 for throttling. Validation messages appear in the error property. Development exposes [OpenAPI JSON](http://localhost:5190/openapi/v1.json).

| Method and path | Inputs and result |
| --- | --- |
| GET /api/auth/status | Authentication, admin, mail and local demo availability |
| POST /api/auth/demo/{index} | Development only. 0–4 creates a new isolated demo account and signs in |
| POST /api/auth/register | fullName, email, password, confirm, accept. Returns Pending Approval. Log in immediately |
| POST /api/auth/recover | email, single-use code, password. Revokes sessions |
| POST /api/recovery-code | Current password. Returns a replacement code once |
| POST /api/auth/login | email, password, remember |
| POST /api/auth/forgot | email. Starts reset |
| POST /api/auth/reset | email, token, password |
| POST /api/auth/logout | Empty object. Clears cookie |
| GET /api/state | Profile, goals, catalog, self-reports, skills, active plan, recent sessions and scores, ranking, notifications, bookmarks, provider availability and settings |
| POST /api/profile | profile, goal, skills. Returns change flag. Creates a new goal on role, level or location change |
| POST /api/account | email set to change, password and token as new password. For deletion use email set to delete and current password |
| POST /api/resume | Multipart file and consent. Returns draft only, no automatic profile writes |
| POST /api/refresh | Research current goal when authorized and configured |
| POST /api/start | mode, count, skillId, topic, difficulty, format, timed, optional activityId. Returns id |
| GET /api/session/{id} | session, serverTime, questions and scores. Solutions and grades are hidden before submission |
| POST /api/answer | id is the answer row ID returned by session, plus value and flag. Join multiple selections with a vertical bar |
| POST /api/finish/{id} | Finalizes the session. Repeated calls cannot add XP |
| POST /api/lesson/{skillId} | follow is an optional question. Returns lesson, source link and AI indicator |
| POST /api/complete/{activityId} | Completes a roadmap activity |
| POST /api/renew | Generates another cycle after the current plan is finished |
| POST /api/pin/{entryId} | Toggles a bookmark |
| POST /api/read | Marks notifications as read |
| POST /api/report | itemId and note |
| GET /api/board | scope is Global, Industry, Profession or Target role. period is Weekly, Monthly or All time. Optional industry, profession, role, search and page |
| GET /api/admin?page=1 | Admin only. User page, configuration, mappings, questions, reports, usage and audit rows |
| POST /api/admin/{action} | Admin only. Actions are member, entry, mapping, question, issue, notice and settings. Send the corresponding record. Omit id for a new record |
| GET /health and /ready | Public liveness and PostgreSQL readiness |
| POST /api/draft | Onboarding step, profile, goal, skills and industry. Only while onboarding |
| GET /api/devices | Last 50 sessions of the caller |
| POST /api/devices/revoke | Session reference or all set to true |
| GET /api/admin/monitor | UTC from and until (exclusive), optional numeric industry, profession, role and skill. Returns live users, totals, system and period analysis |
| GET /api/admin/person/{id} | Authorized learner history, devices, evidence and XP ledger |
| POST /api/admin/person/{id}/revoke | Reference or all flag |
| POST /api/admin/person/{id}/reset | Starts delivery to the registered address when mail is enabled |
| POST /api/admin/insight | Date range and optional cohort IDs or person. Consent required for individual analysis |
| POST /api/admin/export | Audits the report format and target before local file creation |
| SignalR /board | Authenticated long polling. Heartbeat accepts module, secondsIdle and allowed device JSON. The changed event triggers a fresh filtered ranking query |

### Example session

```json
{
  "mode": "Topic practice",
  "count": 5,
  "difficulty": "Adaptive",
  "format": "Mixed",
  "timed": false,
  "skillId": 0,
  "topic": ""
}
```

Skill ID 0 uses the active role. Obtain all catalog IDs from state, including parent relationships for onboarding. The server controls counts for Initial assessment, Daily challenge and Weekly assessment. A timed session allows 90 seconds per question. The server rejects late answer edits. Submit the saved answers to obtain results even after time expires.

Daily challenge dates and five-day consistency follow the configured time zone and Monday week boundaries. The separate comprehensive weekly assessment keeps its UTC period. The state response includes the most recent 250 sessions. Rankings use 20 rows per page and provide total, matches and myRank. The monitor returns the matching learner population. The review list contains the newest 500 question versions and the latest 100 reports, provider calls and audit records.


## V3 additions

See [OpenAPI](openapi.json) for request schemas. State includes approval, emailConfirmed, tier, time zone, five-day week, capability bands, languages, job, preferences and catalog mappings. Review notes are restricted to administrators.

| Route | Contract |
| --- | --- |
| POST /api/zone | title holds a time zone ID such as Asia/Kolkata. Supply an empty route |
| POST /api/draft | Save onboarding step, profile, industry, goal and skills |
| GET /api/studio | Own files, certificates, XP balance, transactions, supported languages and public push key |
| POST /api/file | kind, key, data object and optional delete. 65,000 characters per object. Use main for primary preferences, subscription or current job |
| POST /api/resume | Multipart file and document=true extracts text from TXT, PDF or DOCX up to 5 MB |
| POST /api/posting | title holds an approved HTTPS job board URL. Returns plain text |
| POST /api/coach | kind, text, language. Requires consent and a configured AI provider. Returns structured suggestions |
| POST /api/compile | language, code, input, expected. Requires consent and a dedicated external sandbox |
| POST /api/room | action is create, join, start, state or answer. Supply skill or profession, capacity and seconds at creation, then code and a zero-based number and value for answers |
| POST /api/redeem | Reward catalog id. Debits available XP once |
| POST /api/certificate | Empty object. Issues newly eligible milestones |
| GET /api/certificate/{code} | Public UUID lookup of active achievements. Returns 404 for missing or revoked records |
| GET /api/admin/approvals | Reviewable learners, activity and internal notes |
| POST /api/admin/approval | ids, action, optional note and tier. Approve up to 100. Reject, Suspend, Reactivate, Note and Plan operate on one learner |
| GET /api/admin/operations | UTC from and exclusive until. Optional numeric industry, profession, role and level |
| POST /api/admin/control/{kind} | id. Closes a room or revokes a certificate |
| POST /api/admin/plans | free, pro, premium objects with limit and features. Features lists disabled modules |

SignalR accountChanged refreshes the affected account. roomChanged tells participants to retrieve the server-authoritative state. No answer key is broadcast.
