using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class VoidReversalTests
{
    private static readonly Guid ProductA = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ProductB = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly Guid LotA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid VariantA = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public void ReverseDelta_negates_sale_quantity_delta()
    {
        Assert.Equal(3m, VoidReversal.ReverseDelta(-3m));
        Assert.Equal(-2.5m, VoidReversal.ReverseDelta(2.5m));
        Assert.Equal(0m, VoidReversal.ReverseDelta(0m));
    }

    [Fact]
    public void BuildRestorations_negates_each_sale_stock_effect()
    {
        var saleEffects = new[]
        {
            new SaleStockEffect(ProductA, null, LotA, QuantityDelta: -2m),
            new SaleStockEffect(ProductB, VariantA, null, QuantityDelta: -1.5m),
        };

        var result = VoidReversal.BuildRestorations(saleEffects);

        Assert.True(result.IsSuccess);
        Assert.Equal(
            [
                new VoidStockEffect(ProductA, null, LotA, 2m),
                new VoidStockEffect(ProductB, VariantA, null, 1.5m),
            ],
            result.Value);
    }

    [Fact]
    public void BuildRestorations_allows_empty_when_sale_had_no_stock_effects()
    {
        var result = VoidReversal.BuildRestorations([]);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value!);
    }

    [Fact]
    public void BuildRestorations_rejects_zero_quantity_delta()
    {
        var result = VoidReversal.BuildRestorations(
            [new SaleStockEffect(ProductA, null, null, 0m)]);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.Error!.StatusCode);
    }

    [Fact]
    public void MarkVoided_transitions_completed_to_voided()
    {
        var result = VoidReversal.MarkVoided(SaleStatuses.Completed);

        Assert.True(result.IsSuccess);
        Assert.Equal(SaleStatuses.Voided, result.Value);
    }

    [Theory]
    [InlineData(SaleStatuses.Voided)]
    [InlineData("Draft")]
    [InlineData("PendingSync")]
    public void MarkVoided_rejects_non_completed_status(string status)
    {
        var result = VoidReversal.MarkVoided(status);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("sale.invalid_void", result.Error.Code);
    }
}
