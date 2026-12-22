using Tindafy.Api.Features.Reports;

namespace Tindafy.UnitTests.Features.Reports;

public class ReportPeriodTests
{
    private static readonly DateTimeOffset AsOf =
        new(2026, 12, 22, 15, 30, 0, TimeSpan.Zero); // Tuesday

    [Fact]
    public void Day_uses_utc_calendar_date_half_open_range()
    {
        var range = ReportPeriod.Resolve("day", AsOf, from: null, to: null);

        Assert.Equal(new DateTimeOffset(2026, 12, 22, 0, 0, 0, TimeSpan.Zero), range.FromUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 0, 0, 0, TimeSpan.Zero), range.ToUtcExclusive);
    }

    [Fact]
    public void Week_starts_monday_utc()
    {
        var range = ReportPeriod.Resolve("week", AsOf, from: null, to: null);

        Assert.Equal(new DateTimeOffset(2026, 12, 21, 0, 0, 0, TimeSpan.Zero), range.FromUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 28, 0, 0, 0, TimeSpan.Zero), range.ToUtcExclusive);
    }

    [Fact]
    public void Month_uses_calendar_month_utc()
    {
        var range = ReportPeriod.Resolve("month", AsOf, from: null, to: null);

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), range.FromUtc);
        Assert.Equal(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero), range.ToUtcExclusive);
    }

    [Fact]
    public void Custom_includes_to_date_as_half_open_next_day()
    {
        var range = ReportPeriod.Resolve(
            "custom",
            AsOf,
            from: new DateOnly(2026, 12, 1),
            to: new DateOnly(2026, 12, 10));

        Assert.Equal(new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero), range.FromUtc);
        Assert.Equal(new DateTimeOffset(2026, 12, 11, 0, 0, 0, TimeSpan.Zero), range.ToUtcExclusive);
    }

    [Fact]
    public void Resolve_is_case_insensitive()
    {
        var range = ReportPeriod.Resolve("DAY", AsOf, null, null);
        Assert.Equal(new DateTimeOffset(2026, 12, 22, 0, 0, 0, TimeSpan.Zero), range.FromUtc);
    }

    [Fact]
    public void Custom_without_bounds_throws()
    {
        Assert.Throws<ArgumentException>(() =>
            ReportPeriod.Resolve("custom", AsOf, from: null, to: null));
    }
}
