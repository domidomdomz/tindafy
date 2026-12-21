using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class UserBranch : ITenantOwned
{
    public Guid UserId { get; set; }
    public Guid BranchId { get; set; }
    public Guid OrganizationId { get; set; }
}
