namespace Tindafy.Api.Features.Reports;

public readonly record struct ReportDateRange(DateTimeOffset FromUtc, DateTimeOffset ToUtcExclusive);

public static class ReportPeriod
{
    public const string Day = "day";
    public const string Week = "week";
    public const string Month = "month";
    public const string Custom = "custom";

    public static readonly HashSet<string> All = new(StringComparer.OrdinalIgnoreCase)
    {
        Day, Week, Month, Custom,
    };

    public static ReportDateRange Resolve(
        string period,
        DateTimeOffset asOfUtc,
        DateOnly? from,
        DateOnly? to)
    {
        var key = period.Trim().ToLowerInvariant();
        var asOfDate = DateOnly.FromDateTime(asOfUtc.UtcDateTime);

        return key switch
        {
            Day => DayRange(asOfDate),
            Week => WeekRange(asOfDate),
            Month => MonthRange(asOfDate),
            Custom => CustomRange(from, to),
            _ => throw new ArgumentException($"Unknown report period '{period}'.", nameof(period)),
        };
    }

    private static ReportDateRange DayRange(DateOnly asOfDate) =>
        HalfOpen(asOfDate, asOfDate.AddDays(1));

    private static ReportDateRange WeekRange(DateOnly asOfDate)
    {
        var daysFromMonday = ((int)asOfDate.DayOfWeek + 6) % 7; // Monday = 0
        var monday = asOfDate.AddDays(-daysFromMonday);
        return HalfOpen(monday, monday.AddDays(7));
    }

    private static ReportDateRange MonthRange(DateOnly asOfDate)
    {
        var first = new DateOnly(asOfDate.Year, asOfDate.Month, 1);
        return HalfOpen(first, first.AddMonths(1));
    }

    private static ReportDateRange CustomRange(DateOnly? from, DateOnly? to)
    {
        if (from is null || to is null)
            throw new ArgumentException("Custom period requires from and to dates.");
        return HalfOpen(from.Value, to.Value.AddDays(1));
    }

    private static ReportDateRange HalfOpen(DateOnly fromInclusive, DateOnly toExclusive) =>
        new(
            new DateTimeOffset(fromInclusive.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero),
            new DateTimeOffset(toExclusive.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero));
}
