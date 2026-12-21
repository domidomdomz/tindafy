using Tindafy.Api.Features.Inventory;

namespace Tindafy.UnitTests.Features.Inventory;

public class AdjustStockValidatorTests
{
    [Fact]
    public void Rejects_zero_quantity_delta()
    {
        var validator = new AdjustStockValidator();
        var result = validator.Validate(new AdjustStockRequest(
            ProductId: Guid.NewGuid(),
            ProductVariantId: null,
            QuantityDelta: 0m,
            Reason: "noop"));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "QuantityDelta");
    }

    [Fact]
    public void Accepts_signed_non_zero_delta_with_optional_reason()
    {
        var validator = new AdjustStockValidator();
        var result = validator.Validate(new AdjustStockRequest(
            ProductId: Guid.NewGuid(),
            ProductVariantId: null,
            QuantityDelta: -1.25m,
            Reason: "Shrinkage"));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_missing_product_id()
    {
        var validator = new AdjustStockValidator();
        var result = validator.Validate(new AdjustStockRequest(
            ProductId: Guid.Empty,
            ProductVariantId: null,
            QuantityDelta: 1m));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "ProductId");
    }
}
