using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Sales;

namespace Tindafy.UnitTests.Features.Sales;

public class SyncSalesValidatorTests
{
    [Fact]
    public void Rejects_empty_sales_batch()
    {
        var validator = new SyncSalesValidator();
        var result = validator.Validate(new SyncSalesRequest(Sales: []));
        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Sales");
    }

    [Fact]
    public void Rejects_empty_sale_id()
    {
        var validator = new SyncSalesValidator();
        var result = validator.Validate(new SyncSalesRequest(
        [
            new SyncSaleRequest(
                Guid.Empty,
                DateTimeOffset.UtcNow,
                [new CompleteSaleLineRequest(Guid.NewGuid(), null, 1m)],
                [new CompleteSalePaymentRequest(PaymentMethods.Cash, 10m)]),
        ]));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void Accepts_valid_batch()
    {
        var validator = new SyncSalesValidator();
        var result = validator.Validate(new SyncSalesRequest(
        [
            new SyncSaleRequest(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow.AddMinutes(-5),
                [new CompleteSaleLineRequest(Guid.NewGuid(), null, 1m)],
                [new CompleteSalePaymentRequest(PaymentMethods.Cash, 10m)]),
        ]));
        Assert.True(result.IsValid);
    }
}
