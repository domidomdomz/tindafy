using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Common.Email;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.Api.Persistence.Seeding;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class DemoSandboxTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public DemoSandboxTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task EnsureSeeded_creates_demo_org_with_roles_branches_and_sample_data()
    {
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var seeder = scope.ServiceProvider.GetRequiredService<DemoOrgSeeder>();
            await seeder.EnsureSeededAsync();
        }

        factory.TenantContext.OrganizationId = DemoSeedConstants.OrganizationId;
        await using var verify = factory.Services.CreateAsyncScope();
        var db = verify.ServiceProvider.GetRequiredService<AppDbContext>();

        var org = await db.Organizations.SingleAsync(o => o.Id == DemoSeedConstants.OrganizationId);
        Assert.True(org.IsDemo);
        Assert.Equal(DemoSeedConstants.OrganizationName, org.Name);

        var branches = await db.Branches.OrderBy(b => b.Code).ToListAsync();
        Assert.True(branches.Count >= 2);

        var roles = await db.Users.Select(u => u.Role).OrderBy(r => r).ToListAsync();
        Assert.Contains(AuthPolicies.Owner, roles);
        Assert.Contains(AuthPolicies.Manager, roles);
        Assert.Contains(AuthPolicies.Cashier, roles);
        Assert.Contains(AuthPolicies.Inventory, roles);

        Assert.True(await db.Products.CountAsync() >= 4);
        Assert.True(await db.Suppliers.AnyAsync());
        Assert.True(await db.PurchaseOrders.AnyAsync());
        Assert.True(await db.Customers.AnyAsync());
        Assert.True(await db.CrmTasks.AnyAsync());
        Assert.True(await db.Sales.AnyAsync());
        Assert.True(await db.Lots.AnyAsync());
    }

    [Theory]
    [InlineData(AuthPolicies.Owner)]
    [InlineData(AuthPolicies.Manager)]
    [InlineData(AuthPolicies.Cashier)]
    [InlineData(AuthPolicies.Inventory)]
    public async Task DemoLogin_issues_cookies_and_isDemo_session(string role)
    {
        await SeedDemoAsync();
        var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/demo-login", new { role });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(IsHttpOnlyCookie(response, "tindafy_access"));
        Assert.True(IsHttpOnlyCookie(response, "tindafy_refresh"));

        var session = await response.Content.ReadFromJsonAsync<SessionBody>();
        Assert.NotNull(session);
        Assert.Equal(role, session.Role);
        Assert.True(session.IsDemo);
        Assert.Equal(DemoSeedConstants.OrganizationId, session.OrganizationId);

        var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        var body = await me.Content.ReadFromJsonAsync<SessionBody>();
        Assert.NotNull(body);
        Assert.Equal(role, body.Role);
        Assert.True(body.IsDemo);
    }

    [Fact]
    public async Task DemoLogin_rejects_unknown_role()
    {
        await SeedDemoAsync();
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/demo-login", new { role = "Pharmacist" });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task DemoOutbox_stores_emails_instead_of_external_send()
    {
        await SeedDemoAsync();
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/demo-login", new { role = AuthPolicies.Owner });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var email = scope.ServiceProvider.GetRequiredService<IEmailSender>();
            factory.TenantContext.OrganizationId = DemoSeedConstants.OrganizationId;
            factory.TenantContext.IsDemo = true;
            await email.SendAsync(new EmailMessage(
                "lead@example.com",
                "Welcome to the demo",
                "<p>Hello</p>",
                "Hello"));
        }

        factory.TenantContext.OrganizationId = DemoSeedConstants.OrganizationId;
        factory.TenantContext.IsDemo = true;
        var outbox = await client.GetAsync("/api/demo/outbox");
        Assert.Equal(HttpStatusCode.OK, outbox.StatusCode);
        var messages = await outbox.Content.ReadFromJsonAsync<List<OutboxBody>>();
        Assert.NotNull(messages);
        Assert.Contains(messages, m => m.Subject == "Welcome to the demo" && m.ToAddress == "lead@example.com");
    }

    [Fact]
    public async Task DemoReset_restores_snapshot_and_clears_outbox()
    {
        await SeedDemoAsync();
        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/demo-login", new { role = AuthPolicies.Owner });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        factory.TenantContext.OrganizationId = DemoSeedConstants.OrganizationId;
        factory.TenantContext.IsDemo = true;
        await using (var scope = factory.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var product = await db.Products.FirstAsync();
            product.Name = "Mutated Product Name";
            db.DemoEmailMessages.Add(new DemoEmailMessage
            {
                OrganizationId = DemoSeedConstants.OrganizationId,
                ToAddress = "x@example.com",
                Subject = "temp",
                BodyHtml = "<p>x</p>",
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        var reset = await client.PostAsync("/api/demo/reset", content: null);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);

        factory.TenantContext.OrganizationId = DemoSeedConstants.OrganizationId;
        await using var verify = factory.Services.CreateAsyncScope();
        var verifyDb = verify.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await verifyDb.Products.AnyAsync(p => p.Name == "Mutated Product Name"));
        Assert.Equal(0, await verifyDb.DemoEmailMessages.CountAsync());
        Assert.True(await verifyDb.Products.CountAsync() >= 4);
        Assert.True(await verifyDb.Sales.AnyAsync());
    }

    [Fact]
    public async Task DemoReset_accepts_secret_header_without_session()
    {
        await SeedDemoAsync();
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Demo-Reset-Secret", "test-demo-reset-secret");

        var reset = await client.PostAsync("/api/demo/reset", content: null);
        Assert.Equal(HttpStatusCode.NoContent, reset.StatusCode);
    }

    [Fact]
    public async Task DemoSummary_returns_public_counts()
    {
        await SeedDemoAsync();
        var client = CreateClient();
        var response = await client.GetAsync("/api/demo/summary");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var summary = await response.Content.ReadFromJsonAsync<SummaryBody>();
        Assert.NotNull(summary);
        Assert.Equal(DemoSeedConstants.OrganizationName, summary.OrganizationName);
        Assert.True(summary.BranchCount >= 2);
        Assert.True(summary.ProductCount >= 4);
        Assert.True(summary.CustomerCount >= 1);
    }

    private async Task SeedDemoAsync()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var seeder = scope.ServiceProvider.GetRequiredService<DemoOrgSeeder>();
        await seeder.EnsureSeededAsync(forceReset: true);
    }

    private HttpClient CreateClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", Origin);
        return client;
    }

    private static bool IsHttpOnlyCookie(HttpResponseMessage response, string name)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return false;
        return values.Any(v =>
            v.StartsWith(name + "=", StringComparison.Ordinal)
            && v.Contains("httponly", StringComparison.OrdinalIgnoreCase));
    }

    private sealed record SessionBody(
        Guid UserId,
        Guid OrganizationId,
        string Email,
        string Role,
        bool IsDemo,
        Guid? BranchId);

    private sealed record OutboxBody(
        Guid Id,
        string ToAddress,
        string Subject,
        string BodyHtml,
        string? BodyText,
        DateTimeOffset CreatedAt);

    private sealed record SummaryBody(
        string OrganizationName,
        int BranchCount,
        int ProductCount,
        int CustomerCount,
        int OpenTaskCount);
}
