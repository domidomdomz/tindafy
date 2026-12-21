using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class SuppliersTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public SuppliersTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Inventory_can_create_get_update_supplier()
    {
        var (owner, _) = await RegisterOwner();
        var email = await CreateUser(owner, "Inventory");
        var inventory = await Login(email);

        var created = await inventory.PostAsJsonAsync("/api/suppliers", new
        {
            name = "Metro Drug Dist.",
            phone = "+63 2 8123 4567",
            email = "orders@metrodrug.ph",
            address = "Quezon City",
            notes = "Net 30",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var supplier = await created.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(supplier);
        Assert.Equal("Metro Drug Dist.", supplier.Name);
        Assert.Equal("+63 2 8123 4567", supplier.Phone);
        Assert.Equal("orders@metrodrug.ph", supplier.Email);
        Assert.Equal("Quezon City", supplier.Address);
        Assert.Equal("Net 30", supplier.Notes);
        Assert.True(supplier.IsActive);

        var got = await inventory.GetFromJsonAsync<SupplierBody>($"/api/suppliers/{supplier.Id}");
        Assert.NotNull(got);
        Assert.Equal(supplier.Id, got.Id);

        var updated = await inventory.PutAsJsonAsync($"/api/suppliers/{supplier.Id}", new
        {
            name = "Metro Drug Distribution",
            phone = "+63 2 8123 9999",
            email = "purchasing@metrodrug.ph",
            address = "Makati",
            notes = "Net 15",
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = await updated.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(after);
        Assert.Equal("Metro Drug Distribution", after.Name);
        Assert.Equal("Makati", after.Address);
        Assert.Equal("Net 15", after.Notes);
    }

    [Fact]
    public async Task Search_matches_name_phone_and_email()
    {
        var (owner, _) = await RegisterOwner();

        await owner.PostAsJsonAsync("/api/suppliers", new
        {
            name = "Green Valley Supply",
            phone = "09171230001",
            email = "green@valley.ph",
        });
        await owner.PostAsJsonAsync("/api/suppliers", new
        {
            name = "Blue Ocean Traders",
            phone = "09181230002",
            email = "blue@ocean.ph",
        });

        var byName = await owner.GetFromJsonAsync<List<SupplierBody>>("/api/suppliers?q=green");
        Assert.NotNull(byName);
        Assert.Equal("Green Valley Supply", Assert.Single(byName).Name);

        var byPhone = await owner.GetFromJsonAsync<List<SupplierBody>>("/api/suppliers?q=09181230002");
        Assert.NotNull(byPhone);
        Assert.Equal("Blue Ocean Traders", Assert.Single(byPhone).Name);

        var byEmail = await owner.GetFromJsonAsync<List<SupplierBody>>("/api/suppliers?q=green@valley");
        Assert.NotNull(byEmail);
        Assert.Equal("Green Valley Supply", Assert.Single(byEmail).Name);
    }

    [Fact]
    public async Task Delete_hard_removes_unreferenced_supplier()
    {
        var (owner, _) = await RegisterOwner();
        var created = await owner.PostAsJsonAsync("/api/suppliers", new { name = "Temp Supplier" });
        var supplier = await created.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(supplier);

        var deleted = await owner.DeleteAsync($"/api/suppliers/{supplier.Id}");
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);

        Assert.Equal(HttpStatusCode.NotFound,
            (await owner.GetAsync($"/api/suppliers/{supplier.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_soft_deactivates_when_referenced_by_purchase_order()
    {
        var (owner, orgId) = await RegisterOwner();
        var created = await owner.PostAsJsonAsync("/api/suppliers", new { name = "Referenced Supplier" });
        var supplier = await created.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(supplier);

        var branchId = await GetMainBranchId(orgId);
        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.PurchaseOrders.Add(new PurchaseOrder
            {
                OrganizationId = orgId,
                SupplierId = supplier.Id,
                BranchId = branchId,
                Number = "PO-TEST-0001",
                Status = "Draft",
            });
            await db.SaveChangesAsync();
        }
        factory.TenantContext.OrganizationId = null;

        var deleted = await owner.DeleteAsync($"/api/suppliers/{supplier.Id}");
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        var after = await deleted.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(after);
        Assert.False(after.IsActive);

        var got = await owner.GetFromJsonAsync<SupplierBody>($"/api/suppliers/{supplier.Id}");
        Assert.NotNull(got);
        Assert.False(got.IsActive);
        Assert.Equal("Referenced Supplier", got.Name);
    }

    [Fact]
    public async Task Cashier_can_list_but_not_mutate_suppliers()
    {
        var (owner, _) = await RegisterOwner();
        await owner.PostAsJsonAsync("/api/suppliers", new { name = "Visible Supplier" });

        var email = await CreateUser(owner, "Cashier");
        var cashier = await Login(email);

        var list = await cashier.GetAsync("/api/suppliers");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var create = await cashier.PostAsJsonAsync("/api/suppliers", new { name = "Nope" });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_supplier_access_returns_404()
    {
        var (ownerA, _) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();

        var created = await ownerA.PostAsJsonAsync("/api/suppliers", new
        {
            name = "Secret Supplier",
            email = "secret@supplier.ph",
        });
        var supplier = await created.Content.ReadFromJsonAsync<SupplierBody>();
        Assert.NotNull(supplier);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/suppliers/{supplier.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PutAsJsonAsync($"/api/suppliers/{supplier.Id}", new
            {
                name = "Hacked",
                isActive = true,
            })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.DeleteAsync($"/api/suppliers/{supplier.Id}")).StatusCode);

        var listB = await ownerB.GetFromJsonAsync<List<SupplierBody>>("/api/suppliers?q=Secret");
        Assert.NotNull(listB);
        Assert.Empty(listB);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/suppliers/{Guid.NewGuid()}")).StatusCode);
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

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record SupplierBody(
        Guid Id,
        string Name,
        string? Phone,
        string? Email,
        string? Address,
        string? Notes,
        bool IsActive);
}
