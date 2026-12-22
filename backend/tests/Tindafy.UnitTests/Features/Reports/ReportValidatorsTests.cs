using Tindafy.Api.Features.Reports;

namespace Tindafy.UnitTests.Features.Reports;

public class ReportValidatorsTests
{
    [Fact]
    public void Sales_rejects_unknown_period()
    {
        var validator = new SalesReportQueryValidator();
        var result = validator.Validate(new SalesReportQuery(
            Period: "quarter",
            From: null,
            To: null,
            BranchId: null,
            CashierUserId: null,
            ProductId: null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Period");
    }

    [Fact]
    public void Sales_custom_requires_from_and_to()
    {
        var validator = new SalesReportQueryValidator();
        var result = validator.Validate(new SalesReportQuery(
            Period: "custom",
            From: null,
            To: null,
            BranchId: null,
            CashierUserId: null,
            ProductId: null));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "From");
        Assert.Contains(result.Errors, e => e.PropertyName == "To");
    }

    [Fact]
    public void Sales_custom_rejects_inverted_or_overlong_range()
    {
        var validator = new SalesReportQueryValidator();

        var inverted = validator.Validate(new SalesReportQuery(
            Period: "custom",
            From: new DateOnly(2026, 12, 10),
            To: new DateOnly(2026, 12, 1),
            BranchId: null,
            CashierUserId: null,
            ProductId: null));
        Assert.False(inverted.IsValid);

        var overlong = validator.Validate(new SalesReportQuery(
            Period: "custom",
            From: new DateOnly(2025, 1, 1),
            To: new DateOnly(2026, 12, 31),
            BranchId: null,
            CashierUserId: null,
            ProductId: null));
        Assert.False(overlong.IsValid);
    }

    [Fact]
    public void Sales_accepts_day_without_custom_bounds()
    {
        var validator = new SalesReportQueryValidator();
        var result = validator.Validate(new SalesReportQuery(
            Period: "day",
            From: null,
            To: null,
            BranchId: Guid.NewGuid(),
            CashierUserId: null,
            ProductId: null));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Sales_accepts_valid_custom_range()
    {
        var validator = new SalesReportQueryValidator();
        var result = validator.Validate(new SalesReportQuery(
            Period: "custom",
            From: new DateOnly(2026, 12, 1),
            To: new DateOnly(2026, 12, 22),
            BranchId: null,
            CashierUserId: null,
            ProductId: null));

        Assert.True(result.IsValid);
    }
}
