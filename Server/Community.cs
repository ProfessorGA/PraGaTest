using System.Security.Claims;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using static Forge.Access;
namespace Forge;

public record Key(int Id);
public record RoomAction(string Action, string Code = "", int Skill = 0, int Profession = 0, int Capacity = 4, int Seconds = 30, int Number = 0, string Value = "");
public static class Community
{
    public static void Map(WebApplication app, RouteGroupBuilder api)
    {
        app.MapGet("/api/certificate/{code:guid}", async (Guid code, Db db) =>
        {
            var cert = await db.Certificates.Where(x => x.Code == code && !x.Revoked && !x.Member!.Demo).Select(x => new { x.Learner, x.Title, x.Created, x.Result, x.Code }).SingleOrDefaultAsync();
            return cert == null ? Results.NotFound() : Results.Ok(cert);
        }).RequireRateLimiting("api");
        api.MapPost("/certificate", async (Db db, ClaimsPrincipal u) =>
        {
            var id = u.Uid();
            await Studio.Allow(db, id, "Certificate");
            var p = await db.Profiles.SingleAsync(x => x.MemberId == id);
            Check(!await db.Users.AnyAsync(x => x.Id == id && x.Demo), "Certificates require a real account.");
            var existing = await db.Certificates.Where(x => x.MemberId == id).Select(x => x.Title).ToListAsync();
            void Issue(string title, string result)
            {
                if (!existing.Contains(title))
                    db.Add(new Credential { Title = title, Learner = p.Name, MemberId = id, Result = result });
            }
            var assessments = await db.Sessions.Where(a => a.MemberId == id && a.Submitted != null).OrderByDescending(a => a.Accuracy).ToListAsync();
            var completed = assessments.FirstOrDefault(x => x.Accuracy >= 70&&x.Pending==0&&x.Evaluated>0);
            if (completed != null)
                Issue("Assessment milestone", "Assessment " + completed.Id + " · " + completed.Accuracy + "% average");
            var practical = await db.Answers.Where(x => x.Attempt!.MemberId == id && x.Attempt.Submitted != null && x.Question.Format == "Practical" && x.Basis=="Reviewed" && x.Score >= 70).OrderByDescending(x => x.Score).FirstOrDefaultAsync();
            if (practical != null)
                Issue("Practical assessment", "Practical score " + practical.Score + "%");
            if ((await Platform.Progress(db, await db.Users.SingleAsync(m => m.Id == id))).Streak > 0)
                Issue("Weekly consistency", "Completed five distinct challenge days");
            if (await db.Roadmap.Where(x => db.Goals.Any(g => g.Id == x.GoalId && g.MemberId == id)).GroupBy(x => new { x.Cycle, x.GoalId }).AnyAsync(g => g.Count() >= 30 && g.All(x => x.Done != null)))
                Issue("Learning roadmap", "Completed a full study cycle");
            Check(db.ChangeTracker.Entries<Credential>().Any(x => x.State == EntityState.Added), "No new certificates yet. Reach 70% on an assessment, complete a roadmap or meet the weekly goal.");
            await db.SaveChangesAsync();
        });
        api.MapPost("/redeem", async (Key request, Db db, ClaimsPrincipal u) =>
        {
            var id = u.Uid();
            await Studio.Allow(db, id, "Reward");
            await using var tx = await db.Database.BeginTransactionAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({id}))");
            var reward = await db.Catalog.SingleOrDefaultAsync(x => x.Id == request.Id && x.Kind == "Reward" && x.Enabled);
            Check(reward != null, "Reward unavailable.");
            Check(int.TryParse(reward!.Details, out int cost) && cost > 0, "Invalid price.");
            var earned = await db.Sessions.Where(a => a.MemberId == id && a.Submitted != null).SumAsync(a => a.Xp);
            var spent = await db.Ledger.Where(x => x.MemberId == id && x.Amount < 0).SumAsync(x => x.Amount);
            Check(earned + spent >= cost, "Insufficient XP.");
            var key = "reward-" + reward.Id;
            Check(!await db.Ledger.AnyAsync(x => x.MemberId == id && x.Source == key), "Reward already redeemed.");
            db.Add(new Points { MemberId = id, Amount = -cost, Source = key, Type = reward.Name });
            await db.SaveChangesAsync();
            await tx.CommitAsync();
        });
        api.MapPost("/room", Room);
        var admin = api.MapGroup("/admin").RequireAuthorization(b => b.RequireRole("Admin"));
        admin.MapGet("/operations", async (Db db, DateTime from, DateTime until, int industry = 0, int profession = 0, int role = 0, int level = 0) =>
        {
            Check(from.Kind == DateTimeKind.Utc && until.Kind == DateTimeKind.Utc && from < until, "Choose a UTC range.");
            var users = from m in db.Users
                        where !m.Demo && !db.UserRoles.Any(x => x.UserId == m.Id)
                        join p in db.Profiles on m.Id equals p.MemberId
                        join g in db.Goals on p.MemberId equals g.MemberId
                        where g.Active
                        && (industry == 0 || p.IndustryId == industry) && (profession == 0 || p.ProfessionId == profession) && (role == 0 || g.RoleId == role) && (level == 0 || g.LevelId == level)
                        select m;
            var learners = await users.ToListAsync();
            var ids = learners.Select(x => x.Id).ToArray();
            var modules = await db.Files.Where(x => ids.Contains(x.MemberId) && x.Kind != "Recovery" && x.Updated >= @from && x.Updated < until)
             .GroupBy(x => x.Kind).Select(g => new { module = g.Key, saves = g.Count(), learners = g.Select(x => x.MemberId).Distinct().Count() }).ToListAsync();
            var coach = await db.Visits.Where(x => ids.Contains(x.MemberId) && x.Event.StartsWith("Coach ") && x.Created >= @from && x.Created < until).GroupBy(x => x.Event).Select(g => new { module = g.Key, requests = g.Count() }).ToListAsync();
            var daily = await db.Sessions.Where(a => ids.Contains(a.MemberId) && a.Mode == "Daily challenge" && a.Submitted >= @from && a.Submitted < until).Select(x => new { x.MemberId, x.Submitted }).ToListAsync();
            var zones = learners.ToDictionary(m => m.Id, m => m.Zone);
            var completed = daily.Select(a => new { a.MemberId, d = Platform.Date(a.Submitted!.Value, zones[a.MemberId]) }).Distinct().GroupBy(x => new { x.MemberId, week = x.d.AddDays(-(((int)x.d.DayOfWeek + 6) % 7)) }).Count(g => g.Count() >= 5);
            var skills = await (from e in db.Scores join a in db.Sessions on e.AttemptId equals a.Id where ids.Contains(a.MemberId) && a.Submitted >= @from && a.Submitted < until select new { a.MemberId, e.SkillId, e.Score, e.Id }).ToListAsync();
            var bands = (await db.Config()).Bands;
            var distribution = skills.OrderByDescending(x => x.Id).DistinctBy(x => (x.MemberId, x.SkillId)).GroupBy(x => bands.Count(v => v > x.Score)).Select(g => new { band = g.Key, count = g.Count() });
            return Results.Ok(new
            {
                modules,
                coach,
                completed,
                distribution,
                plans = await Platform.Policy(db),
                rooms = await db.Rooms.Where(x => ids.Contains(x.MemberId) && !x.Closed).OrderByDescending(x => x.Created).Take(80).Select(x => new { x.Id, x.Topic, x.Created }).ToListAsync(),
                certs = await db.Certificates.Where(x => ids.Contains(x.MemberId) && !x.Revoked).OrderByDescending(x => x.Created).Take(150).ToListAsync()
            });
        });
        admin.MapPost("/control/{kind}", async (string kind, Key input, Db db, ClaimsPrincipal actor) =>
        {
            if (kind == "room")
                (await db.Rooms.SingleAsync(x => x.Id == input.Id)).Closed = true;
            else if (kind == "certificate")
                (await db.Certificates.SingleAsync(x => x.Id == input.Id)).Revoked = true;
            else
                throw new InvalidInput("Unknown action.");
            Platform.Audit(db, actor, "Closed " + kind + " " + input.Id);
            await db.SaveChangesAsync();
        });
    }
    static async Task<IResult> Room(RoomAction input, Db db, ClaimsPrincipal actor, IHubContext<BoardHub> hub)
    {
        var id = actor.Uid();
        await Studio.Allow(db, id, "Room");
        Check(input.Code.Length <= 32 && input.Value.Length <= 5000, "Invalid room request.");
        var demo = await db.Users.AnyAsync(x => x.Id == id && x.Demo);
        var code = input.Code.Trim().ToUpperInvariant();
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync();
        MatchRoom room;
        if (input.Action == "create")
        {
            Check(input.Capacity is >= 2 and <= 12 && input.Seconds is >= 10 and <= 120, "Choose 2–12 players and 10–120 seconds.");
            Check(await db.Rooms.CountAsync(x => x.MemberId == id && x.Created > now.AddHours(-1)) < 12, "Room creation limit reached.");
            var skillIds = input.Skill != 0 ? new[] { input.Skill } : await (from r in db.Requirements join e in db.Catalog on r.RoleId equals e.Id where e.ParentId == input.Profession && r.ResearchId == null select r.SkillId).ToArrayAsync();
            var items = await db.Questions.Where(x => x.Enabled && x.OwnerId == null && x.Format == "Single choice" && skillIds.Contains(x.SkillId)).Select(x => x.Id).ToListAsync();
            Check(items.Count > 0, "No public choice questions yet. Select another skill or profession.");
            var title = await db.Catalog.Where(e => e.Id == (input.Skill != 0 ? input.Skill : input.Profession) && e.Enabled).Select(e => e.Name).SingleAsync();
            code = Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
            room = new()
            {
                MemberId = id,
                Code = code,
                Topic = title,
                Capacity = input.Capacity,
                Seconds = input.Seconds,
                Items = items.OrderBy(_ => Random.Shared.Next()).Take(5).ToArray()
            };
            db.Add(room);
            await db.SaveChangesAsync();
        }
        else
        {
            if (input.Action != "state")
                await db.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock(hashtext({code}))");
            room = await db.Rooms.SingleOrDefaultAsync(x => x.Code == code && x.Member!.Demo == demo && x.Created > now.AddDays(-1)) ?? throw new InvalidInput("Room unavailable or expired.");
        }
        Check(!room.Closed, "Room closed.");
        var players = await db.Players.Where(x => x.RoomId == room.Id).OrderBy(x => x.Id).ToListAsync();
        if (!players.Any(x => x.MemberId == id))
        {
            Check(input.Action is "create" or "join" && room.Start == null && players.Count < room.Capacity, "Room full or already started.");
            var p = new Player { MemberId = id, RoomId = room.Id, Alias = "Player " + (players.Count + 1) };
            db.Add(p);
            players.Add(p);
        }
        if (input.Action == "start")
        {
            Check(room.MemberId == id && room.Start == null && players.Count >= 2, "Only the host can start with at least two players.");
            room.Start = DateTime.UtcNow;
        }
        now = DateTime.UtcNow;
        var number = room.Start == null ? -1 : (int)((now - room.Start.Value).TotalSeconds / room.Seconds);
        var finished = number >= room.Items.Length;
        Item? item = number < 0 || finished ? null : await db.Questions.FindAsync(room.Items[number]);
        var plays = await db.Plays.Where(x => x.RoomId == room.Id).ToListAsync();
        if (input.Action == "answer")
        {
            Check(number == input.Number && item != null && item.Options.As<string[]>().Contains(input.Value) && !plays.Any(x => x.MemberId == id && x.Number == number), "This question is closed or already answered.");
            var play = new Play { RoomId = room.Id, MemberId = id, Correct = input.Value == item!.Answer, Number = number };
            db.Add(play);
            plays.Add(play);
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        if (input.Action != "state")
            await hub.Clients.Users(players.Select(x => x.MemberId)).SendAsync("roomChanged", room.Code);
        return Results.Ok(new
        {
            room.Code,
            room.Topic,
            room.Capacity,
            host = room.MemberId == id,
            number,
            finished,
            count = room.Items.Length,
            seconds = room.Start == null ? 0 : Math.Max(0, (room.Start.Value.AddSeconds((number + 1) * room.Seconds) - now).TotalSeconds),
            answered = plays.Any(p => p.MemberId == id && p.Number == number),
            prompt = item?.Prompt,
            options = item?.Options.As<string[]>().OrderBy(_ => Random.Shared.Next()),
            players = players.Select(x => new { x.Alias, me = x.MemberId == id, score = plays.Count(a => a.MemberId == x.MemberId && a.Correct && (a.Number < number || finished)) * 10 }).OrderByDescending(x => x.score),
            review = finished ? await db.Questions.Where(x => room.Items.Contains(x.Id)).Select(x => new { x.Prompt, x.Answer, x.Explanation }).ToArrayAsync() : null
        });
    }
}
