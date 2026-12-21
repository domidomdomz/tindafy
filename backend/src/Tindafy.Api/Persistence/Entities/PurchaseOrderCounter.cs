using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

/// <summary>Per-organization yearly sequence for purchase-order numbers.</summary>
public class PurchaseOrderCounter : ITenantOwned
{
    public Guid OrganizationId { get; set; }
    public int Year { get; set; }
    public int LastValue { get; set; }
}
