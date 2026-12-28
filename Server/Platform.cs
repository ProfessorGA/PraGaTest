using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using static Forge.Access;
namespace Forge;

public record CalendarDay(DateOnly Date, int? Attempt, bool Today);
public record Week(CalendarDay[] Days, int Count, int Remaining, int Rest, int Percent, int Streak, int Xp, string Zone);
public record ApprovalChange(string[] Ids, string Action, string? Note = null, string? Tier = null);
public record Recovery(string Email, string Code, string Password);
public record PlatformOptions(string[] Features, int Limit);
public record TierPolicy(PlatformOptions Free, PlatformOptions Pro, PlatformOptions Premium)
{
    public static TierPolicy Default => new(new([], 30), new([], 100), new([], 200));
    public PlatformOptions For(string tier) => tier == "Premium" ? Premium : tier == "Pro" ? Pro : Free;
}
public static class Platform
{
    public static DateOnly Date(DateTime utc, string zone) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), TimeZoneInfo.FindSystemTimeZoneById(zone)));
    public static Week Weekly(IEnumerable<Attempt> history, string zone, DateTime now)
    {
        var today = Date(now, zone);
        var mon = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        var dates = history.Where(x => x.Submitted != null).Select(a => new { day = Date(a.Submitted!.Value, zone), a.Id, a.Mode, a.Xp }).ToList();
        var days = dates.Where(x => x.Mode == "Daily challenge").ToLookup(x => x.day, x => (int?)x.Id);
        var calendar = Enumerable.Range(0, 7).Select(i => new CalendarDay(mon.AddDays(i), days[mon.AddDays(i)].FirstOrDefault(), mon.AddDays(i) == today)).ToArray();
        int done = Math.Min(5, calendar.Count(x => x.Attempt != null));
        int streak = done == 5 ? 1 : 0;
        for (var end = mon; Enumerable.Range(1, 7).Count(i => days.Contains(end.AddDays(-i))) >= 5; end = end.AddDays(-7))
            streak++;
        return new(calendar, done, 5 - done, Math.Max(0, 2 - calendar.Count(x => x.Date < today && x.Attempt == null)), done * 20, streak, dates.Where(x => x.day >= mon && x.day <= today).Sum(x => x.Xp), zone);
    }
    public static async Task<Week> Progress(Db db, Member m)
    {
        var history = await db.Sessions.AsNoTracking().Where(x => x.MemberId == m.Id && x.Submitted != null).Select(x => new Attempt { Id = x.Id, Mode = x.Mode, Submitted = x.Submitted, Xp = x.Xp }).ToListAsync();
        return Weekly(history, m.Zone, DateTime.UtcNow);
    }
    public static async Task<TierPolicy> Policy(Db db) => (await db.Catalog.SingleOrDefaultAsync(x => x.Kind == "Policy" && x.Name == "Plans"))?.Details.As<TierPolicy>() ?? TierPolicy.Default;
    public static void Audit(Db db, ClaimsPrincipal actor, string action) => db.Logs.Add(new Audit { Actor = actor.Identity!.Name!, Action = action });
    public static void Routes(WebApplication app, RouteGroupBuilder api)
    {
        api.MapPost("/zone", async (Message input, ClaimsPrincipal user, Db db) =>
        {
            Check(input.Title.Length <= 100 && TimeZoneInfo.TryFindSystemTimeZoneById(input.Title, out _), "Choose a valid time zone.");
            var m = await db.Users.SingleAsync(x => x.Id == user.Uid());
            m.Zone = input.Title;
            await db.SaveChangesAsync();
        });
        api.MapPost("/recovery-code", async (Credentials data, ClaimsPrincipal u, Db db, UserManager<Member> users) =>
        {
            var m = (await users.FindByIdAsync(u.Uid()))!;
            Check(!m.Demo && await users.CheckPasswordAsync(m, data.Password), "Check your password.");
            var code = Guid.NewGuid().ToString("N");
            var stored = await db.Files.SingleOrDefaultAsync(x => x.MemberId == m.Id && x.Kind == "Recovery" && x.Key=="");
            if (stored == null)
            {
                stored = new()
                {
                    MemberId = m.Id,
                    Kind = "Recovery"
                };
                db.Add(stored);
            }
            stored.Data = users.PasswordHasher.HashPassword(m, code);
            await db.SaveChangesAsync();
            return new
            {
                code
            };
        }).RequireRateLimiting("generate");
        app.MapPost("/api/auth/recover", async (Recovery data, UserManager<Member> users, Db db, Presence presence) =>
        {
            var m = await users.FindByEmailAsync(data.Email.Trim());
            Check(m != null && !m.Suspended && !m.Demo && m.Approval != "Rejected" && data.Password.Length <= 200 && data.Code.Length <= 100, "Invalid recovery details.");
            await using var tx = await db.Database.BeginTransactionAsync();
            await Support.Lock(db,"support/"+m!.Id);
            var kind=data.Code.StartsWith("PT-")?"operator":"";
            var stored = await db.Files.SingleOrDefaultAsync(x => x.MemberId == m!.Id && x.Kind == "Recovery" && x.Key==kind);
            Check(stored != null && Support.Valid(stored,DateTime.UtcNow) && users.PasswordHasher.VerifyHashedPassword(m!, stored.Data, data.Code) != PasswordVerificationResult.Failed, "Invalid recovery details.");
            Check(await db.Files.Where(x => x.Id == stored!.Id && x.Data == stored.Data).ExecuteDeleteAsync() == 1, "Code already used.");
            var result = await users.ResetPasswordAsync(m!, await users.GeneratePasswordResetTokenAsync(m!), data.Password);
            Check(result.Succeeded, "Check password requirements.");
            await Support.Clear(db,m!.Id);
            db.Add(new Notice{MemberId=m.Id,Title="Password reset completed",Route="settings"});
            await Sessions.Close(db, m!.Id, null, presence);
            await tx.CommitAsync();
        }).RequireRateLimiting("auth");
        var admin = api.MapGroup("/admin").RequireAuthorization(p => p.RequireRole("Admin"));
        admin.MapGet("/approvals", async (Db db) =>
        {
            var people = await (from m in db.Users.AsNoTracking()
                                where !m.Demo && !db.UserRoles.Any(x => x.UserId == m.Id)
                                join p in db.Profiles on m.Id equals p.MemberId into profiles
                                from p in profiles.DefaultIfEmpty()
                                join g in db.Goals.Where(g => g.Active) on m.Id equals g.MemberId into goals
                                from g in goals.DefaultIfEmpty()
                                orderby m.Created descending
                                select new
                                {
                                    m.Id,
                                    m.Email,
                                    m.FullName,
                                    m.Created,
                                    m.EmailConfirmed,
                                    m.ReviewNotes,
                                    m.Tier,
                                    m.Zone,
                                    status = m.Suspended ? "Suspended" : m.Approval,
                                    name = p == null ? "" : p.Name,
                                    industry = (int?)p.IndustryId,
                                    profession = (int?)p.ProfessionId,
                                    years = (double?)p.Years,
                                    role = (int?)g.RoleId,
                                    level = (int?)g.LevelId,
                                    login = db.Logins.Where(x => x.MemberId == m.Id).Max(x => (DateTime?)x.Created),
                                    attempts = db.Sessions.Count(x => x.MemberId == m.Id && x.Submitted != null)
                                }).ToListAsync();
            return Results.Ok(people);
        });
        admin.MapPost("/approval", async (ApprovalChange change, Db db, ClaimsPrincipal actor, Presence presence, Microsoft.AspNetCore.SignalR.IHubContext<BoardHub> hub) =>
        {
            Check(change.Ids is { Length: > 0 and <= 100 } && (change.Ids.Length == 1 || change.Action == "Approve") && (change.Note?.Length ?? 0) <= 2000, "Choose up to 100 pending accounts for approval or a single account.");
            await using var tx = await db.Database.BeginTransactionAsync();
            var users = await db.Users.Where(m => change.Ids.Contains(m.Id) && !m.Demo && m.Id != actor.Uid() && !db.UserRoles.Any(x => x.UserId == m.Id)).ToListAsync();
            Check(users.Count == change.Ids.Length, "Protected or missing account.");
            foreach (var m in users)
            {
                switch (change.Action)
                {
                    case "Approve":
                        Check(!m.Suspended && m.Approval == "Pending Approval", "Only pending accounts can be approved.");
                        m.Approval = "Approved";
                        break;
                    case "Reject":
                        m.Approval = "Rejected";
                        m.Suspended = false;
                        break;
                    case "Suspend":
                        m.Suspended = true;
                        break;
                    case "Reactivate":
                        m.Suspended = false;
                        if (m.Approval == "Rejected")
                            m.Approval = "Pending Approval";
                        break;
                    case "Note":
                        break;
                    case "Plan":
                        Check(change.Tier is "Free" or "Pro" or "Premium", "Unknown plan.");
                        m.Tier = change.Tier!;
                        break;
                    default:
                        throw new InvalidInput("Unknown review action.");
                }
                if (change.Note != null)
                    m.ReviewNotes = change.Note;
                if (m.Suspended || m.Approval == "Rejected")
                    await Sessions.Close(db, m.Id, null, presence);
                else if (change.Action is "Approve" or "Reactivate")
                    db.Add(new Notice { MemberId = m.Id, Title = "Account status · " + m.Approval, Route = "settings" });
                Audit(db, actor, change.Action + " account " + m.Id);
            }
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            await hub.Clients.Users(change.Ids).SendAsync("accountChanged");
        });
        admin.MapPost("/plans", async (TierPolicy data, Db db, ClaimsPrincipal actor) =>
        {
            foreach (var p in new[] { data.Free, data.Pro, data.Premium })
                Check(p.Limit is >= 0 and <= 1000 && p.Features.Length <= 30 && p.Features.All(f => f.Length < 40), "Check feature policy.");
            var row = await db.Catalog.SingleOrDefaultAsync(x => x.Kind == "Policy" && x.Name == "Plans");
            if (row == null)
            {
                row = new Entry { Kind = "Policy", Name = "Plans" };
                db.Add(row);
            }
            row.Details = data.Json();
            Audit(db, actor, "Updated plan permissions");
            await db.SaveChangesAsync();
        });
    }
}
