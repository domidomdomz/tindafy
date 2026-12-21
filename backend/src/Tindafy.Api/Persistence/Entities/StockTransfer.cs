using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

public class StockTransfer : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid FromBranchId { get; set; }
    public Guid ToBranchId { get; set; }
    public Guid ActorUserId { get; set; }
    public string? Notes { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<StockTransferLine> Lines { get; set; } = [];
}
