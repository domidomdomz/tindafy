namespace Tindafy.Api.Common.Tenancy;

public interface ITenantOwned
{
    Guid OrganizationId { get; set; }
}