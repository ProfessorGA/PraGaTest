using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using static Forge.Access;
namespace Forge;

public record Tutor(string Follow = "", int ConceptId = 0);
public record Issue(int ItemId, string Note);
public record Message(string Title, string Route);
public static class Routes
{
    public static void LearningRoutes(this RouteGroupBuilder api)
    {
        api.MapGet("/state", async (Db db, ClaimsPrincipal user, Study study, Mentor mentor,Daily dailyRefresh) =>
        {
            var id = user.Uid();
            var member = await db.Users.SingleAsync(x => x.Id == id);
            if (member.Suspended)
                throw new UnauthorizedAccessException();
            var profile = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(x => x.MemberId == id);
            var goals = await db.Goals.Where(x => x.MemberId == id).OrderByDescending(x => x.Id).ToListAsync();
            var active = goals.Find(x => x.Active);
            if(active!=null&&!member.Demo)dailyRefresh.Wake(id);
            var todayKey="daily/"+active?.Id+"/"+Platform.Date(DateTime.UtcNow,member.Zone).ToString("yyyyMMdd");
            var cat = await db.Catalog.AsNoTracking().Where(x => x.Kind != "Settings" && x.Kind != "Policy" && x.Kind != "Release").OrderBy(x => x.Id).ToListAsync();
            var skills = active == null ? [] : await study.Skills(active);
            var plan = active == null ? [] : await study.Plan(active, skills);
            var sessions = await db.Sessions.AsNoTracking().Where(x => x.MemberId == id).OrderByDescending(x => x.Submitted ?? x.Created).ThenByDescending(x => x.Id).ToListAsync();
            var history = sessions.Where(x => x.Submitted != null).ToList();
            var completed = history.Select(x => x.Id).ToArray();
            var rules = await db.Config(active?.RoleId);
            var market = active == null||profile?.Consent!=true ? null : await db.MarketHistory.Where(x => x.GoalId == active.Id && x.Created>DateTime.UtcNow.AddDays(-1)).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
            var recentSources=active==null||market==null?[]:await db.MarketHistory.Where(x=>x.GoalId==active.Id).OrderByDescending(x=>x.Id).Take(2).ToListAsync();
            string[] emerging=[];
            if(recentSources.Count==2){
              var fresh=recentSources[0].References.As<Reference[]>();var prev=recentSources[1].References.As<Reference[]>();
              if(fresh.Length>=5&&prev.Length>=5)emerging=cat.Where(x=>x.Kind=="Skill"&&x.Enabled&&fresh.Count(r=>CatalogV4.Mentions(r.Summary,x.Name))>=3&&fresh.Count(r=>CatalogV4.Mentions(r.Summary,x.Name))/(double)fresh.Length>prev.Count(r=>CatalogV4.Mentions(r.Summary,x.Name))/(double)prev.Length+.15).Take(5).Select(x=>x.Name).ToArray();
            }
            var scores = await db.Scores.Where(x => completed.Contains(x.AttemptId)).ToListAsync();
            var stats = await db.Answers.Where(x => completed.Contains(x.AttemptId)).Select(x => new { x.AttemptId, x.ItemId, x.Question.SkillId, x.Score,x.Basis,evaluated=x.Basis=="Reviewed"||x.Basis=="Isolated tests", x.Question.Difficulty, x.Question.Format }).ToListAsync();
            var preferences = await db.Files.AsNoTracking().Where(x => x.MemberId == id && (x.Kind == "Preferences" || x.Kind == "Job") && x.Key == "main").ToListAsync();
            var prefs = (preferences.FirstOrDefault(x => x.Kind == "Preferences")?.Data ?? "{}").As<System.Text.Json.JsonElement>();
            var messages = await db.Notifications.Where(x => x.MemberId == id).OrderByDescending(x => x.Id).Take(60).ToListAsync();
            var board = await Rankings(db, id, "Global", "All time");
            return Results.Ok(new
            {
                measurement=active==null?null:Measurement.Summary(skills,await Measurement.Read(db,active),history.Where(a=>a.GoalId==active.Id),rules,DateTime.UtcNow),
                requirements = await db.Requirements.AsNoTracking().Where(x => x.ResearchId == null).ToListAsync(),
                preferences = preferences.FirstOrDefault(x => x.Kind == "Preferences")?.Data,
                job = preferences.FirstOrDefault(x => x.Kind == "Job")?.Data,
                rewards = await db.Ledger.Where(x => x.MemberId == id && x.Amount < 0).Select(x => x.Type).ToListAsync(),
                member.Email,
                member.FullName,
                member.Draft,
                member.Demo,
                member.Approval,
                member.EmailConfirmed,
                member.Tier,
                member.Zone,
                policy = (await Platform.Policy(db)).For(member.Tier),
                rules.Bands,
                rules.Languages,
                week = await Platform.Progress(db, member),
                profile,
                goals,
                active,
                cat,
                skills,
                plan,
                sessions,
                scores,
                stats,
                emerging,
                todaySource=active==null?null:await db.Publications.Where(x=>x.Key==todayKey).Select(x=>new{x.Updated,x.Status}).FirstOrDefaultAsync(),
                market,
                board,
                ai = mentor.Available && rules.Ai,
                jobs = mentor.Jobs && rules.Market,
                mentor.Sandbox,
                claims = await db.Claims.Where(x => x.MemberId == id).ToListAsync(),
                daily = "D" + Platform.Date(DateTime.UtcNow, member.Zone).ToString("yyyyMMdd"),
                weekly = Study.Period("Weekly assessment"),
                streak = Scoring.Streak(history.Select(x => x.Submitted!.Value), member.Zone),
                xp = await db.Sessions.Where(x => x.MemberId == id).SumAsync(x => x.Xp),
                pins = await db.Bookmarks.Where(x => x.MemberId == id).Select(x => x.EntryId).ToListAsync(),
                awards = await db.Awards.Where(x => x.MemberId == id).ToListAsync(),
                notices = messages.Where(x => Reminders.Permitted(prefs, Reminders.Category(x.Title))),
                dailyCount = rules.Daily,
                rules.Weights,
                weeklyCount = rules.Knowledge + rules.Scenarios + rules.Practical
            });
        });
        api.MapPost("/start", async (Start data, ClaimsPrincipal user, Study study) => new { id = await study.Begin(user.Uid(), data) }).RequireRateLimiting("generate");
        api.MapGet("/session/{key:int}", (int key, ClaimsPrincipal user, Study study) => study.Load(user.Uid(), key));
        api.MapPost("/answer", (Save data, ClaimsPrincipal user, Study study) => study.SaveAnswer(user.Uid(), data));
        api.MapPost("/finish/{key:int}", async (int key, ClaimsPrincipal user, Study study, IHubContext<BoardHub> hub) =>
        {
            await study.Finish(user.Uid(), key);
            
        }).RequireRateLimiting("generate");
        api.MapPost("/lesson/{key:int}", async (int key, Tutor data, ClaimsPrincipal user, Db db, Mentor ai) =>
        {
            var id = user.Uid();
            var skill = await db.Catalog.SingleAsync(x => x.Id == key && x.Kind == "Skill");
            Check(data.Follow.Length <= 1000, "Question too long.");
            return await ai.Teach(skill, await db.Goals.SingleAsync(x => x.MemberId == id && x.Active), await db.Profiles.SingleAsync(x => x.MemberId == id), data.Follow, data.ConceptId);
        }).RequireRateLimiting("generate");
        api.MapPost("/complete/{key:int}", async (int key, ClaimsPrincipal user, Db db) =>
        {
            var id = user.Uid();
            var g = await db.Goals.SingleAsync(x => x.MemberId == id && x.Active);
            await db.Roadmap.Where(x => x.GoalId == g.Id && x.Id == key && x.Done == null).ExecuteUpdateAsync(s => s.SetProperty(x => x.Done, DateTime.UtcNow));
        });
        api.MapPost("/renew", async (Study study, Db db, ClaimsPrincipal user) =>
        {
            var id = user.Uid();
            var g = await db.Goals.SingleAsync(x => x.MemberId == id && x.Active);
            await study.Plan(g, await study.Skills(g), true);
        });
        api.MapPost("/refresh", async (Mentor ai, Db db, ClaimsPrincipal user) =>
        {
            var id = user.Uid();
            await Daily.Refresh(db,ai,await db.Goals.SingleAsync(x => x.MemberId == id && x.Active),await db.Profiles.SingleAsync(x=>x.MemberId==id),await db.Users.Where(x=>x.Id==id).Select(x=>x.Zone).SingleAsync(),true);
        }).RequireRateLimiting("generate");
        api.MapPost("/pin/{key:int}", async (int key, Db db, ClaimsPrincipal user) =>
        {
            var id = user.Uid();
            var pin = await db.Bookmarks.SingleOrDefaultAsync(x => x.MemberId == id && x.EntryId == key);
            if (pin == null)
                db.Add(new Pin { MemberId = id, EntryId = key });
            else
                db.Remove(pin);
            await db.SaveChangesAsync();
        });
        api.MapPost("/read", async (Db db, ClaimsPrincipal user) =>
        {
            var id = user.Uid();
            await db.Notifications.Where(x => x.MemberId == id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Seen, true));
        });
        api.MapPost("/report", async (Issue data, ClaimsPrincipal user, Db db) =>
        {
            var reporter = user.Uid();
            Check(await db.Answers.AnyAsync(a => a.ItemId == data.ItemId && a.Attempt!.MemberId == reporter), "Question unavailable.");
            Check(data.Note.Trim().Length is > 2 and <= 1000, "Describe the issue in 3–1000 characters.");
            db.Add(new Feedback { MemberId = user.Uid(), ItemId = data.ItemId, Note = data.Note });
            await db.SaveChangesAsync();
        });
        api.MapGet("/board", (string scope, string period, Db db, ClaimsPrincipal user, string? industry, string? profession, string? role, string? search, int page = 1) => Rankings(db, user.Uid(), scope, period, industry, profession, role, search, page));
    }
    public static async Task<object> Rankings(Db db,string id,string scope,string period,string? industry=null,string? profession=null,string? role=null,string? search=null,int page=1){
        if(!(await db.Config()).Rankings)return new{rows=Array.Empty<object>(),disabled=true};
        var now=DateTime.UtcNow;var today=now.Date;
        var first=period=="Weekly"?today.AddDays(-(((int)today.DayOfWeek+6)%7)):period=="Monthly"?today.AddDays(1-today.Day):DateTime.UnixEpoch;
        var next=period=="Weekly"?first.AddDays(7):period=="Monthly"?first.AddMonths(1):(DateTime?)null;
        var catalog=await db.Catalog.AsNoTracking().Where(x=>x.Kind=="Industry"||x.Kind=="Profession"||x.Kind=="Role").ToListAsync();
        var names=catalog.ToDictionary(x=>x.Id,x=>x.Name);
        int? Filter(string kind,string? value)=>string.IsNullOrWhiteSpace(value)?null:catalog.Find(x=>x.Kind==kind&&(x.Name.Equals(value,StringComparison.OrdinalIgnoreCase)||x.Id.ToString()==value))?.Id??-1;
        var demo=await db.Users.AnyAsync(m=>m.Id==id&&m.Demo);
        var me=await db.Profiles.AsNoTracking().SingleOrDefaultAsync(m=>m.MemberId==id);
        var active=await db.Goals.AsNoTracking().SingleOrDefaultAsync(g=>g.Active&&g.MemberId==id);
        var i=Filter("Industry",industry)??(scope=="Industry"?me?.IndustryId:null);
        var p=Filter("Profession",profession)??(scope=="Profession"?me?.ProfessionId:null);
        var r=Filter("Role",role)??(scope=="Target role"?active?.RoleId:null);
        var data=await (from a in db.Sessions.AsNoTracking() join g in db.Goals on a.GoalId equals g.Id
          join b in db.Profiles on a.MemberId equals b.MemberId
          where a.Submitted>=first&&a.Submitted<=now&&b.Public&&!b.Member!.Suspended&&b.Member.Approval!="Rejected"&&!db.UserRoles.Any(x=>x.UserId==b.MemberId)
          &&(demo?b.Member.Demo&&b.MemberId==id:!b.Member.Demo)
          select new{a.MemberId,b.Alias,b.Picture,a.IndustryAtStart,a.ProfessionAtStart,g.RoleId,a.Submitted,a.Xp,a.Correct,a.Evaluated}).ToListAsync();
        var badges=await db.Awards.GroupBy(x=>x.MemberId).Select(g=>new{g.Key,count=g.Count()}).ToDictionaryAsync(x=>x.Key,x=>x.count);
        int? Personal(IEnumerable<(string key,int xp)> values){var set=values.ToList();return set.Any(x=>x.key==id)?1+set.Count(x=>x.xp>set.First(y=>y.key==id).xp):null;}
        var global=Personal(data.GroupBy(x=>x.MemberId).Select(g=>(g.Key,g.Sum(x=>x.Xp))));
        var local=Personal(data.Where(x=>x.IndustryAtStart==me?.IndustryId&&x.IndustryAtStart!=null).GroupBy(x=>x.MemberId).Select(g=>(g.Key,g.Sum(x=>x.Xp))));
        var cohort=data.Where(x=>(i==null||i==x.IndustryAtStart)&&(p==null||p==x.ProfessionAtStart)&&(r==null||r==x.RoleId)).GroupBy(x=>x.MemberId).Select(g=>{
            var last=g.MaxBy(x=>x.Submitted)!;
            return new{key=g.Key,name=last.Alias,avatar=last.Picture,profession=names.GetValueOrDefault(last.ProfessionAtStart??0,"Legacy"),role=names.GetValueOrDefault(last.RoleId,"Archived"),xp=g.Sum(x=>x.Xp),accuracy=new Ratio(g.Sum(x=>x.Correct),g.Sum(x=>x.Evaluated)).Percent,streak=Scoring.Streak(g.Select(x=>x.Submitted!.Value)),badges=badges.GetValueOrDefault(g.Key),prior=g.Where(a=>a.Submitted<today).Sum(a=>(int?)a.Xp),past=g.Any(a=>a.Submitted<today)};
        }).OrderByDescending(x=>x.xp).ThenBy(x=>x.name,StringComparer.Ordinal).ThenBy(x=>x.key).ToList();
        var ranks=Competition(cohort.Select(x=>x.xp));
        var previous=Competition(cohort.Where(x=>x.past).Select(x=>x.prior??0));
        var ranked=cohort.Select(x=>new{x.name,x.profession,x.role,x.xp,x.accuracy,x.streak,x.badges,me=x.key==id,x.avatar,rank=ranks[x.xp],move=x.past?previous[x.prior??0]-ranks[x.xp]:(int?)null}).ToList();
        var filtered=ranked.Where(x=>string.IsNullOrWhiteSpace(search)||x.name.Contains(search,StringComparison.OrdinalIgnoreCase)).ToList();
        return new{global,industry=local,total=ranked.Count,matches=filtered.Count,myRank=ranked.FirstOrDefault(x=>x.me)?.rank,rows=filtered.Skip((Math.Clamp(page,1,100000)-1)*20).Take(20),updated=now,reset=next,first};
    }
    public static Dictionary<int,int> Competition(IEnumerable<int> xp)=>xp.OrderDescending().Select((v,i)=>(v,i)).GroupBy(x=>x.v).ToDictionary(g=>g.Key,g=>1+g.First().i);
    public static void AdminRoutes(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").RequireAuthorization(p => p.RequireRole("Admin"));
        admin.MapGet("/reconciliation",async(Db db)=>new{before=await db.Publications.Where(x=>x.Key=="cutover-v4").Select(x=>x.Data).FirstOrDefaultAsync(),now=await Measurement.Reconcile(db)});
        admin.MapGet("/", async (Db db, Mentor ai, int page = 1) => new
        {
            users = await db.Users.Where(x => !x.Demo).OrderByDescending(x => x.Created).Skip(Math.Max(0, page - 1) * 50).Take(50).Select(x => new { x.Id, x.Email, x.Demo, x.Suspended, x.Created }).ToListAsync(),
            total = await db.Users.CountAsync(x => !x.Demo),
            sessions = await db.Sessions.CountAsync(x => x.Submitted != null && !x.Member!.Demo),
            mean = Measurement.Accuracy(await db.Sessions.Where(x=>x.Submitted!=null&&!x.Member!.Demo).Select(x=>new Attempt{Correct=x.Correct,Evaluated=x.Evaluated}).ToListAsync()).Percent,
            catalog = await db.Catalog.Where(x => x.Kind != "Settings" && x.Kind != "Policy" && x.Kind != "Release").ToListAsync(),
            requirements = await db.Requirements.Where(x => x.ResearchId == null).ToListAsync(),
            questions = await db.Questions.Where(x => x.OwnerId == null || db.Users.Any(m => m.Id == x.OwnerId && !m.Demo)).OrderByDescending(x => x.Id).Take(500).ToListAsync(),
            issues = await db.Reports.Where(x => !x.Member!.Demo).OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            audit = await db.Logs.OrderByDescending(x => x.Id).Take(100).ToListAsync(),
            usage = await db.Usage.OrderByDescending(x => x.Id).Take(100).Select(x => new { x.Task, x.Model, x.Success, x.Tokens, x.Cost, x.Created }).ToListAsync(),
            config = await db.Config(),
            ai.Available,
            ai.Jobs,
            ai.Sandbox
        });
        admin.MapPost("/{action}", async (string action, System.Text.Json.JsonElement data, ClaimsPrincipal user, Db db, UserManager<Member> users, Presence presence) =>
        {
            var raw = data.GetRawText();
            Check(raw.Length < 50000, "Record too large.");
            var entityId = data.TryGetProperty("id", out var prop) ? prop.ToString() : "";
            switch (action)
            {
                case "member":
                    var m = await users.FindByIdAsync(entityId) ?? throw new InvalidInput("Account unavailable.");
                    Check(!m.Demo && m.Id != user.Uid() && !await users.IsInRoleAsync(m, "Admin"), "Protected account.");
                    Check(m.Approval != "Rejected", "Use Account approvals to reactivate a rejected account.");
                    m.Suspended = !m.Suspended;
                    await users.UpdateSecurityStampAsync(m);
                    if (m.Suspended)
                        await Sessions.Close(db, m.Id, null, presence);
                    break;
                case "entry":
                    var e = raw.As<Entry>();
                    Check(e.Name.Trim().Length is >= 1 and <= 110 && new[] { "Industry", "Profession", "Role", "Level", "Skill", "Badge", "Article", "Concept", "Reward" }.Contains(e.Kind), "Invalid catalog entry.");
                    if (e.Id != 0)
                        Check(await db.Catalog.AnyAsync(x => x.Id == e.Id && x.Kind == e.Kind), "Entry type cannot change.");
                    if(e.Kind=="Role"&&e.Enabled){
                        Check(e.Id!=0&&(await CatalogV4.Report(db,e.Id)).Any(c=>c.Id==e.Id&&c.Ready),"Save this role as disabled until the material passes coverage checks.");
                    }
                    if (e.Kind == "Reward")
                        Check(int.TryParse(e.Details, out int price) && price is > 0 and <= 100000, "Enter the XP price as details.");
                    if (e.Id == 0)
                        db.Add(e);
                    else
                        db.Update(e);
                    break;
                case "mapping":
                    var r = raw.As<Requirement>();
                    Check(r.Importance is >= 1 and <= 100 && r.ResearchId == null, "Invalid requirement.");
                    if (r.Id == 0)
                        db.Add(r);
                    else
                        db.Update(r);
                    break;
                case "question":
                    var q = raw.As<Item>();
                    q.OwnerId = null;
                    Check(q.Prompt.Length > 5 && q.Answer.Length > 0 && Study.Formats.Contains(q.Format) && q.Explanation.Length > 0, "Check question and solution.");
                    try
                    {
                        Check(!Study.Choice(q.Format) || q.Answer.Split('|').All(q.Options.As<string[]>().Contains), "Invalid options.");
                        if (q.Format == "Coding")
                            Check(q.Tests.As<string[][]>().All(t => t.Length == 2), "Invalid tests.");
                    }
                    catch { throw new InvalidInput("Invalid answer choices or test JSON."); }
                    if (q.Id != 0)
                    {
                        var prior = (await db.Questions.FindAsync(q.Id))!;
                        prior.Enabled = false;
                        q.Version = prior.Version + 1;
                        q.Id = 0;
                    }
                    q.Created = DateTime.UtcNow;
                    db.Add(q);
                    break;
                case "issue":
                    (await db.Reports.FindAsync(int.Parse(entityId)))!.Closed = true;
                    break;
                case "notice":
                    var notice = raw.As<Message>();
                    Check(notice.Title.Trim().Length is > 1 and <= 300 && new[] { "daily", "weekly", "learn", "hub", "roadmap", "dashboard" }.Contains(notice.Route), "Check notification.");
                    foreach (var id in await db.Profiles.Select(p => p.MemberId).ToListAsync())
                        db.Add(new Notice { MemberId = id, Title = notice.Title, Route = notice.Route });
                    break;
                case "settings":
                    var rules = raw.As<Rules>();
                    Check(rules.WindowDays is >=14 and <=730&&rules.RequiredTasks is >=5 and <=30&&rules.ExpertTasks>=rules.RequiredTasks&&rules.ExpertTasks<=60&&rules.RetentionDays>=7&&rules.RetentionDays<rules.WindowDays&&rules.RequiredCoverage is >=50 and <=100,"Check the evidence settings.");
                    Check(rules.Bands is { Length: 4 } && rules.Bands.SequenceEqual(rules.Bands.Distinct().OrderDescending()) && rules.Bands.All(n => n > 0 && n <= 100) && rules.Languages is { Length: > 0 and <= 25 } && rules.Languages.All(x => x.Length is > 0 and < 50), "Choose four descending thresholds and valid languages.");
                    Check(rules.IdleMinutes is >= 1 and <= 60 && rules.TokensPerDay >= 0 && rules.Daily is >= 3 and <= 5 && rules.Knowledge is > 0 and <= 25 && rules.Practical is >= 1 and <= 5 && rules.Scenarios is >= 1 and <= 10 && rules.Weights.Length == 6 && rules.Rubric.Length == 7 && rules.Rubric.All(n => n >= 0) && rules.Rubric.Sum() == 100 && rules.Weights.All(n => n >= 0) && rules.Weights.Sum() == 100 && rules.Tasks is >= 1 and <= 4 && rules.XpCap is >= 0 and <= 2000 && rules.RefreshHours >= 1, "Check ranges and ensure both weight groups total 100.");
                    var role = data.TryGetProperty("role", out var v) && v.GetInt32() > 0 ? v.GetInt32() : (int?)null;
                    var entry = await db.Catalog.FirstOrDefaultAsync(x => x.Kind == "Settings" && x.ParentId == role);
                    if (entry == null)
                    {
                        entry = new Entry { Kind = "Settings", Name = "Role " + role, ParentId = role };
                        db.Add(entry);
                    }
                    entry.Details = rules.Json();
                    break;
                default:
                    return Results.NotFound();
            }
            db.Add(new Audit { Actor = user.Identity!.Name!, Action = action + " " + entityId });
            await db.SaveChangesAsync();
            return Results.Ok();
        });
    }
}
