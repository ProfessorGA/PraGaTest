using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using static Forge.Access;
namespace Forge;

public record Beat(string Module, int SecondsIdle, string Device);
public record PresenceRow(string User, Guid Login, string Module, DateTime Last, DateTime Heartbeat);
public class Presence
{
    readonly ConcurrentDictionary<string, PresenceRow> tabs = new();
    public long Requests, Failures;
    public double TotalMs;
    public DateTime? Job;
    public string JobState = "Starting";
    public void Measure(double ms, int status)
    {
        lock (tabs)
        {
            Requests++;
            TotalMs += ms;
            if (status >= 400)
                Failures++;
        }
    }
    public void Pulse(string tab, PresenceRow row) => tabs[tab] = row;
    public void Remove(string tab) => tabs.TryRemove(tab, out _);
    public void SignOut(string id, Guid? reference = null)
    {
        foreach (var (key, row) in tabs)
            if (row.User == id && (reference == null || row.Login == reference))
                Remove(key);
    }
    public PresenceRow[] Active()
    {
        var cutoff = DateTime.UtcNow.AddSeconds(-75);
        foreach (var pair in tabs)
            if (pair.Value.Heartbeat < cutoff)
                tabs.TryRemove(pair);
        return tabs.Values.ToArray();
    }
}
public class BoardHub(Presence presence, Db db) : Hub
{
    public override async Task OnConnectedAsync()
    {
        if (Context.User!.IsInRole("Admin"))
            await Groups.AddToGroupAsync(Context.ConnectionId, "admins");
        await base.OnConnectedAsync();
    }
    public async Task Heartbeat(Beat beat)
    {
        var user = Context.User!;
        var id = user.Uid();
        var reference = Sessions.Ref(user);
        var now = DateTime.UtcNow;
        var row = await db.Logins.SingleOrDefaultAsync(x => x.Reference == reference && x.MemberId == id && x.Revoked == null && x.Expires > now && !x.Member!.Suspended);
        if (row == null)
        {
            Context.Abort();
            return;
        }
        string module = beat.Module.Length < 40 && beat.Module.All(c => char.IsAsciiLetter(c) || c == '-') ? beat.Module : "Unknown";
        var last = now.AddSeconds(-Math.Clamp(beat.SecondsIdle, 0, 86400));
        presence.Pulse(Context.ConnectionId, new(id, reference, module, last, now));
        if ((row.Device == "{}" || now - row.LastActive > TimeSpan.FromMinutes(2)) && last >= row.LastActive.AddSeconds(-5))
        {
            if (beat.Device.Length <= 2048)
            {
                var data = beat.Device.As<Dictionary<string, string>>();
                string[] allowed = ["category", "os", "browser", "engine", "model", "screen", "viewport", "language", "zone", "orientation", "touch", "connection", "version"];
                row.Device = data.Where(x => allowed.Contains(x.Key) && x.Value?.Length <= 100).ToDictionary().Json();
            }
            row.LastActive = last;
            row.Module = module;
            await db.SaveChangesAsync();
        }
    }
    public override async Task OnDisconnectedAsync(Exception? error)
    {
        presence.Remove(Context.ConnectionId);
        await base.OnDisconnectedAsync(error);
    }
}
public record Draft(int Step, Bio Profile, Goal Goal, ClaimSkill[] Skills, int Industry);
public record Revocation(Guid? Reference, bool All = false);
public static class Sessions
{
    public static Guid Ref(ClaimsPrincipal u) => Guid.TryParse(u.FindFirstValue("login"), out var n) ? n : Guid.Empty;
    public static string Mask(HttpContext c)
    {
        var ip = c.Connection.RemoteIpAddress;
        if (ip == null)
            return "Unknown";
        if (ip.IsIPv4MappedToIPv6)
            ip = ip.MapToIPv4();
        var bytes = ip.GetAddressBytes();
        if (bytes.Length == 4)
            return $"{bytes[0]}.{bytes[1]}.{bytes[2]}.x";
        return $"{Convert.ToHexString(bytes[..2])}:{Convert.ToHexString(bytes[2..4])}::/32";
    }
    public static async Task Open(Member m, bool remember, SignInManager<Member> sign, Db db, HttpContext ctx)
    {
        var now = DateTime.UtcNow;
        var expires = now.AddHours(remember ? 336 : 12);
        if (ctx.User.Identity?.IsAuthenticated == true)
            await Close(db, ctx.User.Uid(), Ref(ctx.User), ctx.RequestServices.GetRequiredService<Presence>());
        var login = new Login { MemberId = m.Id, Expires = expires, Address = Mask(ctx) };
        db.Add(login);
        db.Add(new Visit { MemberId = m.Id, Event = "Sign in", Address = login.Address });
        await db.SaveChangesAsync();
        await sign.SignInWithClaimsAsync(m, new AuthenticationProperties { IsPersistent = remember, ExpiresUtc = expires, AllowRefresh = false }, [new Claim("login", login.Reference.ToString()), new Claim("stamp", m.SecurityStamp!)]);
    }
    public static async Task Validate(CookieValidatePrincipalContext c)
    {
        var db = c.HttpContext.RequestServices.GetRequiredService<Db>();
        var u = c.Principal!;
        var reference = Ref(u);
        var id = u.Uid();
        var stamp = u.FindFirstValue("stamp");
        var now = DateTime.UtcNow;
        var demo = c.HttpContext.RequestServices.GetRequiredService<IConfiguration>().IsDemo(c.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>());
        if (!await db.Logins.AsNoTracking().AnyAsync(x => x.Reference == reference && x.MemberId == id && x.Revoked == null && x.Expires > now && x.Member!.SecurityStamp == stamp && !x.Member.Suspended && x.Member.Approval != "Rejected" && (!x.Member.Demo || demo)))
            c.RejectPrincipal();
    }
    public static async Task Close(Db db, string id, Guid? reference, Presence presence)
    {
        var time = DateTime.UtcNow;
        await db.Logins.Where(x => x.MemberId == id && x.Revoked == null && (reference == null || x.Reference == reference)).ExecuteUpdateAsync(b => b.SetProperty(x => x.Revoked, time));
        presence.SignOut(id, reference);
    }
    public static void SessionRoutes(this RouteGroupBuilder api)
    {
        api.MapGet("/devices", async (Db db, ClaimsPrincipal u) =>
        {
            var id = u.Uid();
            var current = Ref(u);
            return await db.Logins.Where(x => x.MemberId == id).OrderByDescending(x => x.Created).Take(50).Select(x => new { x.Reference, x.Device, x.Address, x.Created, x.LastActive, x.Expires, x.Revoked, current = x.Reference == current }).ToListAsync();
        });
        api.MapPost("/devices/revoke", async (Revocation data, Db db, ClaimsPrincipal u, SignInManager<Member> sm, Presence p) =>
        {
            Check(data.All || data.Reference != null, "Select a session.");
            await Close(db, u.Uid(), data.All ? null : data.Reference, p);
            if (data.All || data.Reference == Ref(u))
                await sm.SignOutAsync();
        });
        api.MapPost("/draft", async (Draft d, ClaimsPrincipal u, Db db) =>
        {
            Check(d.Step is >= 1 and <= 5 && d.Json().Length < 550000, "Invalid onboarding draft.");
            var id = u.Uid();
            var member = await db.Users.SingleAsync(m => m.Id == id);
            Check(!await db.Profiles.AnyAsync(p => p.MemberId == id), "Profile already configured.");
            member.Draft = d.Json();
            await db.SaveChangesAsync();
        });
    }
}
