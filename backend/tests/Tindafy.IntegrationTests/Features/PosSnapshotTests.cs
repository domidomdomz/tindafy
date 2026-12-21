using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class PosSnapshotTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public PosSnapshotTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Snapshot_returns_branch_scoped_catalog_stock_and_lots_with_version()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var secondId = await CreateBranch(owner, "Second", "SEC");
        await SelectBranch(owner, mainId);

        var active = await CreateProduct(owner, "SNAP-A", trackStock: true, trackExpiry: true, price: 25m, isActive: true);
        var inactive = await CreateProduct(owner, "SNAP-X", trackStock: true, trackExpiry: false, price: 9m, isActive: false);
        var variantParent = await CreateProduct(owner, "SNAP-V", trackStock: true, trackExpiry: false, price: 40m, isActive: true);
        var variant = await CreateVariant(owner, variantParent.Id, "Large", "SNAP-V-L", 45m);

        await AdjustStock(owner, active.Id, null, 10m);
        await AdjustStock(owner, variantParent.Id, variant.Id, 4m);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lotId = await SeedLot(orgId, mainId, active.Id, "LOT-1", today.AddDays(20), 7m);
        await SeedLot(orgId, secondId, active.Id, "LOT-OTHER", today.AddDays(15), 99m);

        // Stock at second branch must not appear when snapshotting MAIN.
        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.StockItems.Add(new StockItem
            {
                OrganizationId = orgId,
                BranchId = secondId,
                ProductId = active.Id,
                QuantityOnHand = 50m,
            });
            await db.SaveChangesAsync();
        }

        factory.TenantContext.OrganizationId = null;

        var response = await owner.GetAsync("/api/pos/snapshot");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var snapshot = await response.Content.ReadFromJsonAsync<PosSnapshotBody>();
        Assert.NotNull(snapshot);
        Assert.Equal(mainId, snapshot.BranchId);
        Assert.False(string.IsNullOrWhiteSpace(snapshot.SnapshotVersion));
        Assert.True(snapshot.SnapshotAt <= DateTimeOffset.UtcNow.AddMinutes(1));
        Assert.True(snapshot.SnapshotAt >= DateTimeOffset.UtcNow.AddMinutes(-5));

        Assert.DoesNotContain(snapshot.Products, p => p.Id == inactive.Id);
        var product = Assert.Single(snapshot.Products, p => p.Id == active.Id);
        Assert.Equal("SNAP-A", product.Sku);
        Assert.Equal(25m, product.Price);
        Assert.True(product.TrackStock);
        Assert.True(product.TrackExpiry);
        Assert.True(product.IsTaxable);
        Assert.True(product.IsActive);

        var withVariant = Assert.Single(snapshot.Products, p => p.Id == variantParent.Id);
        var snapVariant = Assert.Single(withVariant.Variants);
        Assert.Equal(variant.Id, snapVariant.Id);
        Assert.Equal("SNAP-V-L", snapVariant.Sku);
        Assert.Equal(45m, snapVariant.Price);

        Assert.Equal(2, snapshot.Stock.Count);
        Assert.Contains(snapshot.Stock, s => s.ProductId == active.Id && s.ProductVariantId is null && s.QuantityOnHand == 10m);
        Assert.Contains(
            snapshot.Stock,
            s => s.ProductId == variantParent.Id && s.ProductVariantId == variant.Id && s.QuantityOnHand == 4m);
        Assert.DoesNotContain(snapshot.Stock, s => s.QuantityOnHand == 50m);

        var lot = Assert.Single(snapshot.Lots);
        Assert.Equal(lotId, lot.Id);
        Assert.Equal(active.Id, lot.ProductId);
        Assert.Equal("LOT-1", lot.LotCode);
        Assert.Equal(7m, lot.Quantity);
    }

    [Fact]
    public async Task Snapshot_requires_active_branch_and_pos_access()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await CreateProduct(owner, "SNAP-AUTH", trackStock: false, trackExpiry: false, price: 1m, isActive: true);

        var withoutBranch = await owner.GetAsync("/api/pos/snapshot");
        Assert.Equal(HttpStatusCode.BadRequest, withoutBranch.StatusCode);

        await SelectBranch(owner, branchId);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/pos/snapshot")).StatusCode);

        var inventoryEmail = await CreateUser(owner, "Inventory", [branchId]);
        var inventory = await Login(inventoryEmail);
        await SelectBranch(inventory, branchId);
        Assert.Equal(HttpStatusCode.Forbidden, (await inventory.GetAsync("/api/pos/snapshot")).StatusCode);

        var cashierEmail = await CreateUser(owner, "Cashier", [branchId]);
        var cashier = await Login(cashierEmail);
        await SelectBranch(cashier, branchId);
        Assert.Equal(HttpStatusCode.OK, (await cashier.GetAsync("/api/pos/snapshot")).StatusCode);
    }

    [Fact]
    public async Task Snapshot_rejects_inactive_branch()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var deactivate = await owner.PutAsJsonAsync($"/api/org/branches/{branchId}", new
        {
            name = "Main",
            code = "MAIN",
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var response = await owner.GetAsync("/api/pos/snapshot");
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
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

    private static async Task<Guid> CreateBranch(HttpClient owner, string name, string code)
    {
        var response = await owner.PostAsJsonAsync("/api/org/branches", new { name, code, isActive = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<BranchBody>();
        Assert.NotNull(body);
        return body.Id;
    }

    private static async Task AdjustStock(
        HttpClient client,
        Guid productId,
        Guid? productVariantId,
        decimal quantityDelta)
    {
        var response = await client.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId,
            productVariantId,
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
        bool isActive)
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
            isTaxable = true,
            isActive,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        return product;
    }

    private static async Task<VariantBody> CreateVariant(
        HttpClient client,
        Guid productId,
        string name,
        string sku,
        decimal price)
    {
        var response = await client.PostAsJsonAsync($"/api/products/{productId}/variants", new
        {
            name,
            sku,
            barcode = (string?)null,
            price,
            cost = 3m,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var variant = await response.Content.ReadFromJsonAsync<VariantBody>();
        Assert.NotNull(variant);
        return variant;
    }

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record BranchBody(Guid Id, string Name, string Code, bool IsActive);

    private sealed record ProductBody(Guid Id, string Name, string Sku);

    private sealed record VariantBody(Guid Id, string Name, string Sku, decimal Price);

    private sealed record PosSnapshotVariantBody(
        Guid Id,
        string Name,
        string Sku,
        string? Barcode,
        decimal Price,
        bool IsActive);

    private sealed record PosSnapshotProductBody(
        Guid Id,
        string Name,
        string Sku,
        string? Barcode,
        decimal Price,
        bool TrackStock,
        bool TrackExpiry,
        bool IsTaxable,
        bool IsActive,
        List<PosSnapshotVariantBody> Variants);

    private sealed record PosSnapshotStockBody(
        Guid ProductId,
        Guid? ProductVariantId,
        decimal QuantityOnHand);

    private sealed record PosSnapshotLotBody(
        Guid Id,
        Guid ProductId,
        Guid? ProductVariantId,
        string LotCode,
        DateOnly ExpiryDate,
        decimal Quantity);

    private sealed record PosSnapshotBody(
        Guid BranchId,
        DateTimeOffset SnapshotAt,
        string SnapshotVersion,
        List<PosSnapshotProductBody> Products,
        List<PosSnapshotStockBody> Stock,
        List<PosSnapshotLotBody> Lots);
}
