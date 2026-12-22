using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class LoyaltyMathTests
{
    [Fact]
    public void EarnPoints_floors_grand_total_times_rate()
    {
        // 99.99 * 1 = 99.99 → 99 points
        Assert.Equal(99m, LoyaltyMath.EarnPoints(99.99m, pointsPerCurrencyUnit: 1m));
        // 100 * 0.5 = 50
        Assert.Equal(50m, LoyaltyMath.EarnPoints(100m, pointsPerCurrencyUnit: 0.5m));
        // 10.5 * 1.25 = 13.125 → 13
        Assert.Equal(13m, LoyaltyMath.EarnPoints(10.5m, pointsPerCurrencyUnit: 1.25m));
    }

    [Fact]
    public void EarnPoints_returns_zero_for_non_positive_total_or_rate()
    {
        Assert.Equal(0m, LoyaltyMath.EarnPoints(0m, 1m));
        Assert.Equal(0m, LoyaltyMath.EarnPoints(-5m, 1m));
        Assert.Equal(0m, LoyaltyMath.EarnPoints(100m, 0m));
        Assert.Equal(0m, LoyaltyMath.EarnPoints(100m, -1m));
    }

    [Fact]
    public void RedeemCurrencyValue_multiplies_points_by_rate_and_rounds_display()
    {
        // 100 * 0.01 = 1.00
        Assert.Equal(1.00m, LoyaltyMath.RedeemCurrencyValue(100m, currencyPerPoint: 0.01m));
        // 150 * 0.01 = 1.50
        Assert.Equal(1.50m, LoyaltyMath.RedeemCurrencyValue(150m, currencyPerPoint: 0.01m));
        // 1 * 0.333 = 0.333 → 0.33 display
        Assert.Equal(0.33m, LoyaltyMath.RedeemCurrencyValue(1m, currencyPerPoint: 0.333m));
    }

    [Fact]
    public void ApplyEarn_increases_balance()
    {
        var result = LoyaltyMath.ApplyEarn(currentBalance: 10m, points: 5m);
        Assert.True(result.IsSuccess);
        Assert.Equal(15m, result.Value);
    }

    [Fact]
    public void ApplyEarn_rejects_non_positive_points()
    {
        var result = LoyaltyMath.ApplyEarn(10m, 0m);
        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.Error!.StatusCode);
    }

    [Fact]
    public void ApplyRedeem_decreases_balance_when_sufficient()
    {
        var result = LoyaltyMath.ApplyRedeem(currentBalance: 40m, points: 15m);
        Assert.True(result.IsSuccess);
        Assert.Equal(25m, result.Value);
    }

    [Fact]
    public void ApplyRedeem_rejects_insufficient_balance()
    {
        var result = LoyaltyMath.ApplyRedeem(currentBalance: 10m, points: 11m);
        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("loyalty.insufficient_balance", result.Error.Code);
    }

    [Fact]
    public void ApplyRedeem_rejects_non_positive_points()
    {
        var result = LoyaltyMath.ApplyRedeem(10m, 0m);
        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.Error!.StatusCode);
    }
}
