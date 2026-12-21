using Microsoft.AspNetCore.Identity;
using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class AppUser : IdentityUser<Guid>, ITenantOwned
{
    public Guid OrganizationId { get; set; }
    public string Role { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
}
