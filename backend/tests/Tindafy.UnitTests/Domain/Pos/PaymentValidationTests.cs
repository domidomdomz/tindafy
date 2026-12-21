using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class PaymentValidationTests
{
    [Fact]
    public void Validate_accepts_payments_that_sum_exactly_to_grand_total()
    {
        var payments = new[]
        {
            new PaymentInput(PaymentMethods.Cash, 50m),
            new PaymentInput(PaymentMethods.GCash, 82m),
        };

        var result = PaymentValidation.Validate(payments, saleGrandTotal: 132m);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Validate_accepts_single_full_payment()
    {
        var payments = new[] { new PaymentInput(PaymentMethods.Card, 99.99m) };

        var result = PaymentValidation.Validate(payments, saleGrandTotal: 99.99m);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Validate_rejects_when_payment_sum_does_not_match_grand_total()
    {
        var payments = new[] { new PaymentInput(PaymentMethods.Cash, 100m) };

        var under = PaymentValidation.Validate(payments, saleGrandTotal: 132m);
        Assert.False(under.IsSuccess);
        Assert.Equal(422, under.Error!.StatusCode);
        Assert.Equal("payment.sum_mismatch", under.Error.Code);

        var over = PaymentValidation.Validate(
            [new PaymentInput(PaymentMethods.Cash, 150m)],
            saleGrandTotal: 132m);
        Assert.False(over.IsSuccess);
        Assert.Equal("payment.sum_mismatch", over.Error!.Code);
    }

    [Fact]
    public void Validate_rejects_empty_payments()
    {
        var result = PaymentValidation.Validate([], saleGrandTotal: 10m);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.Error!.StatusCode);
    }

    [Fact]
    public void Validate_rejects_non_positive_payment_amount()
    {
        var zero = PaymentValidation.Validate(
            [new PaymentInput(PaymentMethods.Cash, 0m)],
            saleGrandTotal: 0m);
        Assert.False(zero.IsSuccess);
        Assert.Equal(400, zero.Error!.StatusCode);

        var negative = PaymentValidation.Validate(
            [new PaymentInput(PaymentMethods.Cash, -5m)],
            saleGrandTotal: 10m);
        Assert.False(negative.IsSuccess);
        Assert.Equal(400, negative.Error!.StatusCode);
    }

    [Fact]
    public void Validate_rejects_unknown_payment_method()
    {
        var result = PaymentValidation.Validate(
            [new PaymentInput("Crypto", 10m)],
            saleGrandTotal: 10m);

        Assert.False(result.IsSuccess);
        Assert.Equal(422, result.Error!.StatusCode);
        Assert.Equal("payment.invalid_method", result.Error.Code);
    }

    [Theory]
    [InlineData(PaymentMethods.Cash)]
    [InlineData(PaymentMethods.GCash)]
    [InlineData(PaymentMethods.Card)]
    [InlineData(PaymentMethods.BankTransfer)]
    [InlineData(PaymentMethods.Other)]
    public void Validate_accepts_all_manual_methods(string method)
    {
        var result = PaymentValidation.Validate(
            [new PaymentInput(method, 25m)],
            saleGrandTotal: 25m);

        Assert.True(result.IsSuccess);
    }

    [Fact]
    public void Validate_compares_sums_using_display_rounding()
    {
        // 10.004 + 10.006 → display 10.00 + 10.01 = 20.01
        var payments = new[]
        {
            new PaymentInput(PaymentMethods.Cash, 10.004m),
            new PaymentInput(PaymentMethods.Cash, 10.006m),
        };

        var result = PaymentValidation.Validate(payments, saleGrandTotal: 20.01m);

        Assert.True(result.IsSuccess);
    }
}
