using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Tindafy.Api.Common.Auth;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;
using Tindafy.IntegrationTests.Infrastructure;

namespace Tindafy.IntegrationTests.Features;

public class AuthTests : IClassFixture<TindafyWebAppFactory>
{
    private const string Password = "Password123!";
    private const string Origin = "http://localhost:3000";
    private readonly TindafyWebAppFactory factory;

    public AuthTests(TindafyWebAppFactory factory)
    {
        this.factory = factory;
        factory.TenantContext.OrganizationId = null;
        factory.TenantContext.UserId = null;
        factory.TenantContext.Role = null;
        factory.TenantContext.BranchId = null;
        factory.TenantContext.IsDemo = false;
    }

    [Fact]
    public async Task RegisterOrg_creates_org_default_branch_and_sets_httponly_cookies()
    {
        var email = UniqueEmail();
        var client = CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Acme Pharmacy",
            email,
            password = Password,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.True(IsHttpOnlyCookie(response, "tindafy_access"));
        Assert.True(IsHttpOnlyCookie(response, "tindafy_refresh"));
        Assert.True(HasSameSiteLax(response, "tindafy_access"));
        Assert.True(HasSameSiteLax(response, "tindafy_refresh"));

        var refresh = ReadSetCookie(response, "tindafy_refresh");
        Assert.False(string.IsNullOrWhiteSpace(refresh));

        var meResponse = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var me = await meResponse.Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);
        Assert.Equal(email, me.Email);
        Assert.Equal(AuthPolicies.Owner, me.Role);
        Assert.False(me.IsDemo);
        Assert.NotEqual(Guid.Empty, me.OrganizationId);
        Assert.NotEqual(Guid.Empty, me.UserId);

        factory.TenantContext.OrganizationId = me.OrganizationId;
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var org = await db.Organizations.SingleAsync(o => o.Id == me.OrganizationId);
        Assert.Equal("Acme Pharmacy", org.Name);
        Assert.Equal("PHP", org.CurrencyCode);

        var branch = await db.Branches.SingleAsync();
        Assert.Equal("Main", branch.Name);
        Assert.Equal("MAIN", branch.Code);
        Assert.Equal(me.OrganizationId, branch.OrganizationId);

        var user = await db.Users.SingleAsync();
        Assert.Equal(AuthPolicies.Owner, user.Role);
        Assert.Equal(me.OrganizationId, user.OrganizationId);
        Assert.True(user.IsActive);

        var membership = await db.UserBranches.SingleAsync();
        Assert.Equal(user.Id, membership.UserId);
        Assert.Equal(branch.Id, membership.BranchId);

        var stored = await db.RefreshTokens.SingleAsync();
        Assert.NotEqual(refresh, stored.TokenHash);
        Assert.Equal(64, stored.TokenHash.Length);
        Assert.False(stored.IsRevoked);
        Assert.NotEqual(Guid.Empty, stored.FamilyId);
        Assert.True(stored.ExpiresAt > stored.CreatedAt);
    }

    [Fact]
    public async Task RegisterOrg_rejects_duplicate_email_with_409()
    {
        var email = UniqueEmail();
        var client = CreateClient();
        var first = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "First Pharmacy",
            email,
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var duplicate = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Second Pharmacy",
            email,
            password = Password,
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Contains("problem", duplicate.Content.Headers.ContentType?.MediaType, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Login_returns_401_for_invalid_password()
    {
        var email = UniqueEmail();
        var client = CreateClient();
        var registered = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Login Pharmacy",
            email,
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        var login = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email,
            password = "WrongPassword123!",
        });

        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
    }

    [Fact]
    public async Task Refresh_rotates_token_and_rejects_reused_token()
    {
        var client = CreateClient();
        var registered = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Refresh Pharmacy",
            email = UniqueEmail(),
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        var original = ReadSetCookie(registered, "tindafy_refresh");
        Assert.False(string.IsNullOrWhiteSpace(original));

        var rotated = await client.PostAsync("/api/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var next = ReadSetCookie(rotated, "tindafy_refresh");
        Assert.False(string.IsNullOrWhiteSpace(next));
        Assert.NotEqual(original, next);
        Assert.True(IsHttpOnlyCookie(rotated, "tindafy_refresh"));
        Assert.True(IsHttpOnlyCookie(rotated, "tindafy_access"));

        var replay = CreateClient();
        replay.DefaultRequestHeaders.Add("Cookie", $"tindafy_refresh={original}");
        var rejected = await replay.PostAsync("/api/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);

        var afterReuse = await client.PostAsync("/api/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, afterReuse.StatusCode);
    }

    [Fact]
    public async Task Refresh_restores_branch_id_when_access_cookie_is_missing()
    {
        var client = CreateClient();
        var registered = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Refresh Branch Pharmacy",
            email = UniqueEmail(),
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        var refresh = ReadSetCookie(registered, "tindafy_refresh");
        Assert.False(string.IsNullOrWhiteSpace(refresh));

        var me = await (await client.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);

        factory.TenantContext.OrganizationId = me.OrganizationId;
        Guid branchId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            branchId = await db.Branches.Select(b => b.Id).SingleAsync();
        }

        factory.TenantContext.OrganizationId = null;
        var selected = await client.PostAsJsonAsync("/api/auth/select-branch", new { branchId });
        Assert.Equal(HttpStatusCode.OK, selected.StatusCode);

        var withoutAccess = CreateClient();
        withoutAccess.DefaultRequestHeaders.Add("Cookie", $"tindafy_refresh={refresh}");
        var rotated = await withoutAccess.PostAsync("/api/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);

        var access = ReadSetCookie(rotated, "tindafy_access");
        Assert.False(string.IsNullOrWhiteSpace(access));

        var meClient = CreateClient();
        meClient.DefaultRequestHeaders.Add("Cookie", $"tindafy_access={access}");
        var after = await meClient.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
        var body = await after.Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(body);
        Assert.Equal(branchId, body.BranchId);
    }

    [Fact]
    public async Task SelectBranch_rejects_unassigned_branch_with_403_or_404()
    {
        var email = UniqueEmail();
        var client = CreateClient();
        var registered = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Branch Pharmacy",
            email,
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        var me = await (await client.GetAsync("/api/auth/me")).Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);

        var otherBranchId = Guid.NewGuid();
        factory.TenantContext.OrganizationId = me.OrganizationId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Branches.Add(new Branch
            {
                Id = otherBranchId,
                OrganizationId = me.OrganizationId,
                Name = "Annex",
                Code = "ANNEX",
            });
            await db.SaveChangesAsync();
        }

        factory.TenantContext.OrganizationId = null;
        var response = await client.PostAsJsonAsync("/api/auth/select-branch", new { branchId = otherBranchId });
        Assert.True(
            response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.NotFound,
            $"Expected 403 or 404 but got {(int)response.StatusCode}.");
    }

    [Fact]
    public async Task Me_returns_401_when_unauthenticated_and_200_when_authenticated()
    {
        var anonymous = CreateClient();
        var unauthenticated = await anonymous.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
        Assert.Contains("problem+json", unauthenticated.Content.Headers.ContentType?.MediaType ?? "", StringComparison.Ordinal);
        await using var unauthStream = await unauthenticated.Content.ReadAsStreamAsync();
        using var unauthDoc = await System.Text.Json.JsonDocument.ParseAsync(unauthStream);
        Assert.Equal("auth.unauthenticated", unauthDoc.RootElement.GetProperty("code").GetString());
        Assert.True(unauthDoc.RootElement.TryGetProperty("resolution", out _));
        Assert.True(unauthDoc.RootElement.TryGetProperty("message", out _));

        var email = UniqueEmail();
        var client = CreateClient();
        var registered = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Me Pharmacy",
            email,
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);

        var authenticated = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.OK, authenticated.StatusCode);
        var me = await authenticated.Content.ReadFromJsonAsync<MeBody>();
        Assert.NotNull(me);
        Assert.Equal(email, me.Email);
        Assert.Equal(AuthPolicies.Owner, me.Role);
    }

    [Fact]
    public async Task Logout_revokes_refresh_and_me_returns_401()
    {
        var client = CreateClient();
        var registered = await client.PostAsJsonAsync("/api/auth/register-org", new
        {
            organizationName = "Logout Pharmacy",
            email = UniqueEmail(),
            password = Password,
        });
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        var refresh = ReadSetCookie(registered, "tindafy_refresh");
        Assert.False(string.IsNullOrWhiteSpace(refresh));

        var logout = await client.PostAsync("/api/auth/logout", content: null);
        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);

        var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);

        var replay = CreateClient();
        replay.DefaultRequestHeaders.Add("Cookie", $"tindafy_refresh={refresh}");
        var rejected = await replay.PostAsync("/api/auth/refresh", content: null);
        Assert.Equal(HttpStatusCode.Unauthorized, rejected.StatusCode);
    }

    private HttpClient CreateClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", Origin);
        return client;
    }

    private static string UniqueEmail() => $"owner-{Guid.NewGuid():N}@example.com";

    private static string? ReadSetCookie(HttpResponseMessage response, string name)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return null;

        foreach (var value in values)
        {
            var pair = value.Split(';', 2)[0].Split('=', 2);
            if (pair.Length == 2 && pair[0].Trim().Equals(name, StringComparison.Ordinal))
                return pair[1].Trim();
        }

        return null;
    }

    private static bool IsHttpOnlyCookie(HttpResponseMessage response, string name) =>
        CookieHeader(response, name)?.Contains("httponly", StringComparison.OrdinalIgnoreCase) == true;

    private static bool HasSameSiteLax(HttpResponseMessage response, string name)
    {
        var header = CookieHeader(response, name);
        return header is not null && header.Contains("samesite=lax", StringComparison.OrdinalIgnoreCase);
    }

    private static string? CookieHeader(HttpResponseMessage response, string name)
    {
        if (!response.Headers.TryGetValues("Set-Cookie", out var values))
            return null;

        return values.FirstOrDefault(value => value.StartsWith(name + "=", StringComparison.Ordinal));
    }

    private sealed record MeBody(
        Guid UserId,
        Guid OrganizationId,
        string Email,
        string Role,
        bool IsDemo,
        Guid? BranchId);
}
