using FluentValidation.TestHelper;
using Tindafy.Api.Features.Purchasing;

namespace Tindafy.UnitTests.Features.Purchasing;

public class PurchaseOrderValidatorsTests
{
    private readonly CreatePurchaseOrderValidator createValidator = new();
    private readonly UpdatePurchaseOrderValidator updateValidator = new();

    [Fact]
    public void Create_requires_at_least_one_line()
    {
        var result = createValidator.TestValidate(new CreatePurchaseOrderRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Lines: []));
        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void Create_rejects_non_positive_ordered_qty()
    {
        var result = createValidator.TestValidate(new CreatePurchaseOrderRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            Lines:
            [
                new PurchaseOrderLineRequest(Guid.NewGuid(), null, 0m, 10m),
            ]));
        result.ShouldHaveValidationErrorFor("Lines[0].OrderedQty");
    }

    [Fact]
    public void Create_accepts_valid_request()
    {
        var result = createValidator.TestValidate(new CreatePurchaseOrderRequest(
            Guid.NewGuid(),
            Guid.NewGuid(),
            ExpectedDate: new DateOnly(2026, 4, 1),
            Notes: "Rush",
            Lines:
            [
                new PurchaseOrderLineRequest(Guid.NewGuid(), null, 12.5m, 8.25m),
            ]));
        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public void Update_requires_supplier_and_branch()
    {
        var result = updateValidator.TestValidate(new UpdatePurchaseOrderRequest(
            Guid.Empty,
            Guid.Empty,
            Lines:
            [
                new PurchaseOrderLineRequest(Guid.NewGuid(), null, 1m, 1m),
            ]));
        result.ShouldHaveValidationErrorFor(x => x.SupplierId);
        result.ShouldHaveValidationErrorFor(x => x.BranchId);
    }

    [Fact]
    public void Receive_requires_at_least_one_line()
    {
        var result = new ReceiveGoodsValidator().TestValidate(new ReceiveGoodsRequest(Lines: []));
        result.ShouldHaveValidationErrorFor(x => x.Lines);
    }

    [Fact]
    public void Receive_rejects_non_positive_quantity()
    {
        var result = new ReceiveGoodsValidator().TestValidate(new ReceiveGoodsRequest(
            Lines:
            [
                new ReceiveGoodsLineRequest(Guid.NewGuid(), 0m),
            ]));
        result.ShouldHaveValidationErrorFor("Lines[0].Quantity");
    }
}
