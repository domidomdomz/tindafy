using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Pure loyalty earn/redeem math. No EF or ASP.NET references.
/// </summary>
public static class LoyaltyMath
{
    /// <summary>
    /// Points earned from a sale: floor(grandTotal × pointsPerCurrencyUnit).
    /// Non-positive totals or rates yield zero.
    /// </summary>
    public static decimal EarnPoints(decimal grandTotal, decimal pointsPerCurrencyUnit)
    {
        if (grandTotal <= 0m || pointsPerCurrencyUnit <= 0m)
            return 0m;

        return Math.Floor(grandTotal * pointsPerCurrencyUnit);
    }

    /// <summary>
    /// Currency value when redeeming points, rounded to display money.
    /// </summary>
    public static decimal RedeemCurrencyValue(decimal points, decimal currencyPerPoint)
    {
        if (points <= 0m || currencyPerPoint <= 0m)
            return 0m;

        return MoneyRounding.ToDisplay(points * currencyPerPoint);
    }

    public static Result<decimal> ApplyEarn(decimal currentBalance, decimal points)
    {
        if (points <= 0m)
        {
            return Result<decimal>.Failure(
                DomainError.Validation("Loyalty earn points must be greater than zero."));
        }

        return Result<decimal>.Success(currentBalance + points);
    }

    public static Result<decimal> ApplyRedeem(decimal currentBalance, decimal points)
    {
        if (points <= 0m)
        {
            return Result<decimal>.Failure(
                DomainError.Validation("Loyalty redeem points must be greater than zero."));
        }

        if (points > currentBalance)
        {
            return Result<decimal>.Failure(
                DomainError.Unprocessable(
                    "loyalty.insufficient_balance",
                    "Not enough loyalty points to redeem."));
        }

        return Result<decimal>.Success(currentBalance - points);
    }
}
