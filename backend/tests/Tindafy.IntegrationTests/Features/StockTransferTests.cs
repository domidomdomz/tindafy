using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class StockTransferTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public StockTransferTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Transfer_moves_stock_atomically_between_branches_with_out_and_in_movements()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var annexId = await CreateBranch(owner, "Annex", "ANNEX");
        await AssignOwnerBranches(owner, [mainId, annexId]);
        var product = await CreateProduct(owner, "XFER-1", trackStock: true, trackExpiry: false);

        await SelectBranch(owner, mainId);
        await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 10m,
            reason = "Opening",
        });

        var transfer = await owner.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = annexId,
            notes = "Restock annex",
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 4m, lotId = (Guid?)null },
            },
        });
        Assert.Equal(HttpStatusCode.Created, transfer.StatusCode);
        var body = await transfer.Content.ReadFromJsonAsync<StockTransferBody>();
        Assert.NotNull(body);
        Assert.Equal(mainId, body.FromBranchId);
        Assert.Equal(annexId, body.ToBranchId);
        Assert.Equal("Restock annex", body.Notes);
        Assert.Equal(4m, Assert.Single(body.Lines).Quantity);

        await SelectBranch(owner, mainId);
        var mainStock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.Equal(6m, Assert.Single(mainStock!).QuantityOnHand);

        var mainMovements = await owner.GetFromJsonAsync<List<StockMovementBody>>(
            $"/api/inventory/stock/{mainStock![0].Id}/movements");
        Assert.Contains(mainMovements!, m => m.Type == "TransferOut" && m.QuantityDelta == -4m);

        await SelectBranch(owner, annexId);
        var annexStock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.Equal(4m, Assert.Single(annexStock!).QuantityOnHand);

        var annexMovements = await owner.GetFromJsonAsync<List<StockMovementBody>>(
            $"/api/inventory/stock/{annexStock![0].Id}/movements");
        Assert.Contains(annexMovements!, m => m.Type == "TransferIn" && m.QuantityDelta == 4m);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var audit = await db.AuditEntries.SingleAsync(a => a.EntityId == body.Id);
            Assert.Equal("stock.transfer", audit.Action);
            Assert.Equal(nameof(StockTransfer), audit.EntityType);

            var linked = await db.StockMovements
                .Where(m => m.StockTransferId == body.Id)
                .ToListAsync();
            Assert.Equal(2, linked.Count);
            Assert.Contains(linked, m => m.Type == StockMovementType.TransferOut);
            Assert.Contains(linked, m => m.Type == StockMovementType.TransferIn);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Transfer_with_lot_moves_lot_quantity_to_destination_branch()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var annexId = await CreateBranch(owner, "Annex", "ANNEX");
        await AssignOwnerBranches(owner, [mainId, annexId]);
        var product = await CreateProduct(owner, "XFER-LOT", trackStock: true, trackExpiry: true);

        await SelectBranch(owner, mainId);
        await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 8m,
            reason = "Opening",
        });

        var expiry = DateOnly.FromDateTime(DateTime.UtcNow.Date).AddDays(30);
        var lotId = await SeedLot(orgId, mainId, product.Id, "LOT-A", expiry, 8m);

        var transfer = await owner.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = annexId,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 3m, lotId },
            },
        });
        Assert.Equal(HttpStatusCode.Created, transfer.StatusCode);
        var body = await transfer.Content.ReadFromJsonAsync<StockTransferBody>();
        Assert.NotNull(body);
        var line = Assert.Single(body.Lines);
        Assert.Equal(lotId, line.SourceLotId);
        Assert.NotNull(line.DestinationLotId);
        Assert.NotEqual(lotId, line.DestinationLotId);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var source = await db.Lots.SingleAsync(l => l.Id == lotId);
            Assert.Equal(5m, source.Quantity);

            var dest = await db.Lots.SingleAsync(l => l.Id == line.DestinationLotId);
            Assert.Equal(annexId, dest.BranchId);
            Assert.Equal("LOT-A", dest.LotCode);
            Assert.Equal(expiry, dest.ExpiryDate);
            Assert.Equal(3m, dest.Quantity);
        }

        factory.TenantContext.OrganizationId = null;

        await SelectBranch(owner, annexId);
        var annexLots = await owner.GetFromJsonAsync<List<LotBody>>(
            $"/api/inventory/lots?productId={product.Id}");
        Assert.Equal(3m, Assert.Single(annexLots!).Quantity);
    }

    [Fact]
    public async Task Transfer_rejects_insufficient_stock_same_branch_and_missing_lot_for_expiry()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var annexId = await CreateBranch(owner, "Annex", "ANNEX");
        await AssignOwnerBranches(owner, [mainId, annexId]);
        var tracked = await CreateProduct(owner, "XFER-LOW", trackStock: true, trackExpiry: false);
        var expiryProduct = await CreateProduct(owner, "XFER-EXP", trackStock: true, trackExpiry: true);

        await SelectBranch(owner, mainId);
        await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = tracked.Id,
            quantityDelta = 2m,
        });

        var overdraw = await owner.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = annexId,
            lines = new[]
            {
                new { productId = tracked.Id, quantity = 5m },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, overdraw.StatusCode);

        var sameBranch = await owner.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = mainId,
            lines = new[]
            {
                new { productId = tracked.Id, quantity = 1m },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, sameBranch.StatusCode);

        var missingLot = await owner.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = annexId,
            lines = new[]
            {
                new { productId = expiryProduct.Id, quantity = 1m },
            },
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, missingLot.StatusCode);
    }

    [Fact]
    public async Task Transfer_requires_inventory_role_and_active_branch_cross_tenant_dest_404()
    {
        var (owner, orgId) = await RegisterOwner();
        var mainId = await GetMainBranchId(orgId);
        var annexId = await CreateBranch(owner, "Annex", "ANNEX");
        await AssignOwnerBranches(owner, [mainId, annexId]);
        var product = await CreateProduct(owner, "XFER-ROLE", trackStock: true, trackExpiry: false);

        await SelectBranch(owner, mainId);
        await owner.PostAsJsonAsync("/api/inventory/adjust", new
        {
            productId = product.Id,
            quantityDelta = 5m,
        });

        var email = await CreateUser(owner, "Cashier", [mainId, annexId]);
        var cashier = await Login(email);
        await SelectBranch(cashier, mainId);
        var forbidden = await cashier.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = annexId,
            lines = new[] { new { productId = product.Id, quantity = 1m } },
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        var me = await (await owner.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        var freshOwner = await Login(me!.Email);
        var noBranch = await freshOwner.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = annexId,
            lines = new[] { new { productId = product.Id, quantity = 1m } },
        });
        Assert.Equal(HttpStatusCode.BadRequest, noBranch.StatusCode);

        var (_, orgB) = await RegisterOwner();
        var foreignBranchId = await GetMainBranchId(orgB);
        await SelectBranch(owner, mainId);
        var crossDest = await owner.PostAsJsonAsync("/api/inventory/transfers", new
        {
            toBranchId = foreignBranchId,
            lines = new[] { new { productId = product.Id, quantity = 1m } },
        });
        Assert.Equal(HttpStatusCode.NotFound, crossDest.StatusCode);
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

    private sealed record LotBody(
        Guid Id,
        Guid BranchId,
        Guid ProductId,
        Guid? ProductVariantId,
        string LotCode,
        DateOnly ExpiryDate,
        decimal Quantity);

    private sealed record StockTransferLineBody(
        Guid Id,
        Guid ProductId,
        Guid? ProductVariantId,
        decimal Quantity,
        Guid? SourceLotId,
        Guid? DestinationLotId);

    private sealed record StockTransferBody(
        Guid Id,
        Guid FromBranchId,
        Guid ToBranchId,
        string? Notes,
        DateTimeOffset CreatedAt,
        List<StockTransferLineBody> Lines);
}
