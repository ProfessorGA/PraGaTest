# Relational model

The [PostgreSQL deployment script](schema.sql) is generated from the EF Core migrations. This diagram shows the principal domain relationships. Identity also maintains external logins, token stores and role claims.

```mermaid
erDiagram
 AspNetUsers ||--o{ Files : owns
 AspNetUsers ||--o{ Certificates : earns
 AspNetUsers ||--o{ Rooms : hosts
 Rooms ||--o{ Players : includes
 Rooms ||--o{ Plays : records
 AspNetUsers ||--o{ Players : joins
 AspNetUsers ||--o{ Plays : answers
 AspNetUsers ||--o{ Logins : authenticates
 AspNetUsers ||--o{ Visits : records
 AspNetUsers ||--o{ Ledger : credits
 AspNetUsers ||--o| Profiles : has
 AspNetUsers ||--o{ AspNetUserRoles : assigned
 AspNetRoles ||--o{ AspNetUserRoles : grants
 AspNetUsers ||--o{ Goals : owns
 AspNetUsers ||--o{ Claims : reports
 Catalog ||--o{ Claims : skill
 Catalog ||--o{ Catalog : parent
 Catalog ||--o{ Profiles : industry_profession_role
 Catalog ||--o{ Goals : role_and_level
 Catalog ||--o{ Requirements : role_and_skill
 Goals ||--o{ MarketHistory : researched
 MarketHistory o|--o{ Requirements : snapshot
 Goals ||--o{ Roadmap : schedules
 Catalog ||--o{ Roadmap : topic
 Goals ||--o{ Sessions : assessed
 AspNetUsers ||--o{ Sessions : earns_XP
 Sessions ||--|{ Answers : contains
 Questions ||--o{ Answers : version
 Catalog ||--o{ Questions : tests
 AspNetUsers o|--o{ Questions : private_drafts
 Sessions ||--o{ Scores : evidence
 Catalog ||--o{ Scores : evaluates
 AspNetUsers ||--o{ Notifications : receives
 AspNetUsers ||--o{ Awards : earns
 Catalog ||--o{ Awards : badge
 AspNetUsers ||--o{ Bookmarks : saves
 Catalog ||--o{ Bookmarks : article
 AspNetUsers ||--o{ Reports : submits
 Questions ||--o{ Reports : concerns
 Usage {
  int Id PK
  string Hash
  string Task
  string Model
  int Tokens
  float Cost
  bool Success
 }
 Logs {
  int Id PK
  string Actor
  string Action
  datetime Created
 }
```

## Storage choices

- Catalog has typed rows for industries, professions, roles, skills, levels, badges, reading material, and settings. ParentId links profession to industry, role to profession, article to skill and optional scoring override to role. A filtered unique index on Goals enforces one active goal per user.
- Requirements with a null ResearchId are editorial mappings. A completed market fetch writes a dated snapshot and its requirements in one transaction. The source list is stored as JSON.
- Sessions stores attempts of every kind. A non-null period is unique by member for daily and weekly sessions. Submitted rows retain total XP and readiness. Ledger stores separate credits with a unique member and source reference. Scores stores each skill change. Streaks, ranks, and levels are derived from submitted attempts. PostgreSQL xmin optimistic concurrency protects saves and finalization.
- Answers is the session-question join and stores flags, submissions, evaluations and explanations. Questions contains versioned prompts with JSON options and coding test vectors. New versions preserve old evaluations. The browser receives an explicit redacted projection until submission.
- Each Roadmap row is one activity. Goal, cycle, day and kind are unique together. A completed activity keeps its Done timestamp across replanning.
- Server time is UTC. Identity handles authentication, token validation and role membership. Learner endpoints derive ownership from authenticated claims. No stored resume files are required.


- Logins stores revocable device sessions and Visits records sign-in outcomes. Active SignalR connections are ephemeral. DataProtectionKeys stores the protected key ring. Logs records administrator actions and Usage holds provider metrics.

## WorkspaceV3

Approval and suspension are separate from EmailConfirmed. Files are keyed by owner, kind and item key. Recovery stores a password hash of a single-use code. Subscription and Recovery records are excluded from studio downloads. Certificates have unique public references. The wallet uses submitted XP less negative ledger transactions. Each reward can be claimed once per member. A room accepts one play per member per question number. Room scores never enter assessment evidence.
