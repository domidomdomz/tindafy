using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class SaleSyncTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public SaleSyncTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Sync_accepts_offline_sale_decrements_stock_and_logs_batch()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);
        await SetTaxPercent(owner, 12m);

        var product = await CreateProduct(owner, "SYNC-1", trackStock: true, trackExpiry: false, price: 50m, isTaxable: true);
        await AdjustStock(owner, product.Id, 10m);

        var clientSaleId = Guid.NewGuid();
        var completedAt = DateTimeOffset.UtcNow.AddMinutes(-12);

        var response = await owner.PostAsJsonAsync("/api/sales/sync", new
        {
            sales = new[]
            {
                new
                {
                    saleId = clientSaleId,
                    completedAt,
                    lines = new[]
                    {
                        new { productId = product.Id, productVariantId = (Guid?)null, quantity = 2m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 112m },
                    },
                },
            },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(body);
        Assert.NotEqual(Guid.Empty, body.BatchId);
        Assert.Equal(1, body.RequestedCount);
        Assert.Equal(1, body.AcceptedCount);
        Assert.Equal(0, body.DuplicateCount);
        Assert.Equal(0, body.RejectedCount);

        var result = Assert.Single(body.Results);
        Assert.Equal(clientSaleId, result.SaleId);
        Assert.Equal(SaleSyncOutcomes.Accepted, result.Outcome);
        Assert.Null(result.ErrorCode);
        Assert.NotNull(result.Sale);
        Assert.Equal(clientSaleId, result.Sale.Id);
        Assert.Equal(112m, result.Sale.GrandTotal);
        Assert.Equal(completedAt, result.Sale.CompletedAt);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stock);
        Assert.Equal(8m, Assert.Single(stock).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await db.Sales.CountAsync(s => s.Id == clientSaleId));
            var batch = await db.SaleSyncBatches.SingleAsync(b => b.Id == body.BatchId);
            Assert.Equal(branchId, batch.BranchId);
            Assert.Equal(1, batch.RequestedCount);
            Assert.Equal(1, batch.AcceptedCount);
            Assert.Equal(0, batch.RejectedCount);
            Assert.Equal(0, batch.DuplicateCount);
            var item = Assert.Single(await db.SaleSyncBatchItems.Where(i => i.SaleSyncBatchId == batch.Id).ToListAsync());
            Assert.Equal(clientSaleId, item.ClientSaleId);
            Assert.Equal(SaleSyncOutcomes.Accepted, item.Outcome);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Sync_is_idempotent_for_duplicate_sale_id_without_double_stock_decrement()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "SYNC-DUP", trackStock: true, trackExpiry: false, price: 10m, isTaxable: false);
        await AdjustStock(owner, product.Id, 5m);

        var clientSaleId = Guid.NewGuid();
        var payload = new
        {
            sales = new[]
            {
                new
                {
                    saleId = clientSaleId,
                    completedAt = DateTimeOffset.UtcNow.AddMinutes(-3),
                    lines = new[]
                    {
                        new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 10m },
                    },
                },
            },
        };

        var first = await owner.PostAsJsonAsync("/api/sales/sync", payload);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await owner.PostAsJsonAsync("/api/sales/sync", payload);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        var body = await second.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(body);
        Assert.Equal(1, body.DuplicateCount);
        Assert.Equal(0, body.AcceptedCount);
        var result = Assert.Single(body.Results);
        Assert.Equal(SaleSyncOutcomes.Duplicate, result.Outcome);
        Assert.NotNull(result.Sale);
        Assert.Equal(clientSaleId, result.Sale.Id);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stock);
        Assert.Equal(4m, Assert.Single(stock).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await db.Sales.CountAsync(s => s.Id == clientSaleId));
            Assert.Equal(2, await db.SaleSyncBatches.CountAsync());
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Sync_mixed_batch_accepts_one_and_rejects_insufficient_stock()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "SYNC-MIX", trackStock: true, trackExpiry: false, price: 10m, isTaxable: false);
        await AdjustStock(owner, product.Id, 2m);

        var acceptId = Guid.NewGuid();
        var rejectId = Guid.NewGuid();

        var response = await owner.PostAsJsonAsync("/api/sales/sync", new
        {
            sales = new[]
            {
                new
                {
                    saleId = acceptId,
                    completedAt = DateTimeOffset.UtcNow.AddMinutes(-2),
                    lines = new[]
                    {
                        new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 10m },
                    },
                },
                new
                {
                    saleId = rejectId,
                    completedAt = DateTimeOffset.UtcNow.AddMinutes(-1),
                    lines = new[]
                    {
                        new { productId = product.Id, productVariantId = (Guid?)null, quantity = 5m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 50m },
                    },
                },
            },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(body);
        Assert.Equal(2, body.RequestedCount);
        Assert.Equal(1, body.AcceptedCount);
        Assert.Equal(1, body.RejectedCount);

        var accepted = Assert.Single(body.Results, r => r.SaleId == acceptId);
        Assert.Equal(SaleSyncOutcomes.Accepted, accepted.Outcome);
        Assert.NotNull(accepted.Sale);

        var rejected = Assert.Single(body.Results, r => r.SaleId == rejectId);
        Assert.Equal(SaleSyncOutcomes.Rejected, rejected.Outcome);
        Assert.Equal("stock.insufficient", rejected.ErrorCode);
        Assert.Null(rejected.Sale);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stock);
        Assert.Equal(1m, Assert.Single(stock).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(0, await db.Sales.CountAsync(s => s.Id == rejectId));
            Assert.Equal(1, await db.Sales.CountAsync(s => s.Id == acceptId));
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Sync_rejects_insufficient_stock_without_persisting_sale_or_changing_stock()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "SYNC-LOW", trackStock: true, trackExpiry: false, price: 10m, isTaxable: false);
        await AdjustStock(owner, product.Id, 1m);

        var clientSaleId = Guid.NewGuid();
        var response = await owner.PostAsJsonAsync("/api/sales/sync", new
        {
            sales = new[]
            {
                new
                {
                    saleId = clientSaleId,
                    completedAt = DateTimeOffset.UtcNow.AddMinutes(-5),
                    lines = new[]
                    {
                        new { productId = product.Id, productVariantId = (Guid?)null, quantity = 3m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 30m },
                    },
                },
            },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(body);
        Assert.Equal(1, body.RequestedCount);
        Assert.Equal(0, body.AcceptedCount);
        Assert.Equal(1, body.RejectedCount);
        Assert.Equal(0, body.DuplicateCount);

        var result = Assert.Single(body.Results);
        Assert.Equal(clientSaleId, result.SaleId);
        Assert.Equal(SaleSyncOutcomes.Rejected, result.Outcome);
        Assert.Equal("stock.insufficient", result.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
        Assert.Null(result.Sale);

        var stock = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stock);
        Assert.Equal(1m, Assert.Single(stock).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(0, await db.Sales.CountAsync(s => s.Id == clientSaleId));
            var batch = await db.SaleSyncBatches.SingleAsync(b => b.Id == body.BatchId);
            Assert.Equal(1, batch.RejectedCount);
            var item = Assert.Single(await db.SaleSyncBatchItems.Where(i => i.SaleSyncBatchId == batch.Id).ToListAsync());
            Assert.Equal(SaleSyncOutcomes.Rejected, item.Outcome);
            Assert.Equal("stock.insufficient", item.ErrorCode);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Sync_rejects_unknown_product_without_persisting_sale()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var unknownProductId = Guid.NewGuid();
        var clientSaleId = Guid.NewGuid();
        var response = await owner.PostAsJsonAsync("/api/sales/sync", new
        {
            sales = new[]
            {
                new
                {
                    saleId = clientSaleId,
                    completedAt = DateTimeOffset.UtcNow.AddMinutes(-4),
                    lines = new[]
                    {
                        new { productId = unknownProductId, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 10m },
                    },
                },
            },
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(body);
        Assert.Equal(1, body.RejectedCount);
        Assert.Equal(0, body.AcceptedCount);

        var result = Assert.Single(body.Results);
        Assert.Equal(clientSaleId, result.SaleId);
        Assert.Equal(SaleSyncOutcomes.Rejected, result.Outcome);
        Assert.Equal("product.not_found", result.ErrorCode);
        Assert.False(string.IsNullOrWhiteSpace(result.ErrorMessage));
        Assert.Null(result.Sale);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(0, await db.Sales.CountAsync(s => s.Id == clientSaleId));
            var batch = await db.SaleSyncBatches.SingleAsync(b => b.Id == body.BatchId);
            Assert.Equal(1, batch.RejectedCount);
            var item = Assert.Single(await db.SaleSyncBatchItems.Where(i => i.SaleSyncBatchId == batch.Id).ToListAsync());
            Assert.Equal("product.not_found", item.ErrorCode);
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Offline_to_online_reject_then_retry_accepts_same_sale_id_after_stock_fix()
    {
        // Flow C: reject stays local for fix/retry; same client SaleId then accepts once.
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "SYNC-RETRY", trackStock: true, trackExpiry: false, price: 10m, isTaxable: false);
        await AdjustStock(owner, product.Id, 1m);

        var clientSaleId = Guid.NewGuid();
        var completedAt = DateTimeOffset.UtcNow.AddMinutes(-8);
        var payload = new
        {
            sales = new[]
            {
                new
                {
                    saleId = clientSaleId,
                    completedAt,
                    lines = new[]
                    {
                        new { productId = product.Id, productVariantId = (Guid?)null, quantity = 2m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 20m },
                    },
                },
            },
        };

        var rejected = await owner.PostAsJsonAsync("/api/sales/sync", payload);
        Assert.Equal(HttpStatusCode.OK, rejected.StatusCode);
        var rejectBody = await rejected.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(rejectBody);
        Assert.Equal(1, rejectBody.RejectedCount);
        Assert.Equal(0, rejectBody.AcceptedCount);
        Assert.Equal(SaleSyncOutcomes.Rejected, Assert.Single(rejectBody.Results).Outcome);

        var stockAfterReject = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stockAfterReject);
        Assert.Equal(1m, Assert.Single(stockAfterReject).QuantityOnHand);

        await AdjustStock(owner, product.Id, 5m);

        var accepted = await owner.PostAsJsonAsync("/api/sales/sync", payload);
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        var acceptBody = await accepted.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(acceptBody);
        Assert.Equal(1, acceptBody.AcceptedCount);
        Assert.Equal(0, acceptBody.RejectedCount);
        Assert.Equal(0, acceptBody.DuplicateCount);
        var result = Assert.Single(acceptBody.Results);
        Assert.Equal(SaleSyncOutcomes.Accepted, result.Outcome);
        Assert.Equal(clientSaleId, result.Sale!.Id);
        Assert.Equal(completedAt, result.Sale.CompletedAt);

        var stockAfterAccept = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stockAfterAccept);
        Assert.Equal(4m, Assert.Single(stockAfterAccept).QuantityOnHand);

        var again = await owner.PostAsJsonAsync("/api/sales/sync", payload);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var againBody = await again.Content.ReadFromJsonAsync<SyncSalesBody>();
        Assert.NotNull(againBody);
        Assert.Equal(1, againBody.DuplicateCount);
        Assert.Equal(SaleSyncOutcomes.Duplicate, Assert.Single(againBody.Results).Outcome);

        var stockAfterDup = await owner.GetFromJsonAsync<List<StockItemBody>>("/api/inventory/stock");
        Assert.NotNull(stockAfterDup);
        Assert.Equal(4m, Assert.Single(stockAfterDup).QuantityOnHand);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(1, await db.Sales.CountAsync(s => s.Id == clientSaleId));
            Assert.Equal(3, await db.SaleSyncBatches.CountAsync());
        }

        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Sync_rejects_inactive_branch()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var product = await CreateProduct(owner, "SYNC-BR", trackStock: true, trackExpiry: false, price: 10m, isTaxable: false);
        await AdjustStock(owner, product.Id, 5m);

        var deactivate = await owner.PutAsJsonAsync($"/api/org/branches/{branchId}", new
        {
            name = "Main",
            code = "MAIN",
            isActive = false,
        });
        Assert.Equal(HttpStatusCode.OK, deactivate.StatusCode);

        var clientSaleId = Guid.NewGuid();
        var response = await owner.PostAsJsonAsync("/api/sales/sync", new
        {
            sales = new[]
            {
                new
                {
                    saleId = clientSaleId,
                    completedAt = DateTimeOffset.UtcNow.AddMinutes(-2),
                    lines = new[]
                    {
                        new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
                    },
                    payments = new[]
                    {
                        new { method = PaymentMethods.Cash, amount = 10m },
                    },
                },
            },
        });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>();
        Assert.NotNull(problem);
        Assert.Equal("branch.inactive", problem.Code);

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.Equal(0, await db.Sales.CountAsync(s => s.Id == clientSaleId));
            Assert.Equal(0, await db.SaleSyncBatches.CountAsync());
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
        Guid? CustomerId,
        string Status,
        decimal Subtotal,
        decimal TaxTotal,
        decimal GrandTotal,
        string TaxLabel,
        decimal TaxPercent,
        DateTimeOffset CompletedAt,
        List<SaleLineBody> Lines,
        List<SalePaymentBody> Payments);

    private sealed record SyncSaleResultBody(
        Guid SaleId,
        string Outcome,
        string? ErrorCode,
        string? ErrorMessage,
        SaleBody? Sale);

    private sealed record SyncSalesBody(
        Guid BatchId,
        int RequestedCount,
        int AcceptedCount,
        int DuplicateCount,
        int RejectedCount,
        List<SyncSaleResultBody> Results);

    private sealed record ProblemBody(string? Detail, string? Code);
}
