using Tindafy.Api.Common.Tenancy;

namespace Tindafy.Api.Persistence.Entities;

/// <summary>
/// Minimal append-only audit row for sensitive mutations (expanded in Phase 5).
/// </summary>
public class AuditEntry : ITenantOwned
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrganizationId { get; set; }
    public Guid ActorUserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid EntityId { get; set; }
    public string? Details { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
