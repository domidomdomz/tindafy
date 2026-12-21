namespace Tindafy.Api.Common.Tenancy;

public interface ITenantContext
{
    Guid? OrganizationId { get; }
    Guid? UserId { get; }
    string? Role { get; }
    bool IsDemo { get; }
    Guid? BranchId { get; }
    Guid RequireOrganizationId();
    Guid RequireUserId();
    Guid RequireBranchId();
}