using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class GoodsReceiptTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public GoodsReceiptTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Partial_then_full_receive_updates_stock_status_and_po_receive_movements()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var supplier = await CreateSupplier(owner, "Receive Supplier");
        var product = await CreateProduct(owner, "RECV-FULL", trackStock: true, trackExpiry: false, cost: 5m);
        var po = await CreateOrderedPo(owner, supplier.Id, branchId, product.Id, orderedQty: 10m, unitCost: 4.25m);
        var lineId = po.Lines[0].Id;

        var partial = await owner.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            supplierInvoiceRef = "DR-100",
            lines = new[]
            {
                new { purchaseOrderLineId = lineId, quantity = 4m, lotCode = (string?)null, expiryDate = (DateOnly?)null },
            },
        });
        Assert.Equal(HttpStatusCode.Created, partial.StatusCode);
        var receipt1 = await partial.Content.ReadFromJsonAsync<GoodsReceiptBody>();
        Assert.NotNull(receipt1);
        Assert.Equal(po.Id, receipt1.PurchaseOrderId);
        Assert.Equal("DR-100", receipt1.SupplierInvoiceRef);
        Assert.Equal(4m, Assert.Single(receipt1.Lines).Quantity);
        Assert.Equal(4.25m, receipt1.Lines[0].UnitCost);

        var afterPartial = await owner.GetFromJsonAsync<PurchaseOrderBody>($"/api/purchase-orders/{po.Id}");
        Assert.NotNull(afterPartial);
        Assert.Equal(PurchaseOrderStatuses.PartiallyReceived, afterPartial.Status);
        Assert.Equal(4m, afterPartial.Lines[0].ReceivedQty);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stock);
        var stockItem = Assert.Single(stock);
        Assert.Equal(4m, stockItem.QuantityOnHand);

        var movements = await owner.GetFromJsonAsync<List<StockMovementBody>>(
            $"/api/inventory/stock/{stockItem.Id}/movements");
        Assert.NotNull(movements);
        Assert.Contains(movements, m => m.Type == "PoReceive" && m.QuantityDelta == 4m);

        var full = await owner.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new { purchaseOrderLineId = lineId, quantity = 6m, lotCode = (string?)null, expiryDate = (DateOnly?)null },
            },
        });
        Assert.Equal(HttpStatusCode.Created, full.StatusCode);

        var afterFull = await owner.GetFromJsonAsync<PurchaseOrderBody>($"/api/purchase-orders/{po.Id}");
        Assert.NotNull(afterFull);
        Assert.Equal(PurchaseOrderStatuses.Received, afterFull.Status);
        Assert.Equal(10m, afterFull.Lines[0].ReceivedQty);

        stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.Equal(10m, Assert.Single(stock!).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var productRow = await db.Products.SingleAsync(p => p.Id == product.Id);
            Assert.Equal(4.25m, productRow.Cost);
            var linked = await db.StockMovements
                .Where(m => m.Type == StockMovementType.PoReceive)
                .ToListAsync();
            Assert.Equal(2, linked.Count);
            Assert.All(linked, m => Assert.NotNull(m.GoodsReceiptId));
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Over_receive_returns_422_and_does_not_mutate_stock()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var supplier = await CreateSupplier(owner, "Over Supplier");
        var product = await CreateProduct(owner, "OVER-SKU", trackStock: true, trackExpiry: false);
        var po = await CreateOrderedPo(owner, supplier.Id, branchId, product.Id, orderedQty: 5m, unitCost: 2m);

        var response = await owner.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 6m,
                    lotCode = (string?)null,
                    expiryDate = (DateOnly?)null,
                },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stock);
        Assert.Empty(stock);

        var after = await owner.GetFromJsonAsync<PurchaseOrderBody>($"/api/purchase-orders/{po.Id}");
        Assert.Equal(PurchaseOrderStatuses.Ordered, after!.Status);
        Assert.Equal(0m, after.Lines[0].ReceivedQty);
    }

    [Fact]
    public async Task Track_expiry_receive_requires_lot_and_creates_lot_row()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var supplier = await CreateSupplier(owner, "Lot Supplier");
        var product = await CreateProduct(owner, "LOT-RECV", trackStock: true, trackExpiry: true);
        var po = await CreateOrderedPo(owner, supplier.Id, branchId, product.Id, orderedQty: 8m, unitCost: 3m);
        var expiry = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(60);

        var missingLot = await owner.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 3m,
                    lotCode = (string?)null,
                    expiryDate = (DateOnly?)null,
                },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingLot.StatusCode);

        var ok = await owner.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 3m,
                    lotCode = "LOT-A1",
                    expiryDate = expiry,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, ok.StatusCode);

        var lots = await owner.GetFromJsonAsync<List<LotBody>>($"/api/inventory/lots?productId={product.Id}");
        Assert.NotNull(lots);
        var lot = Assert.Single(lots);
        Assert.Equal("LOT-A1", lot.LotCode);
        Assert.Equal(expiry, lot.ExpiryDate);
        Assert.Equal(3m, lot.Quantity);
    }

    [Fact]
    public async Task Close_short_marks_received_without_inventing_stock()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var supplier = await CreateSupplier(owner, "Short Supplier");
        var product = await CreateProduct(owner, "SHORT-SKU", trackStock: true, trackExpiry: false);
        var po = await CreateOrderedPo(owner, supplier.Id, branchId, product.Id, orderedQty: 10m, unitCost: 2m);

        var receive = await owner.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 7m,
                    lotCode = (string?)null,
                    expiryDate = (DateOnly?)null,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, receive.StatusCode);

        var close = await owner.PostAsync($"/api/purchase-orders/{po.Id}/close-short", null);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);
        var closed = await close.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(closed);
        Assert.Equal(PurchaseOrderStatuses.Received, closed.Status);
        Assert.NotNull(closed.ClosedShortAt);
        Assert.Equal(7m, closed.Lines[0].ReceivedQty);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.Equal(7m, Assert.Single(stock!).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await db.AuditEntries.CountAsync(a =>
                a.Action == "po.close_short" && a.EntityId == po.Id));
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Inventory_can_receive_but_not_close_short_cashier_forbidden()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var inventoryEmail = await CreateUser(owner, "Inventory", [branchId]);
        var inventory = await Login(inventoryEmail);
        await SelectBranch(inventory, branchId);
        await SelectBranch(owner, branchId);

        var supplier = await CreateSupplier(owner, "Role Supplier");
        var product = await CreateProduct(owner, "ROLE-SKU", trackStock: true, trackExpiry: false);
        var po = await CreateOrderedPo(owner, supplier.Id, branchId, product.Id, orderedQty: 5m, unitCost: 1m);

        var receive = await inventory.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 2m,
                    lotCode = (string?)null,
                    expiryDate = (DateOnly?)null,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, receive.StatusCode);

        var closeDenied = await inventory.PostAsync($"/api/purchase-orders/{po.Id}/close-short", null);
        Assert.Equal(HttpStatusCode.Forbidden, closeDenied.StatusCode);

        var cashierEmail = await CreateUser(owner, "Cashier", [branchId]);
        var cashier = await Login(cashierEmail);
        await SelectBranch(cashier, branchId);
        var cashierReceive = await cashier.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 1m,
                    lotCode = (string?)null,
                    expiryDate = (DateOnly?)null,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Forbidden, cashierReceive.StatusCode);
    }

    [Fact]
    public async Task Update_product_cost_on_receive_respects_org_flag()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var supplier = await CreateSupplier(owner, "Cost Supplier");
        var product = await CreateProduct(owner, "COST-SKU", trackStock: true, trackExpiry: false, cost: 9m);
        var po = await CreateOrderedPo(owner, supplier.Id, branchId, product.Id, orderedQty: 2m, unitCost: 3.5m);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var org = await db.Organizations.SingleAsync(o => o.Id == orgId);
            org.UpdateProductCostOnReceive = false;
            await db.SaveChangesAsync();
        }

        factory.TenantContext.OrganizationId = null;

        var receive = await owner.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 2m,
                    lotCode = (string?)null,
                    expiryDate = (DateOnly?)null,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, receive.StatusCode);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var productRow = await db.Products.SingleAsync(p => p.Id == product.Id);
            Assert.Equal(9m, productRow.Cost);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Cross_tenant_receive_and_close_short_return_404()
    {
        var (ownerA, orgA) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgA);
        await SelectBranch(ownerA, branchId);
        var supplier = await CreateSupplier(ownerA, "Secret GR");
        var product = await CreateProduct(ownerA, "SECRET-GR", trackStock: true, trackExpiry: false);
        var po = await CreateOrderedPo(ownerA, supplier.Id, branchId, product.Id, orderedQty: 4m, unitCost: 1m);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
            {
                lines = new[]
                {
                    new
                    {
                        purchaseOrderLineId = po.Lines[0].Id,
                        quantity = 1m,
                        lotCode = (string?)null,
                        expiryDate = (DateOnly?)null,
                    },
                },
            })).StatusCode);

        var receive = await ownerA.PostAsJsonAsync($"/api/purchase-orders/{po.Id}/receive", new
        {
            lines = new[]
            {
                new
                {
                    purchaseOrderLineId = po.Lines[0].Id,
                    quantity = 1m,
                    lotCode = (string?)null,
                    expiryDate = (DateOnly?)null,
                },
            },
        });
        Assert.Equal(HttpStatusCode.Created, receive.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PostAsync($"/api/purchase-orders/{po.Id}/close-short", null)).StatusCode);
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

    private Task<Guid> GetMainBranchId(Guid orgId)
    {
        factory.TenantContext.OrganizationId = orgId;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var branchId = db.Branches.Single(b => b.Code == "MAIN").Id;
        factory.TenantContext.OrganizationId = null;
        return Task.FromResult(branchId);
    }

    private static async Task SelectBranch(HttpClient client, Guid branchId)
    {
        var response = await client.PostAsJsonAsync("/api/auth/select-branch", new { branchId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<SupplierBody> CreateSupplier(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/suppliers", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var supplier = await response.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(supplier);
        return supplier;
    }

    private static async Task<ProductBody> CreateProduct(
        HttpClient client,
        string sku,
        bool trackStock,
        bool trackExpiry,
        decimal cost = 5m)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = sku,
            sku,
            price = 10m,
            cost,
            trackStock,
            trackExpiry,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        return product;
    }

    private static async Task<PurchaseOrderBody> CreateOrderedPo(
        HttpClient client,
        Guid supplierId,
        Guid branchId,
        Guid productId,
        decimal orderedQty,
        decimal unitCost)
    {
        var create = await client.PostAsJsonAsync("/api/purchase-orders", new
        {
            supplierId,
            branchId,
            lines = new[]
            {
                new { productId, productVariantId = (Guid?)null, orderedQty, unitCost },
            },
        });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var po = await create.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(po);

        var order = await client.PostAsync($"/api/purchase-orders/{po.Id}/order", null);
        Assert.Equal(HttpStatusCode.OK, order.StatusCode);
        var ordered = await order.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(ordered);
        return ordered;
    }

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record SupplierBody(Guid Id, string Name);

    private sealed record ProductBody(Guid Id, string Name, string Sku);

    private sealed record PurchaseOrderLineBody(
        Guid Id,
        int LineNumber,
        Guid ProductId,
        Guid? ProductVariantId,
        decimal OrderedQty,
        decimal UnitCost,
        decimal ReceivedQty);

    private sealed record PurchaseOrderBody(
        Guid Id,
        string Number,
        string Status,
        Guid SupplierId,
        Guid BranchId,
        DateOnly? ExpectedDate,
        string? Notes,
        DateTimeOffset? OrderedAt,
        DateTimeOffset? CancelledAt,
        DateTimeOffset? ClosedShortAt,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        List<PurchaseOrderLineBody> Lines);

    private sealed record GoodsReceiptLineBody(
        Guid Id,
        Guid PurchaseOrderLineId,
        Guid ProductId,
        Guid? ProductVariantId,
        decimal Quantity,
        decimal UnitCost,
        string? LotCode,
        DateOnly? ExpiryDate,
        Guid? LotId);

    private sealed record GoodsReceiptBody(
        Guid Id,
        Guid PurchaseOrderId,
        Guid BranchId,
        string? SupplierInvoiceRef,
        DateTimeOffset ReceivedAt,
        List<GoodsReceiptLineBody> Lines);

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

    private sealed record LotBody(
        Guid Id,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        string LotCode,
        DateOnly ExpiryDate,
        decimal Quantity);
}
