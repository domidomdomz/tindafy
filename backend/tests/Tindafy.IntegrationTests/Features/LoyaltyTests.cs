using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class LoyaltyTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public LoyaltyTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Earn_and_redeem_require_loyalty_enabled()
    {
        var (owner, _) = await RegisterOwner();
        var customer = await CreateCustomer(owner, "No Loyalty Yet");

        var earn = await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/earn", new
        {
            points = 10m,
            note = "Welcome",
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, earn.StatusCode);

        var redeem = await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/redeem", new
        {
            points = 5m,
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, redeem.StatusCode);
    }

    [Fact]
    public async Task Earn_redeem_and_get_ledger_when_enabled()
    {
        var (owner, _) = await RegisterOwner();
        await EnableLoyalty(owner);
        var customer = await CreateCustomer(owner, "Loyal Shopper");

        var earn = await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/earn", new
        {
            points = 100m,
            note = "Promo",
        });
        Assert.Equal(HttpStatusCode.OK, earn.StatusCode);
        var afterEarn = await earn.Content.ReadFromJsonAsync<LoyaltyAccountBody>();
        Assert.NotNull(afterEarn);
        Assert.Equal(100m, afterEarn.Balance);
        Assert.Equal(1.00m, afterEarn.BalanceCurrencyValue);

        var redeem = await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/redeem", new
        {
            points = 40m,
            note = "Reward",
        });
        Assert.Equal(HttpStatusCode.OK, redeem.StatusCode);
        var afterRedeem = await redeem.Content.ReadFromJsonAsync<LoyaltyAccountBody>();
        Assert.NotNull(afterRedeem);
        Assert.Equal(60m, afterRedeem.Balance);
        Assert.Equal(0.60m, afterRedeem.BalanceCurrencyValue);

        var account = await owner.GetFromJsonAsync<LoyaltyAccountBody>($"/api/customers/{customer.Id}/loyalty");
        Assert.NotNull(account);
        Assert.Equal(60m, account.Balance);
        Assert.Equal(2, account.Entries.Count);
        Assert.Equal(LoyaltyEntryTypes.Redeem, account.Entries[0].EntryType);
        Assert.Equal(40m, account.Entries[0].Points);
        Assert.Equal(LoyaltyEntryTypes.Earn, account.Entries[1].EntryType);
        Assert.Equal(100m, account.Entries[1].Points);
    }

    [Fact]
    public async Task Redeem_rejects_insufficient_balance()
    {
        var (owner, _) = await RegisterOwner();
        await EnableLoyalty(owner);
        var customer = await CreateCustomer(owner, "Low Balance");

        await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/earn", new { points = 5m });
        var redeem = await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/redeem", new
        {
            points = 10m,
        });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, redeem.StatusCode);
    }

    [Fact]
    public async Task Inventory_cannot_mutate_loyalty_but_can_read()
    {
        var (owner, _) = await RegisterOwner();
        await EnableLoyalty(owner);
        var customer = await CreateCustomer(owner, "Read Only Points");
        await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/earn", new { points = 20m });

        var email = await CreateUser(owner, "Inventory");
        var inventory = await Login(email);

        Assert.Equal(HttpStatusCode.OK,
            (await inventory.GetAsync($"/api/customers/{customer.Id}/loyalty")).StatusCode);

        var earn = await inventory.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/earn", new { points = 1m });
        Assert.Equal(HttpStatusCode.Forbidden, earn.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_loyalty_returns_404()
    {
        var (ownerA, _) = await RegisterOwner();
        await EnableLoyalty(ownerA);
        var customerA = await CreateCustomer(ownerA, "Tenant A");

        var (ownerB, _) = await RegisterOwner();
        await EnableLoyalty(ownerB);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/customers/{customerA.Id}/loyalty")).StatusCode);

        var earn = await ownerB.PostAsJsonAsync($"/api/customers/{customerA.Id}/loyalty/earn", new { points = 1m });
        Assert.Equal(HttpStatusCode.NotFound, earn.StatusCode);
    }

    [Fact]
    public async Task Owner_can_configure_loyalty_rates()
    {
        var (owner, _) = await RegisterOwner();

        var before = await owner.GetFromJsonAsync<SettingsBody>("/api/org/settings");
        Assert.NotNull(before);
        Assert.Equal(1m, before.LoyaltyPointsPerCurrencyUnit);
        Assert.Equal(0.01m, before.LoyaltyCurrencyPerPoint);

        var put = await owner.PutAsJsonAsync("/api/org/settings", new
        {
            loyaltyEnabled = true,
            loyaltyPointsPerCurrencyUnit = 0.5m,
            loyaltyCurrencyPerPoint = 0.02m,
        });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var after = await owner.GetFromJsonAsync<SettingsBody>("/api/org/settings");
        Assert.NotNull(after);
        Assert.True(after.LoyaltyEnabled);
        Assert.Equal(0.5m, after.LoyaltyPointsPerCurrencyUnit);
        Assert.Equal(0.02m, after.LoyaltyCurrencyPerPoint);
    }

    [Fact]
    public async Task Linked_sale_auto_earns_points_when_loyalty_enabled()
    {
        var (owner, orgId) = await RegisterOwner();
        await EnableLoyalty(owner);
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var customer = await CreateCustomer(owner, "Checkout Earn");
        var product = await CreateProduct(owner, "LOY-EARN-1", price: 100m);
        await AdjustStock(owner, product.Id, 5m);

        var sale = await owner.PostAsJsonAsync("/api/sales", new
        {
            customerId = customer.Id,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[] { new { method = PaymentMethods.Cash, amount = 100m } },
        });
        Assert.Equal(HttpStatusCode.Created, sale.StatusCode);

        var account = await owner.GetFromJsonAsync<LoyaltyAccountBody>($"/api/customers/{customer.Id}/loyalty");
        Assert.NotNull(account);
        Assert.Equal(100m, account.Balance);
        Assert.Equal(LoyaltyEntryTypes.Earn, Assert.Single(account.Entries).EntryType);
    }

    [Fact]
    public async Task Sale_can_redeem_points_as_loyalty_payment()
    {
        var (owner, orgId) = await RegisterOwner();
        await EnableLoyalty(owner);
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var customer = await CreateCustomer(owner, "Checkout Redeem");
        await owner.PostAsJsonAsync($"/api/customers/{customer.Id}/loyalty/earn", new { points = 100m });

        var product = await CreateProduct(owner, "LOY-RED-1", price: 50m);
        await AdjustStock(owner, product.Id, 5m);

        // 100 points × 0.01 = ₱1.00 Loyalty payment; remainder cash
        var sale = await owner.PostAsJsonAsync("/api/sales", new
        {
            customerId = customer.Id,
            loyaltyPointsToRedeem = 100m,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[]
            {
                new { method = PaymentMethods.Loyalty, amount = 1.00m },
                new { method = PaymentMethods.Cash, amount = 49.00m },
            },
        });
        Assert.Equal(HttpStatusCode.Created, sale.StatusCode);

        var account = await owner.GetFromJsonAsync<LoyaltyAccountBody>($"/api/customers/{customer.Id}/loyalty");
        Assert.NotNull(account);
        // Started 100, redeemed 100 at checkout, then earned floor(50*1)=50
        Assert.Equal(50m, account.Balance);
    }

    [Fact]
    public async Task Void_reverses_loyalty_entries_for_sale()
    {
        var (owner, orgId) = await RegisterOwner();
        await EnableLoyalty(owner);
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var customer = await CreateCustomer(owner, "Void Reverse");
        var product = await CreateProduct(owner, "LOY-VOID-1", price: 80m);
        await AdjustStock(owner, product.Id, 5m);

        var saleResponse = await owner.PostAsJsonAsync("/api/sales", new
        {
            customerId = customer.Id,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[] { new { method = PaymentMethods.Cash, amount = 80m } },
        });
        Assert.Equal(HttpStatusCode.Created, saleResponse.StatusCode);
        var sale = await saleResponse.Content.ReadFromJsonAsync<SaleBody>();
        Assert.NotNull(sale);

        var beforeVoid = await owner.GetFromJsonAsync<LoyaltyAccountBody>($"/api/customers/{customer.Id}/loyalty");
        Assert.NotNull(beforeVoid);
        Assert.Equal(80m, beforeVoid.Balance);

        var voided = await owner.PostAsync($"/api/sales/{sale.Id}/void", null);
        Assert.Equal(HttpStatusCode.OK, voided.StatusCode);

        var afterVoid = await owner.GetFromJsonAsync<LoyaltyAccountBody>($"/api/customers/{customer.Id}/loyalty");
        Assert.NotNull(afterVoid);
        Assert.Equal(0m, afterVoid.Balance);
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

    private async Task EnableLoyalty(HttpClient owner)
    {
        var put = await owner.PutAsJsonAsync("/api/org/settings", new { loyaltyEnabled = true });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
    }

    private static async Task<CustomerBody> CreateCustomer(HttpClient client, string name)
    {
        var response = await client.PostAsJsonAsync("/api/customers", new { name, isActive = true });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var customer = await response.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);
        return customer;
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

    private async Task SelectBranch(HttpClient client, Guid branchId)
    {
        var response = await client.PostAsJsonAsync("/api/auth/select-branch", new { branchId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<ProductBody> CreateProduct(HttpClient client, string sku, decimal price = 50m)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Loyalty Product " + sku,
            sku,
            barcode = (string?)null,
            price,
            cost = 5m,
            trackStock = true,
            trackExpiry = false,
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

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record CustomerBody(Guid Id, string Name, string? Phone, string? Notes, bool IsActive);

    private sealed record ProductBody(Guid Id, string Name, string Sku);

    private sealed record SaleBody(Guid Id);

    private sealed record LoyaltyLedgerEntryBody(
        Guid Id,
        string EntryType,
        decimal Points,
        decimal BalanceAfter,
        Guid? SaleId,
        string? Note,
        DateTimeOffset CreatedAt);

    private sealed record LoyaltyAccountBody(
        Guid CustomerId,
        decimal Balance,
        decimal BalanceCurrencyValue,
        IReadOnlyList<LoyaltyLedgerEntryBody> Entries);

    private sealed record SettingsBody(
        string Name,
        string CurrencyCode,
        bool LoyaltyEnabled,
        decimal LoyaltyPointsPerCurrencyUnit,
        decimal LoyaltyCurrencyPerPoint);
}
