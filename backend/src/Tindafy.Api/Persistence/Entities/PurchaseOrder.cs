using Tindafy.Api.Common.Tenancy;
using Tindafy.Api.Domain.Pos;

namespace Tindafy.Api.Persistence.Entities;

public class PurchaseOrder : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid SupplierId { get; set; }
    public Guid BranchId { get; set; }
    public string Number { get; set; } = string.Empty;
    public string Status { get; set; } = PurchaseOrderStatuses.Draft;
    public DateOnly? ExpectedDate { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset? OrderedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }
    public DateTimeOffset? ClosedShortAt { get; set; }
    public Guid? ClosedShortByUserId { get; set; }
    public uint Version { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<PurchaseOrderLine> Lines { get; set; } = [];
}
