using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class AuditWriteTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public AuditWriteTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Stock_adjust_writes_audit_entry()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var product = await CreateProduct(owner, "AUD-ADJ");

        var adjust = await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            productVariantId = (Guid?)null,
            quantityDelta = 5m,
            reason = "Opening count",
        });
        Assert.Equal(HttpStatusCode.OK, adjust.StatusCode);
        var stock = await adjust.Content.ReadFromJsonAsync<StockItemBody>();
        Assert.NotNull(stock);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var audit = await db.AuditEntries.SingleAsync(a => a.Action == "stock.adjust");
            Assert.Equal(nameof(StockItem), audit.EntityType);
            Assert.Equal(stock.Id, audit.EntityId);
            Assert.Contains("Opening count", audit.Details);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Org_settings_user_and_branch_mutations_write_audit()
    {
        var (owner, orgId) = await RegisterOwner();
        var me = await (await owner.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);

        var put = await owner.PutAsJsonAsync("/api/org/settings", new { taxPercent = 12m });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var createBranch = await owner.PostAsJsonAsync("/api/org/branches", new
        {
            name = "Annex",
            code = "ANX",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, createBranch.StatusCode);
        var branch = await createBranch.Content.ReadFromJsonAsync<BranchBody>();
        Assert.NotNull(branch);

        var updateBranch = await owner.PutAsJsonAsync($"/api/org/branches/{branch.Id}", new
        {
            name = "Annex Updated",
            code = "ANX",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, updateBranch.StatusCode);

        var createUser = await owner.PostAsJsonAsync("/api/org/users", new
        {
            email = $"cashier-{Guid.NewGuid():N}@example.com",
            password = Password,
            role = "Cashier",
            branchIds = new[] { branch.Id },
        });
        Assert.Equal(HttpStatusCode.Created, createUser.StatusCode);
        var user = await createUser.Content.ReadFromJsonAsync<UserBody>();
        Assert.NotNull(user);

        var patchUser = await owner.PatchAsJsonAsync($"/api/org/users/{user.Id}", new
        {
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, patchUser.StatusCode);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var settings = await db.AuditEntries.SingleAsync(a => a.Action == "org.settings.update");
            Assert.Equal(nameof(Organization), settings.EntityType);
            Assert.Equal(orgId, settings.EntityId);
            Assert.Equal(me.UserId, settings.ActorUserId);

            var branchCreate = await db.AuditEntries.SingleAsync(a => a.Action == "org.branch.create");
            Assert.Equal(nameof(Branch), branchCreate.EntityType);
            Assert.Equal(branch.Id, branchCreate.EntityId);

            var branchUpdate = await db.AuditEntries.SingleAsync(a => a.Action == "org.branch.update");
            Assert.Equal(branch.Id, branchUpdate.EntityId);

            var userCreate = await db.AuditEntries.SingleAsync(a => a.Action == "org.user.create");
            Assert.Equal(nameof(AppUser), userCreate.EntityType);
            Assert.Equal(user.Id, userCreate.EntityId);

            var userUpdate = await db.AuditEntries.SingleAsync(a => a.Action == "org.user.update");
            Assert.Equal(user.Id, userUpdate.EntityId);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Po_place_order_and_cancel_write_audit()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        var supplier = await CreateSupplier(owner, "Audit Supplier");
        var product = await CreateProduct(owner, "AUD-PO", trackStock: false);

        var draft = await CreatePo(owner, supplier.Id, branchId, product.Id);
        var place = await owner.PostAsync($"/api/purchase-orders/{draft.Id}/order", null);
        Assert.Equal(HttpStatusCode.OK, place.StatusCode);

        var cancel = await owner.PostAsync($"/api/purchase-orders/{draft.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var placeAudit = await db.AuditEntries.SingleAsync(a => a.Action == "po.place_order");
            Assert.Equal(nameof(PurchaseOrder), placeAudit.EntityType);
            Assert.Equal(draft.Id, placeAudit.EntityId);

            var cancelAudit = await db.AuditEntries.SingleAsync(a => a.Action == "po.cancel");
            Assert.Equal(draft.Id, cancelAudit.EntityId);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Sale_void_still_writes_audit_via_writer()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var product = await CreateProduct(owner, "AUD-VOID", price: 10m, trackStock: false);

        var saleResponse = await owner.PostAsJsonAsync("/api/sales", new
        {
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[] { new { method = PaymentMethods.Cash, amount = 10m } },
        });
        Assert.Equal(HttpStatusCode.Created, saleResponse.StatusCode);
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);

        var voidResponse = await owner.PostAsync($"/api/sales/{sale.Id}/void", null);
        Assert.Equal(HttpStatusCode.OK, voidResponse.StatusCode);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var audit = await db.AuditEntries.SingleAsync(a => a.EntityId == sale.Id && a.Action == "sale.void");
            Assert.Equal(nameof(Sale), audit.EntityType);
        }

        factory.TenantContext.OrganizationId = null;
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

    private static async Task<ProductBody> CreateProduct(
        HttpClient client,
        string sku,
        decimal price = 50m,
        bool trackStock = true)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Product " + sku,
            sku,
            barcode = (string?)null,
            price,
            cost = 5m,
            trackStock,
            trackExpiry = false,
            isTaxable = false,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        return product;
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
            notes = (string?)null,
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
    private sealed record BranchBody(Guid Id, string Name, string Code, bool IsActive);
    private sealed record ProductBody(Guid Id, string Name, string Sku);
    private sealed record SupplierBody(Guid Id, string Name);
    private sealed record StockItemBody(Guid Id, Guid BranchId, Guid ProductId, Guid? ProductVariantId, decimal QuantityOnHand);
    private sealed record SaleBody(Guid Id, decimal GrandTotal, string Status);
    private sealed record UserBody(Guid Id, string Email, string Role, bool IsActive, Guid[] BranchIds);
    private sealed record PurchaseOrderLineBody(Guid Id);
    private sealed record PurchaseOrderBody(Guid Id, string Number, string Status, List<PurchaseOrderLineBody> Lines);
}
