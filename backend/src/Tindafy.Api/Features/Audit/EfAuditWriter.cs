using Tindafy.Api.Common.Audit;
using Tindafy.Api.Common.Time;
using Tindafy.Api.Persistence;
using Tindafy.Api.Persistence.Entities;

namespace Tindafy.Api.Features.Audit;

public sealed class EfAuditWriter(AppDbContext db, IClock clock) : IAuditWriter
{
    public void Write(
        Guid organizationId,
        Guid actorUserId,
        string action,
        string entityType,
        Guid entityId,
        string? details = null,
        DateTimeOffset? createdAt = null)
    {
        db.AuditEntries.Add(new AuditEntry
        {
            OrganizationId = organizationId,
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Details = details,
            CreatedAt = createdAt ?? clock.UtcNow,
        });
    }
}
