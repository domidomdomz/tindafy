using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Domain.Pos;

public sealed record PaymentInput(string Method, decimal Amount);

/// <summary>
/// Pure payment sum / method validation for completed sales.
/// </summary>
public static class PaymentValidation
{
    public static Result<bool> Validate(
        IReadOnlyList<PaymentInput> payments,
        decimal saleGrandTotal)
    {
        if (payments.Count == 0)
        {
            return Result<bool>.Failure(
                DomainError.Validation("Sale must include at least one payment."));
        }

        decimal sum = 0m;
        foreach (var payment in payments)
        {
            if (payment.Amount <= 0m)
            {
                return Result<bool>.Failure(
                    DomainError.Validation("Payment amount must be greater than zero."));
            }

            if (!PaymentMethods.IsKnown(payment.Method))
            {
                return Result<bool>.Failure(
                    DomainError.Unprocessable(
                        "payment.invalid_method",
                        "Payment method is not supported."));
            }

            sum += MoneyRounding.ToDisplay(payment.Amount);
        }

        var roundedSum = MoneyRounding.ToDisplay(sum);
        var roundedTotal = MoneyRounding.ToDisplay(saleGrandTotal);
        if (roundedSum != roundedTotal)
        {
            return Result<bool>.Failure(
                DomainError.Unprocessable(
                    "payment.sum_mismatch",
                    "Payments must sum exactly to the sale total."));
        }

        return Result<bool>.Success(true);
    }
}
