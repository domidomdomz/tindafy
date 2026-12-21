using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Persistence;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class OrgSettingsTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public OrgSettingsTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task Owner_can_get_and_update_settings()
    {
        var (owner, _) = await RegisterOwner();

        var before = await owner.GetFromJsonAsync<SettingsBody>("/api/org/settings");
        Assert.NotNull(before);
        Assert.Equal("PHP", before.CurrencyCode);

        var put = await owner.PutAsJsonAsync("/api/org/settings", new
        {
            accentColorHex = "#112233",
            taxPercent = 12.5m,
            loyaltyEnabled = true,
            isDemo = true,
        });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);

        var after = await owner.GetFromJsonAsync<SettingsBody>("/api/org/settings");
        Assert.NotNull(after);
        Assert.Equal("#112233", after.AccentColorHex);
        Assert.Equal(12.5m, after.TaxPercent);
        Assert.True(after.LoyaltyEnabled);
        Assert.Equal("PHP", after.CurrencyCode);
        Assert.False(after.IsDemo);
    }

    [Fact]
    public async Task Update_settings_rejects_invalid_values()
    {
        var (owner, _) = await RegisterOwner();
        var bad = await owner.PutAsJsonAsync("/api/org/settings", new { accentColorHex = "red", taxPercent = 101m });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var currency = await owner.PutAsJsonAsync("/api/org/settings", new { currencyCode = "PHPP" });
        Assert.Equal(HttpStatusCode.BadRequest, currency.StatusCode);
    }

    [Fact]
    public async Task Manager_cannot_update_settings_but_can_read()
    {
        var (owner, _) = await RegisterOwner();
        var email = await CreateUser(owner, "Manager");
        var manager = await Login(email);

        var put = await manager.PutAsJsonAsync("/api/org/settings", new { loyaltyEnabled = true });
        Assert.Equal(HttpStatusCode.Forbidden, put.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await manager.GetAsync("/api/org/settings")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/org/users")).StatusCode);
    }

    [Fact]
    public async Task Cross_tenant_branch_access_returns_404()
    {
        var (ownerA, _) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();

        var branchesA = await ownerA.GetFromJsonAsync<List<BranchBody>>("/api/org/branches");
        Assert.NotNull(branchesA);
        var branchA = Assert.Single(branchesA);

        var put = await ownerB.PutAsJsonAsync($"/api/org/branches/{branchA.Id}", new { name = "Hacked", code = "HACK", isActive = true });
        Assert.Equal(HttpStatusCode.NotFound, put.StatusCode);

        var branchesB = await ownerB.GetFromJsonAsync<List<BranchBody>>("/api/org/branches");
        Assert.NotNull(branchesB);
        Assert.DoesNotContain(branchesB, b => b.Id == branchA.Id);

        var unknown = await ownerB.PutAsJsonAsync($"/api/org/branches/{Guid.NewGuid()}", new { name = "X", code = "X", isActive = true });
        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
    }

    [Fact]
    public async Task Owner_creates_and_updates_branch_and_cashier_sees_only_assigned()
    {
        var (owner, _) = await RegisterOwner();
        var created = await owner.PostAsJsonAsync("/api/org/branches", new { name = "Annex", code = "ANNEX" });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var annex = await created.Content.ReadFromJsonAsync<BranchBody>();
        Assert.NotNull(annex);
        Assert.True(annex.IsActive);

        var updated = await owner.PutAsJsonAsync($"/api/org/branches/{annex.Id}", new { name = "Annex 2", code = "ANNEX", isActive = false });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);

        var all = await owner.GetFromJsonAsync<List<BranchBody>>("/api/org/branches");
        Assert.NotNull(all);
        Assert.Equal(2, all.Count);

        var main = all.Single(b => b.Code == "MAIN");
        var email = await CreateUser(owner, "Cashier", [main.Id]);
        var cashier = await Login(email);
        var visible = await cashier.GetFromJsonAsync<List<BranchBody>>("/api/org/branches");
        Assert.NotNull(visible);
        Assert.Equal(main.Id, Assert.Single(visible).Id);
        Assert.Equal(HttpStatusCode.Forbidden,
            (await cashier.PostAsJsonAsync("/api/org/branches", new { name = "Z", code = "Z" })).StatusCode);
    }

    [Fact]
    public async Task Owner_creates_manager_who_can_login()
    {
        var (owner, _) = await RegisterOwner();
        var email = await CreateUser(owner, "Manager");

        var client = CreateClient();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);

        var users = await owner.GetFromJsonAsync<List<UserBody>>("/api/org/users");
        Assert.NotNull(users);
        Assert.Equal(2, users.Count);
        Assert.Contains(users, u => u.Email == email && u.Role == "Manager" && u.IsActive);

        var second = await owner.PostAsJsonAsync("/api/org/users", new { email = $"o-{Guid.NewGuid():N}@example.com", password = Password, role = "Owner" });
        Assert.Equal(HttpStatusCode.BadRequest, second.StatusCode);
    }

    [Fact]
    public async Task Patch_user_assigns_branch_and_select_branch_works()
    {
        var (owner, _) = await RegisterOwner();
        var annexResponse = await owner.PostAsJsonAsync("/api/org/branches", new { name = "Annex", code = "ANNEX" });
        var annex = await annexResponse.Content.ReadFromJsonAsync<BranchBody>();
        Assert.NotNull(annex);

        var email = await CreateUser(owner, "Cashier");
        var users = await owner.GetFromJsonAsync<List<UserBody>>("/api/org/users");
        var user = users!.Single(u => u.Email == email);
        Assert.Empty(user.BranchIds);

        var patch = await owner.PatchAsJsonAsync($"/api/org/users/{user.Id}", new { branchIds = new[] { annex.Id } });
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.UserBranches.IgnoreQueryFilters()
                .AnyAsync(ub => ub.UserId == user.Id && ub.BranchId == annex.Id));
        }

        var cashier = await Login(email);
        var select = await cashier.PostAsJsonAsync("/api/auth/select-branch", new { branchId = annex.Id });
        Assert.Equal(HttpStatusCode.OK, select.StatusCode);

        var off = await owner.PatchAsJsonAsync($"/api/org/users/{user.Id}", new { isActive = false });
        Assert.Equal(HttpStatusCode.OK, off.StatusCode);
        var denied = await CreateClient().PostAsJsonAsync("/api/auth/login", new { email, password = Password });
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
    }

    [Fact]
    public async Task Patch_cross_tenant_user_returns_404()
    {
        var (ownerA, _) = await RegisterOwner();
        var (ownerB, _) = await RegisterOwner();
        var emailA = await CreateUser(ownerA, "Cashier");
        var usersA = await ownerA.GetFromJsonAsync<List<UserBody>>("/api/org/users");
        var target = usersA!.Single(u => u.Email == emailA);

        var patch = await ownerB.PatchAsJsonAsync($"/api/org/users/{target.Id}", new { isActive = false });
        Assert.Equal(HttpStatusCode.NotFound, patch.StatusCode);
    }

    [Fact]
    public async Task Demo_org_blocks_user_mutation_with_403()
    {
        var (owner, orgId) = await RegisterOwner();
        var email = await CreateUser(owner, "Cashier");
        var users = await owner.GetFromJsonAsync<List<UserBody>>("/api/org/users");
        var target = users!.Single(u => u.Email == email);

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            await db.Organizations.Where(o => o.Id == orgId).ExecuteUpdateAsync(s => s.SetProperty(o => o.IsDemo, true));
        }

        // New session picks up is_demo claim.
        var demoOwner = CreateClient();
        // owner email is unknown here; refresh issues a new access token carrying is_demo.
        var refreshed = await owner.PostAsync("/api/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.OK, refreshed.StatusCode);

        var patch = await owner.PatchAsJsonAsync($"/api/org/users/{target.Id}", new { isActive = false });
        Assert.Equal(HttpStatusCode.Forbidden, patch.StatusCode);
        Assert.NotNull(demoOwner);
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

    private sealed record SettingsBody(
        string Name, string CurrencyCode, string AccentColorHex, decimal TaxPercent, bool LoyaltyEnabled, bool IsDemo);

    private sealed record BranchBody(Guid Id, string Name, string Code, bool IsActive);

    private sealed record UserBody(Guid Id, string Email, string Role, bool IsActive, Guid[] BranchIds);
}

