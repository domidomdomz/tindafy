using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Domain.Pos;
using Tindafy.Api.Persistence;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class CustomersTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public CustomersTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Crm_roles_can_create_get_update_customer()
    {
        var (owner, _) = await RegisterOwner();
        var email = await CreateUser(owner, "Cashier");
        var cashier = await Login(email);

        var created = await cashier.PostAsJsonAsync("/api/customers", new
        {
            name = "Ana Reyes",
            phone = "+63 917 111 2222",
            notes = "Prefers SMS",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var customer = await created.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);
        Assert.Equal("Ana Reyes", customer.Name);
        Assert.Equal("+63 917 111 2222", customer.Phone);
        Assert.Equal("Prefers SMS", customer.Notes);
        Assert.True(customer.IsActive);

        var got = await cashier.GetFromJsonAsync<CustomerBody>($"/api/customers/{customer.Id}");
        Assert.NotNull(got);
        Assert.Equal(customer.Id, got.Id);

        var updated = await cashier.PutAsJsonAsync($"/api/customers/{customer.Id}", new
        {
            name = "Ana R. Reyes",
            phone = "+63 917 999 8888",
            notes = "Courtesy follow-up",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = await updated.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(after);
        Assert.Equal("Ana R. Reyes", after.Name);
        Assert.Equal("+63 917 999 8888", after.Phone);
        Assert.Equal("Courtesy follow-up", after.Notes);
    }

    [Fact]
    public async Task Search_matches_name_and_phone()
    {
        var (owner, _) = await RegisterOwner();

        await owner.PostAsJsonAsync("/api/customers", new
        {
            name = "Green Valley Shopper",
            phone = "09171230001",
        });
        await owner.PostAsJsonAsync("/api/customers", new
        {
            name = "Blue Ocean Buyer",
            phone = "09181230002",
        });

        var byName = await owner.GetFromJsonAsync<List<CustomerBody>>("/api/customers?q=green");
        Assert.NotNull(byName);
        Assert.Equal("Green Valley Shopper", Assert.Single(byName).Name);

        var byPhone = await owner.GetFromJsonAsync<List<CustomerBody>>("/api/customers?q=09181230002");
        Assert.NotNull(byPhone);
        Assert.Equal("Blue Ocean Buyer", Assert.Single(byPhone).Name);
    }

    [Fact]
    public async Task Delete_hard_removes_unreferenced_customer()
    {
        var (owner, _) = await RegisterOwner();
        var created = await owner.PostAsJsonAsync("/api/customers", new { name = "Temp Customer" });
        var customer = await created.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);

        var deleted = await owner.DeleteAsync($"/api/customers/{customer.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound,
            (await owner.GetAsync($"/api/customers/{customer.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_soft_deactivates_when_referenced_by_sale()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var created = await owner.PostAsJsonAsync("/api/customers", new { name = "Referenced Customer" });
        var customer = await created.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);

        var product = await CreateProduct(owner, "CRM-REF-1");
        await AdjustStock(owner, product.Id, 5m);
        var sale = await owner.PostAsJsonAsync("/api/sales", new
        {
            customerId = customer.Id,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[] { new { method = PaymentMethods.Cash, amount = 50m } },
        });
        Assert.Equal(HttpStatusCode.Created, sale.StatusCode);

        var deleted = await owner.DeleteAsync($"/api/customers/{customer.Id}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        var after = await deleted.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(after);
        Assert.False(after.IsActive);

        var got = await owner.GetFromJsonAsync<CustomerBody>($"/api/customers/{customer.Id}");
        Assert.NotNull(got);
        Assert.False(got.IsActive);
    }

    [Fact]
    public async Task Inventory_can_list_but_not_mutate_customers()
    {
        var (owner, _) = await RegisterOwner();
        await owner.PostAsJsonAsync("/api/customers", new { name = "Visible Customer" });

        var email = await CreateUser(owner, "Inventory");
        var inventory = await Login(email);

        var list = await inventory.GetAsync("/api/customers");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var create = await inventory.PostAsJsonAsync("/api/customers", new { name = "Nope" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_customer_access_returns_404()
    {
        var (ownerA, _) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();

        var created = await ownerA.PostAsJsonAsync("/api/customers", new
        {
            name = "Secret Customer",
            phone = "09170000000",
        });
        var customer = await created.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/customers/{customer.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PutAsJsonAsync($"/api/customers/{customer.Id}", new
            {
                name = "Hacked",
                isActive = true,
            })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.DeleteAsync($"/api/customers/{customer.Id}")).StatusCode);

        var listB = await ownerB.GetFromJsonAsync<List<CustomerBody>>("/api/customers?q=Secret");
        Assert.NotNull(listB);
        Assert.Empty(listB);
    }

    [Fact]
    public async Task Lists_sales_history_for_customer()
    {
        var (owner, orgId) = await RegisterOwner();
        var branchId = await GetMainBranchId(orgId);
        await SelectBranch(owner, branchId);

        var created = await owner.PostAsJsonAsync("/api/customers", new { name = "History Customer" });
        var customer = await created.Content.ReadFromJsonAsync<CustomerBody>();
        Assert.NotNull(customer);

        var product = await CreateProduct(owner, "CRM-HIST-1");
        await AdjustStock(owner, product.Id, 5m);

        var saleResponse = await owner.PostAsJsonAsync("/api/sales", new
        {
            customerId = customer.Id,
            lines = new[]
            {
                new { productId = product.Id, productVariantId = (Guid?)null, quantity = 1m, lotId = (Guid?)null },
            },
            payments = new[] { new { method = PaymentMethods.Cash, amount = 50m } },
        });
        Assert.Equal(HttpStatusCode.Created, saleResponse.StatusCode);

        var history = await owner.GetFromJsonAsync<List<CustomerSaleSummaryBody>>(
            $"/api/customers/{customer.Id}/sales");
        Assert.NotNull(history);
        var summary = Assert.Single(history);
        Assert.Equal(50m, summary.GrandTotal);
        Assert.Equal(SaleStatuses.Completed, summary.Status);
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

    private async Task SelectBranch(HttpClient client, Guid branchId)
    {
        var response = await client.PostAsJsonAsync("/api/auth/select-branch", new { branchId });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<ProductBody> CreateProduct(HttpClient client, string sku)
    {
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Hist Product " + sku,
            sku,
            barcode = (string?)null,
            price = 50m,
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

    private sealed record CustomerBody(
        Guid Id,
        string Name,
        string? Phone,
        string? Notes,
        bool IsActive);

    private sealed record CustomerSaleSummaryBody(
        Guid Id,
        Guid BranchId,
        string Status,
        decimal GrandTotal,
        DateTimeOffset CompletedAt);

    private sealed record ProductBody(Guid Id, string Name, string Sku);
}
