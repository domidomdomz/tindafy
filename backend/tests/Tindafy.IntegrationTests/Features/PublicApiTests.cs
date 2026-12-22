using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.Api.Persistence.Seeding;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class PublicApiTests(TindafyWebAppFactory factory) : IClassFixture<TindafyWebAppFactory>
{
    [Fact]
    public async Task Index_lists_public_endpoints()
    {
        var (status, body) = await GetAsync("/api/v1");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains(
            "/api/v1/demo/products",
            body.GetProperty("endpoints").EnumerateArray().Select(e => e.GetString()));
    }

    [Fact]
    public async Task Products_are_searchable_anonymously_and_hide_cost()
    {
        await SeedAsync();
        var (status, body) = await GetAsync("/api/v1/demo/products?limit=2");
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(2, body.GetProperty("items").GetArrayLength());
        Assert.True(body.GetProperty("totalCount").GetInt32() >= 4);

        var item = body.GetProperty("items")[0];
        Assert.False(item.TryGetProperty("cost", out _));
        Assert.Equal("PHP", item.GetProperty("currencyCode").GetString());

        var sku = item.GetProperty("sku").GetString()!;
        var (_, found) = await GetAsync($"/api/v1/demo/products?q={Uri.EscapeDataString(sku)}");
        Assert.Contains(sku, found.GetProperty("items").EnumerateArray().Select(p => p.GetProperty("sku").GetString()));

        var (oneStatus, one) = await GetAsync($"/api/v1/demo/products/{item.GetProperty("id").GetString()}");
        Assert.Equal(HttpStatusCode.OK, oneStatus);
        Assert.Equal(sku, one.GetProperty("sku").GetString());
    }

    [Fact]
    public async Task Products_of_other_organizations_are_never_returned()
    {
        await SeedAsync();
        var org = new Organization { Name = "Private Shop" };
        var secret = new Product { OrganizationId = org.Id, Name = "Private Item", Sku = "PRIVATE-1", Price = 1m };
        factory.TenantContext.OrganizationId = org.Id;
        try
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Organizations.Add(org);
            db.Products.Add(secret);
            await db.SaveChangesAsync();
        }
        finally
        {
            factory.TenantContext.OrganizationId = null;
        }

        var (_, list) = await GetAsync("/api/v1/demo/products?q=PRIVATE-1");
        Assert.Equal(0, list.GetProperty("totalCount").GetInt32());
        var (status, _) = await GetAsync($"/api/v1/demo/products/{secret.Id}");
        Assert.Equal(HttpStatusCode.NotFound, status);
    }

    [Theory]
    [InlineData("/api/v1/demo/products?limit=0", HttpStatusCode.BadRequest)]
    [InlineData("/api/v1/demo/products?limit=51", HttpStatusCode.BadRequest)]
    [InlineData("/api/v1/demo/products?limit=abc", HttpStatusCode.BadRequest)]
    [InlineData("/api/v1/demo/products/00000000-0000-0000-0000-000000000001", HttpStatusCode.NotFound)]
    [InlineData("/api/v1/nope", HttpStatusCode.NotFound)]
    public async Task Errors_are_problem_json_with_code_message_and_resolution(string path, HttpStatusCode expected)
    {
        var (status, body) = await GetAsync(path, "application/problem+json");
        Assert.Equal(expected, status);
        Assert.False(string.IsNullOrEmpty(body.GetProperty("code").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("message").GetString()));
        Assert.False(string.IsNullOrEmpty(body.GetProperty("resolution").GetString()));
    }

    private async Task<(HttpStatusCode Status, JsonElement Body)> GetAsync(
        string path,
        string mediaType = "application/json")
    {
        var response = await factory.CreateClient().GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode || mediaType != "application/json")
        {
            Assert.Equal(mediaType, response.Content.Headers.ContentType?.MediaType);
        }

        using var document = JsonDocument.Parse(text);
        return (response.StatusCode, document.RootElement.Clone());
    }

    private async Task SeedAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DemoOrgSeeder>().EnsureSeededAsync();
    }
}
