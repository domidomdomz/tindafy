using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class AuditListTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public AuditListTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Owner_lists_audit_newest_first_with_before_cursor()
    {
        var (owner, orgId) = await RegisterOwner();
        var me = await (await owner.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);

        var t1 = DateTimeOffset.Parse("2026-12-20T10:00:00Z");
        var t2 = DateTimeOffset.Parse("2026-12-21T10:00:00Z");
        var t3 = DateTimeOffset.Parse("2026-12-22T10:00:00Z");
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var id3 = Guid.NewGuid();

        factory.TenantContext.OrganizationId = orgId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AuditEntries.AddRange(
                new AuditEntry
                {
                    Id = id1,
                    OrganizationId = orgId,
                    ActorUserId = me.UserId,
                    Action = "org.settings.update",
                    EntityType = nameof(Organization),
                    EntityId = orgId,
                    CreatedAt = t1,
                },
                new AuditEntry
                {
                    Id = id2,
                    OrganizationId = orgId,
                    ActorUserId = me.UserId,
                    Action = "stock.adjust",
                    EntityType = nameof(StockItem),
                    EntityId = Guid.NewGuid(),
                    Details = "delta=1",
                    CreatedAt = t2,
                },
                new AuditEntry
                {
                    Id = id3,
                    OrganizationId = orgId,
                    ActorUserId = me.UserId,
                    Action = "sale.void",
                    EntityType = nameof(Sale),
                    EntityId = Guid.NewGuid(),
                    CreatedAt = t3,
                });
            await db.SaveChangesAsync();
        }

        factory.TenantContext.OrganizationId = null;

        var page1 = await owner.GetFromJsonAsync<AuditListBody>("/api/audit?take=2");
        Assert.NotNull(page1);
        Assert.Equal(2, page1.Items.Count);
        Assert.Equal(id3, page1.Items[0].Id);
        Assert.Equal("sale.void", page1.Items[0].Action);
        Assert.Equal(id2, page1.Items[1].Id);

        var before = Uri.EscapeDataString(page1.Items[^1].CreatedAt.ToString("O"));
        var page2 = await owner.GetFromJsonAsync<AuditListBody>($"/api/audit?take=2&before={before}");
        Assert.NotNull(page2);
        Assert.Equal(id1, Assert.Single(page2.Items).Id);
        Assert.Equal(me.UserId, page2.Items[0].ActorUserId);
        Assert.Equal(nameof(Organization), page2.Items[0].EntityType);
    }

    [Fact]
    public async Task Non_owners_forbidden_and_empty_org_returns_empty_list()
    {
        var (owner, _) = await RegisterOwner();
        var empty = await owner.GetFromJsonAsync<AuditListBody>("/api/audit");
        Assert.NotNull(empty);
        Assert.Empty(empty.Items);

        var managerEmail = await CreateUser(owner, "Manager");
        var cashierEmail = await CreateUser(owner, "Cashier");
        var inventoryEmail = await CreateUser(owner, "Inventory");
        var manager = await Login(managerEmail);
        var cashier = await Login(cashierEmail);
        var inventory = await Login(inventoryEmail);

        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/audit")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await cashier.GetAsync("/api/audit")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await inventory.GetAsync("/api/audit")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync("/api/audit")).StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_audit_entries_are_not_visible()
    {
        var (ownerA, orgA) = await RegisterOwner();
        var (ownerB, orgB) = await RegisterOwner();
        var meA = await (await ownerA.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(meA);

        factory.TenantContext.OrganizationId = orgA;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.AuditEntries.Add(new AuditEntry
            {
                OrganizationId = orgA,
                ActorUserId = meA.UserId,
                Action = "org.settings.update",
                EntityType = nameof(Organization),
                EntityId = orgA,
                CreatedAt = DateTimeOffset.UtcNow,
            });
            await db.SaveChangesAsync();
        }

        factory.TenantContext.OrganizationId = null;

        var listB = await ownerB.GetFromJsonAsync<AuditListBody>("/api/audit");
        Assert.NotNull(listB);
        Assert.Empty(listB.Items);

        var listA = await ownerA.GetFromJsonAsync<AuditListBody>("/api/audit");
        Assert.NotNull(listA);
        Assert.Single(listA.Items);
        _ = orgB;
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

    private async Task<string> CreateUser(HttpClient owner, string role)
    {
        var email = $"{role.ToLowerInvariant()}-{Guid.NewGuid():N}@example.com";
        var response = await owner.PostAsJsonAsync("/api/org/users", new
        {
            email,
            password = Password,
            role,
            branchIds = Array.Empty<Guid>(),
        });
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

    private sealed record AuditEntryBody(
        Guid Id,
        Guid ActorUserId,
        string Action,
        string EntityType,
        Guid EntityId,
        string? Details,
        DateTimeOffset CreatedAt);

    private sealed record AuditListBody(List<AuditEntryBody> Items);
}
