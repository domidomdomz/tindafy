using System.Net;
using System.Net.Http.Json;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class ProductsTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public ProductsTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Inventory_can_create_get_update_product_with_flags_and_prices()
    {
        var (owner, _) = await RegisterOwner();
        var email = await CreateUser(owner, "Inventory");
        var inventory = await Login(email);

        var created = await inventory.PostAsJsonAsync("/api/products", new
        {
            name = "Paracetamol 500mg",
            sku = "PARA-500",
            barcode = "4801234567890",
            price = 12.5m,
            cost = 8.25m,
            trackStock = true,
            trackExpiry = true,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var product = await created.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);
        Assert.Equal("Paracetamol 500mg", product.Name);
        Assert.Equal("PARA-500", product.Sku);
        Assert.Equal("4801234567890", product.Barcode);
        Assert.Equal(12.5m, product.Price);
        Assert.Equal(8.25m, product.Cost);
        Assert.True(product.TrackStock);
        Assert.True(product.TrackExpiry);
        Assert.True(product.IsTaxable);
        Assert.True(product.IsActive);
        Assert.Empty(product.Variants);

        var got = await inventory.GetFromJsonAsync<ProductBody>($"/api/products/{product.Id}");
        Assert.NotNull(got);
        Assert.Equal(product.Id, got.Id);

        var updated = await inventory.PutAsJsonAsync($"/api/products/{product.Id}", new
        {
            name = "Paracetamol 500mg Caplet",
            sku = "PARA-500",
            barcode = "4801234567890",
            price = 13m,
            cost = 8.5m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = false,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var after = await updated.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(after);
        Assert.Equal("Paracetamol 500mg Caplet", after.Name);
        Assert.Equal(13m, after.Price);
        Assert.False(after.TrackExpiry);
        Assert.False(after.IsTaxable);
    }

    [Fact]
    public async Task Search_matches_name_sku_and_barcode()
    {
        var (owner, _) = await RegisterOwner();

        await owner.PostAsJsonAsync("/api/products", new
        {
            name = "Green Tea",
            sku = "TEA-GRN",
            barcode = "1111111111111",
            price = 50m,
            cost = 30m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        await owner.PostAsJsonAsync("/api/products", new
        {
            name = "Black Coffee",
            sku = "COF-BLK",
            barcode = "2222222222222",
            price = 40m,
            cost = 20m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });

        var byName = await owner.GetFromJsonAsync<List<ProductSummaryBody>>("/api/products?q=green");
        Assert.NotNull(byName);
        Assert.Equal("TEA-GRN", Assert.Single(byName).Sku);

        var bySku = await owner.GetFromJsonAsync<List<ProductSummaryBody>>("/api/products?q=COF-BLK");
        Assert.NotNull(bySku);
        Assert.Equal("Black Coffee", Assert.Single(bySku).Name);

        var byBarcode = await owner.GetFromJsonAsync<List<ProductSummaryBody>>("/api/products?q=1111111111111");
        Assert.NotNull(byBarcode);
        Assert.Equal("Green Tea", Assert.Single(byBarcode).Name);
    }

    [Fact]
    public async Task Variants_can_be_created_and_updated_and_searched_by_sku()
    {
        var (owner, _) = await RegisterOwner();
        var create = await owner.PostAsJsonAsync("/api/products", new
        {
            name = "T-Shirt",
            sku = "TSHIRT",
            barcode = (string?)null,
            price = 299m,
            cost = 150m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        var product = await create.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);

        var variantCreate = await owner.PostAsJsonAsync($"/api/products/{product.Id}/variants", new
        {
            name = "Large",
            sku = "TSHIRT-L",
            barcode = "3333333333333",
            price = 319m,
            cost = 160m,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, variantCreate.StatusCode);
        var variant = await variantCreate.Content.ReadFromJsonAsync<VariantBody>();
        Assert.NotNull(variant);
        Assert.Equal("Large", variant.Name);
        Assert.Equal("TSHIRT-L", variant.Sku);
        Assert.Equal(319m, variant.Price);

        var variantUpdate = await owner.PutAsJsonAsync($"/api/products/{product.Id}/variants/{variant.Id}", new
        {
            name = "Large / XL fit",
            sku = "TSHIRT-L",
            barcode = "3333333333333",
            price = 329m,
            cost = 165m,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.OK, variantUpdate.StatusCode);

        var detail = await owner.GetFromJsonAsync<ProductBody>($"/api/products/{product.Id}");
        Assert.NotNull(detail);
        var listed = Assert.Single(detail.Variants);
        Assert.Equal("Large / XL fit", listed.Name);
        Assert.Equal(329m, listed.Price);

        var search = await owner.GetFromJsonAsync<List<ProductSummaryBody>>("/api/products?q=TSHIRT-L");
        Assert.NotNull(search);
        Assert.Equal(product.Id, Assert.Single(search).Id);
    }

    [Fact]
    public async Task Duplicate_sku_returns_409_and_track_expiry_requires_track_stock()
    {
        var (owner, _) = await RegisterOwner();
        var first = await owner.PostAsJsonAsync("/api/products", new
        {
            name = "Item A",
            sku = "DUP-1",
            barcode = (string?)null,
            price = 10m,
            cost = 5m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var dup = await owner.PostAsJsonAsync("/api/products", new
        {
            name = "Item B",
            sku = "DUP-1",
            barcode = (string?)null,
            price = 11m,
            cost = 6m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Conflict, dup.StatusCode);

        var badFlags = await owner.PostAsJsonAsync("/api/products", new
        {
            name = "Expiry without stock",
            sku = "EXP-NO-STOCK",
            barcode = (string?)null,
            price = 10m,
            cost = 5m,
            trackStock = false,
            trackExpiry = true,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.BadRequest, badFlags.StatusCode);
    }

    [Fact]
    public async Task Cashier_can_list_but_not_mutate_products()
    {
        var (owner, _) = await RegisterOwner();
        await owner.PostAsJsonAsync("/api/products", new
        {
            name = "Visible",
            sku = "VIS-1",
            barcode = (string?)null,
            price = 10m,
            cost = 5m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });

        var email = await CreateUser(owner, "Cashier");
        var cashier = await Login(email);

        var list = await cashier.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.OK, list.StatusCode);

        var create = await cashier.PostAsJsonAsync("/api/products", new
        {
            name = "Nope",
            sku = "NOPE",
            barcode = (string?)null,
            price = 1m,
            cost = 1m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        Assert.Equal(HttpStatusCode.Forbidden, create.StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_product_access_returns_404()
    {
        var (ownerA, _) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();

        var created = await ownerA.PostAsJsonAsync("/api/products", new
        {
            name = "Secret",
            sku = "SEC-1",
            barcode = "9999999999999",
            price = 10m,
            cost = 5m,
            trackStock = true,
            trackExpiry = false,
            isTaxable = true,
            isActive = true,
        });
        var product = await created.Content.ReadFromJsonAsync<ProductBody>();
        Assert.NotNull(product);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/products/{product.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.PutAsJsonAsync($"/api/products/{product.Id}", new
            {
                name = "Hacked",
                sku = "SEC-1",
                barcode = "9999999999999",
                price = 1m,
                cost = 1m,
                trackStock = true,
                trackExpiry = false,
                isTaxable = true,
                isActive = true,
            })).StatusCode);

        var listB = await ownerB.GetFromJsonAsync<List<ProductSummaryBody>>("/api/products?q=Secret");
        Assert.NotNull(listB);
        Assert.Empty(listB);

        Assert.Equal(HttpStatusCode.NotFound,
            (await ownerB.GetAsync($"/api/products/{Guid.NewGuid()}")).StatusCode);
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

    private sealed record MeBody(Guid UserId, Guid OrganizationId, string Email, string Role, bool IsDemo, Guid? BranchId);

    private sealed record ProductSummaryBody(
        Guid Id, string Name, string Sku, string? Barcode, decimal Price, bool TrackStock, bool TrackExpiry, bool IsActive);

    private sealed record VariantBody(
        Guid Id, string Name, string Sku, string? Barcode, decimal Price, decimal Cost, bool IsActive);

    private sealed record ProductBody(
        Guid Id,
        string Name,
        string Sku,
        string? Barcode,
        decimal Price,
        decimal Cost,
        bool TrackStock,
        bool TrackExpiry,
        bool IsTaxable,
        bool IsActive,
        List<VariantBody> Variants);
}
