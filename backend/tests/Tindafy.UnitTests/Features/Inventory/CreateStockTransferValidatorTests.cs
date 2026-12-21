using Tindafy.Api.Features.Inventory;

namespace Tindafy.UnitTests.Features.Inventory;

public class CreateStockTransferValidatorTests
{
    [Fact]
    public void Rejects_empty_destination_and_empty_lines()
    {
        var validator = new CreateStockTransferValidator();
        var result = validator.Validate(new CreateStockTransferRequest(
            ToBranchId: Guid.Empty,
            Lines: []));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "ToBranchId");
        Assert.Contains(result.Errors, e => e.PropertyName == "Lines");
    }

    [Fact]
    public void Rejects_line_with_non_positive_quantity_or_missing_product()
    {
        var validator = new CreateStockTransferValidator();
        var result = validator.Validate(new CreateStockTransferRequest(
            ToBranchId: Guid.NewGuid(),
            Lines:
            [
                new CreateStockTransferLineRequest(
                    ProductId: Guid.Empty,
                    ProductVariantId: null,
                    Quantity: 0m),
            ]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Lines[0].ProductId");
        Assert.Contains(result.Errors, e => e.PropertyName == "Lines[0].Quantity");
    }

    [Fact]
    public void Accepts_valid_transfer_request()
    {
        var validator = new CreateStockTransferValidator();
        var result = validator.Validate(new CreateStockTransferRequest(
            ToBranchId: Guid.NewGuid(),
            Lines:
            [
                new CreateStockTransferLineRequest(
                    ProductId: Guid.NewGuid(),
                    ProductVariantId: null,
                    Quantity: 2.5m,
                    LotId: Guid.NewGuid()),
            ],
            Notes: "Restock annex"));

        Assert.True(result.IsValid);
    }
}
