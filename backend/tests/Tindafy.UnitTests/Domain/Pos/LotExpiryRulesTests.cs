using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class LotExpiryRulesTests
{
    [Theory]
    [InlineData(2026, 1, 15, 2026, 1, 1, 30, true)]   // within window
    [InlineData(2026, 1, 31, 2026, 1, 1, 30, true)]   // on boundary
    [InlineData(2026, 2, 1, 2026, 1, 1, 30, false)]   // just outside
    [InlineData(2025, 12, 1, 2026, 1, 1, 30, true)]   // already expired counts as near-expiry
    [InlineData(2026, 1, 1, 2026, 1, 1, 0, true)]     // warn=0: expiry today
    [InlineData(2026, 1, 2, 2026, 1, 1, 0, false)]    // warn=0: tomorrow not near
    public void IsNearExpiry_matches_org_warn_window(
        int expiryY, int expiryM, int expiryD,
        int asOfY, int asOfM, int asOfD,
        int warnDays,
        bool expected)
    {
        var expiry = new DateOnly(expiryY, expiryM, expiryD);
        var asOf = new DateOnly(asOfY, asOfM, asOfD);

        Assert.Equal(expected, LotExpiryRules.IsNearExpiry(expiry, asOf, warnDays));
    }

    [Fact]
    public void SelectNearExpiry_keeps_positive_qty_within_window_ordered_by_fefo()
    {
        var asOf = new DateOnly(2026, 6, 1);
        var lots = new[]
        {
            new LotQuantity(Guid.Parse("11111111-1111-1111-1111-111111111111"), new DateOnly(2026, 6, 30), 5m),
            new LotQuantity(Guid.Parse("22222222-2222-2222-2222-222222222222"), new DateOnly(2026, 5, 1), 3m),
            new LotQuantity(Guid.Parse("33333333-3333-3333-3333-333333333333"), new DateOnly(2026, 6, 20), 0m),
            new LotQuantity(Guid.Parse("44444444-4444-4444-4444-444444444444"), new DateOnly(2027, 1, 1), 9m),
            new LotQuantity(Guid.Parse("55555555-5555-5555-5555-555555555555"), new DateOnly(2026, 6, 10), 2m),
        };

        var near = LotExpiryRules.SelectNearExpiry(lots, asOf, warnWithinDays: 30);

        Assert.Equal(
            [
                lots[1], // May 1 already expired
                lots[4], // Jun 10
                lots[0], // Jun 30 (within Jun 1 + 30d)
            ],
            near);
    }
}
