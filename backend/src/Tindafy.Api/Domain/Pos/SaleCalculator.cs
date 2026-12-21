using Tindafy.Api.Common.Errors;

namespace Tindafy.Api.Domain.Pos;

/// <summary>
/// Pure sale line/tax totals. Prices are tax-exclusive; tax applies per taxable line.
/// </summary>
public static class SaleCalculator
{
    public static Result<SaleLineTotals> CalculateLine(SaleLineInput input, decimal taxPercent)
    {
        if (input.Quantity <= 0m)
        {
            return Result<SaleLineTotals>.Failure(
                DomainError.Validation("Quantity must be greater than zero."));
        }

        if (input.UnitPrice < 0m)
        {
            return Result<SaleLineTotals>.Failure(
                DomainError.Validation("Unit price cannot be negative."));
        }

        if (taxPercent < 0m)
        {
            return Result<SaleLineTotals>.Failure(
                DomainError.Validation("Tax percent cannot be negative."));
        }

        var lineSubtotal = MoneyRounding.ToDisplay(input.Quantity * input.UnitPrice);
        var taxAmount = input.IsTaxable
            ? MoneyRounding.ToDisplay(lineSubtotal * taxPercent / 100m)
            : 0m;
        var lineTotal = MoneyRounding.ToDisplay(lineSubtotal + taxAmount);

        return Result<SaleLineTotals>.Success(
            new SaleLineTotals(
                input.Quantity,
                input.UnitPrice,
                lineSubtotal,
                taxAmount,
                lineTotal));
    }

    public static Result<SaleTotals> CalculateSale(
        IReadOnlyList<SaleLineInput> lines,
        decimal taxPercent)
    {
        if (lines.Count == 0)
        {
            return Result<SaleTotals>.Failure(
                DomainError.Validation("Sale must include at least one line."));
        }

        var computed = new List<SaleLineTotals>(lines.Count);
        foreach (var line in lines)
        {
            var lineResult = CalculateLine(line, taxPercent);
            if (!lineResult.IsSuccess)
                return Result<SaleTotals>.Failure(lineResult.Error!);

            computed.Add(lineResult.Value!);
        }

        var subtotal = MoneyRounding.ToDisplay(computed.Sum(l => l.LineSubtotal));
        var taxTotal = MoneyRounding.ToDisplay(computed.Sum(l => l.TaxAmount));
        var grandTotal = MoneyRounding.ToDisplay(computed.Sum(l => l.LineTotal));

        return Result<SaleTotals>.Success(
            new SaleTotals(computed, subtotal, taxTotal, grandTotal));
    }
}
