using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class ReportsTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public ReportsTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Dashboard_kpis_for_active_branch_and_rollup()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var annexId = await CreateBranch(owner, "Annex", "ANX");
        await AssignOwnerBranches(owner, [mainId, annexId]);
        await SelectBranch(owner, mainId);

        var product = await CreateProduct(owner, "RPT-KPI", price: 50m);
        await AdjustStock(owner, product.Id, 3m); // below default threshold 5

        await SelectBranch(owner, annexId);
        await AdjustStock(owner, product.Id, 20m);
        await CompleteSale(owner, product.Id, 50m);

        await SelectBranch(owner, mainId);
        await CompleteSale(owner, product.Id, 50m);

        var customer = await CreateCustomer(owner, "KPI Customer");
        await owner.PostAsJsonAsync("/api/tasks", new
        {
            customerId = customer.Id,
            title = "Restock check",
            dueDate = "2026-12-25",
        });

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await SeedLot(orgId, mainId, product.Id, "NEAR", today.AddDays(5), 2m);
        await SeedLot(orgId, annexId, product.Id, "FAR", today.AddDays(90), 2m);
        await SetExpiryWarnDays(orgId, 30);

        var mainDash = await owner.GetFromJsonAsync<DashboardBody>($"/api/reports/dashboard?branchId={mainId}");
        Assert.NotNull(mainDash);
        Assert.Equal(mainId, mainDash.BranchId);
        Assert.Equal(50m, mainDash.SalesTotalToday);
        Assert.Equal(1, mainDash.TicketCountToday);
        Assert.Equal(1, mainDash.LowStockCount);
        Assert.Equal(1, mainDash.NearExpiryCount);
        Assert.Equal(1, mainDash.OpenTaskCount);

        var rollup = await owner.GetFromJsonAsync<DashboardBody>("/api/reports/dashboard");
        Assert.NotNull(rollup);
        Assert.Null(rollup.BranchId);
        Assert.Equal(100m, rollup.SalesTotalToday);
        Assert.Equal(2, rollup.TicketCountToday);
        Assert.Equal(1, rollup.LowStockCount); // annex has 19 after sale? wait: annex started 20, sold 1 → 19 > 5
        Assert.Equal(1, rollup.NearExpiryCount);
        Assert.Equal(1, rollup.OpenTaskCount);
    }

    [Fact]
    public async Task Sales_report_excludes_voided_and_filters_period_branch_cashier_product()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        await SelectBranch(owner, mainId);

        var productA = await CreateProduct(owner, "RPT-A", price: 40m, trackStock: false);
        var productB = await CreateProduct(owner, "RPT-B", price: 10m, trackStock: false);

        var saleKeep = await CompleteSale(owner, productA.Id, 40m);
        var saleVoid = await CompleteSale(owner, productB.Id, 10m);
        var voided = await owner.PostAsync($"/api/sales/{saleVoid.Id}/void", null);
        Assert.Equal(HttpStatusCode.OK, voided.StatusCode);

        var cashierEmail = await CreateUser(owner, "Cashier", [mainId]);
        var cashier = await Login(cashierEmail);
        await SelectBranch(cashier, mainId);
        await CompleteSale(cashier, productA.Id, 40m);
        var meCashier = await (await cashier.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(meCashier);

        var day = await owner.GetFromJsonAsync<SalesReportBody>("/api/reports/sales?period=day");
        Assert.NotNull(day);
        Assert.Equal(80m, day.SalesTotal);
        Assert.Equal(2, day.TicketCount);
        Assert.DoesNotContain(day.Sales, s => s.Id == saleVoid.Id);
        Assert.Contains(day.Sales, s => s.Id == saleKeep.Id);

        var byProduct = await owner.GetFromJsonAsync<SalesReportBody>(
            $"/api/reports/sales?period=day&productId={productA.Id}");
        Assert.NotNull(byProduct);
        Assert.Equal(80m, byProduct.SalesTotal);
        Assert.Equal(2, byProduct.TicketCount);

        var byCashier = await owner.GetFromJsonAsync<SalesReportBody>(
            $"/api/reports/sales?period=day&cashierUserId={meCashier.UserId}");
        Assert.NotNull(byCashier);
        Assert.Equal(40m, byCashier.SalesTotal);
        Assert.Equal(1, byCashier.TicketCount);

        var custom = await owner.GetFromJsonAsync<SalesReportBody>(
            "/api/reports/sales?period=custom&from=2099-01-01&to=2099-01-02");
        Assert.NotNull(custom);
        Assert.Equal(0m, custom.SalesTotal);
        Assert.Empty(custom.Sales);
    }

    [Fact]
    public async Task Inventory_report_lists_on_hand_low_stock_near_expiry_and_open_pos()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        await SelectBranch(owner, mainId);

        var product = await CreateProduct(owner, "RPT-INV", price: 10m, trackStock: true, trackExpiry: true);
        await AdjustStock(owner, product.Id, 2m);
        await SetLowStockThreshold(orgId, 5);
        await SetExpiryWarnDays(orgId, 30);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await SeedLot(orgId, mainId, product.Id, "EXP-NEAR", today.AddDays(3), 2m);

        var supplier = await CreateSupplier(owner, "Report Supplier");
        var draft = await owner.PostAsJsonAsync("/api/purchase-orders", new
        {
            supplierId = supplier.Id,
            branchId = mainId,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, orderedQty = 10m, unitCost = 4m },
            },
        });
        var po = await draft.Content.ReadFromJsonAsync<PoBody>();
        Assert.NotNull(po);
        var ordered = await owner.PostAsync($"/api/purchase-orders/{po.Id}/order", null);
        Assert.Equal(HttpStatusCode.OK, ordered.StatusCode);

        var report = await owner.GetFromJsonAsync<InventoryReportBody>(
            $"/api/reports/inventory?branchId={mainId}");
        Assert.NotNull(report);
        Assert.Equal(mainId, report.BranchId);
        Assert.Contains(report.OnHand, r => r.ProductId == product.Id && r.QuantityOnHand == 2m);
        Assert.Contains(report.LowStock, r => r.ProductId == product.Id && r.Threshold == 5);
        Assert.Contains(report.NearExpiry, r => r.LotCode == "EXP-NEAR");
        Assert.Contains(report.OpenPurchaseOrders, r => r.Id == po.Id && r.Status == PurchaseOrderStatuses.Ordered);
        Assert.Equal("Report Supplier", Assert.Single(report.OpenPurchaseOrders).SupplierName);
    }

    [Fact]
    public async Task Reports_require_owner_or_manager()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);

        var cashierEmail = await CreateUser(owner, "Cashier", [mainId]);
        var inventoryEmail = await CreateUser(owner, "Inventory", [mainId]);
        var managerEmail = await CreateUser(owner, "Manager", [mainId]);

        var cashier = await Login(cashierEmail);
        var inventory = await Login(inventoryEmail);
        var manager = await Login(managerEmail);

        Assert.Equal(HttpStatusCode.Forbidden, (await cashier.GetAsync("/api/reports/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await inventory.GetAsync("/api/reports/sales?period=day")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await inventory.GetAsync("/api/reports/inventory")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync("/api/reports/dashboard")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/reports/sales?period=week")).StatusCode);
    }

    [Fact]
    public async Task Sales_rejects_invalid_custom_query()
    {
        var (owner, _) = await RegisterOwner();
        var response = await owner.GetAsync("/api/reports/sales?period=custom");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

    private async Task SelectBranch(HttpClient client, Guid branchId)
    {
        var response = await client.PostAsJsonAsync("/api/auth/select-branch", new { branchId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private async Task<Guid> GetMainBranchId(Guid orgId)
    {
        factory.TenantContext.OrganizationId = orgId;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id = await db.Branches.Where(b => b.Code == "MAIN").Select(b => b.Id).SingleAsync();
        factory.TenantContext.OrganizationId = null;
        return id;
    }

    private async Task<Guid> CreateBranch(HttpClient owner, string name, string code)
    {
        var response = await owner.PostAsJsonAsync("/api/org/branches", new { name, code });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<BranchBody>();
        return body!.Id;
    }

    private async Task AssignOwnerBranches(HttpClient owner, Guid[] branchIds)
    {
        var me = await (await owner.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);
        var patch = await owner.PatchAsJsonAsync($"/api/org/users/{me.UserId}", new { branchIds });
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
    }

    private static async Task<ProductBody> CreateProduct(
        HttpClient client,
        string sku,
        decimal price = 50m,
        bool trackStock = true,
        bool trackExpiry = false)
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
            isTaxable = false,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        return product;
    }

    private static async Task AdjustStock(HttpClient client, Guid productId, decimal quantity)
    {
        var response = await client.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId,
            productVariantId = (Guid?)null,
            quantityDelta = quantity,
            reason = "Test seed",
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<SaleBody> CompleteSale(HttpClient client, Guid productId, decimal payAmount)
    {
        var response = await client.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[] { new { method = PaymentMethods.Cash, amount = payAmount } },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = await response.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);
        return sale;
    }

    private static async Task<CustomerBody> CreateCustomer(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/customers", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var customer = await response.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);
        return customer;
    }

    private static async Task<SupplierBody> CreateSupplier(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/suppliers", new
        {
            name,
            phone = (string?)null,
            email = (string?)null,
            notes = (string?)null,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var supplier = await response.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(supplier);
        return supplier;
    }

    private async Task SeedLot(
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
        db.Lots.Add(new Lot
        {
            OrganizationId = orgId,
            BranchId = branchId,
            ProductId = productId,
            LotCode = lotCode,
            ExpiryDate = expiryDate,
            Quantity = quantity,
        });
        await db.SaveChangesAsync();
        factory.TenantContext.OrganizationId = null;
    }

    private async Task SetExpiryWarnDays(Guid orgId, int days)
    {
        factory.TenantContext.OrganizationId = orgId;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var org = await db.Organizations.SingleAsync(o => o.Id == orgId);
        org.ExpiryWarnWithinDays = days;
        await db.SaveChangesAsync();
        factory.TenantContext.OrganizationId = null;
    }

    private async Task SetLowStockThreshold(Guid orgId, int threshold)
    {
        factory.TenantContext.OrganizationId = orgId;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var org = await db.Organizations.SingleAsync(o => o.Id == orgId);
        org.LowStockDefaultThreshold = threshold;
        await db.SaveChangesAsync();
        factory.TenantContext.OrganizationId = null;
    }

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);
    private sealed record BranchBody(Guid Id, string Name, string Code, bool IsActive);
    private sealed record ProductBody(Guid Id, string Name, string Sku);
    private sealed record CustomerBody(Guid Id, string Name);
    private sealed record SupplierBody(Guid Id, string Name);
    private sealed record SaleBody(Guid Id, decimal GrandTotal, string Status);
    private sealed record PoBody(Guid Id, string Number, string Status);

    private sealed record DashboardBody(
        Guid? BranchId,
        decimal SalesTotalToday,
        int TicketCountToday,
        int LowStockCount,
        int NearExpiryCount,
        int OpenTaskCount);

    private sealed record SalesReportSaleBody(
        Guid Id,
        DateTimeOffset CompletedAt,
        Guid BranchId,
        Guid CashierUserId,
        decimal GrandTotal,
        string Status);

    private sealed record SalesReportBody(
        Guid? BranchId,
        string Period,
        DateTimeOffset FromUtc,
        DateTimeOffset ToUtcExclusive,
        decimal SalesTotal,
        int TicketCount,
        List<SalesReportSaleBody> Sales);

    private sealed record InventoryOnHandBody(
        Guid StockItemId,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        string ProductName,
        string Sku,
        decimal QuantityOnHand);

    private sealed record InventoryLowStockBody(
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        string ProductName,
        string Sku,
        decimal QuantityOnHand,
        int Threshold);

    private sealed record InventoryNearExpiryBody(
        Guid LotId,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        string ProductName,
        string Sku,
        string LotCode,
        DateOnly ExpiryDate,
        decimal Quantity);

    private sealed record InventoryOpenPoBody(
        Guid Id,
        Guid BranchId,
        Guid SupplierId,
        string SupplierName,
        string Number,
        string Status,
        DateOnly? ExpectedDate,
        DateTimeOffset? OrderedAt);

    private sealed record InventoryReportBody(
        Guid? BranchId,
        List<InventoryOnHandBody> OnHand,
        List<InventoryLowStockBody> LowStock,
        List<InventoryNearExpiryBody> NearExpiry,
        List<InventoryOpenPoBody> OpenPurchaseOrders);
}
