using Forge;
using Xunit;
using System.Text.Json;

public class PlatformTests
{
    static readonly DateTime Monday = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    static Attempt Day(int offset) => new() { Id = offset + 20, Mode = "Daily challenge", Submitted = Monday.AddDays(offset), Xp = 10 };

    [Fact]
    public void TwoRestDaysAndSundayFinishMaintainConsistency()
    {
        var history = new[] { -7, -6, -5, -4, -3, 0, 2, 3, 5, 6 }.Select(Day);
        var w = Platform.Weekly(history, "UTC", Monday.AddDays(6));
        Assert.Equal(2, w.Streak);
        Assert.Equal(0, w.Rest);
        Assert.Equal(0, w.Remaining);
        Assert.Equal(100, w.Percent);
        Assert.Equal(50, w.Xp);
        Assert.Equal(2, Platform.Weekly(history, "UTC", Monday.AddDays(7)).Streak);
        Assert.Equal(0, Platform.Weekly(history, "UTC", Monday.AddDays(14)).Streak);
    }
    [Fact]
    public void DuplicateDaysAndWeeklyExamDoNotRaiseCompletion()
    {
        var w = Platform.Weekly([Day(0), Day(0), new Attempt { Mode = "Weekly assessment", Submitted = Monday.AddDays(1) }], "UTC", Monday.AddDays(2));
        Assert.Equal(1, w.Count);
        Assert.Equal(20, w.Percent);
        Assert.Equal(1, w.Rest);
        var all = Platform.Weekly(Enumerable.Range(0, 7).Select(Day), "UTC", Monday.AddDays(6));
        Assert.Equal(5, all.Count);
        Assert.Equal(7, all.Days.Count(d => d.Attempt != null));
        Assert.Equal(100, all.Percent);
    }
    [Fact]
    public void LocalMidnightStartsANewWeek()
    {
        var a = Day(6);
        a.Submitted = Monday.AddDays(6).AddHours(7);
        Assert.Equal(1, Platform.Weekly([a], "Asia/Kolkata", Monday.AddDays(7)).Count);
        Assert.Equal(0, Platform.Weekly([a], "UTC", Monday.AddDays(7)).Count);
    }
    [Fact]
    public void QuietHoursSpanMidnight()
    {
        Assert.True(Reminders.Quiet(22, 22, 7));
        Assert.True(Reminders.Quiet(6, 22, 7));
        Assert.False(Reminders.Quiet(7, 22, 7));
        Assert.False(Reminders.Quiet(8, 8, 8));
    }
    [Theory]
    [InlineData("https://fcm.googleapis.com/fcm/send/test", true)]
    [InlineData("https://example.test", false)]
    [InlineData("http://web.push.apple.com/example", false)]
    public void LimitPushDestinations(string endpoint, bool ok)
    {
        var data = JsonSerializer.SerializeToElement(new { endpoint, keys = new { auth = "test", p256dh = "test" } });
        Assert.Equal(ok, Reminders.Subscription(data));
    }
}
