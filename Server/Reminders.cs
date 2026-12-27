using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using WebPush;
namespace Forge;

public static class Reminders
{
    public static bool Permitted(JsonElement prefs, string key) => !prefs.TryGetProperty(key, out var v) || v.ValueKind != JsonValueKind.False;
    public static string Category(string title) => title switch
    {
        _ when title.StartsWith("Badge") => "achievements",
        _ when title.StartsWith("Account status") => "approval",
        _ when title.StartsWith("Weekly") => "weekly",
        _ when title.StartsWith("Interview") => "interview",
        _ when title.StartsWith("Readiness") => "readiness",
        _ when title.StartsWith("Leaderboard") => "rank",
        _ => "reminders"
    };
    public static bool Quiet(int hour, int start, int end) => start <= end ? hour >= start && hour < end : hour >= start || hour < end;
    static int Hour(JsonElement prefs, string key, int fallback) => prefs.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) && n is >= 0 and < 24 ? n : fallback;
    public static bool Subscription(JsonElement sub)
    {
        if (!sub.TryGetProperty("endpoint", out var url) || url.ValueKind != JsonValueKind.String || !Uri.TryCreate(url.GetString(), UriKind.Absolute, out var u) || u.Scheme != "https" || u.Port != 443 || u.UserInfo != "")
            return false;
        if (u.Host is not ("fcm.googleapis.com" or "updates.push.services.mozilla.com" or "web.push.apple.com" or "wns2-bl2p.notify.windows.com") && !u.Host.EndsWith(".notify.windows.com", StringComparison.Ordinal))
            return false;
        return sub.TryGetProperty("keys", out var keys) && keys.ValueKind == JsonValueKind.Object && keys.TryGetProperty("p256dh", out var pk) && pk.ValueKind == JsonValueKind.String && keys.TryGetProperty("auth", out var auth) && auth.ValueKind == JsonValueKind.String;
    }
    public static async Task Tick(Db db, IConfiguration config, CancellationToken stop)
    {
        var now = DateTime.UtcNow;
        var subscribers = await db.Profiles.Where(x => !x.Member!.Demo && !x.Member.Suspended && x.Member.Approval != "Rejected").Select(x => new { x.MemberId, x.Reminders, x.Member!.Zone, x.Public }).ToListAsync(stop);
        var files = (await db.Files.Where(x => x.Key == "main" && (x.Kind == "Preferences" || x.Kind == "Subscription" || x.Kind == "Job")).ToListAsync(stop)).ToLookup(x => x.MemberId);
        var recent = (await db.Notifications.Where(x => x.Created >= now.AddDays(-2)).ToListAsync(stop)).ToLookup(x => x.MemberId);
        var pushed = (await db.Visits.Where(x => x.Event == "Push sent" && x.Created > now.AddHours(-24)).Select(x => x.MemberId).ToListAsync(stop)).ToHashSet();
        var challenges = (await db.Sessions.AsNoTracking().Where(x => x.Mode == "Daily challenge" && x.Submitted >= now.AddDays(-8))
          .Select(x => new Attempt { MemberId = x.MemberId, Id = x.Id, Submitted = x.Submitted, Mode = x.Mode }).ToListAsync(stop)).ToLookup(x => x.MemberId);
        using var push = new WebPushClient();
        foreach (var p in subscribers)
        {
            var zone = TimeZoneInfo.FindSystemTimeZoneById(p.Zone);
            var date = TimeZoneInfo.ConvertTimeFromUtc(now, zone);
            var docs = files[p.MemberId].ToDictionary(x => x.Kind, x => x.Data.As<JsonElement>());
            var settings = docs.GetValueOrDefault("Preferences", "{}".As<JsonElement>());
            if (Quiet(date.Hour, Hour(settings, "start", 22), Hour(settings, "end", 7)))
                continue;
            var today = recent[p.MemberId].Where(x => TimeZoneInfo.ConvertTimeFromUtc(x.Created, zone).Date == date.Date).ToList();
            void Add(string title, string route)
            {
                if (today.Any(x => x.Route == route) || !Permitted(settings, Category(title)))
                    return;
                var item = new Notice { MemberId = p.MemberId, Title = title, Route = route };
                db.Add(item);
                today.Add(item);
            }
            if (p.Reminders && date.Hour >= 8)
            {
                var week = Platform.Weekly(challenges[p.MemberId], p.Zone, now);
                if (week.Remaining > 0 && !week.Days.Single(d => d.Today).Attempt.HasValue)
                    Add("Weekly challenge · " + week.Remaining + " days to go", "daily");
            }
            if (docs.TryGetValue("Job", out var job) && job.TryGetProperty("date", out var dt) && dt.ValueKind == JsonValueKind.String && DateOnly.TryParse(dt.GetString(), out var target))
            {
                int days = target.DayNumber - DateOnly.FromDateTime(date).DayNumber;
                if (days is 0 or 1 or 3 or 7 or 14 or 30)
                    Add("Interview countdown · " + days + " days", "interviews");
            }
            if (pushed.Contains(p.MemberId) || !today.Any(x => !x.Seen && Permitted(settings, Category(x.Title))) || !docs.TryGetValue("Subscription", out var sub) || !Subscription(sub) || config["Push:PrivateKey"] is not string secret || config["Push:PublicKey"] is not string key)
                continue;
            try
            {
                var keys = sub.GetProperty("keys");
                var subscription = new PushSubscription(sub.GetProperty("endpoint").GetString(), keys.GetProperty("p256dh").GetString(), keys.GetProperty("auth").GetString());
                await push.SendNotificationAsync(subscription, "Study reminder", new VapidDetails(config["PublicUrl"], key, secret), stop);
                db.Add(new Visit { MemberId = p.MemberId, Event = "Push sent" });
            }
            catch (WebPushException ex) when ((int)ex.StatusCode is 404 or 410) { db.Remove(files[p.MemberId].First(x => x.Kind == "Subscription")); }
            catch (Exception) when (!stop.IsCancellationRequested) { db.Add(new Visit { MemberId = p.MemberId, Event = "Push unavailable" }); }
        }
        await db.SaveChangesAsync(stop);
    }
}
