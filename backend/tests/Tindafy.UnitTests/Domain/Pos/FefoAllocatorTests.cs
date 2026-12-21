using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class FefoAllocatorTests
{
    private static readonly Guid LotA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid LotB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid LotC = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    [Fact]
    public void Allocate_takes_earliest_expiry_first()
    {
        var lots = new[]
        {
            new LotQuantity(LotB, new DateOnly(2027, 6, 1), 10m),
            new LotQuantity(LotA, new DateOnly(2026, 3, 1), 4m),
            new LotQuantity(LotC, new DateOnly(2026, 9, 1), 8m),
        };

        var result = FefoAllocator.Allocate(lots, 6m);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [
                new LotAllocation(LotA, 4m),
                new LotAllocation(LotC, 2m),
            ],
            result.Value);
    }

    [Fact]
    public void Allocate_skips_zero_and_negative_available_qty()
    {
        var lots = new[]
        {
            new LotQuantity(LotA, new DateOnly(2026, 1, 1), 0m),
            new LotQuantity(LotB, new DateOnly(2026, 2, 1), -1m),
            new LotQuantity(LotC, new DateOnly(2026, 3, 1), 5m),
        };

        var result = FefoAllocator.Allocate(lots, 3m);

        Assert.True(result.IsSuccess);
        var allocation = Assert.Single(result.Value!);
        Assert.Equal(new LotAllocation(LotC, 3m), allocation);
    }

    [Fact]
    public void Allocate_uses_stable_tiebreak_when_expiry_dates_match()
    {
        var lots = new[]
        {
            new LotQuantity(LotC, new DateOnly(2026, 5, 1), 2m),
            new LotQuantity(LotA, new DateOnly(2026, 5, 1), 2m),
            new LotQuantity(LotB, new DateOnly(2026, 5, 1), 2m),
        };

        var result = FefoAllocator.Allocate(lots, 3m);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [
                new LotAllocation(LotA, 2m),
                new LotAllocation(LotB, 1m),
            ],
            result.Value);
    }

    [Fact]
    public void Allocate_fails_when_available_qty_is_insufficient()
    {
        var lots = new[]
        {
            new LotQuantity(LotA, new DateOnly(2026, 1, 1), 2m),
            new LotQuantity(LotB, new DateOnly(2026, 2, 1), 1.5m),
        };

        var result = FefoAllocator.Allocate(lots, 4m);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("lot.insufficient", result.Error.Code);
    }

    [Fact]
    public void Allocate_rejects_non_positive_requested_qty()
    {
        var lots = new[] { new LotQuantity(LotA, new DateOnly(2026, 1, 1), 5m) };

        var zero = FefoAllocator.Allocate(lots, 0m);
        Assert.False(zero.IsSuccess);
        Assert.Equal(400, zero.Error!.StatusCode);

        var negative = FefoAllocator.Allocate(lots, -1m);
        Assert.False(negative.IsSuccess);
        Assert.Equal(400, negative.Error!.StatusCode);
    }

    [Fact]
    public void Allocate_supports_fractional_quantities()
    {
        var lots = new[]
        {
            new LotQuantity(LotA, new DateOnly(2026, 1, 1), 1.25m),
            new LotQuantity(LotB, new DateOnly(2026, 2, 1), 2m),
        };

        var result = FefoAllocator.Allocate(lots, 1.75m);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [
                new LotAllocation(LotA, 1.25m),
                new LotAllocation(LotB, 0.5m),
            ],
            result.Value);
    }
}
