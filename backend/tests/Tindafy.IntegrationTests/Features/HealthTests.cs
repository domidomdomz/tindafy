using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class HealthTests(TindafyWebAppFactory factory) : IClassFixture<TindafyWebAppFactory>
{
    [Fact]
    public async Task Health_returns_ok()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<Dictionary<string, string>>();
        Assert.Equal("ok", body!["status"]);
    }

    [Fact]
    public async Task Ready_returns_ok_when_database_reachable()
    {
        var client = factory.CreateClient();
        var response = await client.GetAsync("/api/health/ready");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Branch_queries_never_leak_across_tenants()
    {
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();

        await SeedAsync(orgA, "Org A", "Branch A");
        await SeedAsync(orgB, "Org B", "Branch B");

        factory.TenantContext.OrganizationId = orgB;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var names = db.Branches.Select(b => b.Name).ToList();
        Assert.Equal(["Branch B"], names);

        factory.TenantContext.OrganizationId = null;
        using var scope2 = factory.Services.CreateScope();
        var db2 = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Empty(db2.Branches.ToList());
        factory.TenantContext.OrganizationId = null;
    }

    [Fact]
    public async Task Modifying_another_tenants_row_is_rejected()
    {
        var orgA = Guid.NewGuid();
        var orgB = Guid.NewGuid();
        await SeedAsync(orgA, "Org A2", "Branch A2");

        factory.TenantContext.OrganizationId = orgA;
        Branch branch;
        using (var scope = factory.Services.CreateScope())
        {
            branch = scope.ServiceProvider.GetRequiredService<AppDbContext>().Branches.Single();
        }

        factory.TenantContext.OrganizationId = orgB;
        using var scope2 = factory.Services.CreateScope();
        var db = scope2.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Branches.Update(branch);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        factory.TenantContext.OrganizationId = null;
    }

    private async Task SeedAsync(Guid orgId, string orgName, string branchName)
    {
        factory.TenantContext.OrganizationId = null;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Organizations.Add(new Organization { Id = orgId, Name = orgName });
        await db.SaveChangesAsync();

        factory.TenantContext.OrganizationId = orgId;
        db.Branches.Add(new Branch { Name = branchName, Code = "MAIN" });
        await db.SaveChangesAsync();
        factory.TenantContext.OrganizationId = null;
    }
}
