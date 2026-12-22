namespace Tindafy.Api.Common.Audit;

/// <summary>
/// Append-only audit seam for sensitive mutations. Implementations stage rows;
/// callers own <c>SaveChanges</c> / transactions.
/// </summary>
public interface IAuditWriter
{
    void Write(
        Guid organizationId,
        Guid actorUserId,
        string action,
        string entityType,
        Guid entityId,
        string? details = null,
        DateTimeOffset? createdAt = null);
}
