namespace Tindafy.Api.Domain.Pos;

public sealed record SaleLineInput(decimal Quantity, decimal UnitPrice, bool IsTaxable);

public sealed record SaleLineTotals(
    decimal Quantity,
    decimal UnitPrice,
    decimal LineSubtotal,
    decimal TaxAmount,
    decimal LineTotal);

public sealed record SaleTotals(
    IReadOnlyList<SaleLineTotals> Lines,
    decimal Subtotal,
    decimal TaxTotal,
    decimal GrandTotal);
