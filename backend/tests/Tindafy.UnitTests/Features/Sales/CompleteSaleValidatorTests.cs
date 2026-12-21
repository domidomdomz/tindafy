using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Sales;

namespace Tindafy.UnitTests.Features.Sales;

public class CompleteSaleValidatorTests
{
    [Fact]
    public void Rejects_empty_lines_and_payments()
    {
        var validator = new CompleteSaleValidator();
        var result = validator.Validate(new CompleteSaleRequest(Lines: [], Payments: []));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == "Lines");
        Assert.Contains(result.Errors, e => e.PropertyName == "Payments");
    }

    [Fact]
    public void Rejects_non_positive_quantity_and_payment_amount()
    {
        var validator = new CompleteSaleValidator();
        var result = validator.Validate(new CompleteSaleRequest(
            Lines:
            [
                new CompleteSaleLineRequest(Guid.NewGuid(), null, 0m),
            ],
            Payments:
            [
                new CompleteSalePaymentRequest(PaymentMethods.Cash, 0m),
            ]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("Quantity"));
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("Amount"));
    }

    [Fact]
    public void Accepts_valid_lines_and_payments()
    {
        var validator = new CompleteSaleValidator();
        var result = validator.Validate(new CompleteSaleRequest(
            Lines:
            [
                new CompleteSaleLineRequest(Guid.NewGuid(), null, 2m),
            ],
            Payments:
            [
                new CompleteSalePaymentRequest(PaymentMethods.Cash, 100m),
            ]));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Rejects_missing_product_id()
    {
        var validator = new CompleteSaleValidator();
        var result = validator.Validate(new CompleteSaleRequest(
            Lines:
            [
                new CompleteSaleLineRequest(Guid.Empty, null, 1m),
            ],
            Payments:
            [
                new CompleteSalePaymentRequest(PaymentMethods.GCash, 10m),
            ]));

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName.Contains("ProductId"));
    }
}
