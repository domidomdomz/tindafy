using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class InventoryStockTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public InventoryStockTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Adjust_creates_stock_item_and_append_only_adjust_movement_for_active_branch()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "PARA-500", trackStock: true);

        var adjust = await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            productVariantId = (Guid?)null,
            quantityDelta = 12.5m,
            reason = "Opening count",
        });
        Assert.Equal(HttpStatusCode.OK, adjust.StatusCode);
        var stock = await adjust.Content.ReadFromJsonAsync<StockItemBody>();
        Assert.NotNull(stock);
        Assert.Equal(product.Id, stock.ProductId);
        Assert.Null(stock.ProductVariantId);
        Assert.Equal(branchId, stock.BranchId);
        Assert.Equal(12.5m, stock.QuantityOnHand);

        var listed = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(listed);
        Assert.Equal(12.5m, Assert.Single(listed).QuantityOnHand);

        var detail = await owner.GetFromJsonAsync<StockItemBody>($"/api/inventory/stock/{stock.Id}");
        Assert.NotNull(detail);
        Assert.Equal(stock.Id, detail.Id);

        var movements = await owner.GetFromJsonAsync<List<StockMovementBody>>(
            $"/api/inventory/stock/{stock.Id}/movements");
        Assert.NotNull(movements);
        var movement = Assert.Single(movements);
        Assert.Equal("Adjust", movement.Type);
        Assert.Equal(12.5m, movement.QuantityDelta);
        Assert.Equal(12.5m, movement.QuantityAfter);
        Assert.Equal("Opening count", movement.Reason);

        var second = await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = -2m,
            reason = "Shrinkage",
        });
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var after = await second.Content.ReadFromJsonAsync<StockItemBody>();
        Assert.NotNull(after);
        Assert.Equal(10.5m, after.QuantityOnHand);

        movements = await owner.GetFromJsonAsync<List<StockMovementBody>>(
            $"/api/inventory/stock/{stock.Id}/movements");
        Assert.NotNull(movements);
        Assert.Equal(2, movements.Count);
        Assert.All(movements, m => Assert.Equal("Adjust", m.Type));
        Assert.Equal(10.5m, movements[0].QuantityAfter);
    }

    [Fact]
    public async Task Adjust_rejects_negative_on_hand_and_non_tracked_products()
    {
        var (owner, orgId) = await RegisterOwner();
        await SelectBranch(owner, await GetMainBranchId(orgId));

        var tracked = await CreateProduct(owner, "TRK-1", trackStock: true);
        var untracked = await CreateProduct(owner, "NTR-1", trackStock: false);

        var overdraw = await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = tracked.Id,
            quantityDelta = -1m,
            reason = "Bad",
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, overdraw.StatusCode);

        var ignoreTrack = await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = untracked.Id,
            quantityDelta = 5m,
            reason = "Nope",
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, ignoreTrack.StatusCode);
    }

    [Fact]
    public async Task Adjust_requires_active_branch_and_inventory_role()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var product = await CreateProduct(owner, "BR-1", trackStock: true);

        var withoutBranch = await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 1m,
        });
        Assert.Equal(HttpStatusCode.BadRequest, withoutBranch.StatusCode);

        var email = await CreateUser(owner, "Cashier", [mainId]);
        var cashier = await Login(email);
        await SelectBranch(cashier, mainId);

        var forbidden = await cashier.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 1m,
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var listOk = await cashier.GetAsync("/api/inventory/stock");
        Assert.Equal(HttpStatusCode.OK, listOk.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_stock_access_returns_404()
    {
        var (ownerA, orgA) = await RegisterOwner();
        await SelectBranch(ownerA, await GetMainBranchId(orgA));
        var product = await CreateProduct(ownerA, "SEC-STK", trackStock: true);
        var created = await ownerA.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 3m,
        });
        var stock = await created.Content.ReadFromJsonAsync<StockItemBody>();
        Assert.NotNull(stock);

        var (ownerB, orgB) = await RegisterOwner();
        await SelectBranch(ownerB, await GetMainBranchId(orgB));

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/inventory/stock/{stock.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/inventory/stock/{stock.Id}/movements")).StatusCode);

        var listB = await ownerB.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(listB);
        Assert.Empty(listB);
    }

    [Fact]
    public async Task Stock_items_are_isolated_per_branch()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var annexId = await CreateBranch(owner, "Annex", "ANNEX");
        await AssignOwnerBranches(owner, [mainId, annexId]);
        var product = await CreateProduct(owner, "BR-ISO", trackStock: true);

        await SelectBranch(owner, mainId);
        await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 10m,
        });

        await SelectBranch(owner, annexId);
        await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 4m,
        });

        var annexStock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(annexStock);
        Assert.Equal(4m, Assert.Single(annexStock).QuantityOnHand);

        await SelectBranch(owner, mainId);
        var mainStock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(mainStock);
        Assert.Equal(10m, Assert.Single(mainStock).QuantityOnHand);
    }

    [Fact]
    public async Task Stock_item_xmin_rejects_stale_concurrent_update()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        var product = await CreateProduct(owner, "CONC-1", trackStock: true);
        var adjust = await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 5m,
        });
        var stock = await adjust.Content.ReadFromJsonAsync<StockItemBody>();
        Assert.NotNull(stock);

        factory.TenantContext.OrganizationId = orgId;
        StockItem stale;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            stale = await db.StockItems.AsNoTracking().SingleAsync(s => s.Id == stock.Id);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var current = await db.StockItems.SingleAsync(s => s.Id == stock.Id);
            current.QuantityOnHand += 1m;
            await db.SaveChangesAsync();
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.StockItems.Attach(stale);
            stale.QuantityOnHand += 2m;
            db.Entry(stale).Property(x => x.QuantityOnHand).IsModified = true;
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => db.SaveChangesAsync());
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public void Stock_movement_type_includes_po_receive_for_purchasing()
    {
        Assert.Contains(StockMovementType.PoReceive, Enum.GetValues<StockMovementType>());
        Assert.Contains(StockMovementType.Adjust, Enum.GetValues<StockMovementType>());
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

    private static async Task<ProductBody> CreateProduct(HttpClient client, string sku, bool trackStock)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Product " + sku,
            sku,
            barcode = (string?)null,
            price = 10m,
            cost = 5m,
            trackStock,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        return product;
    }

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record BranchBody(Guid Id, string Name, string Code, bool IsActive);

    private sealed record ProductBody(Guid Id, string Name, string Sku);

    private sealed record StockItemBody(
        Guid Id,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        decimal QuantityOnHand);

    private sealed record StockMovementBody(
        Guid Id,
        string Type,
        decimal QuantityDelta,
        decimal QuantityAfter,
        string? Reason,
        DateTimeOffset CreatedAt);
}
