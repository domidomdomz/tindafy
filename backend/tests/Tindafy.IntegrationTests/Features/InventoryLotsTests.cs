using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class InventoryLotsTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public InventoryLotsTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Near_expiry_lists_positive_qty_lots_within_org_warn_window_for_active_branch()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var annexId = await CreateBranch(owner, "Annex", "ANX");
        await AssignOwnerBranches(owner, [mainId, annexId]);
        await SelectBranch(owner, mainId);

        var product = await CreateProduct(owner, "EXP-1", trackStock: true, trackExpiry: true);
        await SetExpiryWarnDays(orgId, 30);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await SeedLot(orgId, mainId, product.Id, "NEAR-1", today.AddDays(10), 5m);
        await SeedLot(orgId, mainId, product.Id, "ZERO", today.AddDays(5), 0m);
        await SeedLot(orgId, mainId, product.Id, "FAR", today.AddDays(90), 8m);
        await SeedLot(orgId, annexId, product.Id, "OTHER-BR", today.AddDays(7), 4m);

        var response = await owner.GetAsync("/api/inventory/near-expiry");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<NearExpiryLotBody>>();
        Assert.NotNull(items);
        var item = Assert.Single(items);
        Assert.Equal("NEAR-1", item.LotCode);
        Assert.Equal(5m, item.Quantity);
        Assert.Equal(product.Id, item.ProductId);
        Assert.Equal(mainId, item.BranchId);
        Assert.Equal(product.Name, item.ProductName);
        Assert.Equal(product.Sku, item.Sku);
    }

    [Fact]
    public async Task List_lots_returns_branch_lots_ordered_by_expiry_fefo()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        await SelectBranch(owner, mainId);

        var product = await CreateProduct(owner, "LOT-1", trackStock: true, trackExpiry: true);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await SeedLot(orgId, mainId, product.Id, "L-B", today.AddDays(40), 2m);
        await SeedLot(orgId, mainId, product.Id, "L-A", today.AddDays(10), 3m);

        var response = await owner.GetAsync($"/api/inventory/lots?productId={product.Id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var items = await response.Content.ReadFromJsonAsync<List<LotBody>>();
        Assert.NotNull(items);
        Assert.Equal(2, items.Count);
        Assert.Equal("L-A", items[0].LotCode);
        Assert.Equal("L-B", items[1].LotCode);
    }

    [Fact]
    public async Task Near_expiry_and_lots_require_active_branch_and_hide_cross_tenant()
    {
        var (ownerA, orgA) = await RegisterOwner();
        var (ownerB, orgB) = await RegisterOwner();
        var branchA = await GetMainBranchId(orgA);
        var branchB = await GetMainBranchId(orgB);

        await SelectBranch(ownerA, branchA);
        var meA = await (await ownerA.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(meA);
        var productA = await CreateProduct(ownerA, "XA-1", trackStock: true, trackExpiry: true);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await SeedLot(orgA, branchA, productA.Id, "SECRET", today.AddDays(5), 2m);

        // Fresh login has no active branch claim.
        var ownerANoBranch = await Login(meA.Email);
        var withoutBranch = await ownerANoBranch.GetAsync("/api/inventory/near-expiry");
        Assert.Equal(HttpStatusCode.BadRequest, withoutBranch.StatusCode);

        await SelectBranch(ownerB, branchB);
        var crossNear = await ownerB.GetFromJsonAsync<List<NearExpiryLotBody>>("/api/inventory/near-expiry");
        Assert.NotNull(crossNear);
        Assert.Empty(crossNear);

        var crossLots = await ownerB.GetFromJsonAsync<List<LotBody>>(
            $"/api/inventory/lots?productId={productA.Id}");
        Assert.NotNull(crossLots);
        Assert.Empty(crossLots);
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
        bool trackStock,
        bool trackExpiry)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Product " + sku,
            sku,
            barcode = (string?)null,
            price = 10m,
            cost = 5m,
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

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record BranchBody(Guid Id, string Name, string Code, bool IsActive);

    private sealed record ProductBody(Guid Id, string Name, string Sku);

    private sealed record LotBody(
        Guid Id,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        string LotCode,
        DateOnly ExpiryDate,
        decimal Quantity);

    private sealed record NearExpiryLotBody(
        Guid Id,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        string ProductName,
        string Sku,
        string LotCode,
        DateOnly ExpiryDate,
        decimal Quantity);
}
