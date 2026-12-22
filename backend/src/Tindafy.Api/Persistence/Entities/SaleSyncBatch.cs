using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

/// <summary>
/// Server log of an offline sale sync attempt (idempotency / debug).
/// </summary>
public class SaleSyncBatch : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid BranchId { get; set; }
    public Guid ActorUserId { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public int RequestedCount { get; set; }
    public int AcceptedCount { get; set; }
    public int DuplicateCount { get; set; }
    public int RejectedCount { get; set; }

    public List<SaleSyncBatchItem> Items { get; set; } = [];
}
