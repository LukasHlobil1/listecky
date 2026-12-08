using Listecky.Core;

namespace Listecky.Core.Tests;

public sealed class RelativeTimeTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 8, 15, 30, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Under_a_minute_is_just_now() =>
        Assert.Equal("právě teď", RelativeTime.Format(Now.AddSeconds(-20), Now));

    [Fact]
    public void Future_is_just_now() =>
        Assert.Equal("právě teď", RelativeTime.Format(Now.AddMinutes(5), Now));

    [Fact]
    public void Minutes_ago() =>
        Assert.Equal("před 12 min", RelativeTime.Format(Now.AddMinutes(-12), Now));

    [Fact]
    public void Earlier_today_shows_time() =>
        Assert.Equal("8:05", RelativeTime.Format(new DateTimeOffset(2026, 12, 8, 8, 5, 0, Now.Offset), Now));

    [Fact]
    public void Yesterday() =>
        Assert.Equal("včera", RelativeTime.Format(Now.AddDays(-1).AddHours(-3), Now));

    [Fact]
    public void Same_year_shows_day_and_month() =>
        Assert.Equal("3. 2.", RelativeTime.Format(new DateTimeOffset(2026, 2, 3, 9, 0, 0, Now.Offset), Now));

    [Fact]
    public void Other_year_shows_full_date() =>
        Assert.Equal("24. 12. 2025", RelativeTime.Format(new DateTimeOffset(2025, 12, 24, 18, 0, 0, Now.Offset), Now));
}
