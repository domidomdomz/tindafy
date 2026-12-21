using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Sales;

public static class OperationalReceiptMapper
{
    public const string DocumentKind = "OperationalReceipt";

    public const string Disclaimer =
        "This is an operational receipt for store records only. It is not a BIR Official Receipt or Sales Invoice.";

    public static OperationalReceiptResponse FromSale(
        Sale sale,
        Organization organization,
        Branch branch,
        string cashierEmail) =>
        new(
            sale.Id,
            DocumentKind,
            Disclaimer,
            organization.Name,
            organization.Address,
            organization.CurrencyCode,
            organization.ReceiptHeader,
            organization.ReceiptFooter,
            branch.Id,
            branch.Name,
            branch.Code,
            cashierEmail,
            sale.Status,
            sale.CompletedAt,
            sale.TaxLabel,
            sale.TaxPercent,
            sale.Subtotal,
            sale.TaxTotal,
            sale.GrandTotal,
            sale.Lines
                .OrderBy(l => l.LineNumber)
                .Select(l => new OperationalReceiptLineResponse(
                    l.LineNumber,
                    l.ProductName,
                    l.Sku,
                    l.Quantity,
                    l.UnitPrice,
                    l.IsTaxable,
                    l.LineSubtotal,
                    l.TaxAmount,
                    l.LineTotal))
                .ToList(),
            sale.Payments
                .Select(p => new OperationalReceiptPaymentResponse(p.Method, p.Amount))
                .ToList());
}
