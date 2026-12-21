using System.Security.Claims;

namespace Tindafy.Api.Common.Tenancy;

public sealed class HttpTenantContext(IHttpContextAccessor httpContextAccessor) : ITenantContext
{
    public Guid? OrganizationId => GetGuidClaim("org_id");

    public Guid? UserId => GetGuidClaim("uid");

    public string? Role => GetClaimValue("role");

    public bool IsDemo =>
        bool.TryParse(GetClaimValue("is_demo"), out var isDemo) && isDemo;

    public Guid? BranchId => GetGuidClaim("branch_id");

    public Guid RequireOrganizationId() =>
        OrganizationId
        ?? throw new InvalidOperationException("Required claim 'org_id' is missing or invalid.");

    public Guid RequireUserId() =>
        UserId
        ?? throw new InvalidOperationException("Required claim 'uid' is missing or invalid.");

    public Guid RequireBranchId() =>
        BranchId
        ?? throw new InvalidOperationException("Required claim 'branch_id' is missing or invalid.");

    private string? GetClaimValue(string claimType) =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(claimType);

    private Guid? GetGuidClaim(string claimType)
    {
        var value = GetClaimValue(claimType);
        return Guid.TryParse(value, out var guid) ? guid : null;
    }
}