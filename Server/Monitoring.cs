using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using static Forge.Access;
namespace Forge;

public static class Monitoring
{
    public static void MonitorRoutes(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin").RequireAuthorization(b => b.RequireRole("Admin"));
        group.MapGet("/monitor", Report);
        group.MapGet("/person/{id}", Details);
        group.MapPost("/person/{id}/revoke", async (string id, Revocation r, Db db, Presence p, ClaimsPrincipal actor) =>
        {
            Check(id != actor.Uid() && await Learners(db).AnyAsync(x => x.Id == id) && (r.Reference != null || r.All), "Choose a learner and device.");
            await Sessions.Close(db, id, r.All ? null : r.Reference, p);
            await AuditAction(db, actor, "Revoked sessions for " + id);
        });
        group.MapPost("/person/{id}/reset", async (string id, Db db, UserManager<Member> users, IConfiguration config, IWebHostEnvironment env, ClaimsPrincipal actor) =>
        {
            var member = await Learners(db).SingleAsync(m => m.Id == id);
            await AuditAction(db, actor, "Requested reset for " + id);
            await Accounts.Send(member, true, users, config, env);
        });
        group.MapPost("/export", async (Message e, Db db, ClaimsPrincipal actor) =>
        {
            Check(e.Title.Length <= 100 && e.Route.Length <= 100, "Invalid export.");
            await AuditAction(db, actor, "Report export " + e.Title + " " + e.Route);
        });
        group.MapPost("/insight", async (Query q, Db db, ClaimsPrincipal actor, Mentor ai) =>
        {
            var result = await Aggregate(db, q);
            Check(result.Count > 0, "No assessed data.");
            if (q.Person != null)
                Check(await db.Profiles.AnyAsync(x => x.MemberId == q.Person && x.Consent), "Learner has not consented to external analysis.");
            else
                Check(result.Count >= 5, "External cohort analysis requires five assessed learners.");
            await AuditAction(db, actor, "AI analysis " + (q.Person ?? "cohort"));
            return Results.Ok(await ai.Insight(result.Analysis) ?? throw new InvalidInput("AI analysis unavailable. Review measured results instead."));
        }).RequireRateLimiting("generate");
    }
    static async Task AuditAction(Db db, ClaimsPrincipal actor, string action)
    {
        db.Logs.Add(new Audit { Actor = actor.Identity!.Name!, Action = action });
        await db.SaveChangesAsync();
    }
    public record Query(DateTime From, DateTime Until, int Industry = 0, int Profession = 0, int Role = 0, int Skill = 0, string? Person = null);
    static IQueryable<Member> Learners(Db db) => db.Users.AsNoTracking().Where(x => !x.Demo && !db.UserRoles.Any(r => r.UserId == x.Id && db.Roles.Any(role => role.Id == r.RoleId && role.Name == "Admin")));
    static int Longest(IEnumerable<DateTime> times)
    {
        DateTime? last = null;
        int max = 0, n = 0;
        foreach (var d in times.Select(x => x.Date).Distinct().Order())
        {
            n = last?.AddDays(1) == d ? n + 1 : 1;
            max = Math.Max(max, n);
            last = d;
        }
        return max;
    }
    static async Task<(int Count, object Analysis)> Aggregate(Db db, Query q)
    {
        var start = q.From.ToUniversalTime();
        var stop = q.Until.ToUniversalTime();
        Check(start < stop, "Choose an ordered date range.");
        var attempts = from a in db.Sessions.AsNoTracking()
                       join m in Learners(db) on a.MemberId equals m.Id
                       join g in db.Goals on a.GoalId equals g.Id
                       join p in db.Profiles on m.Id equals p.MemberId
                       where a.Submitted >= start && a.Submitted < stop && (q.Person == null || a.MemberId == q.Person)
                       && (q.Industry == 0 || q.Industry == p.IndustryId) && (q.Profession == 0 || q.Profession == p.ProfessionId)
                       && (q.Role == 0 || q.Role == g.RoleId) && (q.Skill == 0 || db.Scores.Any(x => x.AttemptId == a.Id && x.SkillId == q.Skill))
                       select a;
        var rows = await attempts.OrderBy(x => x.Submitted).ToArrayAsync();
        var answers = await (from x in db.Answers.AsNoTracking()
                             join a in attempts on x.AttemptId equals a.Id
                             where q.Skill == 0 || q.Skill == x.Question.SkillId
                             select new
                             {
                                 x.ItemId,
                                 x.Question.SkillId,
                                 x.Question.Difficulty,
                                 x.Question.Format,
                                 x.Score,
                                 answered = x.Value != "",evaluated=x.Basis=="Reviewed"||x.Basis=="Isolated tests",
                                 a.MemberId,
                                 a.Submitted
                             }).ToListAsync();
        var evidence = await (from e in db.Scores join a in attempts on e.AttemptId equals a.Id where q.Skill == 0 || q.Skill == e.SkillId orderby a.Submitted select new { e.SkillId, e.Score, a.MemberId }).ToListAsync();
        var names = await db.Catalog.AsNoTracking().ToDictionaryAsync(e => e.Id, e => e.Name);
        var groups = rows.GroupBy(x => x.MemberId).ToArray();
        int? Mean(IEnumerable<int> ns) => ns.Any() ? Scoring.Avg(ns) : null;
        var skillData = evidence.GroupBy(x => x.SkillId).Select(g =>
        {
            var learners = g.GroupBy(x => x.MemberId).ToArray();
            var repeated = learners.Where(x => x.Count() > 1).ToArray();
            return new
            {
                name = names[g.Key],
                learners = learners.Length,
                average = Mean(learners.Select(x => x.Last().Score)),
                assessed = g.Count(),
                retests = repeated.Length,
                change = Mean(repeated.Select(x => x.Last().Score - x.First().Score))
            };
        }).OrderBy(x => x.average).ToArray();
        var answered = answers.Where(x => x.answered&&x.evaluated).ToList();
        var retests = answered.GroupBy(x => new { x.MemberId, x.ItemId }).Where(g => g.Count() > 1).Select(g => g.OrderBy(x => x.Submitted).ToArray()).ToArray();
        var retained = retests.Where(a => a[0].Score >= 70).ToArray();
        var analysis = new
        {
            secondsPerAnswer = answered.Count == 0 ? (int?)null : (int)Math.Round(rows.Sum(x => (double)x.Seconds) / answered.Count),
            repeatedMistakes = retests.Count(a => a.Count(x => x.Score < 70) > 1),
            retentionSamples = retained.Length,
            retentionPercent = Mean(retained.Select(a => a[^1].Score >= 70 ? 100 : 0)),
            topics = answered.GroupBy(x => new { x.SkillId, x.Format }).Select(g => new { skill = names[g.Key.SkillId], format = g.Key.Format, mean = Mean(g.Select(x => x.Score)), count = g.Count() }).OrderBy(x => x.mean).ToArray(),
            assessed = groups.Length,
            assessments = rows.Length,
            answered = answers.Count(x => x.answered),
            skipped = answers.Count(x => !x.answered),
            evaluated=answered.Count, pending=answers.Count(x=>x.answered&&!x.evaluated),correct = answered.Count(x => x.Score >= 70),
            incorrect = answered.Count(x => x.Score < 70),
            version=Measurement.Version,accuracy = new Ratio(answered.Count(x=>x.Score>=70),answered.Count).Percent,
            readiness = Mean(groups.Select(g => g.Last().Readiness)),
            knowledge = Mean(groups.Select(g => g.Last().Breakdown.As<int?[]>().FirstOrDefault()).OfType<int>()),
            practical = Mean(answers.Where(x => x.Format == "Practical" || x.Format == "Coding").Select(x => x.Score)),
            improvement = Mean(groups.Where(x => x.Count() > 1).Select(x => x.Last().Readiness - x.First().Readiness)),
            consistency = Mean(groups.Select(g => g.Last().Consistency)),
            xp = rows.Sum(x => x.Xp),
            minutes = rows.Sum(x => (long)x.Seconds) / 60,
            averageSeconds = Mean(rows.Select(x => x.Seconds)),
            daily = rows.Count(x => x.Mode == "Daily challenge"),
            weekly = rows.Count(x => x.Mode == "Weekly assessment"),
            practice = rows.Count(x => x.Mode is not ("Daily challenge" or "Weekly assessment" or "Initial assessment")),
            practicalTasks = answers.Count(x => x.answered && (x.Format == "Practical" || x.Format == "Coding")),
            confidence = groups.Length < 5 || rows.Length < 10 ? "Limited evidence" : groups.Length < 25 ? "Developing" : "Broader sample",
            skillData,
            difficult = answers.Where(x => x.answered && x.Score < 70).GroupBy(x => x.ItemId).OrderByDescending(g => g.Count()).Take(12).Select(g => new { question = g.Key, skill = names[g.First().SkillId], missed = g.Count() }).ToArray(),
            difficulty = answers.GroupBy(x => x.Difficulty).Select(g => new { label = g.Key, score = Mean(g.Select(x => x.Score)), count = g.Count() }).ToArray(),
            distribution = new[] { 0, 20, 40, 60, 80 }.Select(low => new { low, count = groups.Count(g => g.Last().Readiness >= low && g.Last().Readiness < (low == 80 ? 101 : low + 20)) }).ToArray(),
            trend = rows.GroupBy(x => x.Submitted!.Value.Date).Select(g => new { day = g.Key, count = g.Count(), accuracy=Measurement.Accuracy(g).Percent, score = Mean(g.Select(x => x.Readiness)), practical = Mean(g.Select(x => x.Practical)) }).ToArray()
        };
        return (groups.Length, analysis);
    }
    static async Task<IResult> Report(Db db, Presence presence, DateTime from, DateTime until, int industry = 0, int profession = 0, int role = 0, int skill = 0)
    {
        var now = DateTime.UtcNow;
        var today = now.Date;
        var week = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var month = today.AddDays(1 - today.Day);
        var rules = await db.Config();
        var members = await (from m in Learners(db)
                             join p in db.Profiles on m.Id equals p.MemberId into profiles
                             from p in profiles.DefaultIfEmpty()
                             join g in db.Goals.Where(x => x.Active) on m.Id equals g.MemberId into goals
                             from g in goals.DefaultIfEmpty()
                             where (industry == 0 || p.IndustryId == industry) && (profession == 0 || p.ProfessionId == profession) && (role == 0 || g.RoleId == role)
                             && (skill == 0 || db.Claims.Any(x => x.MemberId == m.Id && x.SkillId == skill) || db.Requirements.Any(x => x.RoleId == g.RoleId && x.SkillId == skill))
                             select new
                             {
                                 m.Id,
                                 m.Email,m.UserName,
                                 m.FullName,
                                 m.EmailConfirmed,
                                 m.Approval,
                                 m.Suspended,
                                 m.Created,
                                 picture = p == null ? "" : p.Picture,
                                 industry = (int?)p.IndustryId,
                                 profession = (int?)p.ProfessionId,
                                 role = (int?)g.RoleId,
                                 goal = (int?)g.Id
                             }).ToListAsync();
        var ids = members.Select(x => x.Id).ToArray();
        var logins = await db.Logins.Where(x => ids.Contains(x.MemberId)).OrderByDescending(x => x.LastActive).Select(x => new { x.MemberId, x.Reference, x.Created, x.Expires, x.Revoked, x.LastActive, x.Module }).ToListAsync();
        var live = logins.Where(x => x.Expires > now && x.Revoked == null).ToArray();
        var refs = live.Select(x => x.Reference).ToHashSet();
        var tabs = presence.Active().Where(x => refs.Contains(x.Login)).ToLookup(x => x.User);
        var progress = await db.Sessions.Where(x => ids.Contains(x.MemberId) && x.Submitted != null).OrderByDescending(x => x.Submitted).Select(x => new { x.MemberId, x.GoalId, x.Xp, x.Readiness, date = x.Submitted!.Value }).ToListAsync();
        var tasks = await (from x in db.Roadmap join g in db.Goals on x.GoalId equals g.Id where ids.Contains(g.MemberId) && x.Done >= today group x by g.MemberId into grp select new { grp.Key, n = grp.Count() }).ToDictionaryAsync(x => x.Key, x => x.n);
        var byPerson = progress.ToLookup(x => x.MemberId);
        var devices = logins.ToLookup(x => x.MemberId);
        var users = members.Select(m =>
        {
            var tab = tabs[m.Id].OrderByDescending(x => x.Last).FirstOrDefault();
            var sessions = devices[m.Id].Where(x => x.Expires > now && x.Revoked == null).ToArray();
            var last = devices[m.Id].FirstOrDefault();
            var work = byPerson[m.Id];
            return new
            {
                m.Id,
                m.Email,m.UserName,
                m.FullName,
                m.EmailConfirmed,
                m.Approval,
                m.Suspended,
                m.Created,
                m.picture,
                m.industry,
                m.profession,
                m.role,
                status = tab == null ? "Offline" : tab.Last < now.AddMinutes(-rules.IdleMinutes) ? "Idle" : "Online",
                module = tab?.Module ?? last?.Module,
                lastActive = tab?.Last ?? last?.LastActive,
                login = sessions.FirstOrDefault()?.Created,
                devices = sessions.Length,
                tabs = tabs[m.Id].Count(),
                tasks = tasks.GetValueOrDefault(m.Id),
                xp = work.Sum(x => x.Xp),
                streak = Scoring.Streak(work.Select(x => x.date)),
                readiness = work.FirstOrDefault(x => x.GoalId == m.goal)?.Readiness
            };
        }).OrderByDescending(x => x.lastActive ?? x.Created).ToArray();
        var dates = tabs.SelectMany(g => g.Select(t => (MemberId: t.User, LastActive: t.Last))).Concat(logins.Select(x => (x.MemberId, x.LastActive))).Concat(progress.Select(x => (x.MemberId, x.date))).ToList();
        int Active(DateTime since) => dates.Where(x => x.Item2 >= since).Select(x => x.MemberId).Distinct().Count();
        var report = await Aggregate(db, new(from, until, industry, profession, role, skill));
        var calls = await db.Usage.Where(x => x.Created >= from && x.Created < until).Select(x => new { x.Tokens, x.Success, x.Cost }).ToListAsync();
        return Results.Ok(new
        {
            users,
            analysis = report.Analysis,
            now,
            roles = members.Where(x => x.role != null).GroupBy(x => x.role).Select(g => new { role = g.Key, count = g.Count() }).OrderByDescending(x => x.count).Take(10),
            totals = new
            {
                registered = users.Length,
                verified = users.Count(x => x.EmailConfirmed),
                approved = users.Count(x => x.Approval == "Approved" && !x.Suspended),
                loggedIn = users.Count(x => x.devices > 0),
                online = users.Count(x => x.status == "Online"),
                idle = users.Count(x => x.status == "Idle"),
                offline = users.Count(x => x.status == "Offline"),
                sessions = live.Length,
                today = users.Count(x => x.Created >= today),
                thisWeek = users.Count(x => x.Created >= week),
                thisMonth = users.Count(x => x.Created >= month),
                periodRegistrations = users.Count(x => x.Created >= from && x.Created < until),
                dailyActive = Active(today),
                weeklyActive = Active(today.AddDays(-6)),
                monthlyActive = Active(today.AddDays(-29)),
                inactive = users.Length - Active(today.AddDays(-29)),
                returning = devices.Count(g => g.Count() > 1),
                averageStreak = Scoring.Avg(users.Select(x => x.streak)),
                highestStreak = users.Select(x => x.streak).DefaultIfEmpty().Max()
            },
            system = new
            {
                backend = "Healthy",
                database = "Connected",
                connections = tabs.Sum(g => g.Count()),
                requests = presence.Requests,
                failed = presence.Failures,
                averageMs = Math.Round(presence.TotalMs / Math.Max(1, presence.Requests), 1),
                jobs = presence.JobState,
                lastJob = presence.Job,
                aiRequests = calls.Count,
                aiFailures = calls.Count(x => !x.Success),
                tokens = calls.Sum(x => x.Tokens),
                costUsd = Math.Round(calls.Sum(x => x.Cost), 5)
            }
        });
    }
    static async Task<IResult> Details(string id, Db db, ClaimsPrincipal actor)
    {
        var m = await Learners(db).SingleOrDefaultAsync(x => x.Id == id) ?? throw new InvalidInput("Learner unavailable.");
        await AuditAction(db, actor, "Viewed user " + id);
        var sessions = await db.Sessions.Where(x => x.MemberId == id).OrderByDescending(x => x.Created).ToListAsync();
        var times = sessions.Where(x => x.Submitted != null).Select(x => x.Submitted!.Value).ToArray();
        var analysis = await Aggregate(db, new(DateTime.UnixEpoch, DateTime.UtcNow, Person: id));
        var points = sessions.Sum(x => x.Xp);
        var standing=(await Routes.Rankings(db,id,"Global","All time")).Json().As<System.Text.Json.JsonElement>();
        var rank=standing.TryGetProperty("myRank",out var pos)?(pos.ValueKind==System.Text.Json.JsonValueKind.Number?pos.GetInt32():(int?)null):(int?)null;
        return Results.Ok(new
        {
            m.Id,
            m.FullName,
            m.Email,m.UserName,
            m.EmailConfirmed,
            m.Approval,
            m.Suspended,
            m.Created,
            rank,
            locked=m.LockoutEnd>DateTimeOffset.UtcNow,
            hasRecovery=await db.Files.AnyAsync(x=>x.MemberId==id&&x.Kind=="Recovery"&&x.Key==""),
            lastLogin=await db.Logins.Where(x=>x.MemberId==id).MaxAsync(x=>(DateTime?)x.Created),
            profile = await db.Profiles.SingleOrDefaultAsync(x => x.MemberId == id),
            skills = await db.Claims.Where(x => x.MemberId == id).ToListAsync(),
            goals = await db.Goals.Where(x => x.MemberId == id).ToListAsync(),
            sessions,
            analysis = analysis.Analysis,
            activities = await db.Roadmap.Where(x => db.Goals.Any(g => g.Id == x.GoalId && g.MemberId == id)).ToListAsync(),
            devices = await db.Logins.Where(x => x.MemberId == id).OrderByDescending(x => x.Created).ToListAsync(),
            visits = await db.Visits.Where(x => x.MemberId == id).OrderByDescending(x => x.Created).Take(150).ToListAsync(),
            ledger = await db.Ledger.Where(x => x.MemberId == id).OrderByDescending(x => x.Created).ToListAsync(),
            awards = await db.Awards.Where(x => x.MemberId == id).ToListAsync(),
            streak = Scoring.Streak(times),
            best = Longest(times),
            activeDays = times.Select(t => t.Date).Distinct().Count()
        });
    }
}
