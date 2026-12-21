using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class SalesTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public SalesTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Complete_sale_snapshots_line_fields_and_decrements_stock_atomically()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        await SetTaxPercent(owner, 12m);

        var product = await CreateProduct(owner, "SALE-1", trackStock: true, trackExpiry: false, price: 50m, isTaxable: true);
        await AdjustStock(owner, product.Id, 10m);

        var me = await (await owner.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);

        var response = await owner.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 2m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 112m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = await response.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);
        Assert.Equal(SaleStatuses.Completed, sale.Status);
        Assert.Equal(branchId, sale.BranchId);
        Assert.Equal(me.UserId, sale.CashierUserId);
        Assert.Equal(100m, sale.Subtotal);
        Assert.Equal(12m, sale.TaxTotal);
        Assert.Equal(112m, sale.GrandTotal);
        Assert.Equal(12m, sale.TaxPercent);

        var line = Assert.Single(sale.Lines);
        Assert.Equal(product.Id, line.ProductId);
        Assert.Equal(product.Name, line.ProductName);
        Assert.Equal(product.Sku, line.Sku);
        Assert.Equal(2m, line.Quantity);
        Assert.Equal(50m, line.UnitPrice);
        Assert.True(line.IsTaxable);
        Assert.Equal(100m, line.LineSubtotal);
        Assert.Equal(12m, line.TaxAmount);
        Assert.Equal(112m, line.LineTotal);

        var payment = Assert.Single(sale.Payments);
        Assert.Equal(PaymentMethods.Cash, payment.Method);
        Assert.Equal(112m, payment.Amount);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stock);
        Assert.Equal(8m, Assert.Single(stock).QuantityOnHand);

        var movements = await owner.GetFromJsonAsync<List<StockMovementBody>>(
            $"/api/inventory/stock/{stock[0].Id}/movements");
        Assert.NotNull(movements);
        Assert.Contains(movements, m => m.Type == "Sale" && m.QuantityDelta == -2m);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var linked = await db.StockMovements
                .Where(m => m.Type == StockMovementType.Sale && m.SaleId == sale.Id)
                .ToListAsync();
            Assert.Single(linked);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Track_expiry_sale_uses_fefo_and_decrements_lots()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "SALE-LOT", trackStock: true, trackExpiry: true, price: 10m, isTaxable: false);
        await AdjustStock(owner, product.Id, 10m);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var earlyLotId = await SeedLot(orgId, branchId, product.Id, "EARLY", today.AddDays(10), 3m);
        await SeedLot(orgId, branchId, product.Id, "LATE", today.AddDays(40), 7m);

        var response = await owner.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 5m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.GCash, amount = 50m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = await response.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);
        Assert.Equal(50m, sale.GrandTotal);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.Equal(5m, Assert.Single(stock!).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var lots = await db.Lots.Where(l => l.ProductId == product.Id).OrderBy(l => l.ExpiryDate).ToListAsync();
            Assert.Equal(2, lots.Count);
            Assert.Equal(0m, lots[0].Quantity);
            Assert.Equal(earlyLotId, lots[0].Id);
            Assert.Equal(5m, lots[1].Quantity);

            var saleMoves = await db.StockMovements
                .Where(m => m.SaleId == sale.Id && m.Type == StockMovementType.Sale)
                .OrderBy(m => m.CreatedAt)
                .ToListAsync();
            Assert.Equal(2, saleMoves.Count);
            Assert.Equal(-3m, saleMoves[0].QuantityDelta);
            Assert.Equal(earlyLotId, saleMoves[0].LotId);
            Assert.Equal(-2m, saleMoves[1].QuantityDelta);
            Assert.Equal(lots[1].Id, saleMoves[1].LotId);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Insufficient_stock_returns_422_and_does_not_persist_sale()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "SALE-LOW", trackStock: true, trackExpiry: false, price: 10m, isTaxable: false);
        await AdjustStock(owner, product.Id, 1m);

        var response = await owner.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 2m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 20m },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.Equal(1m, Assert.Single(stock!).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(0, await db.Sales.CountAsync());
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Complete_sale_requires_active_branch_and_pos_access()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var product = await CreateProduct(owner, "SALE-AUTH", trackStock: true, trackExpiry: false, price: 10m, isTaxable: false);
        await SelectBranch(owner, branchId);
        await AdjustStock(owner, product.Id, 5m);

        var inventoryEmail = await CreateUser(owner, "Inventory", [branchId]);
        var inventory = await Login(inventoryEmail);
        await SelectBranch(inventory, branchId);

        var denied = await inventory.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 10m },
            },
        });
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        var cashierEmail = await CreateUser(owner, "Cashier", [branchId]);
        var cashierNoBranch = await Login(cashierEmail);
        var withoutBranch = await cashierNoBranch.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 10m },
            },
        });
        Assert.Equal(HttpStatusCode.BadRequest, withoutBranch.StatusCode);

        await SelectBranch(cashierNoBranch, branchId);
        var ok = await cashierNoBranch.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 10m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);
    }

    [Fact]
    public async Task Payment_sum_mismatch_returns_422()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var product = await CreateProduct(owner, "SALE-PAY", trackStock: false, trackExpiry: false, price: 10m, isTaxable: false);

        var response = await owner.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 9m },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(0, await db.Sales.CountAsync());
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Split_manual_payments_are_recorded_on_completed_sale()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var product = await CreateProduct(owner, "SALE-SPLIT", trackStock: false, trackExpiry: false, price: 100m, isTaxable: false);

        var response = await owner.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 40m },
                new { method = PaymentMethods.GCash, amount = 30m },
                new { method = PaymentMethods.Card, amount = 20m },
                new { method = PaymentMethods.BankTransfer, amount = 5m },
                new { method = PaymentMethods.Other, amount = 5m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = await response.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);
        Assert.Equal(100m, sale.GrandTotal);
        Assert.Equal(5, sale.Payments.Count);
        Assert.Contains(sale.Payments, p => p.Method == PaymentMethods.Cash && p.Amount == 40m);
        Assert.Contains(sale.Payments, p => p.Method == PaymentMethods.GCash && p.Amount == 30m);
        Assert.Contains(sale.Payments, p => p.Method == PaymentMethods.Card && p.Amount == 20m);
        Assert.Contains(sale.Payments, p => p.Method == PaymentMethods.BankTransfer && p.Amount == 5m);
        Assert.Contains(sale.Payments, p => p.Method == PaymentMethods.Other && p.Amount == 5m);
    }

    [Fact]
    public async Task Get_operational_receipt_includes_branding_lines_payments_and_disclaimer()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        await SetTaxPercent(owner, 12m);

        var settingsPut = await owner.PutAsJsonAsync("/api/org/settings", new
        {
            name = "Botica Demo",
            address = "123 Mabini St",
            receiptHeader = "Thank you for shopping",
            receiptFooter = "No returns after 7 days",
            taxPercent = 12m,
        });
        Assert.Equal(HttpStatusCode.OK, settingsPut.StatusCode);

        var product = await CreateProduct(owner, "SALE-RCPT", trackStock: false, trackExpiry: false, price: 50m, isTaxable: true);
        var me = await (await owner.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);

        var create = await owner.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 2m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 50m },
                new { method = PaymentMethods.GCash, amount = 62m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var sale = await create.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);

        var response = await owner.GetAsync($"/api/sales/{sale.Id}/receipt");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var receipt = await response.Content.ReadFromJsonAsync<OperationalReceiptBody>();
        Assert.NotNull(receipt);
        Assert.Equal(sale.Id, receipt.SaleId);
        Assert.Equal("OperationalReceipt", receipt.DocumentKind);
        Assert.Contains("BIR", receipt.Disclaimer, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Botica Demo", receipt.OrganizationName);
        Assert.Equal("123 Mabini St", receipt.OrganizationAddress);
        Assert.Equal("PHP", receipt.CurrencyCode);
        Assert.Equal("Thank you for shopping", receipt.ReceiptHeader);
        Assert.Equal("No returns after 7 days", receipt.ReceiptFooter);
        Assert.Equal(branchId, receipt.BranchId);
        Assert.Equal("MAIN", receipt.BranchCode);
        Assert.False(string.IsNullOrWhiteSpace(receipt.BranchName));
        Assert.Equal(me.Email, receipt.CashierEmail);
        Assert.Equal(SaleStatuses.Completed, receipt.Status);
        Assert.Equal(100m, receipt.Subtotal);
        Assert.Equal(12m, receipt.TaxTotal);
        Assert.Equal(112m, receipt.GrandTotal);
        Assert.Equal(12m, receipt.TaxPercent);

        var line = Assert.Single(receipt.Lines);
        Assert.Equal(product.Name, line.ProductName);
        Assert.Equal(product.Sku, line.Sku);
        Assert.Equal(2m, line.Quantity);
        Assert.Equal(50m, line.UnitPrice);
        Assert.Equal(112m, line.LineTotal);

        Assert.Equal(2, receipt.Payments.Count);
        Assert.Contains(receipt.Payments, p => p.Method == PaymentMethods.Cash && p.Amount == 50m);
        Assert.Contains(receipt.Payments, p => p.Method == PaymentMethods.GCash && p.Amount == 62m);
    }

    [Fact]
    public async Task Get_operational_receipt_unknown_or_cross_tenant_returns_404()
    {
        var (ownerA, orgIdA) = await RegisterOwner();
        var branchA = await GetMainBranchId(orgIdA);
        await SelectBranch(ownerA, branchA);
        var product = await CreateProduct(ownerA, "SALE-RCPT-X", trackStock: false, trackExpiry: false, price: 10m, isTaxable: false);
        var create = await ownerA.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Cash, amount = 10m },
            },
        });
        var sale = await create.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);

        var (ownerB, _) = await RegisterOwner();
        Assert.Equal(HttpStatusCode.NotFound, (await ownerB.GetAsync($"/api/sales/{sale.Id}/receipt")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await ownerA.GetAsync($"/api/sales/{Guid.NewGuid()}/receipt")).StatusCode);
    }

    private HttpClient CreateClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", Origin);
        return client;
    }

    private async Task<(HttpClient Client, Guid OrgId)> RegisterOwner()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Org " + Guid.NewGuid().ToString("N")[..6],
            email = $"owner-{Guid.NewGuid():N}@example.com",
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var me = await response.Content.ReadFromJsonAsync<MeBody>();
        return (client, me!.OrganizationId);
    }

    private async Task<string> CreateUser(HttpClient owner, string role, Guid[]? branchIds = null)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com";
        var response = await owner.PostAsJsonAsync("/api/org/users", new { email, password = Password, role, branchIds });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return email;
    }

    private async Task<HttpClient> Login(string email)
    {
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return client;
    }

    private static async Task SelectBranch(HttpClient client, Guid branchId)
    {
        var response = await client.PostAsJsonAsync("/api/auth/select-branch", new { branchId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task<Guid> GetMainBranchId(Guid orgId)
    {
        factory.TenantContext.OrganizationId = orgId;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var branchId = db.Branches.Single(b => b.Code == "MAIN").Id;
        factory.TenantContext.OrganizationId = null;
        return Task.FromResult(branchId);
    }

    private static async Task SetTaxPercent(HttpClient client, decimal taxPercent)
    {
        var response = await client.PutAsJsonAsync("/api/org/settings", new { taxPercent });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task AdjustStock(HttpClient client, Guid productId, decimal quantityDelta)
    {
        var response = await client.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId,
            productVariantId = (Guid?)null,
            quantityDelta,
            reason = "Test seed",
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Guid> SeedLot(
        Guid orgId,
        Guid branchId,
        Guid productId,
        string lotCode,
        DateOnly expiryDate,
        decimal quantity)
    {
        factory.TenantContext.OrganizationId = orgId;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var lot = new Lot
        {
            OrganizationId = orgId,
            BranchId = branchId,
            ProductId = productId,
            LotCode = lotCode,
            ExpiryDate = expiryDate,
            Quantity = quantity,
        };
        db.Lots.Add(lot);
        await db.SaveChangesAsync();
        factory.TenantContext.OrganizationId = null;
        return lot.Id;
    }

    private static async Task<ProductBody> CreateProduct(
        HttpClient client,
        string sku,
        bool trackStock,
        bool trackExpiry,
        decimal price,
        bool isTaxable)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Product " + sku,
            sku,
            barcode = (string?)null,
            price,
            cost = 5m,
            trackStock,
            trackExpiry,
            isTaxable,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        return product;
    }

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record ProductBody(Guid Id, string Name, string Sku);

    private sealed record StockItemBody(
        Guid Id,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        decimal QuantityOnHand);

    private sealed record StockMovementBody(
        string Type,
        decimal QuantityDelta,
        decimal QuantityAfter,
        string? Reason,
        DateTimeOffset CreatedAt);

    private sealed record SaleLineBody(
        Guid Id,
        int LineNumber,
        Guid ProductId,
        Guid? ProductVariantId,
        string ProductName,
        string Sku,
        decimal Quantity,
        decimal UnitPrice,
        bool IsTaxable,
        decimal LineSubtotal,
        decimal TaxAmount,
        decimal LineTotal);

    private sealed record SalePaymentBody(Guid Id, string Method, decimal Amount);

    private sealed record SaleBody(
        Guid Id,
        Guid BranchId,
        Guid CashierUserId,
        string Status,
        decimal Subtotal,
        decimal TaxTotal,
        decimal GrandTotal,
        string TaxLabel,
        decimal TaxPercent,
        DateTimeOffset CompletedAt,
        List<SaleLineBody> Lines,
        List<SalePaymentBody> Payments);

    private sealed record OperationalReceiptLineBody(
        int LineNumber,
        string ProductName,
        string Sku,
        decimal Quantity,
        decimal UnitPrice,
        bool IsTaxable,
        decimal LineSubtotal,
        decimal TaxAmount,
        decimal LineTotal);

    private sealed record OperationalReceiptPaymentBody(string Method, decimal Amount);

    private sealed record OperationalReceiptBody(
        Guid SaleId,
        string DocumentKind,
        string Disclaimer,
        string OrganizationName,
        string? OrganizationAddress,
        string CurrencyCode,
        string? ReceiptHeader,
        string? ReceiptFooter,
        Guid BranchId,
        string BranchName,
        string BranchCode,
        string CashierEmail,
        string Status,
        DateTimeOffset CompletedAt,
        string TaxLabel,
        decimal TaxPercent,
        decimal Subtotal,
        decimal TaxTotal,
        decimal GrandTotal,
        List<OperationalReceiptLineBody> Lines,
        List<OperationalReceiptPaymentBody> Payments);

}
