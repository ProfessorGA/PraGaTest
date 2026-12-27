# HTTP and real-time interface

All endpoints except authentication require an ASP.NET Core Identity application cookie. Send mutations from the same origin with `X-Forge: 1`. Cross-origin requests are not enabled. Use JSON unless otherwise marked. Failures use HTTP 400 for invalid input, 401 for missing authentication, 403 for forbidden operations, 409 for database conflicts, and 429 for throttling. Validation messages appear in the error property. Development exposes [OpenAPI JSON](http://localhost:5186/openapi/v1.json).

| Method and path | Inputs and result |
| --- | --- |
| GET /api/auth/status | Authentication, admin and local demo availability |
| POST /api/auth/demo/{index} | Development only. 0–4 creates a new isolated demo account and signs in |
| POST /api/auth/register | email, password. Starts verification |
| POST /api/auth/resend | email. Issues another verification link |
| POST /api/auth/verify | email, token |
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
| GET /api/board | scope is Global, Industry, Profession or Target role. period is Weekly, Monthly or All time |
| GET /api/admin/?page=1 | Admin only. User page, configuration, mappings, questions, reports, usage and audit rows |
| POST /api/admin/{action} | Admin only. Actions are member, entry, mapping, question, issue, notice and settings. Send the corresponding record. Omit id for a new record |
| SignalR /board | Authenticated clients listen for changed and fetch their own filtered standings |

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

Daily and weekly periods follow UTC with Monday week boundaries. The state response includes the most recent 250 sessions. Leaderboards show the top 100 plus the current learner. Administrator user pages contain 50 records. The review list contains the newest 500 question versions and the latest 100 reports, provider calls and audit records.

