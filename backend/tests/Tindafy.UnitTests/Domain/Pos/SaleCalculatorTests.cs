using Tindafy.Api.Domain.Pos;

namespace Tindafy.UnitTests.Domain.Pos;

public class SaleCalculatorTests
{
    [Fact]
    public void CalculateLine_multiplies_qty_by_unit_price_and_rounds_away_from_zero()
    {
        var result = SaleCalculator.CalculateLine(
            new SaleLineInput(Quantity: 3m, UnitPrice: 10.005m, IsTaxable: false),
            taxPercent: 12m);

        Assert.True(result.IsSuccess);
        Assert.Equal(30.02m, result.Value!.LineSubtotal);
        Assert.Equal(0m, result.Value.TaxAmount);
        Assert.Equal(30.02m, result.Value.LineTotal);
    }

    [Fact]
    public void CalculateLine_applies_tax_on_taxable_line_with_away_from_zero_rounding()
    {
        // 2 * 33.33 = 66.66; tax 12% of 66.66 = 7.9992 → 8.00
        var result = SaleCalculator.CalculateLine(
            new SaleLineInput(Quantity: 2m, UnitPrice: 33.33m, IsTaxable: true),
            taxPercent: 12m);

        Assert.True(result.IsSuccess);
        Assert.Equal(66.66m, result.Value!.LineSubtotal);
        Assert.Equal(8.00m, result.Value.TaxAmount);
        Assert.Equal(74.66m, result.Value.LineTotal);
    }

    [Fact]
    public void CalculateLine_skips_tax_when_line_is_not_taxable()
    {
        var result = SaleCalculator.CalculateLine(
            new SaleLineInput(Quantity: 1m, UnitPrice: 100m, IsTaxable: false),
            taxPercent: 12m);

        Assert.True(result.IsSuccess);
        Assert.Equal(100m, result.Value!.LineSubtotal);
        Assert.Equal(0m, result.Value.TaxAmount);
        Assert.Equal(100m, result.Value.LineTotal);
    }

    [Fact]
    public void CalculateLine_rejects_non_positive_quantity()
    {
        var zero = SaleCalculator.CalculateLine(
            new SaleLineInput(0m, 10m, true), taxPercent: 12m);
        Assert.False(zero.IsSuccess);
        Assert.Equal(400, zero.Error!.StatusCode);

        var negative = SaleCalculator.CalculateLine(
            new SaleLineInput(-1m, 10m, true), taxPercent: 12m);
        Assert.False(negative.IsSuccess);
        Assert.Equal(400, negative.Error!.StatusCode);
    }

    [Fact]
    public void CalculateLine_rejects_negative_unit_price()
    {
        var result = SaleCalculator.CalculateLine(
            new SaleLineInput(1m, -0.01m, true), taxPercent: 12m);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.Error!.StatusCode);
    }

    [Fact]
    public void CalculateLine_rejects_negative_tax_percent()
    {
        var result = SaleCalculator.CalculateLine(
            new SaleLineInput(1m, 10m, true), taxPercent: -1m);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.Error!.StatusCode);
    }

    [Fact]
    public void CalculateSale_sums_line_subtotals_tax_and_grand_total()
    {
        var lines = new[]
        {
            new SaleLineInput(2m, 50m, IsTaxable: true),
            new SaleLineInput(1m, 20m, IsTaxable: false),
        };

        var result = SaleCalculator.CalculateSale(lines, taxPercent: 12m);

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Value!.Lines.Count);
        Assert.Equal(120m, result.Value.Subtotal);
        Assert.Equal(12m, result.Value.TaxTotal);
        Assert.Equal(132m, result.Value.GrandTotal);
    }

    [Fact]
    public void CalculateSale_rejects_empty_lines()
    {
        var result = SaleCalculator.CalculateSale([], taxPercent: 12m);

        Assert.False(result.IsSuccess);
        Assert.Equal(400, result.Error!.StatusCode);
    }
}
