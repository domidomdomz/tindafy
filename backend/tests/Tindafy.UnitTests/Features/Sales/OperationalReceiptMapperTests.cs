using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Features.Sales;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.UnitTests.Features.Sales;

public class OperationalReceiptMapperTests
{
    [Fact]
    public void FromSale_maps_operational_receipt_fields_and_disclaimer()
    {
        var orgId = Guid.NewGuid();
        var branchId = Guid.NewGuid();
        var saleId = Guid.NewGuid();
        var completedAt = DateTimeOffset.Parse("2026-12-22T03:00:00Z");

        var sale = new Sale
        {
            Id = saleId,
            OrganizationId = orgId,
            BranchId = branchId,
            CashierUserId = Guid.NewGuid(),
            Status = SaleStatuses.Completed,
            Subtotal = 100m,
            TaxTotal = 12m,
            GrandTotal = 112m,
            TaxLabel = "VAT",
            TaxPercent = 12m,
            CompletedAt = completedAt,
            Lines =
            [
                new SaleLine
                {
                    LineNumber = 1,
                    ProductName = "Biogesic 500mg",
                    Sku = "BIO-500",
                    Quantity = 2m,
                    UnitPrice = 50m,
                    IsTaxable = true,
                    LineSubtotal = 100m,
                    TaxAmount = 12m,
                    LineTotal = 112m,
                },
            ],
            Payments =
            [
                new SalePayment { Method = PaymentMethods.Cash, Amount = 50m },
                new SalePayment { Method = PaymentMethods.GCash, Amount = 62m },
            ],
        };

        var organization = new Organization
        {
            Id = orgId,
            Name = "Botica Demo",
            Address = "123 Mabini St",
            CurrencyCode = "PHP",
            ReceiptHeader = "Header",
            ReceiptFooter = "Footer",
        };

        var branch = new Branch
        {
            Id = branchId,
            OrganizationId = orgId,
            Name = "Main Branch",
            Code = "MAIN",
        };

        var receipt = OperationalReceiptMapper.FromSale(sale, organization, branch, "cashier@example.com");

        Assert.Equal(saleId, receipt.SaleId);
        Assert.Equal(OperationalReceiptMapper.DocumentKind, receipt.DocumentKind);
        Assert.Equal(OperationalReceiptMapper.Disclaimer, receipt.Disclaimer);
        Assert.Contains("BIR", receipt.Disclaimer, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Botica Demo", receipt.OrganizationName);
        Assert.Equal("123 Mabini St", receipt.OrganizationAddress);
        Assert.Equal("PHP", receipt.CurrencyCode);
        Assert.Equal("Header", receipt.ReceiptHeader);
        Assert.Equal("Footer", receipt.ReceiptFooter);
        Assert.Equal(branchId, receipt.BranchId);
        Assert.Equal("Main Branch", receipt.BranchName);
        Assert.Equal("MAIN", receipt.BranchCode);
        Assert.Equal("cashier@example.com", receipt.CashierEmail);
        Assert.Equal(SaleStatuses.Completed, receipt.Status);
        Assert.Equal(completedAt, receipt.CompletedAt);
        Assert.Equal(112m, receipt.GrandTotal);

        var line = Assert.Single(receipt.Lines);
        Assert.Equal("Biogesic 500mg", line.ProductName);
        Assert.Equal("BIO-500", line.Sku);

        Assert.Equal(2, receipt.Payments.Count);
        Assert.Contains(receipt.Payments, p => p.Method == PaymentMethods.Cash && p.Amount == 50m);
        Assert.Contains(receipt.Payments, p => p.Method == PaymentMethods.GCash && p.Amount == 62m);
    }
}
