using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class PurchaseOrdersTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public PurchaseOrdersTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Inventory_can_create_get_update_draft_and_place_order()
    {
        var (owner, orgId) = await RegisterOwner();
        var email = await CreateUser(owner, "Inventory");
        var inventory = await Login(email);
        var branchId = await GetMainBranchId(orgId);
        var supplier = await CreateSupplier(inventory, "Metro Drug");
        var product = await CreateProduct(inventory, "BIOGESIC-500");

        var created = await inventory.PostAsJsonAsync("/api/purchase-orders", new
        {
            supplierId = supplier.Id,
            branchId,
            expectedDate = "2026-04-15",
            notes = "First order",
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, orderedQty = 24m, unitCost = 3.5m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var draft = await created.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(draft);
        Assert.Equal(PurchaseOrderStatuses.Draft, draft.Status);
        Assert.StartsWith("PO-20", draft.Number);
        Assert.EndsWith("-0001", draft.Number);
        Assert.Equal(supplier.Id, draft.SupplierId);
        Assert.Equal(branchId, draft.BranchId);
        Assert.Equal("First order", draft.Notes);
        var line = Assert.Single(draft.Lines);
        Assert.Equal(1, line.LineNumber);
        Assert.Equal(24m, line.OrderedQty);
        Assert.Equal(3.5m, line.UnitCost);
        Assert.Equal(0m, line.ReceivedQty);

        var got = await inventory.GetFromJsonAsync<PurchaseOrderBody>($"/api/purchase-orders/{draft.Id}");
        Assert.NotNull(got);
        Assert.Equal(draft.Number, got.Number);

        var product2 = await CreateProduct(inventory, "NEOZEP");
        var updated = await inventory.PutAsJsonAsync($"/api/purchase-orders/{draft.Id}", new
        {
            supplierId = supplier.Id,
            branchId,
            notes = "Updated draft",
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, orderedQty = 12m, unitCost = 3.25m },
                new { productId = product2.Id, productVariantId = (Guid?)null, orderedQty = 6m, unitCost = 5m },
            },
        });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var afterUpdate = await updated.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(afterUpdate);
        Assert.Equal("Updated draft", afterUpdate.Notes);
        Assert.Equal(2, afterUpdate.Lines.Count);

        var ordered = await inventory.PostAsync($"/api/purchase-orders/{draft.Id}/order", null);
        Assert.Equal(HttpStatusCode.OK, ordered.StatusCode);
        var afterOrder = await ordered.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(afterOrder);
        Assert.Equal(PurchaseOrderStatuses.Ordered, afterOrder.Status);
        Assert.NotNull(afterOrder.OrderedAt);

        var locked = await inventory.PutAsJsonAsync($"/api/purchase-orders/{draft.Id}", new
        {
            supplierId = supplier.Id,
            branchId,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, orderedQty = 99m, unitCost = 1m },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, locked.StatusCode);
    }

    [Fact]
    public async Task Sequential_po_numbers_increment_within_org()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var supplier = await CreateSupplier(owner, "Seq Supplier");
        var product = await CreateProduct(owner, "SEQ-SKU");

        var first = await CreatePo(owner, supplier.Id, branchId, product.Id);
        var second = await CreatePo(owner, supplier.Id, branchId, product.Id);

        Assert.EndsWith("-0001", first.Number);
        Assert.EndsWith("-0002", second.Number);
        Assert.Equal(first.Number[..^4], second.Number[..^4]);
    }

    [Fact]
    public async Task Cancel_draft_and_ordered_when_nothing_received()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var supplier = await CreateSupplier(owner, "Cancel Supplier");
        var product = await CreateProduct(owner, "CANCEL-SKU");

        var draft = await CreatePo(owner, supplier.Id, branchId, product.Id);
        var cancelDraft = await owner.PostAsync($"/api/purchase-orders/{draft.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelDraft.StatusCode);
        var cancelledDraft = await cancelDraft.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(cancelledDraft);
        Assert.Equal(PurchaseOrderStatuses.Cancelled, cancelledDraft.Status);
        Assert.NotNull(cancelledDraft.CancelledAt);

        var ordered = await CreatePo(owner, supplier.Id, branchId, product.Id);
        var place = await owner.PostAsync($"/api/purchase-orders/{ordered.Id}/order", null);
        Assert.Equal(HttpStatusCode.OK, place.StatusCode);
        var cancelOrdered = await owner.PostAsync($"/api/purchase-orders/{ordered.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelOrdered.StatusCode);
        var cancelledOrdered = await cancelOrdered.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(cancelledOrdered);
        Assert.Equal(PurchaseOrderStatuses.Cancelled, cancelledOrdered.Status);

        var again = await owner.PostAsync($"/api/purchase-orders/{ordered.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, again.StatusCode);
    }

    [Fact]
    public async Task Cancel_rejects_when_line_has_received_qty()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var supplier = await CreateSupplier(owner, "Recv Supplier");
        var product = await CreateProduct(owner, "RECV-SKU");
        var po = await CreatePo(owner, supplier.Id, branchId, product.Id);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var line = await db.PurchaseOrderLines.SingleAsync(l => l.PurchaseOrderId == po.Id);
            line.ReceivedQty = 1m;
            var entity = await db.PurchaseOrders.SingleAsync(p => p.Id == po.Id);
            entity.Status = PurchaseOrderStatuses.Ordered;
            await db.SaveChangesAsync();
        }
        factory.TenantContext.OrganizationId = null;

        var cancel = await owner.PostAsync($"/api/purchase-orders/{po.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, cancel.StatusCode);
    }

    [Fact]
    public async Task Purchase_order_xmin_rejects_stale_concurrent_update()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var supplier = await CreateSupplier(owner, "Xmin Supplier");
        var product = await CreateProduct(owner, "XMIN-SKU");
        var po = await CreatePo(owner, supplier.Id, branchId, product.Id);

        factory.TenantContext.OrganizationId = orgId;
        PurchaseOrder stale;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            stale = await db.PurchaseOrders.AsNoTracking().SingleAsync(p => p.Id == po.Id);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var current = await db.PurchaseOrders.SingleAsync(p => p.Id == po.Id);
            current.Notes = "Concurrent edit";
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.PurchaseOrders.Attach(stale);
            stale.Notes = "Stale edit";
            db.Entry(stale).Property(x => x.Notes).IsModified = true;
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Cashier_can_list_but_not_mutate_purchase_orders()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var supplier = await CreateSupplier(owner, "Visible PO Supplier");
        var product = await CreateProduct(owner, "VISIBLE-SKU");
        await CreatePo(owner, supplier.Id, branchId, product.Id);

        var email = await CreateUser(owner, "Cashier");
        var cashier = await Login(email);

        var list = await cashier.GetAsync("/api/purchase-orders");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var create = await cashier.PostAsJsonAsync("/api/purchase-orders", new
        {
            supplierId = supplier.Id,
            branchId,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, orderedQty = 1m, unitCost = 1m },
            },
        });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_purchase_order_access_returns_404()
    {
        var (ownerA, orgA) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgA);
        var supplier = await CreateSupplier(ownerA, "Secret PO Supplier");
        var product = await CreateProduct(ownerA, "SECRET-SKU");
        var po = await CreatePo(ownerA, supplier.Id, branchId, product.Id);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/purchase-orders/{po.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PutAsJsonAsync($"/api/purchase-orders/{po.Id}", new
            {
                supplierId = supplier.Id,
                branchId,
                lines = new[]
                {
                    new { productId = product.Id, productVariantId = (Guid?)null, orderedQty = 1m, unitCost = 1m },
                },
            })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PostAsync($"/api/purchase-orders/{po.Id}/order", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PostAsync($"/api/purchase-orders/{po.Id}/cancel", null)).StatusCode);

        var listB = await ownerB.GetFromJsonAsync<List<PurchaseOrderSummaryBody>>("/api/purchase-orders");
        Assert.NotNull(listB);
        Assert.DoesNotContain(listB, x => x.Id == po.Id);
    }

    [Fact]
    public async Task List_filters_by_status_and_supplier()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var supplierA = await CreateSupplier(owner, "Filter A");
        var supplierB = await CreateSupplier(owner, "Filter B");
        var product = await CreateProduct(owner, "FILTER-SKU");

        var draft = await CreatePo(owner, supplierA.Id, branchId, product.Id);
        var ordered = await CreatePo(owner, supplierB.Id, branchId, product.Id);
        await owner.PostAsync($"/api/purchase-orders/{ordered.Id}/order", null);

        var byStatus = await owner.GetFromJsonAsync<List<PurchaseOrderSummaryBody>>(
            $"/api/purchase-orders?status={PurchaseOrderStatuses.Draft}");
        Assert.NotNull(byStatus);
        Assert.Contains(byStatus, x => x.Id == draft.Id);
        Assert.DoesNotContain(byStatus, x => x.Id == ordered.Id);

        var bySupplier = await owner.GetFromJsonAsync<List<PurchaseOrderSummaryBody>>(
            $"/api/purchase-orders?supplierId={supplierB.Id}");
        Assert.NotNull(bySupplier);
        Assert.Equal(ordered.Id, Assert.Single(bySupplier).Id);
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

    private static async Task<SupplierBody> CreateSupplier(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/suppliers", new { name });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var supplier = await response.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(supplier);
        return supplier;
    }

    private static async Task<ProductBody> CreateProduct(HttpClient client, string sku)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = sku,
            sku,
            price = 10m,
            cost = 5m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        return product;
    }

    private static async Task<PurchaseOrderBody> CreatePo(
        HttpClient client,
        Guid supplierId,
        Guid branchId,
        Guid productId)
    {
        var response = await client.PostAsJsonAsync("/api/purchase-orders", new
        {
            supplierId,
            branchId,
            lines = new[]
            {
                new { productId, productVariantId = (Guid?)null, orderedQty = 10m, unitCost = 2m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var po = await response.Content.ReadFromJsonAsync<PurchaseOrderBody>();
        Assert.NotNull(po);
        return po;
    }

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record SupplierBody(Guid Id, string Name, string? Phone, string? Email, string? Address, string? Notes, bool IsActive);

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
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        List<PurchaseOrderLineBody> Lines);

    private sealed record PurchaseOrderSummaryBody(
        Guid Id,
        string Number,
        string Status,
        Guid SupplierId,
        Guid BranchId,
        DateOnly? ExpectedDate,
        DateTimeOffset CreatedAt,
        DateTimeOffset UpdatedAt,
        int LineCount);
}
