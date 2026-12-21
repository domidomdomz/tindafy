using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

// Minimal shell for supplier reference checks; Task 2.5 expands purchasing workflow fields.
public class PurchaseOrder : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid BranchId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Status { get; set; } = "Draft";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
